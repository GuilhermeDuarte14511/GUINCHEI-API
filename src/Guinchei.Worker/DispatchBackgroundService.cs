using Guinchei.Application.Dispatch;
using Microsoft.Extensions.Options;

namespace Guinchei.Worker;

public sealed class DispatchBackgroundService : BackgroundService
{
    private readonly ILogger<DispatchBackgroundService> _logger;
    private readonly DispatchOptions _dispatchOptions;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public DispatchBackgroundService(
        ILogger<DispatchBackgroundService> logger,
        IOptions<DispatchOptions> dispatchOptions,
        IServiceScopeFactory serviceScopeFactory)
    {
        _logger = logger;
        _dispatchOptions = dispatchOptions.Value;
        _serviceScopeFactory = serviceScopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Dispatch worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var orchestrator = scope.ServiceProvider.GetRequiredService<IDispatchOrchestrator>();

                var processedRides = await orchestrator.ProcessTimedOutRidesAsync(stoppingToken);
                if (processedRides > 0)
                {
                    _logger.LogInformation("Processed {ProcessedRides} timed out rides.", processedRides);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unhandled dispatch worker error.");
            }

            await Task.Delay(TimeSpan.FromSeconds(_dispatchOptions.WorkerPollSeconds), stoppingToken);
        }

        _logger.LogInformation("Dispatch worker stopped.");
    }
}
