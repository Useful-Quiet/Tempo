"""Promote an explicitly accepted CI artifact; never rebuild or overwrite."""
import hashlib
import io
import json
import pathlib
import re
import subprocess
import tempfile
import zipfile
from release_common import require_package_artifact_name

def gh(*args):
    return subprocess.check_output(["gh", *args])

def api(path):
    return json.loads(gh("api", path))

def require(condition, message):
    if not condition:
        raise RuntimeError(message)

request = json.loads(pathlib.Path(".github/publish-request.json").read_text())
version = request["version"]
sha = request["source_sha"]
run_id = request["run_id"]
artifact_id = request["artifact_id"]
digest = request["artifact_digest"]
require(re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version), "Invalid version")
require(re.fullmatch(r"[a-f0-9]{40}", sha), "Invalid source SHA")
require(type(run_id) is int and type(artifact_id) is int, "Invalid IDs")
require(re.fullmatch(r"sha256:[a-f0-9]{64}", digest), "Invalid artifact digest")
import os
repo = os.environ["GH_REPO"]
require(repo.lower() in ("dlee0864/tempo", "useful-quiet/tempo"), "Wrong repository")
base = "repos/" + repo
require(api(base)["id"] == 1495896171, "Wrong repository ID")
workflow = api(base + "/actions/workflows/build.yml")
require(request["repository_id"] == 1495896171 and request["accepted"] is True and bool(request["accepted_by"].strip()), "Explicit owner acceptance required")
require(workflow["id"] == request["workflow_id"], "Workflow ID mismatch")
run = api(base + "/actions/runs/" + str(run_id))
require(run["workflow_id"] == workflow["id"] and run["path"] == ".github/workflows/build.yml" and run["status"] == "completed" and run["event"] in ("push", "workflow_dispatch") and run["head_sha"] == sha and run["head_branch"] == "main" and run["conclusion"] == "success" and run["name"] == "Build Tempo", "Candidate run mismatch")
jobs = api(base + "/actions/runs/" + str(run_id) + "/jobs")["jobs"]
build = next(j for j in jobs if j["name"] == "build")
require(build["conclusion"] == "success", "Build did not succeed")
steps = {s["name"]: s["conclusion"] for s in build["steps"]}
for step in ("Release infrastructure checks", "Compile Tempo", "Updater regression checks", "Calendar subscription regression checks", "Desktop placement regression checks", "Verify executable and package", "Verify actual candidate package", "Upload candidate"):
    require(steps.get(step) == "success", "Required check failed: " + step)
reservation = next(j for j in jobs if j["name"] == "reserve-tag")
require(reservation["conclusion"] == "success" and any(s["name"] == "Reserve candidate version tag without publication" and s["conclusion"] == "success" for s in reservation["steps"]), "Reservation did not succeed")
artifact = api(base + "/actions/artifacts/" + str(artifact_id))
require_package_artifact_name(artifact, version)
require(not artifact["expired"] and artifact["workflow_run"]["id"] == run_id and artifact["workflow_run"]["head_sha"] == sha and artifact["digest"] == digest, "Artifact metadata mismatch")
tag = "v" + version
# Fail closed on all lookup errors except an explicit HTTP 404.
existing = subprocess.run(["gh", "api", "--include", base + "/releases/tags/" + tag], capture_output=True, text=True)
status = re.match(r"HTTP/\S+\s+(\d{3})\b", existing.stdout)
require(existing.returncode != 0 and status is not None and status.group(1) == "404", "Release exists or absence could not be confirmed")
def verify_tag():
    ref = api(base + "/git/ref/tags/" + tag)
    require(ref["ref"] == "refs/tags/" + tag and ref["object"]["type"] == "commit" and ref["object"]["sha"] == sha, "Tag does not point directly to accepted source")
verify_tag()
archive = gh("api", base + "/actions/artifacts/" + str(artifact_id) + "/zip")
require("sha256:" + hashlib.sha256(archive).hexdigest() == digest, "Artifact digest mismatch")
name = "Tempo-" + version + ".zip"
with zipfile.ZipFile(io.BytesIO(archive)) as outer:
    require(outer.namelist() == [name], "Unexpected artifact contents")
    package = outer.read(name)
with zipfile.ZipFile(io.BytesIO(package)) as inner:
    require(inner.testzip() is None and sorted(inner.namelist()) == sorted(["Tempo.exe", "README.md", "LICENSE-Cubby.txt"]), "Invalid package")
with tempfile.TemporaryDirectory() as temp:
    path = pathlib.Path(temp) / name
    path.write_bytes(package)
    checksum = "sha256:" + hashlib.sha256(package).hexdigest()
    print("Accepted package digest:", checksum, flush=True)
    require(checksum == request["package_digest"], "Accepted inner package digest mismatch")
    verify_tag()
    subprocess.run(["gh", "release", "create", tag, str(path), "--verify-tag", "--title", "Tempo " + version, "--notes", request["notes"], "--latest"], check=True)
    release = api(base + "/releases/tags/" + tag)
    matches = [a for a in release["assets"] if a["name"] == name]
    require(len(matches) == 1 and matches[0]["digest"] == checksum and matches[0]["size"] == len(package), "Published asset verification failed")
    verify_tag()
    require(not release["draft"] and not release["prerelease"] and release["tag_name"] == tag, "Unexpected release state")
    print("Published and verified", tag, release["html_url"])
