"""Update the Jellyfin catalog only after a real release asset exists."""
import base64
import datetime
import hashlib
import json
import os
import subprocess
import tempfile

repo = os.environ["GITHUB_REPOSITORY"]
version = "0.1.0.0"
tag = "v" + version
filename = "watch-tracker_" + version + ".zip"

with open(filename, "rb") as f:
    checksum = hashlib.md5(f.read()).hexdigest()  # Jellyfin plugin catalogs use MD5.

def github(args):
    return json.loads(subprocess.check_output(["gh", "api", *args], text=True))

api = "repos/" + repo + "/contents/manifest.json"
file_data = github([api])
catalog = json.loads(base64.b64decode(file_data["content"]))
versions = catalog[0]["versions"] if catalog else []
versions = [v for v in versions if v["version"] != version]
versions.insert(0, {
    "version": version,
    "changelog": "Initial admin dashboard, playback history, filters, settings and CSV export.",
    "targetAbi": "12.4.0.0",
    "sourceUrl": "https://github.com/" + repo + "/releases/download/" + tag + "/" + filename,
    "checksum": checksum,
    "timestamp": datetime.datetime.now(datetime.timezone.utc).isoformat().replace("+00:00", "Z")
})
result = [{
    "guid": "0e98dceb-18be-429c-8a3c-5f852a118d31",
    "name": "Watch Tracker",
    "description": "Lightweight, local, admin-only playback tracking.",
    "overview": "Playback history, basic statistics and CSV export.",
    "owner": "certified-dumbass",
    "category": "General",
    "versions": versions
}]
encoded = base64.b64encode((json.dumps(result, indent=2) + "\n").encode()).decode()
with tempfile.NamedTemporaryFile(mode="w", delete=False) as f:
    json.dump({"message": "chore: publish Watch Tracker manifest [skip ci]",
               "content": encoded, "sha": file_data["sha"], "branch": "main"}, f)
    path = f.name
subprocess.check_call(["gh", "api", "--method", "PUT", api, "--input", path])
os.unlink(path)
