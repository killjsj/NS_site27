"""Build AudioManagerAPI from pinned MIT sources against the SCP:SL 15.0 server."""
from pathlib import Path
import shutil
import subprocess
import tempfile

REVISION = "cbc3df5491048ff9c3c7f63e2da286bb3c5690bb"


def build_audio(managed, packages, output):
    managed, packages, output = map(lambda p: Path(p).resolve(), (managed, packages, output))
    output.mkdir(exist_ok=True, parents=True)
    sdk = Path(shutil.which("dotnet")).resolve().parent / "sdk"
    compiler = sdk / subprocess.check_output(["dotnet", "--version"], text=True).strip() / "Roslyn/bincore/csc.dll"
    references = [managed / f"{name}.dll" for name in (
        "mscorlib", "System", "System.Core", "netstandard", "Northwood.SCPSL", "DigitalDust",
        "LabApi", "Assembly-CSharp", "UnityEngine.CoreModule", "UnityEngine.AudioModule",
        "Mirror", "System.Text.Json", "System.Memory", "Assembly-CSharp-firstpass")]
    for name, version, target in (("NAudio", "2.3.0", "net472"), ("NLayer", "2.0.1", "netstandard2.0"),
                                  ("NAudio.Core", "2.3.0", "netstandard2.0"),
                                  ("NAudio.WinMM", "2.3.0", "netstandard2.0")):
        references.append(packages / f"{name}.{version}/lib/{target}/{name}.dll")
    dll = output / "AudioManagerAPI.dll"
    with tempfile.TemporaryDirectory() as temp:
        subprocess.run(["git", "clone", "--quiet", "--no-checkout",
                        "https://github.com/iomatix/-SCPSL-AudioManagerAPI.git", temp], check=True)
        subprocess.run(["git", "checkout", "--quiet", "--detach", REVISION], cwd=temp, check=True)
        src = Path(temp) / "AudioManagerAPI"
        subprocess.run(["dotnet", compiler, "-nologo", "-langversion:latest", "-target:library",
                        "-nostdlib", "-unsafe", "-optimize+", f"-out:{dll}",
                        *(f"-r:{path}" for path in references), *sorted(src.rglob("*.cs"))], check=True)
        shutil.copy2(src / "LICENSE.md", output / "AudioManagerAPI-LICENSE.md")
    return dll


if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    for argument in ("managed", "packages", "output"):
        parser.add_argument(argument, type=Path)
    build_audio(**vars(parser.parse_args()))
