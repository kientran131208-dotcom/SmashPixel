"""Run PPO self-play with an optional isolated, headless Unity Editor."""
import argparse
from pathlib import Path
import os
import signal
import subprocess
import sys

root = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser()
parser.add_argument("--run-id", required=True)
parser.add_argument("--project", type=Path, help="Prepared Unity project with RLTraining.unity, opened headlessly")
parser.add_argument("--unity", type=Path, default=Path("/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity"))
parser.add_argument("--resume", action="store_true")
args = parser.parse_args()
command = [
    str(root / ".venv-rl/bin/mlagents-learn"),
    str(root / "Tools/Training/config/ppo-selfplay-smoke.yaml"),
    "--run-id", args.run_id, "--results-dir", str(root / "Artifacts/Training/results"),
    "--seed", "42", "--timeout-wait", "600",
]
if args.resume:
    command.append("--resume")
environment = os.environ.copy()
environment.update(OMP_NUM_THREADS="2", MKL_NUM_THREADS="2")
(root / "Artifacts/Unity").mkdir(parents=True, exist_ok=True)
editor = None
trainer = subprocess.Popen(command, cwd=root, env=environment, stdout=subprocess.PIPE,
                           stderr=subprocess.STDOUT, text=True)
try:
    for line in trainer.stdout:
        print(line, end="", flush=True)
        if args.project and editor is None and "Listening on port" in line:
            editor = subprocess.Popen([
                str(args.unity), "-batchmode", "-nographics", "-projectPath", str(args.project.resolve()),
                "-executeMethod", "SmashPixel.Editor.RLTrainingBuilder.Play",
                "--mlagents-port", "5004", "-logFile",
                str(root / "Artifacts/Unity" / (args.run_id + "-editor.log")),
            ])
    code = trainer.wait()
except KeyboardInterrupt:
    trainer.send_signal(signal.SIGINT)
    code = trainer.wait()
finally:
    if editor is not None and editor.poll() is None:
        editor.terminate()
        try:
            editor.wait(timeout=20)
        except subprocess.TimeoutExpired:
            editor.kill()
            editor.wait()
sys.exit(code)
