namespace Guinchei.Application.Common.Models;

public sealed record NotificationMessage(
    string Title,
    string Body,
    IReadOnlyDictionary<string, string> Data);
