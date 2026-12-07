"""Create the official Universal 3D template in staging and merge without overwrites."""
from __future__ import annotations

import json
import hashlib
import shutil
import tarfile
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parents[1]
VERSION = "6000.3.30f1"


def main():
    if (ROOT / "ProjectSettings/ProjectVersion.txt").exists():
        raise SystemExit("Project already initialized; no files changed")
    editor = ROOT / ".local-tools/UnityEditors" / VERSION / "Unity.app"
    if not editor.is_dir():
        raise SystemExit("Install the pinned Unity Hub/Editor first; see docs/ENVIRONMENT_SETUP.md")
    staging_parent = ROOT / ".local-tools/unity-bootstrap"
    staging = staging_parent / "SmashPixelTemplate"
    resources = editor / "Contents/Resources/PackageManager"
    archive = resources / "ProjectTemplates/com.unity.template.3d-cross-platform-17.0.14.tgz"
    # Extract data only. This does not execute the Editor, template scripts or package hooks.
    with tarfile.open(archive) as template:
        for member in template:
            relative = PurePosixPath(member.name)
            if relative.is_absolute() or ".." in relative.parts:
                raise SystemExit("Unsafe template member")
            prefix = ("package", "ProjectData~")
            if relative.parts[:2] != prefix or len(relative.parts) < 4:
                continue
            if relative.parts[2] not in ("Assets", "Packages", "ProjectSettings"):
                continue
            if relative.name == "packages-lock.json" or not member.isfile():
                continue
            target = staging.joinpath(*relative.parts[2:])
            target.parent.mkdir(parents=True, exist_ok=True)
            source = template.extractfile(member)
            with source, target.open("wb") as destination:
                shutil.copyfileobj(source, destination)
    (staging / "ProjectSettings/ProjectVersion.txt").write_text(f"m_EditorVersion: {VERSION}\n")
    # Validate the template before touching the existing workspace.
    manifest = staging / "Packages/manifest.json"
    if not manifest.is_file() or not (staging / "ProjectSettings/ProjectVersion.txt").is_file():
        raise SystemExit("Template incomplete; inspect the CLI output before retrying")
    data = json.loads(manifest.read_text())
    dependencies = data.get("dependencies", {})
    if "com.unity.render-pipelines.universal" not in dependencies:
        raise SystemExit("Template is not Universal 3D URP; refusing to merge")
    files = [(source, ROOT / source.relative_to(staging)) for folder in ("Assets", "Packages", "ProjectSettings")
             for source in (staging / folder).rglob("*") if source.is_file()]
    conflicts = [str(target.relative_to(ROOT)) for source, target in files
                 if target.exists() and source.read_bytes() != target.read_bytes()]
    if conflicts:
        raise SystemExit("Existing files differ; no files copied: " + ", ".join(conflicts))
    for source, target in files:
        if not target.exists():
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(source, target)
    dependencies["com.unity.2d.sprite"] = "1.0.0"
    builtin_urp = json.loads((resources / "BuiltInPackages/com.unity.render-pipelines.universal/package.json").read_text())
    dependencies["com.unity.render-pipelines.universal"] = builtin_urp["version"]
    dependencies["com.unity.modules.physics2d"] = "1.0.0"
    # The bundled template can predate this Editor's package API. Align direct
    # dependencies to the actual official packages shipped with the selected Editor.
    for name in list(dependencies):
        package = resources / "BuiltInPackages" / name / "package.json"
        if package.is_file():
            dependencies[name] = json.loads(package.read_text())["version"]
    recommended = json.loads((resources / "Editor/manifest.json").read_text())["packages"]
    for name in list(dependencies):
        if recommended.get(name, {}).get("version"):
            dependencies[name] = recommended[name]["version"]
    (ROOT / "Packages/manifest.json").write_text(json.dumps(data, indent=2) + "\n")
    report = {"editor_version": VERSION, "template_archive": archive.name,
              "template_sha256": hashlib.sha256(archive.read_bytes()).hexdigest(),
              "urp_version": builtin_urp["version"], "sprite_package": "1.0.0",
              "mode": "offline template data extraction; no Editor execution",
              "editor_compile_verified": False, "runtime_verified": False}
    (ROOT / "docs/unity_bootstrap_report.json").write_text(json.dumps(report, indent=2) + "\n")
    print(f"Prepared Universal 3D URP project at {ROOT}; Editor compile/play still needs verification")


if __name__ == "__main__":
    main()
