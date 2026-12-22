"""Offline checks for the two classic MSBuild projects. Requires Python 3.9+."""
from collections import Counter
from pathlib import Path
import re
from xml.etree import ElementTree as ET

HEAVY = Path(__file__).resolve().parent
API = HEAVY.parent / "NS_site27_api"
LEGACY = re.compile(r"\b(?:Exiled\.|ExMod\.Exiled|HintServiceMeow-Exiled)", re.I)
EVENT = re.compile(
    r"\b((?:\w+(?:Events|Handlers)|InventoryExtensions|ItemPickupBase|StaticUnityMethods)"
    r"\.\w+)\s*([+-])=\s*([\w.]+)\s*;"
)


def check_heavy_sources():
    duplicate = re.compile(
        r"\b(?:class|interface)\s+(?:BotZombie|BetterZombie|PlayerFollower|Scp049ControlModule|"
        r"SettingManager|ScpToPlayerChat|IModule|ModuleBase|ModuleConfigManager|ModuleConfigStore)\b"
    )
    legacy_content = re.compile(r"\b(?:CustomItem|NS_site27_api\.Modules\.CustomRolePlus)\b")
    # Include source files left outside the classic project's explicit Compile list.
    for path in (HEAVY / "heavy").rglob("*.cs"):
        code = re.sub(r"//[^\n]*|/\*.*?\*/", "", path.read_text(encoding="utf-8-sig"), flags=re.S)
        if LEGACY.search(code) or legacy_content.search(code) or duplicate.search(code):
            raise ValueError(f"Legacy dependency or duplicate API implementation in {path}")


def check_project(folder):
    project = next(folder.glob("*.csproj"))
    root = ET.parse(project)
    hints = {node.text for node in root.findall(".//{*}HintPath")}
    for assembly in ("LabApi", "YamlDotNet", "NorthwoodLib", "Northwood.SCPSL"):
        if f"$(ScpManagedDir)\\{assembly}.dll" not in hints:
            raise ValueError(f"{project} must use the server copy of {assembly}")
    packages = ET.parse(folder / "packages.config")
    versions = {p.attrib["id"]: p.attrib["version"] for p in packages.findall("package")}
    for file in (project, folder / "packages.config"):
        if LEGACY.search(file.read_text(encoding="utf-8-sig")):
            raise ValueError(f"Legacy dependency in {file}")
    files = [folder / x.attrib["Include"].replace("\\", "/") for x in root.findall(".//{*}Compile")]
    if folder == HEAVY:
        role = HEAVY / "heavy/Module/CustomRolePlus/CustomRole.cs"
        if role not in files or not role.with_name("LICENSE-EXILED.txt").is_file():
            raise ValueError("Missing local CustomRole implementation or upstream license")
    if not files or len(files) != len(set(files)):
        raise ValueError(f"Empty or duplicate source list in {project}")
    pairs = 0
    for path in files:
        text = path.read_text(encoding="utf-8-sig")
        code = re.sub(r"//[^\n]*|/\*.*?\*/", "", text, flags=re.S)
        if LEGACY.search(code):
            raise ValueError(f"Legacy code in {path}")
        if folder == HEAVY:
            counts = Counter()
            for event, sign, handler in EVENT.findall(code):
                counts[event, handler] += 1 if sign == "+" else -1
                pairs += sign == "+"
            if any(counts.values()):
                raise ValueError(f"Unpaired events in {path}: {+counts}, {-counts}")
    print(f"{project.name}: {len(files)} source files checked")
    if folder == HEAVY:
        if not pairs:
            raise ValueError("No heavy event subscriptions found")
        print(f"{pairs} heavy subscription pairs checked")
    return versions


if __name__ == "__main__":
    check_heavy_sources()
    api = check_project(API)
    heavy = check_project(HEAVY)
    for name in ("Lib.Harmony", "NAudio"):
        if api[name] != heavy[name]:
            raise ValueError(f"Version mismatch for {name}")
        print(name, heavy[name])
