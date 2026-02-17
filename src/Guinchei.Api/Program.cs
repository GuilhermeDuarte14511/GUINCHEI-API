using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation.AspNetCore;
using Guinchei.Api.Authentication;
using Guinchei.Api.Authorization;
using Guinchei.Api.Middleware;
using Guinchei.Api.Realtime;
using Guinchei.Api.Security;
using Guinchei.Api.Serialization;
using Guinchei.Api.Swagger;
using Guinchei.Application;
using Guinchei.Application.Common.Events;
using Guinchei.Application.Common.Interfaces;
using Guinchei.Application.Common.Telemetry;
using Guinchei.Application.Dispatch;
using Guinchei.Application.Rides.Events;
using Guinchei.Domain.Identity;
using Guinchei.Infrastructure;
using Guinchei.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Serilog;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((_, _, loggerConfiguration) =>
{
    loggerConfiguration
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Service", "Guinchei.Api")
        .WriteTo.Console();
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new PaymentMethodJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new PaymentStatusJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(new PaymentMethodJsonConverter());
        options.PayloadSerializerOptions.Converters.Add(new PaymentStatusJsonConverter());
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("Guinchei.Api"))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddConsoleExporter();
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddMeter(TelemetryMeters.Rides)
            .AddConsoleExporter();
    });

builder.Services.Configure<DispatchOptions>(builder.Configuration.GetSection(DispatchOptions.SectionName));
var rateLimitingOptions = builder.Configuration.GetSection("RateLimiting").Get<RateLimitingOptions>() ?? new RateLimitingOptions();
builder.Services.Configure<RateLimitingOptions>(builder.Configuration.GetSection("RateLimiting"));

var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
builder.Services.Configure<JwtOptions>(jwtSection);
var jwtOptions = jwtSection.Get<JwtOptions>() ?? throw new InvalidOperationException("As configurações de JWT são obrigatórias.");

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(15)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrWhiteSpace(accessToken) && path.StartsWithSegments("/hubs/ride"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(PolicyNames.RiderOnly, policy => policy.Requirements.Add(new RiderProfileRequirement()));
    options.AddPolicy(PolicyNames.DriverOnly, policy => policy.Requirements.Add(new ApprovedDriverRequirement()));
    options.AddPolicy(PolicyNames.AdminOnly, policy => policy.RequireRole(RoleNames.Admin));
});

