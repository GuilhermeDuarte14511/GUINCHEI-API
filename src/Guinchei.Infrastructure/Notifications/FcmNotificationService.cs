using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Google.Apis.Auth.OAuth2;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Models;
using Guinchei.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Guinchei.Infrastructure.Notifications;

public sealed class FcmNotificationService : INotificationService
{
    private const string DefaultLegacyEndpoint = "https://fcm.googleapis.com/fcm/send";
    private const string FcmScope = "https://www.googleapis.com/auth/firebase.messaging";
    private const int MaxTokensPerRequest = 500;

    private readonly GuincheiDbContext _dbContext;
    private readonly HttpClient _httpClient;
    private readonly ILogger<FcmNotificationService> _logger;
    private readonly IOptionsMonitor<NotificationOptions> _notificationOptions;

    public FcmNotificationService(
        GuincheiDbContext dbContext,
        HttpClient httpClient,
        ILogger<FcmNotificationService> logger,
        IOptionsMonitor<NotificationOptions> notificationOptions)
    {
        _dbContext = dbContext;
        _httpClient = httpClient;
        _logger = logger;
        _notificationOptions = notificationOptions;
    }

    public Task SendToAccountAsync(Guid accountId, NotificationMessage message, CancellationToken cancellationToken)
    {
        return SendToManyAsync([accountId], message, cancellationToken);
    }

    public async Task SendToManyAsync(
        IReadOnlyCollection<Guid> accountIds,
        NotificationMessage message,
        CancellationToken cancellationToken)
    {
        var distinctAccountIds = accountIds
            .Where(accountId => accountId != Guid.Empty)
            .Distinct()
            .ToArray();

        if (distinctAccountIds.Length == 0)
        {
            return;
        }

        var options = _notificationOptions.CurrentValue;
        if (!options.Fcm.Enabled)
        {
            _logger.LogDebug(
                "FCM notification skipped because it is disabled. Accounts: {AccountsCount}.",
                distinctAccountIds.Length);
            return;
        }

        var authentication = await ResolveAuthenticationAsync(options.Fcm, cancellationToken);
        if (authentication is null)
        {
            return;
        }

        var tokens = await _dbContext.Devices
            .AsNoTracking()
            .Where(device => device.IsActive && distinctAccountIds.Contains(device.AccountId))
            .Select(device => device.PushToken)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        if (tokens.Length == 0)
        {
            _logger.LogDebug(
                "No active push tokens found for notification. Accounts: {AccountsCount}.",
                distinctAccountIds.Length);
            return;
        }

        if (authentication.Mode == FcmAuthenticationMode.LegacyServerKey)
        {
            foreach (var tokenChunk in tokens.Chunk(MaxTokensPerRequest))
            {
                await SendLegacyChunkAsync(tokenChunk, message, authentication, cancellationToken);
            }

            return;
        }

        foreach (var pushToken in tokens)
        {
            await SendServiceAccountMessageAsync(pushToken, message, authentication, cancellationToken);
        }
    }

    private async Task<FcmAuthentication?> ResolveAuthenticationAsync(FcmOptions fcmOptions, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(fcmOptions.ServiceAccountJsonPath))
        {
            if (string.IsNullOrWhiteSpace(fcmOptions.ProjectId))
            {
                _logger.LogWarning("FCM ProjectId is required when ServiceAccountJsonPath is configured.");
                return null;
            }

            if (!File.Exists(fcmOptions.ServiceAccountJsonPath))
            {
                _logger.LogWarning("FCM service account json was not found at '{ServiceAccountJsonPath}'.", fcmOptions.ServiceAccountJsonPath);
                return null;
            }

            try
            {
                var credential = GoogleCredential.FromFile(fcmOptions.ServiceAccountJsonPath);
                if (credential.IsCreateScopedRequired)
                {
                    credential = credential.CreateScoped(FcmScope);
                }

                var accessToken = await credential.UnderlyingCredential.GetAccessTokenForRequestAsync(null, cancellationToken);
                if (string.IsNullOrWhiteSpace(accessToken))
                {
                    _logger.LogWarning("Unable to obtain FCM access token from service account credentials.");
                    return null;
                }

                var endpoint = string.IsNullOrWhiteSpace(fcmOptions.Endpoint) ||
                               string.Equals(fcmOptions.Endpoint, DefaultLegacyEndpoint, StringComparison.OrdinalIgnoreCase)
                    ? $"https://fcm.googleapis.com/v1/projects/{fcmOptions.ProjectId}/messages:send"
                    : fcmOptions.Endpoint;

                return new FcmAuthentication(FcmAuthenticationMode.ServiceAccountBearer, endpoint, $"Bearer {accessToken}");
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Unable to prepare FCM service account authentication.");
                return null;
            }
        }

