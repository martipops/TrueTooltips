import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
STEAM = Path("C:/Program Files (x86)/Steam") if os.name == "nt" else Path.home() / ".local/share/Steam"
TML = Path(os.getenv("TML", STEAM / "steamapps/common/tModLoader")).resolve()
DOTNET = TML / "dotnet" / ("dotnet.exe" if os.name == "nt" else "dotnet")
OUTPUT = ROOT / ".local"


def record(work, destination):
    source = work / "TrueTooltips"
    source.mkdir()
    for file in ROOT.rglob("*.cs"):
        relative = file.relative_to(ROOT)
        if relative.parts[0] in (".local", "bin", "obj", "tests"):
            continue
        (source / relative.parent).mkdir(parents=True, exist_ok=True)
        shutil.copy(file, source / relative)
    for folder in ("Localization", "Assets"):
        shutil.copytree(ROOT / folder, source / folder)
    shutil.copy(ROOT / "tests/Recorder.cs.in", source / "Recorder.cs")
    (source / "build.txt").write_text("displayName = True Tooltips\nside = Both\n")
    for folder in ("Libraries", "Content"):
        try:
            (work / folder).symlink_to(TML / folder, target_is_directory=True)
        except OSError:
            # Windows may require elevated privileges for symlinks.
            shutil.copytree(TML / folder, work / folder)
    for file in ("tModLoader.dll", "tModLoader.deps.json", "tModLoader.runtimeconfig.json",
                 "tModLoader.runtimeconfig.dev.json"):
        shutil.copy(TML / file, work)
    workshop = work / "workshop"
    workshop.mkdir()
    env = dict(os.environ, HOME=str(work), XDG_DATA_HOME=str(work / "data"),
               XDG_CONFIG_HOME=str(work / "config"), DOTNET_ROOT=str(TML / "dotnet"))
    command = [DOTNET, "tModLoader.dll", "-server", "-nosteam",
               "-savedirectory", work / "save", "-tmlsavedirectory", work / "tml",
               "-steamworkshopfolder", workshop]
    for args in (["-build", source], []):
        result = subprocess.run(command + args, cwd=work, env=env, timeout=60,
                                stdin=subprocess.DEVNULL, stdout=subprocess.PIPE,
                                stderr=subprocess.STDOUT, text=True, errors="replace")
        for line in result.stdout.splitlines():
            if not any(skip in line for skip in ("warning CS0649", "TrueTooltips.Captured",
                                                  "Exception has been thrown by the target")):
                print(line)
        if result.returncode:
            sys.exit(result.returncode)
    os.link(work / "complete.jsonl", destination)


if __name__ == "__main__":
    if not DOTNET.is_file():
        sys.exit(f"Missing {DOTNET}. Set TML to the tModLoader installation folder.")
    name, = sys.argv[1:]
    if not name.isidentifier():
        sys.exit("Use a simple snapshot name such as v1")
    OUTPUT.mkdir(exist_ok=True)
    destination = OUTPUT / f"{name}.jsonl"
    if destination.exists():
        sys.exit(f"{destination} already exists")
    with tempfile.TemporaryDirectory(dir=OUTPUT) as folder:
        record(Path(folder), destination)
    print(destination)
