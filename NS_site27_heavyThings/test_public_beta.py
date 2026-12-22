"""Windows build test using a fresh, disposable SCP:SL dedicated server."""
import hashlib
import os
from pathlib import Path
import re
import subprocess
import tempfile
import urllib.request
import zipfile

from build_audio15 import build_audio

ROOT = Path(__file__).resolve().parents[1]
HEAVY = ROOT / "NS_site27_heavyThings"
DEPOT = ("https://github.com/SteamRE/DepotDownloader/releases/download/"
         "DepotDownloader_3.4.0/DepotDownloader-windows-x64.zip")
MER = "https://github.com/Michal78900/MapEditorReborn/releases/download/2026.12.20.1/MER.dll"


def download(url, path, digest):
    urllib.request.urlretrieve(url, path)
    if hashlib.sha256(path.read_bytes()).hexdigest() != digest:
        raise RuntimeError(f"SHA256 mismatch for {path.name}")


def install(work):
    archive = work / "depot.zip"
    download(DEPOT, archive, "41c9e9f0df54b3ad02e67a11726756e5c73283bd7c2e1b04acfa5ae4c2ed3767")
    with zipfile.ZipFile(archive) as z:
        z.extract("DepotDownloader.exe", work)
    server = work / "server"
    # Select the Windows game depot explicitly, excluding shared Steam redistributables.
    result = subprocess.run([work / "DepotDownloader.exe", "-app", "996560", "-depot", "996561",
                             "-branch", "public-beta", "-dir", server], cwd=work,
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, timeout=900)
    print(result.stdout[-1500:])
    result.check_returncode()
    if "Using app branch: 'public-beta'" not in result.stdout or "Trying public branch" in result.stdout:
        raise RuntimeError("Steam did not confirm public-beta")
    metadata = (server / "SCPSL_Data/globalgamemanagers").read_bytes()
    version = re.search(rb"\b15\.0\.\d+\b", metadata)
    if not version:
        raise RuntimeError("Expected SCP:SL 15.0.x in globalgamemanagers")
    print("Steam public-beta version", version[0].decode())
    return server


def build(server, lab):
    managed = server / "SCPSL_Data" / "Managed"
    for name in ("Assembly-CSharp.dll", "LabApi.dll"):
        if not (managed / name).is_file():
            raise FileNotFoundError(managed / name)
    plugins = lab / "plugins/global"
    plugins.mkdir(parents=True)
    download(MER, plugins / "MER.dll", "e1c218402b9e4cf07d4380b1d8187548a1618db9c2840565265f9405bef4639d")
    packages = ROOT / "packages"
    for project in (ROOT / "NS_site27_api", HEAVY):
        subprocess.run(["nuget", "restore", project / "packages.config", "-PackagesDirectory",
                        packages, "-NonInteractive", "-Verbosity", "quiet"], cwd=ROOT, check=True)
    audio = build_audio(managed, packages, plugins)
    subprocess.run(["msbuild", HEAVY / "NS_site27_heavy.csproj", "-t:Rebuild", "-verbosity:minimal",
                    "-p:Configuration=Release", "-p:Platform=AnyCPU", f"-p:ScpManagedDir={managed}",
                    f"-p:AudioManagerPath={audio}", f"-p:LabApiRoot={lab}"], cwd=ROOT, check=True)
    for name in ("NS_site27_api.dll", "NS_site27_heavy.dll"):
        if not (plugins / name).is_file():
            raise FileNotFoundError(plugins / name)


if __name__ == "__main__":
    if os.name != "nt" or os.getenv("RUNNER_ENVIRONMENT") != "github-hosted":
        raise SystemExit("Use a disposable GitHub-hosted Windows runner to avoid local LabAPI config changes")
    with tempfile.TemporaryDirectory() as temp:
        work = Path(temp)
        server = install(work)
        profile = Path(os.environ["APPDATA"])
        build(server, profile / "SCP Secret Laboratory/LabAPI")
