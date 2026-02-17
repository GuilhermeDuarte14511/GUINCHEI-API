namespace Guinchei.Domain.Drivers;

public sealed class Driver
{
    public Guid AccountId { get; private set; }

    public DriverApprovalStatus ApprovalStatus { get; private set; }

    public bool IsOnline { get; private set; }

    public double ServiceRadiusKm { get; private set; }

    public decimal AvgRating { get; private set; }

    public int RatingCount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private Driver()
    {
    }

    public Driver(Guid accountId, double serviceRadiusKm, DateTimeOffset now)
    {
        if (serviceRadiusKm <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(serviceRadiusKm), "Service radius must be positive.");
        }

        AccountId = accountId;
        ServiceRadiusKm = serviceRadiusKm;
        ApprovalStatus = DriverApprovalStatus.Pending;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void SetApprovalStatus(DriverApprovalStatus status, DateTimeOffset now)
    {
        ApprovalStatus = status;
        UpdatedAt = now;

        if (status is DriverApprovalStatus.Rejected or DriverApprovalStatus.Suspended)
        {
            IsOnline = false;
        }
    }

    public void SetOnline(bool isOnline, DateTimeOffset now)
    {
        if (isOnline && ApprovalStatus != DriverApprovalStatus.Approved)
        {
            throw new InvalidOperationException("Only approved drivers can go online.");
        }

        IsOnline = isOnline;
        UpdatedAt = now;
    }

    public void UpdateServiceRadius(double serviceRadiusKm, DateTimeOffset now)
    {
        if (serviceRadiusKm <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(serviceRadiusKm), "Service radius must be positive.");
        }

        ServiceRadiusKm = serviceRadiusKm;
        UpdatedAt = now;
    }

    public void RegisterRating(int score, DateTimeOffset now)
    {
        if (score is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "Score must be between 1 and 5.");
        }

        var total = (AvgRating * RatingCount) + score;
        RatingCount += 1;
        AvgRating = Math.Round(total / RatingCount, 2, MidpointRounding.AwayFromZero);
        UpdatedAt = now;
    }
}
