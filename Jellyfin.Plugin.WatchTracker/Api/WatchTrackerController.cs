using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Jellyfin.Plugin.WatchTracker.Models;
using Jellyfin.Plugin.WatchTracker.Services;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.WatchTracker.Api;

[ApiController]
[Authorize(Policy = Policies.RequiresElevation)]
[Route("WatchTracker")]
public sealed class WatchTrackerController : ControllerBase
{
    private readonly WatchStore _store;
    public WatchTrackerController(WatchStore store) => _store = store;

    [HttpGet("Report")]
    public ActionResult GetReport([FromQuery] int days = 30, [FromQuery] string? userId = null, [FromQuery] string? type = null)
    {
        var records = Query(days, userId, type).ToList();
        return Ok(new
        {
            totalPlays = records.Count,
            totalHours = Math.Round(records.Sum(x => x.WatchedSeconds) / 3600, 1),
            activeUsers = records.Select(x => x.UserId).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            completedPlays = records.Count(x => x.PlayedToCompletion),
            users = records.GroupBy(x => new { x.UserId, x.Username })
                .Select(x => new { id = x.Key.UserId, name = x.Key.Username })
                .OrderBy(x => x.name).ToArray(),
            daily = records.GroupBy(x => x.FinishedUtc.UtcDateTime.Date)
                .OrderBy(x => x.Key)
                .Select(x => new { date = x.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), plays = x.Count(), hours = Math.Round(x.Sum(a => a.WatchedSeconds) / 3600, 2) }).ToArray(),
            topMedia = records.GroupBy(x => new { x.ItemId, x.ItemName, x.ItemType })
                .OrderByDescending(x => x.Count()).Take(15)
                .Select(x => new { name = x.Key.ItemName, type = x.Key.ItemType, plays = x.Count(), hours = Math.Round(x.Sum(a => a.WatchedSeconds) / 3600, 1) }).ToArray(),
            methods = records.GroupBy(x => x.PlayMethod)
                .Select(x => new { method = x.Key, plays = x.Count() }).OrderByDescending(x => x.plays).ToArray(),
            recent = records.OrderByDescending(x => x.FinishedUtc).Take(200).ToArray()
        });
    }

    [HttpGet("Export")]
    public FileContentResult Export([FromQuery] int days = 30, [FromQuery] string? userId = null, [FromQuery] string? type = null)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Finished UTC,Username,Item,Type,Client,Device,Play method,Watched seconds,Percent complete,Completed");
        foreach (var record in Query(days, userId, type).OrderByDescending(x => x.FinishedUtc))
        {
            builder.AppendJoin(',', new[]
            {
                Csv(record.FinishedUtc.ToString("O", CultureInfo.InvariantCulture)), Csv(record.Username),
                Csv(record.ItemName), Csv(record.ItemType), Csv(record.Client), Csv(record.Device),
                Csv(record.PlayMethod), record.WatchedSeconds.ToString(CultureInfo.InvariantCulture),
                record.PercentComplete?.ToString(CultureInfo.InvariantCulture) ?? "",
                record.PlayedToCompletion ? "true" : "false"
            });
            builder.AppendLine();
        }
        return File(new UTF8Encoding(true).GetBytes(builder.ToString()), "text/csv", "watch-tracker.csv");
    }

    private System.Collections.Generic.IEnumerable<WatchRecord> Query(int days, string? userId, string? type)
    {
        days = Math.Clamp(days, 1, 3650);
        var since = DateTimeOffset.UtcNow.AddDays(-days);
        return _store.GetRecords().Where(x => x.FinishedUtc >= since
            && (string.IsNullOrWhiteSpace(userId) || string.Equals(x.UserId, userId, StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrWhiteSpace(type) || string.Equals(x.ItemType, type, StringComparison.OrdinalIgnoreCase)));
    }

    private static string Csv(string? value)
    {
        value ??= "";
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0], StringComparison.Ordinal))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
}