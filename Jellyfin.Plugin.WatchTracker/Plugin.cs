using System;
using System.Collections.Generic;
using Jellyfin.Plugin.WatchTracker.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.WatchTracker;

public sealed class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public const string PluginGuid = "0e98dceb-18be-429c-8a3c-5f852a118d31";
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer) => Instance = this;

    public static Plugin? Instance { get; private set; }
    public override string Name => "Watch Tracker";
    public override string Description => "Lightweight, admin-only playback tracking for Jellyfin.";
    public override Guid Id => Guid.Parse(PluginGuid);

    public IEnumerable<PluginPageInfo> GetPages() =>
        [new PluginPageInfo { Name = "Watch Tracker",
            EmbeddedResourcePath = "Jellyfin.Plugin.WatchTracker.Configuration.configPage.html" }];
}