# Watch Tracker 🍿

**Lightweight, admin-only playback history for Jellyfin 12.4.x (.NET 10).**

Watch Tracker adds a single configuration/dashboard page under **Dashboard → Plugins → Watch Tracker**. It does **not** modify the viewer UI, inject client-side scripts into regular Jellyfin pages, or call third-party services.

## Features (initial 0.1.0 beta)

- Playback sessions captured on server playback events, written on stop
- Recent history, watched time, completed plays, active viewers
- Top played items and play methods
- Filter by date range, user and media type
- CSV export (admin-only endpoint)
- Enable/disable recording, exclude users by ID, minimum duration and retention
- Local JSONL storage; no separate database or external service

**Limitations:** History begins after installation; no backfill. Watch time is estimated from Jellyfin play/progress/stop events; pauses reported by clients are excluded, and gaps over 90 seconds are capped. Files never watched are not scanned in this first build. Retention pruning happens after every 100 recorded sessions. A browser cannot display progress that the client never reported.

## Build

Requires **.NET SDK 10**:

    dotnet restore Jellyfin.Plugin.WatchTracker/Jellyfin.Plugin.WatchTracker.csproj
    dotnet build Jellyfin.Plugin.WatchTracker/Jellyfin.Plugin.WatchTracker.csproj -c Release

The plugin is compiled against Jellyfin.Controller and Jellyfin.Model **12.4.0**. GitHub Actions builds on every push or pull request. After a successful main build, Actions publishes the v0.1.0.0 ZIP and updates the catalog checksum.

## Installation

1. After the first successful build and release, in Jellyfin open **Dashboard → Plugins → Repositories**.
2. Add `https://raw.githubusercontent.com/certified-dumbass/watch-tracker/main/manifest.json`.
3. Install **Watch Tracker** from the catalog and restart the server.
4. Open **Dashboard → Plugins → Watch Tracker** for reports and settings.

To install manually, extract the release ZIP into its own plugin directory and restart Jellyfin.

## Privacy and security

- Reports and export are protected by Jellyfin's administrator authorization policy.
- Data stays in Jellyfin's local data directory: `watch-tracker/history.jsonl`.
- Excluded user IDs are never recorded while exclusion is enabled; hiding a user does not erase historical records.
- Protect your Jellyfin backups, since history contains viewing information.

## Project

Repository: https://github.com/certified-dumbass/watch-tracker

Initial implementation requires build verification and real-world testing on Jellyfin 12.4.x.
