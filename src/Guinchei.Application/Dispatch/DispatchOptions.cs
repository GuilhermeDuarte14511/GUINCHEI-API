namespace Guinchei.Application.Dispatch;

public sealed class DispatchOptions
{
    public const string SectionName = "Dispatch";

    public int CandidateLimit { get; init; } = 10;

    public int AwaitingAcceptTimeoutSeconds { get; init; } = 30;

    public int MaxRideAwaitingSeconds { get; init; } = 900;

    public decimal AttemptTimeoutBackoffMultiplier { get; init; } = 1.4m;

    public int WorkerBatchSize { get; init; } = 100;

    public int MaxAttempts { get; init; } = 3;

    public List<double> AttemptRadiiMeters { get; init; } = [5000, 8000, 12000];

    public int WorkerPollSeconds { get; init; } = 5;
}

