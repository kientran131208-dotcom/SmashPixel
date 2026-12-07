"""Run repeatable Unity validation with logs and result artifacts."""
from __future__ import annotations

import argparse
import json
import subprocess
import time
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DEFAULT_EDITOR = Path("/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--mode", choices=("phase", "editmode", "playmode"), default="phase")
    parser.add_argument("--editor", type=Path, default=DEFAULT_EDITOR)
    args = parser.parse_args()
    editor = args.editor.resolve()
    executable = editor / "Contents/MacOS/Unity"
    if not executable.is_file():
        parser.error("Editor not found; provide --editor /path/to/Unity.app")
    signature = subprocess.run(["/usr/bin/codesign", "--verify", "--strict", str(editor)],
                          capture_output=True, text=True, timeout=60)
    if signature.returncode:
        parser.exit(1, "Editor signature verification failed; reinstall through Unity Hub.\n")
    output = ROOT / "Artifacts/Unity"
    output.mkdir(parents=True, exist_ok=True)
    stamp = time.strftime("%Y%m%d-%H%M%S")
    log = output / f"{args.mode}-{stamp}.log"
    result_file = output / f"{args.mode}-{stamp}.xml"
    # LaunchServices applies the machine's normal app-launch policy, including any
    # required first-launch dialog. Do not change Gatekeeper or quarantine settings.
    command = ["/usr/bin/open", "-n", "-W", "-a", str(editor), "--args",
               "-batchmode", "-projectPath", str(ROOT), "-logFile", str(log)]
    if args.mode == "phase":
        command += ["-executeMethod", "SmashPixel.Editor.PhaseValidation.Run"]
    else:
        command += ["-runTests", "-testPlatform", "EditMode" if args.mode == "editmode" else "PlayMode",
                    "-assemblyNames", "SmashPixel.EditModeTests" if args.mode == "editmode" else "SmashPixel.PlayModeTests",
                    "-testResults", str(result_file)]
    started = time.time()
    print(f"Unity {args.mode}: log at {log}", flush=True)
    try:
        result = subprocess.run(command, cwd=ROOT, timeout=900)
    except subprocess.TimeoutExpired:
        parser.exit(1, f"Unity timed out; inspect {log}\n")
    if result.returncode:
        parser.exit(1, f"Unity exited {result.returncode}; inspect {log}\n")
    if args.mode == "phase":
        report = output / "phase_validation.json"
        if not report.exists() or report.stat().st_mtime < started or "SMASHPIXEL_PHASE_VALIDATION_PASSED" not in log.read_text(errors="replace"):
            parser.exit(1, f"No fresh validation report; inspect {log}\n")
        if not json.loads(report.read_text()).get("validation_passed"):
            parser.exit(1, "Phase validation did not pass\n")
    else:
        if not result_file.is_file():
            parser.exit(1, f"Unity did not write test results; inspect {log}\n")
        report = ET.parse(result_file).getroot()
        if report.attrib.get("result") != "Passed" or int(report.attrib.get("passed", 0)) == 0:
            parser.exit(1, f"Tests did not pass: {report.attrib}\n")
        print(f"Passed {report.attrib['passed']} {args.mode} tests", flush=True)
    print(f"Unity {args.mode}: PASS", flush=True)


if __name__ == "__main__":
    main()