        if (string.IsNullOrWhiteSpace(fcmOptions.ServerKey))
        {
            _logger.LogWarning("FCM server key is not configured. Notification was not sent.");
            return null;
        }

        return new FcmAuthentication(
            FcmAuthenticationMode.LegacyServerKey,
            string.IsNullOrWhiteSpace(fcmOptions.Endpoint) ? DefaultLegacyEndpoint : fcmOptions.Endpoint,
            $"key={fcmOptions.ServerKey}");
    }

    private async Task SendLegacyChunkAsync(
        string[] pushTokens,
        NotificationMessage message,
        FcmAuthentication authentication,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, authentication.Endpoint);
        request.Headers.TryAddWithoutValidation("Authorization", authentication.AuthorizationHeaderValue);

        var payload = new FcmLegacyRequest(
            pushTokens,
            new FcmNotification(message.Title, message.Body),
            new Dictionary<string, string>(message.Data));

        request.Content = JsonContent.Create(payload);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            _logger.LogInformation("FCM legacy notification sent successfully to {TokenCount} token(s).", pushTokens.Length);
            return;
        }

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogWarning(
            "FCM legacy notification failed. StatusCode: {StatusCode}, Response: {Response}",
            (int)response.StatusCode,
            responseContent);
    }

    private async Task SendServiceAccountMessageAsync(
        string pushToken,
        NotificationMessage message,
        FcmAuthentication authentication,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, authentication.Endpoint);
        request.Headers.TryAddWithoutValidation("Authorization", authentication.AuthorizationHeaderValue);

        var payload = new FcmV1Request(
            new FcmV1Message(
                pushToken,
                new FcmNotification(message.Title, message.Body),
                new Dictionary<string, string>(message.Data)));

        request.Content = JsonContent.Create(payload);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            _logger.LogInformation("FCM v1 notification sent successfully.");
            return;
        }

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogWarning(
            "FCM v1 notification failed. StatusCode: {StatusCode}, Response: {Response}",
            (int)response.StatusCode,
            responseContent);
    }

    private sealed record FcmLegacyRequest(
        [property: JsonPropertyName("registration_ids")]
        IReadOnlyCollection<string> RegistrationIds,
        [property: JsonPropertyName("notification")]
        FcmNotification Notification,
        [property: JsonPropertyName("data")]
        IReadOnlyDictionary<string, string> Data);

    private sealed record FcmV1Request(
        [property: JsonPropertyName("message")]
        FcmV1Message Message);

    private sealed record FcmV1Message(
        [property: JsonPropertyName("token")]
        string Token,
        [property: JsonPropertyName("notification")]
        FcmNotification Notification,
        [property: JsonPropertyName("data")]
        IReadOnlyDictionary<string, string> Data);

    private sealed record FcmNotification(
        [property: JsonPropertyName("title")]
        string Title,
        [property: JsonPropertyName("body")]
        string Body);

    private sealed record FcmAuthentication(
        FcmAuthenticationMode Mode,
        string Endpoint,
        string AuthorizationHeaderValue);

    private enum FcmAuthenticationMode
    {
        LegacyServerKey = 1,
        ServiceAccountBearer = 2
    }
}
