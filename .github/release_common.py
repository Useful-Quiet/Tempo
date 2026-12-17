"""Shared fail-closed GitHub and package verification for Tempo release operations."""
import json, re, subprocess

def require(value, message):
    if not value:
        raise RuntimeError(message)

def gh(*args):
    return subprocess.check_output(["gh", *args])

def api(path):
    return json.loads(gh("api", path))

def optional(path):
    result = subprocess.run(["gh", "api", "--include", path], capture_output=True, text=True)
    status = re.match(r"HTTP/\S+\s+(\d{3})\b", result.stdout)
    require(status is not None, "No trustworthy HTTP status: " + path)
    if result.returncode == 0 and status[1] == "200":
        return api(path)
    require(result.returncode != 0 and status[1] == "404", "Lookup failed: " + path)
    return None

def identity(repo, expected_id=1495896171):
    require(repo in ("dlee0864/Tempo", "Useful-Quiet/Tempo"), "Unauthorized repository")
    data = api("repos/" + repo)
    require(data["id"] == expected_id and data["full_name"] == repo and data["default_branch"] == "main", "Repository identity mismatch")
    return "repos/" + repo

def source_tag(base, version, sha):
    ref = api(base + "/git/ref/tags/v" + version)
    require(ref["ref"] == "refs/tags/v" + version and ref["object"]["type"] == "commit" and ref["object"]["sha"] == sha, "Tag must directly match accepted source")


def candidate_package_name(version):
    require(re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version), "Invalid candidate version")
    return "Tempo-" + version + "-release-package"

def require_package_artifact_name(artifact, version):
    require(artifact["name"] == candidate_package_name(version), "Artifact name/version mismatch")
