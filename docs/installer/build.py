"""Build the offline installer from an extracted, trusted Windows payload."""
import hashlib
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import zipfile

here = Path(__file__).resolve().parent
src, version, output = Path(sys.argv[1]), sys.argv[2], Path(sys.argv[3]).resolve()
if not re.fullmatch(r"\d+\.\d+\.\d+\.\d+", version):
    raise ValueError(version)
csc = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework/v4.0.30319/csc.exe"
files = ["LICENSE", "NOTICE.md", "BiliUWP.cer", "BiliUWP-x64.msix", "BiliUWP-x86.msix"]
for arch in ("x64", "x86"):
    deps = sorted((src / "Dependencies" / arch).glob("Microsoft.*.appx"))
    if len(deps) != 5:
        raise ValueError(arch)
    files.extend(f.relative_to(src).as_posix() for f in deps)
files.extend(f.relative_to(src).as_posix() for f in sorted((src/"licenses").glob("*.txt")))
if len(files) <= 15:
    raise ValueError("Missing notices")
with tempfile.TemporaryDirectory() as tmp:
    archive = Path(tmp) / "payload.zip"
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_STORED) as z:
        for name in files:
            z.writestr(zipfile.ZipInfo(name), (src / name).read_bytes())
        z.writestr(zipfile.ZipInfo("Install.ps1"), (here/"Install.ps1").read_bytes())
    digest = hashlib.sha256(archive.read_bytes()).hexdigest().upper()
    code = (here/"Setup.cs").read_text(encoding="utf-8-sig")
    Path(tmp, "Setup.cs").write_text(code.replace("__VERSION__", version).replace("__SHA256__", digest),encoding="utf-8-sig")
    subprocess.run([str(csc), "/nologo", "/target:winexe", "/optimize+", "/platform:anycpu",
                    "/r:System.IO.Compression.dll", "/r:System.IO.Compression.FileSystem.dll",
                    "/resource:payload.zip,payload", "/out:"+str(output), "Setup.cs"],cwd=tmp,check=True)
