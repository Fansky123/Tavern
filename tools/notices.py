"""Collect license texts for the single-file desktop distribution."""
import subprocess
import sys
from pathlib import Path

base = Path(__file__).resolve().parents[1]
target = base / "dist"
target.mkdir(exist_ok=True)
sdk = Path(sys.argv[1])
go = lambda *args: subprocess.check_output(["go", *args], cwd=base / "server", text=True, encoding="utf-8").strip()
sections = []
def include(title, file):
    sections.append(title + "\n" + "-"*64 + "\n" + file.read_text(encoding="utf-8-sig").strip())
include("Microsoft .NET", sdk / "LICENSE.txt")
include("Microsoft .NET third-party notices", sdk / "ThirdPartyNotices.txt")
include("Go", Path(go("env","GOROOT")) / "LICENSE")
modules = go("list","-deps","-f","{{if .Module}}{{if not .Module.Main}}{{.Module.Path}} {{.Module.Version}} {{.Module.Dir}}{{end}}{{end}}",".")
for line in sorted(set(modules.splitlines())):
    if not line.strip(): continue
    name, version, location = line.split(" ",2)
    licenses = sorted(p for p in Path(location).iterdir() if p.is_file() and p.name.lower().startswith(("license","copying","notice","licence")))
    if not licenses: raise SystemExit("Inspect license for " + name)
    for p in licenses: include(name+" "+version+" "+p.name, p)
(target / "ThirdPartyNotices.txt").write_text("\n\n".join(sections)+"\n",encoding="utf-8")
for f in ("LICENSE", "NOTICE.md", "README.md"):
    (target / f).write_bytes((base / f).read_bytes())
print("Notices collected:",len(sections))
