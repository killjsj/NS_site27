"""Windows smoke test using a fresh, disposable SCP:SL dedicated server."""
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import time
import urllib.request
import zipfile

ROOT = Path(__file__).resolve().parents[1]
HEAVY = ROOT / "NS_site27_heavyThings"
STEAM = "https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip"


def install(work):
    archive = work / "steamcmd.zip"
    urllib.request.urlretrieve(STEAM, archive)
    with zipfile.ZipFile(archive) as z:
        z.extract("steamcmd.exe", work)
    server = work / "server"
    subprocess.run([work / "steamcmd.exe", "+@ShutdownOnFailedCommand", "1",
                    "+force_install_dir", server, "+login", "anonymous",
                    "+app_update", "996560", "-beta", "public-beta", "validate",
                    "+quit"], cwd=work, check=True, timeout=900)
    manifest = next(work.rglob("appmanifest_996560.acf")).read_text(encoding="utf-8")
    if not re.search(r'"betakey"\s+"public-beta"', manifest, re.I):
        raise RuntimeError("Steam did not confirm public-beta in appmanifest_996560.acf")
    print("Steam public-beta build", re.search(r'"buildid"\s+"(\d+)"', manifest, re.I)[1])
    return server


def build(server, lab):
    managed = server / "SCPSL_Data" / "Managed"
    for name in ("Assembly-CSharp.dll", "LabApi.dll"):
        if not (managed / name).is_file():
            raise FileNotFoundError(managed / name)
    plugins = lab / "plugins/global"
    deps = lab / "dependencies/global"
    for directory in (plugins, deps):
        directory.mkdir(parents=True)
    packages = ROOT / "packages"
    for project in (ROOT / "NS_site27_api", HEAVY):
        subprocess.run(["nuget", "restore", project / "packages.config", "-PackagesDirectory",
                        packages, "-NonInteractive", "-Verbosity", "quiet"], cwd=ROOT, check=True)
    audio = next((packages / "SCPSL-AudioManagerAPI.2.4.2").rglob("AudioManagerAPI.dll"))
    subprocess.run(["msbuild", HEAVY / "NS_site27_heavy.csproj", "-t:Rebuild", "-verbosity:minimal",
                    "-p:Configuration=Release", "-p:Platform=AnyCPU", f"-p:ScpManagedDir={managed}",
                    f"-p:AudioManagerPath={audio}", f"-p:LabApiRoot={lab}"], cwd=ROOT, check=True)
    for name in ("NS_site27_api.dll", "NS_site27_heavy.dll"):
        if not (plugins / name).is_file():
            raise FileNotFoundError(plugins / name)
    shutil.copy2(audio, plugins)
    shutil.copy2(ROOT / "NS_site27_api/deps/ProjectMER.dll", plugins)
    for folder in (ROOT / "NS_site27_api/bin/Release", HEAVY / "bin/Release"):
        for dll in folder.glob("*.dll"):
            if not (managed / dll.name).exists() and not (plugins / dll.name).exists():
                shutil.copy2(dll, deps)


def check_log(log):
    # Require the server version itself, not a plugin version or Steam build number.
    checks = [r"(?:game version|scp:?\s*(?:sl|secret laboratory)|server version)[^\n]{0,50}?\b15\.0(?:\.\d+)?\b",
              r"NS_site27 plugin enabled with [1-9]\d* modules",
              r"Heavy registered 4 roles and 7 items",
              r"NS_site27 heavy plugin enabled with [1-9]\d* modules"]
    for pattern in checks:
        if not re.search(pattern, log, re.I):
            raise RuntimeError(f"Missing startup evidence: {pattern}")
    if re.search(r"Failed to (?:load module|register)|(?:TypeLoad|MissingMethod|Harmony|FileNotFound)Exception", log):
        raise RuntimeError("Startup errors detected")


def smoke(server, profile):
    output = profile / "console.txt"
    with output.open("wb") as stream:
        process = subprocess.Popen([server / "LocalAdmin.exe", "17877", "-silent"], cwd=server,
                                   stdin=subprocess.PIPE, stdout=stream, stderr=subprocess.STDOUT)
        try:
            time.sleep(100)
            alive = process.poll() is None
        finally:
            if process.poll() is None:
                subprocess.run(["taskkill", "/PID", str(process.pid), "/T", "/F"], check=True)
    files = [output, *profile.glob("SCP Secret Laboratory/**/*.log"), *profile.glob("SCP Secret Laboratory/ServerLogs/**/*.txt")]
    log = "\n".join(path.read_text(errors="replace", encoding="utf-8") for path in files)
    for line in log.splitlines():
        if re.search(r"version|NS_site27|Heavy registered|Exception|failed to (load|register)", line, re.I):
            if not re.search(r"token|password|secret key|authkey", line, re.I):
                print(line[:350])
    if not alive:
        raise RuntimeError("LocalAdmin exited early")
    check_log(log)


if __name__ == "__main__":
    if os.name != "nt" or os.getenv("RUNNER_ENVIRONMENT") != "github-hosted":
        raise SystemExit("Use a disposable GitHub-hosted Windows runner to avoid local LabAPI config changes")
    with tempfile.TemporaryDirectory() as temp:
        work = Path(temp)
        server = install(work)
        profile = Path(os.environ["APPDATA"])
        build(server, profile / "SCP Secret Laboratory/LabAPI")
        smoke(server, profile)
