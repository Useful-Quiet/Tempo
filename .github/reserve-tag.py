"""Reserve only the successfully packaged candidate's exact source tag."""
import os, re
from release_common import *

def reserve(base, version, sha):
    require(re.fullmatch(r"\d+\.\d+\.\d+", version) and re.fullmatch(r"[a-f0-9]{40}", sha), "Invalid candidate identity")
    def head():
        require(api(base + "/git/ref/heads/main")["object"]["sha"] == sha, "Main moved; reservation stopped")
    head()
    require(optional(base + "/releases/tags/v" + version) is None, "Version already released")
    existing = optional(base + "/git/ref/tags/v" + version)
    if existing is None:
        head()
        gh("api", "--method", "POST", base + "/git/refs", "-f", "ref=refs/tags/v" + version, "-f", "sha=" + sha)
    source_tag(base, version, sha)
    head()
    print("Reserved exact source tag v" + version + "; no release published")

if __name__ == "__main__":
    require(os.environ["GITHUB_REF"] == "refs/heads/main", "Reservation requires main")
    reserve(identity(os.environ["GH_REPO"]), os.environ["VERSION"], os.environ["GITHUB_SHA"])
