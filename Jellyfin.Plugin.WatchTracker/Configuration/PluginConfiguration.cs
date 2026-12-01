using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.WatchTracker.Configuration;

public sealed class PluginConfiguration : BasePluginConfiguration
{
    public bool Enabled { get; set; } = true;
    public int RetentionDays { get; set; } = 180;
    public int MinimumSeconds { get; set; } = 30;
    public string ExcludedUserIds { get; set; } = string.Empty;
}