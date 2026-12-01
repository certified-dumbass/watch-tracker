using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Jellyfin.Plugin.WatchTracker.Models;
using MediaBrowser.Common.Configuration;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.WatchTracker.Services;

public sealed class WatchStore
{
    private readonly object _gate = new();
    private readonly string _path;
    private readonly ILogger<WatchStore> _logger;
    private int _writes;

    public WatchStore(IApplicationPaths paths, ILogger<WatchStore> logger)
    {
        _logger = logger;
        var folder = Path.Combine(paths.DataPath, "watch-tracker");
        Directory.CreateDirectory(folder);
        _path = Path.Combine(folder, "history.jsonl");
    }

    public void Add(WatchRecord record)
    {
        lock (_gate)
        {
            try
            {
                File.AppendAllText(_path, JsonSerializer.Serialize(record) + "\n", Encoding.UTF8);
                if (++_writes % 100 == 0) TrimOldEntries();
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Unable to write Watch Tracker history.");
            }
        }
    }

    public List<WatchRecord> GetRecords()
    {
        lock (_gate) return ReadRecords();
    }

    private List<WatchRecord> ReadRecords()
    {
        var entries = new List<WatchRecord>();
        if (!File.Exists(_path)) return entries;
        try
        {
            foreach (var line in File.ReadLines(_path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    var item = JsonSerializer.Deserialize<WatchRecord>(line);
                    if (item != null) entries.Add(item);
                }
                catch (JsonException)
                {
                    _logger.LogWarning("Skipping an invalid line in Watch Tracker history.");
                }
            }
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "Unable to read Watch Tracker history.");
        }
        return entries;
    }

    private void TrimOldEntries()
    {
        try
        {
            var days = Math.Clamp(Plugin.Instance?.Configuration.RetentionDays ?? 180, 1, 3650);
            var since = DateTimeOffset.UtcNow.AddDays(-days);
            var records = ReadRecords().Where(x => x.FinishedUtc >= since);
            var temp = _path + ".tmp";
            File.WriteAllLines(temp, records.Select(x => JsonSerializer.Serialize(x)), new UTF8Encoding(false));
            File.Move(temp, _path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Watch Tracker history retention cleanup failed.");
        }
    }
}