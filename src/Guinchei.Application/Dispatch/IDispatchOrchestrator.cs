namespace Guinchei.Application.Dispatch;

public interface IDispatchOrchestrator
{
    Task<int> ProcessTimedOutRidesAsync(CancellationToken cancellationToken);
}

