namespace Guinchei.Infrastructure.Notifications;

public sealed class NotificationOptions
{
    public const string SectionName = "Notifications";

    public bool UseMock { get; set; } = true;

    public FcmOptions Fcm { get; set; } = new();
}

public sealed class FcmOptions
{
    public bool Enabled { get; set; }

    public string Endpoint { get; set; } = "https://fcm.googleapis.com/fcm/send";

    public string? ServerKey { get; set; }

    public string? ProjectId { get; set; }

    public string? ServiceAccountJsonPath { get; set; }
}
