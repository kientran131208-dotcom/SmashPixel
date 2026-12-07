"""Generate original geometric idle frames as pipeline fixtures, not character art."""
from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image, ImageDraw


def make_placeholder(output: Path, size: int = 128) -> None:
    output.mkdir(parents=True, exist_ok=True)
    # Fixed world scale: changing canvas adds space without scaling the figure.
    foot_y = size - round(size * 0.125) - 1
    center = size // 2
    for index, bob in enumerate((0, -1, -2, -1)):
        frame = Image.new("RGBA", (size, size))
        draw = ImageDraw.Draw(frame)
        draw.rectangle((center - 10, foot_y - 42 + bob, center + 10, foot_y - 15),
                       fill=(42, 140, 180, 255))
        draw.rectangle((center - 8, foot_y - 60 + bob, center + 8, foot_y - 44 + bob),
                       fill=(240, 190, 105, 255))
        draw.rectangle((center - 10, foot_y - 14, center - 2, foot_y), fill=(64, 50, 89, 255))
        draw.rectangle((center + 2, foot_y - 14, center + 10, foot_y), fill=(64, 50, 89, 255))
        frame.save(output / f"idle_{index:04d}.png")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path,
                        default=Path(__file__).resolve().parents[2] / "Assets/Art/Placeholders/idle")
    parser.add_argument("--size", type=int, choices=(96, 128, 192), default=128)
    args = parser.parse_args()
    make_placeholder(args.output, args.size)
    print(f"Created 4 geometric fixture frames in {args.output}")