builder.Services.AddRateLimiter(rateLimiterOptions =>
{
    rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    rateLimiterOptions.OnRejected = static (context, _) =>
    {
        context.HttpContext.Response.Headers.Append("Retry-After", "5");
        return ValueTask.CompletedTask;
    };

    rateLimiterOptions.AddPolicy("driver-location", httpContext =>
    {
        var partitionKey = ResolvePartitionKey(httpContext, "driver-location");
        var driverLocationPermitLimit = Math.Max(rateLimitingOptions.DriverLocation.PermitLimit, 1);
        var driverLocationWindowSeconds = Math.Max(rateLimitingOptions.DriverLocation.WindowSeconds, 1);

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = driverLocationPermitLimit,
                Window = TimeSpan.FromSeconds(driverLocationWindowSeconds),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    rateLimiterOptions.AddPolicy("rider-create-ride", httpContext =>
    {
        var partitionKey = ResolvePartitionKey(httpContext, "rider-create-ride");
        var riderCreateRidePermitLimit = Math.Max(rateLimitingOptions.RiderCreateRide.PermitLimit, 1);
        var riderCreateRideWindowSeconds = Math.Max(rateLimitingOptions.RiderCreateRide.WindowSeconds, 1);

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = riderCreateRidePermitLimit,
                Window = TimeSpan.FromSeconds(riderCreateRideWindowSeconds),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Guinchei API",
        Version = "v1"
    });

    options.SchemaFilter<RequestExampleSchemaFilter>();

    var securityScheme = new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "JWT Authorization header using the Bearer scheme.",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new Microsoft.OpenApi.Models.OpenApiReference
        {
            Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    options.AddSecurityDefinition("Bearer", securityScheme);

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        [securityScheme] = []
    });
});

builder.Services.AddSingleton<ITokenIssuer, JwtTokenGenerator>();
builder.Services.AddScoped<IAuthorizationHandler, RiderProfileRequirementHandler>();
builder.Services.AddScoped<IAuthorizationHandler, ApprovedDriverRequirementHandler>();
builder.Services.AddScoped<SignalREventHandler>();
builder.Services.AddScoped<IEventHandler<RideCreatedIntegrationEvent>>(serviceProvider => serviceProvider.GetRequiredService<SignalREventHandler>());
builder.Services.AddScoped<IEventHandler<RideOfferedIntegrationEvent>>(serviceProvider => serviceProvider.GetRequiredService<SignalREventHandler>());
builder.Services.AddScoped<IEventHandler<RideAcceptedIntegrationEvent>>(serviceProvider => serviceProvider.GetRequiredService<SignalREventHandler>());
builder.Services.AddScoped<IEventHandler<RideStatusChangedIntegrationEvent>>(serviceProvider => serviceProvider.GetRequiredService<SignalREventHandler>());
builder.Services.AddScoped<IEventHandler<RideCanceledIntegrationEvent>>(serviceProvider => serviceProvider.GetRequiredService<SignalREventHandler>());
builder.Services.AddScoped<IEventHandler<RideExpiredIntegrationEvent>>(serviceProvider => serviceProvider.GetRequiredService<SignalREventHandler>());
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

await ApplyMigrationsWithRetryAsync(app.Services, app.Logger, app.Lifetime.ApplicationStopping);

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = static (diagnosticContext, httpContext) =>
    {
        var accountIdValue = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? httpContext.User.FindFirstValue(ClaimTypes.Name)
                             ?? httpContext.User.FindFirstValue("sub");

        diagnosticContext.Set("CorrelationId", httpContext.TraceIdentifier);
        diagnosticContext.Set("RequestPath", httpContext.Request.Path);

        if (!string.IsNullOrWhiteSpace(accountIdValue))
        {
            diagnosticContext.Set("AccountId", accountIdValue);
        }
    };
});
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger(options =>
{
    options.RouteTemplate = "openapi/{documentName}.json";
});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapScalarApiReference("/docs", options =>
{
    options.WithTitle("Guinchei API");
    options.WithOpenApiRoutePattern("/openapi/{documentName}.json");
});

app.MapHub<RideHub>("/hubs/ride").RequireAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/docs"));

await app.RunAsync();

static async Task ApplyMigrationsWithRetryAsync(
    IServiceProvider services,
    Microsoft.Extensions.Logging.ILogger logger,
    CancellationToken cancellationToken)
{
    const int maxAttempts = 20;

    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            await DatabaseInitializer.MigrateAsync(services, cancellationToken);
            logger.LogInformation("Migrações do banco aplicadas com sucesso.");
            return;
        }
        catch (Exception exception) when (attempt < maxAttempts)
        {
            logger.LogWarning(
                exception,
                "Falha ao aplicar migrações (tentativa {Attempt}/{MaxAttempts}). Nova tentativa em 3 segundos.",
                attempt,
                maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
        }
    }

    throw new InvalidOperationException("Não foi possível aplicar as migrações do banco após múltiplas tentativas.");
}

static string ResolvePartitionKey(HttpContext httpContext, string policy)
{
    var accountIdValue = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? httpContext.User.FindFirstValue(ClaimTypes.Name)
                         ?? httpContext.User.FindFirstValue("sub");

    if (!string.IsNullOrWhiteSpace(accountIdValue))
    {
        return $"{policy}:{accountIdValue}";
    }

    var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
    return $"{policy}:{ip}";
}

