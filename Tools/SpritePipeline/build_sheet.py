"""Convert equal-size RGBA PNG frames into a pixel sheet and animation metadata."""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path

from PIL import Image, ImageFilter


def build_sheet(input_dir: Path, output_dir: Path, *, size: int = 128,
                fps: float = 8, colors: int = 32, outline: int = 1,
                dither: bool = False, columns: int = 8,
                pivot: tuple[float, float] = (0.5, 0.125),
                pixels_per_unit: float = 64, preview_scale: int = 1,
                preserve_colors: bool = False) -> dict:
    if size not in (96, 128, 192):
        raise ValueError("Canvas must be 96, 128 or 192 pixels")
    if not math.isfinite(fps) or fps <= 0 or not math.isfinite(pixels_per_unit) or pixels_per_unit <= 0:
        raise ValueError("FPS and pixels_per_unit must be finite and positive")
    if not 2 <= colors <= 256 or not 0 <= outline <= 4:
        raise ValueError("Colors must be 2..256; outline must be 0..4 pixels")
    if columns < 1 or preview_scale < 1 or preview_scale > 8:
        raise ValueError("Columns must be positive; preview_scale must be 1..8")
    if len(pivot) != 2 or not all(math.isfinite(v) and 0 <= v <= 1 for v in pivot):
        raise ValueError("Pivot must contain two finite values in [0, 1]")
    paths = sorted(input_dir.glob("*.png"))
    if not paths:
        raise ValueError(f"No PNG frames found in {input_dir}")
    frames = []
    for path in paths:
        with Image.open(path) as source:
            frame = source.convert("RGBA")
        if frame.size != (size, size):
            raise ValueError(f"{path.name}: expected {size}x{size}, got {frame.size}")
        bounds = frame.getchannel("A").getbbox()
        if bounds is None:
            raise ValueError(f"{path.name}: empty frame")
        if outline and (bounds[0] < outline or bounds[1] < outline or
                        bounds[2] > size - outline or bounds[3] > size - outline):
            raise ValueError(f"{path.name}: reserve {outline}px transparent margin for outline")
        frames.append(frame)

    # Choose one palette for the entire clip to avoid per-frame color flicker.
    # Transparent pixels are excluded from palette selection.
    if not preserve_colors:
        visible = [rgb for frame in frames for *rgb, alpha in frame.get_flattened_data() if alpha > 0]
        palette_source = Image.new("RGB", (len(visible), 1))
        palette_source.putdata([tuple(rgb) for rgb in visible])
        palette = palette_source.quantize(colors=colors, method=Image.Quantize.MEDIANCUT)
    dither_mode = Image.Dither.FLOYDSTEINBERG if dither else Image.Dither.NONE
    cols = min(columns, len(frames))
    rows = math.ceil(len(frames) / cols)
    sheet = Image.new("RGBA", (cols * size, rows * size))
    metadata_frames = []
    for index, (path, frame) in enumerate(zip(paths, frames)):
        alpha = frame.getchannel("A")
        if preserve_colors:
            processed = frame
        else:
            processed = frame.convert("RGB").quantize(palette=palette, dither=dither_mode).convert("RGBA")
            processed.putalpha(alpha)
        if outline:
            mask = alpha.point(lambda value: 255 if value else 0)
            mask = mask.filter(ImageFilter.MaxFilter(2 * outline + 1))
            backing = Image.new("RGBA", frame.size, (25, 20, 35, 0))
            backing.putalpha(mask)
            processed = Image.alpha_composite(backing, processed)
        x, y = (index % cols) * size, (index // cols) * size
        # No mask here: copy RGBA exactly, including partial alpha values.
        sheet.paste(processed, (x, y))
        metadata_frames.append({
            "name": path.stem, "source": path.name,
            "rect_top_left": {"x": x, "y": y, "width": size, "height": size},
            "rect_unity_bottom_left": {"x": x, "y": sheet.height - y - size,
                                       "width": size, "height": size},
            "duration_seconds": 1 / fps,
        })
    metadata = {
        "schema_version": 1, "image": "sheet.png", "canvas": [size, size],
        "sheet_size": list(sheet.size), "fps": fps, "loop": True,
        "frame_order": "lexicographic_filename", "pivot_normalized_bottom_left": list(pivot),
        "pixels_per_unit": pixels_per_unit, "filter_mode": "Point",
        "compression": "Uncompressed", "mipmaps": False,
        "processing": {"palette_colors": None if preserve_colors else colors, "outline_pixels": outline,
                       "dither": dither and not preserve_colors,
                       "palette_scope": "source" if preserve_colors else "whole_clip",
                       "resized": False},
        "frames": metadata_frames,
    }
    output_dir.mkdir(parents=True, exist_ok=True)
    sheet.save(output_dir / "sheet.png")
    (output_dir / "animation.json").write_text(
        json.dumps(metadata, indent=2) + "\n", encoding="utf-8")
    if preview_scale > 1:
        sheet.resize((sheet.width * preview_scale, sheet.height * preview_scale),
                     Image.Resampling.NEAREST).save(output_dir / "preview.png")
    return metadata


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--size", type=int, choices=(96, 128, 192), default=128)
    parser.add_argument("--fps", type=float, default=8)
    parser.add_argument("--colors", type=int, default=32)
    parser.add_argument("--outline", type=int, default=1)
    parser.add_argument("--dither", action="store_true")
    parser.add_argument("--columns", type=int, default=8)
    parser.add_argument("--pivot", type=float, nargs=2, default=(0.5, 0.125))
    parser.add_argument("--pixels-per-unit", type=float, default=64)
    parser.add_argument("--preview-scale", type=int, default=1)
    args = parser.parse_args()
    try:
        result = build_sheet(args.input, args.output, size=args.size, fps=args.fps,
                             colors=args.colors, outline=args.outline, dither=args.dither,
                             columns=args.columns, pivot=tuple(args.pivot),
                             pixels_per_unit=args.pixels_per_unit, preview_scale=args.preview_scale)
    except (ValueError, OSError) as error:
        parser.exit(1, f"Sprite pipeline: {error}\n")
    print(f"Wrote {len(result['frames'])} frames to {args.output}")


if __name__ == "__main__":
    main()
