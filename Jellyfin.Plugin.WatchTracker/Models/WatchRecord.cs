using System;
namespace Jellyfin.Plugin.WatchTracker.Models;

public sealed class WatchRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string ItemId { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string ItemType { get; set; } = string.Empty;
    public string Client { get; set; } = string.Empty;
    public string Device { get; set; } = string.Empty;
    public string PlayMethod { get; set; } = "Unknown";
    public DateTimeOffset StartedUtc { get; set; }
    public DateTimeOffset FinishedUtc { get; set; }
    public double WatchedSeconds { get; set; }
    public double? DurationSeconds { get; set; }
    public double? PercentComplete { get; set; }
    public bool PlayedToCompletion { get; set; }
}