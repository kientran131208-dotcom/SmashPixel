"""Run Blender fixture rendering and PNG processing without copyrighted models."""
from __future__ import annotations

import argparse
import json
import shutil
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "Tools/SpritePipeline"))
from build_sheet import build_sheet


def write_comparison(output, sizes, variants, entries):
    scale, cell = 3, 192 * 3 + 20
    board = Image.new("RGB", (cell * len(sizes), cell * len(variants) + 80), (23, 28, 42))
    draw = ImageDraw.Draw(board)
    draw.text((12, 12), "SMASHPIXEL / ORIGINAL PIPELINE FIXTURES / NOT MARIO OR LINK", fill="white")
    for row, variant in enumerate(variants):
        for col, size in enumerate(sizes):
            entry = next(e for e in entries if e["variant"] == variant and e["size"] == size)
            with Image.open(output / entry["sheet"]) as sheet:
                frame = sheet.crop((0, 0, size, size)).resize((size * scale, size * scale), Image.Resampling.NEAREST)
            x, y = col * cell + 10, row * cell + 70
            draw.text((x, y - 20), f"{variant} | {size}px | 64 PPU", fill="white")
            # Align the world-space ground line, rather than the top of each canvas.
            origin = (x + (192 - size) * scale // 2, y + round((192 - size) * scale * 0.875))
            board.paste(frame, origin, frame)
    board.save(output / "comparison.png")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--blender", type=Path)
    parser.add_argument("--sizes", type=int, nargs="+", choices=(96, 128, 192), default=(96, 128, 192))
    parser.add_argument("--variants", nargs="+", choices=("striker", "sentinel"), default=("striker", "sentinel"))
    parser.add_argument("--output", type=Path, default=ROOT / "Assets/Art/Generated/blender_samples")
    parser.add_argument("--frames", type=int, choices=range(2, 17), default=4)
    args = parser.parse_args()
    executable = args.blender or ROOT / ".local-tools/Blender.app/Contents/MacOS/Blender"
    if not executable.is_file():
        executable = Path(shutil.which("blender") or executable)
    if not executable.is_file():
        parser.error("Blender not found; provide --blender /absolute/path/to/executable")
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    entries = []
    for variant in args.variants:
        for size in args.sizes:
            sample = output / variant / str(size)
            frames = sample / "frames"
            if frames.exists() and any(frames.glob("*.png")):
                parser.exit(1, f"Output already has frames: {frames}; choose a new --output directory.\n")
            sample.mkdir(parents=True, exist_ok=True)
            command = [str(executable), "--background", "--factory-startup", "--disable-autoexec",
                       "--python-exit-code", "1", "--python", str(ROOT / "Tools/Blender/render_placeholder.py"),
                       "--", "--output", str(frames), "--size", str(size),
                       "--variant", variant, "--frames", str(args.frames)]
            print(f"Rendering {variant} at {size}px", flush=True)
            with (sample / "blender.log").open("w") as log:
                subprocess.run(command, stdout=log, stderr=subprocess.STDOUT, check=True, timeout=300)
            metadata = build_sheet(frames, sample / "sprites", size=size, preview_scale=3)
            # Runtime check: a nonempty, transparent, changing idle clip must come from Blender.
            images = []
            for path in sorted(frames.glob("*.png")):
                with Image.open(path) as source:
                    images.append(source.convert("RGBA"))
            if any(im.getpixel((0, 0))[3] != 0 for im in images):
                raise ValueError("Blender did not preserve transparent frame corners")
            if len({im.tobytes() for im in images}) < 2:
                raise ValueError("Idle render has no changing frames")
            manifest = json.loads((frames / "render_manifest.json").read_text())
            entries.append({"variant": variant, "size": size, "frames": len(metadata["frames"]),
                            "manifest": str((frames / "render_manifest.json").relative_to(output)),
                            "sheet": str((sample / "sprites/sheet.png").relative_to(output)),
                            "blender_version": manifest["blender_version"],
                            "bounds_first_frame": list(images[0].getchannel("A").getbbox())})
    # Same character scale and ground anchor across all canvases.
    for variant in args.variants:
        samples = [e for e in entries if e["variant"] == variant]
        extents = {(e["bounds_first_frame"][2] - e["bounds_first_frame"][0],
                    e["bounds_first_frame"][3] - e["bounds_first_frame"][1]) for e in samples}
        if len(extents) != 1:
            raise ValueError(f"Inconsistent pixel density for {variant}: {extents}")
        for entry in samples:
            # EEVEE antialiasing can extend the foot silhouette by at most one pixel.
            if abs(entry["bounds_first_frame"][3] - entry["size"] * 0.875) > 1:
                raise ValueError(f"Ground pivot mismatch for {variant} at {entry['size']}px")
    write_comparison(output, args.sizes, args.variants, entries)
    (output / "validation.json").write_text(json.dumps({"samples": entries, "production_art": False}, indent=2) + "\n")
    print(f"Validated {len(entries)} samples; comparison: {output / 'comparison.png'}")


if __name__ == "__main__":
    main()
