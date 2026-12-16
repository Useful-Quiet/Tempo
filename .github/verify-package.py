"""Check the actual versioned archive against the just-compiled executable."""
import hashlib, pathlib, re, sys, zipfile
from release_common import require
version = sys.argv[1]
require(re.fullmatch(r"\d+\.\d+\.\d+", version), "Invalid candidate version")
package = pathlib.Path("Tempo-" + version + ".zip")
with zipfile.ZipFile(package) as archive:
    require(sorted(archive.namelist()) == sorted(["Tempo.exe", "README.md", "LICENSE-Cubby.txt"]), "Unexpected package entries")
    require(archive.testzip() is None, "Corrupt candidate package")
    for name in archive.namelist():
        data = archive.read(name)
        require(bool(data) and data == pathlib.Path(name).read_bytes(), "Packaged file mismatch: " + name)
print("Candidate package SHA-256:", hashlib.sha256(package.read_bytes()).hexdigest(), flush=True)
