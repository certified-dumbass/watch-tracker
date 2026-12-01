using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Jellyfin.Plugin.WatchTracker.Models;
using MediaBrowser.Controller.Events;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.WatchTracker.Services;

/// <summary>Event-driven session tracking; records are written only after playback stops.</summary>
public sealed class PlaybackListener :
    IEventConsumer<PlaybackStartEventArgs>,
    IEventConsumer<PlaybackProgressEventArgs>,
    IEventConsumer<PlaybackStopEventArgs>
{
    private readonly ConcurrentDictionary<string, ActiveWatch> _active = new();
    private readonly WatchStore _store;

    public PlaybackListener(WatchStore store) => _store = store;

    public Task OnEvent(PlaybackStartEventArgs e)
    {
        if (!ShouldRecord(e)) return Task.CompletedTask;
        var now = DateTimeOffset.UtcNow;
        foreach (var user in e.Users)
            _active[Key(e, user.Id.ToString("N"))] = new ActiveWatch(now, e.IsPaused);

        if (_active.Count > 2048)
            foreach (var pair in _active.Where(x => now - x.Value.Started > TimeSpan.FromDays(1)))
                _active.TryRemove(pair.Key, out _);
        return Task.CompletedTask;
    }

    public Task OnEvent(PlaybackProgressEventArgs e)
    {
        if (!ShouldRecord(e)) return Task.CompletedTask;
        var now = DateTimeOffset.UtcNow;
        foreach (var user in e.Users)
            if (_active.TryGetValue(Key(e, user.Id.ToString("N")), out var active))
                active.Update(now, e.IsPaused);
        return Task.CompletedTask;
    }

    public Task OnEvent(PlaybackStopEventArgs e)
    {
        if (e.Item == null || e.Users.Count == 0) return Task.CompletedTask;
        var now = DateTimeOffset.UtcNow;
        foreach (var user in e.Users)
        {
            if (!_active.TryRemove(Key(e, user.Id.ToString("N")), out var active)) continue;
            active.Update(now, true);
            var settings = Plugin.Instance?.Configuration;
            if (settings?.Enabled != true || IsExcluded(user.Id.ToString("N"), settings.ExcludedUserIds)) continue;
            var seconds = active.Seconds;
            if (seconds < Math.Clamp(settings.MinimumSeconds, 0, 3600)) continue;
            double? runtime = e.Item.RunTimeTicks is > 0
                ? e.Item.RunTimeTicks.Value / 10_000_000.0 : null;
            double? percent = runtime is > 0 && e.PlaybackPositionTicks.HasValue
                ? Math.Clamp(e.PlaybackPositionTicks.Value / 10_000_000.0 / runtime.Value * 100, 0, 100) : null;

            _store.Add(new WatchRecord
            {
                UserId = user.Id.ToString("N"), Username = user.Username ?? "Unknown",
                ItemId = e.Item.Id.ToString("N"), ItemName = e.Item.Name ?? "Unknown",
                ItemType = e.Item.GetType().Name, Client = e.ClientName ?? string.Empty,
                Device = e.DeviceName ?? string.Empty,
                PlayMethod = e.Session?.PlayState?.PlayMethod?.ToString() ?? "Unknown",
                StartedUtc = active.Started, FinishedUtc = now,
                WatchedSeconds = Math.Round(seconds, 1), DurationSeconds = runtime,
                PercentComplete = percent.HasValue ? Math.Round(percent.Value, 1) : null,
                PlayedToCompletion = e.PlayedToCompletion
            });
        }
        return Task.CompletedTask;
    }

    private static bool ShouldRecord(PlaybackProgressEventArgs e)
    {
        var settings = Plugin.Instance?.Configuration;
        return settings?.Enabled == true && e.Item != null && !e.Item.IsThemeMedia
            && e.Users != null && e.Users.Count > 0;
    }

    private static bool IsExcluded(string id, string excluded)
        => excluded.Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Contains(id, StringComparer.OrdinalIgnoreCase);

    private static string Key(PlaybackProgressEventArgs e, string userId)
    {
        var session = !string.IsNullOrWhiteSpace(e.PlaySessionId) ? e.PlaySessionId : e.DeviceId ?? "";
        return session + ":" + userId + ":" + e.Item?.Id.ToString("N");
    }

    private sealed class ActiveWatch
    {
        private readonly object _gate = new();
        private DateTimeOffset _last;
        private bool _paused;
        private double _seconds;
        public ActiveWatch(DateTimeOffset now, bool paused) { Started = now; _last = now; _paused = paused; }
        public DateTimeOffset Started { get; }
        public double Seconds { get { lock (_gate) return _seconds; } }
        public void Update(DateTimeOffset now, bool paused)
        {
            lock (_gate)
            {
                if (!_paused) _seconds += Math.Clamp((now - _last).TotalSeconds, 0, 90);
                _last = now; _paused = paused;
            }
        }
    }
}