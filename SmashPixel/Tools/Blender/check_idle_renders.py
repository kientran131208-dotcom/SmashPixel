"""Validate Phase 04 RGBA frames and make an animated side-by-side preview."""
import argparse
import hashlib
import json
import math
from pathlib import Path

from PIL import Image, ImageDraw

VARIANTS = ("robot", "knight")


def check_frames(folder, size, count):
    paths = sorted((folder / str(size)).glob("idle_*.png"))
    if len(paths) != count:
        raise ValueError(f"{folder.name}/{size}: expected {count} frames, got {len(paths)}")
    frames, bounds = [], []
    for path in paths:
        with Image.open(path) as source:
            if source.mode != "RGBA" or source.size != (size, size):
                raise ValueError(f"Invalid RGBA canvas: {path}")
            frame = source.copy()
        box = frame.getchannel("A").getbbox()
        if not box or min(box[0], box[1], size - box[2], size - box[3]) < 2:
            raise ValueError(f"Empty frame or insufficient outline padding: {path}, {box}")
        frames.append(frame)
        bounds.append(box)
    distinct = len({hashlib.sha256(frame.tobytes()).digest() for frame in frames})
    if distinct <= 1:
        raise ValueError(f"Idle has no visible motion: {folder.name}/{size}")
    return frames, {"canvas": size, "distinct_frames": distinct,
                    "minimum_margin_px": min(min(x0, y0, size - x1, size - y1)
                                             for x0, y0, x1, y1 in bounds),
                    "first_frame_bounds": bounds[0]}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    root = parser.parse_args().output
    previews = []
    results = {}
    for variant in VARIANTS:
        folder = root / variant
        manifest = json.loads((folder / "render_manifest.json").read_text())
        if manifest["pixels_per_unit"] != 64 or manifest["normalized_pivot"] != [0.5, 0.125]:
            raise ValueError(f"Unexpected projection contract: {variant}")
        sizes = []
        for size in manifest["canvases"]:
            frames, check = check_frames(folder, size, manifest["sample_count"])
            x0, y0, x1, y1 = check["first_frame_bounds"]
            check["first_extent_px"] = [x1 - x0, y1 - y0]
            sizes.append(check)
            if size == 128:
                previews.append((frames, manifest["loop_seconds"]))
        for axis in range(2):
            values = [item["first_extent_px"][axis] for item in sizes]
            if max(values) - min(values) > 1:
                raise ValueError(f"Scale changed across resolutions: {variant}")
        results[variant] = {"source": manifest["source"], "action": manifest["action"],
                            "loop_seconds": manifest["loop_seconds"], "checks": sizes}
    preview = []
    for tick in range(math.ceil(max(seconds for _, seconds in previews) / 0.05)):
        board = Image.new("RGB", (808, 465), (32, 40, 55))
        draw = ImageDraw.Draw(board)
        for column, (frames, seconds) in enumerate(previews):
            x = 16 + column * 392
            draw.text((x, 16), f"{VARIANTS[column].upper()} / 128 px / 64 PPU", fill="#e1eaf3")
            draw.line((x, 379, x + 383, 379), fill="#72829c")
            index = int(tick * 0.05 / seconds * len(frames)) % len(frames)
            frame = frames[index].resize((384, 384), Image.Resampling.NEAREST)
            board.paste(frame, (x, 43), frame)
        preview.append(board)
    preview[0].save(root / "idle_preview.png")
    preview[0].save(root / "idle_preview.gif", save_all=True, append_images=preview[1:],
                    duration=50, loop=0, disposal=2)
    (root / "validation.json").write_text(json.dumps(results, indent=2) + "\n")
    print(f"Validated {sum(len(m['checks']) for m in results.values())} render sets")


if __name__ == "__main__":
    main()
