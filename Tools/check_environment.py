"""Report local tools without installing or modifying system software."""
from __future__ import annotations

import argparse
import importlib.metadata
import json
import platform
import plistlib
import shutil
import subprocess
import sys
from datetime import datetime
from pathlib import Path
from zoneinfo import ZoneInfo


ROOT = Path(__file__).resolve().parents[1]


def probe(command: str, version_flag: str = "--version", local: Path | None = None) -> dict:
    executable = str(local) if local and local.is_file() else shutil.which(command)
    if not executable:
        return {"available": False, "path": None, "version": None}
    try:
        result = subprocess.run(
            [executable, version_flag], capture_output=True, text=True, timeout=10
        )
        lines = (result.stdout or result.stderr).strip().splitlines()
        return {"available": result.returncode == 0, "path": executable,
                "version": lines[-1] if command == "unity_cli" and lines else lines[0] if lines else None}
    except (OSError, subprocess.TimeoutExpired) as error:
        return {"available": False, "path": executable, "error": str(error)}


def report() -> dict:
    try:
        pillow = {"available": True, "version": importlib.metadata.version("Pillow")}
    except importlib.metadata.PackageNotFoundError:
        pillow = {"available": False, "version": None}
    roots = [ROOT / ".local-tools", Path("/Applications"), Path("/Applications/Coding"), Path.home() / "Applications"]
    names = {"blender": "Blender.app", "unity_hub": "Unity Hub.app",
             "libresprite": "LibreSprite.app", "aseprite": "Aseprite.app"}
    apps = {key: [str(root / name) for root in roots if (root / name).exists()]
            for key, name in names.items()}
    editor_roots = [ROOT / ".local-tools/UnityEditors", Path("/Applications/Unity/Hub/Editor")]
    editors = sorted(p for base in editor_roots for p in base.glob("*/Unity.app"))
    apps["unity_editors"] = [str(p) for p in editors]
    local_executables = {
        "blender": ROOT / ".local-tools/Blender.app/Contents/MacOS/Blender",
        "unity_cli": ROOT / ".local-tools/Unity Hub.app/Contents/Resources/unity",
        "Unity": editors[0] / "Contents/MacOS/Unity" if editors else None,
    }
    commands = {name: probe(name, local=local_executables.get(name)) for name in
                ("git", "blender", "unity_cli", "libresprite", "aseprite")}
    # Query installed Editor metadata without launching a process that needs a license.
    if editors:
        info = plistlib.loads((editors[0] / "Contents/Info.plist").read_bytes())
        validation_path = ROOT / "Artifacts/Unity/phase_validation.json"
        validation = json.loads(validation_path.read_text()) if validation_path.is_file() else {}
        commands["Unity"] = {"available": local_executables["Unity"].is_file(),
                             "path": str(local_executables["Unity"]),
                             "version": info.get("CFBundleVersion"),
                             "runtime_verified": validation.get("validation_passed", False) and
                                                 validation.get("editor") == info.get("CFBundleVersion")}
    else:
        commands["Unity"] = probe("Unity", version_flag="-version")
    return {
        "checked_at": datetime.now(ZoneInfo("Asia/Ho_Chi_Minh")).isoformat(),
        "platform": platform.platform(),
        "python": {"available": sys.version_info >= (3, 10),
                   "version": platform.python_version(), "path": sys.executable},
        "virtualenv_active": sys.prefix != sys.base_prefix,
        "pillow": pillow,
        "commands": commands,
        "mac_apps": apps,
        "scope": "Project-local tools, PATH and common macOS application locations; not a full disk inventory",
    }


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    data = json.dumps(report(), indent=2, ensure_ascii=False) + "\n"
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(data, encoding="utf-8")
    print(data, end="")


if __name__ == "__main__":
    main()
