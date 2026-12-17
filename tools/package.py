"""Assemble an allowlisted portable ZIP and checksums beside the NSIS EXE."""
import hashlib
import re
import zipfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
dist = root / "dist"
version = re.search(r'!define VERSION "([0-9.]+)"', (root / "installer" / "Tavern.nsi").read_text(encoding="utf-8")).group(1)
setup = dist / f"Tavern-{version}-Setup-x64.exe"
portable = dist / f"Tavern-{version}-Portable-x64.zip"
payload = ["Tavern.exe", "coach.exe", "README.md", "LICENSE", "NOTICE.md", "ThirdPartyNotices.txt"]


def digest(file):
    with file.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


if not setup.is_file():
    raise SystemExit(f"Compile {setup.name} with NSIS first")
for name in payload:
    if not (dist / name).is_file():
        raise SystemExit(f"Missing file: {name}")
with zipfile.ZipFile(portable, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=7) as z:
    for name in payload:
        z.write(dist / name, name)
with zipfile.ZipFile(portable) as z:
    if z.namelist() != payload or z.testzip() is not None:
        raise SystemExit("Portable archive verification failed")

sums = "".join(f"{digest(file)}  {file.name}\n" for file in (setup, portable))
(dist / "SHA256SUMS.txt").write_text(sums, encoding="ascii", newline="\n")
print(sums, end="")
