"""Register the supplied stage image bytes and define its Unity source rectangle."""
from argparse import ArgumentParser
import hashlib
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/Art/Generated/SuppliedStage"


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("image", type=Path)
    args = parser.parse_args()
    with Image.open(args.image, formats=["PNG"]) as image:
        if image.size != (1105, 636):
            raise ValueError("Expected the submitted 1105x636 editor screenshot")
    source = args.image.read_bytes()
    # Slice inside the selection handles. The stage art itself stays byte-for-byte.
    left, top, right, bottom = 274, 110, 831, 526
    size = (right - left, bottom - top)
    rect = {"x": left, "y": 636 - bottom, "width": size[0], "height": size[1]}
    metadata = {
        "schema_version": 1, "image": "sheet.png", "sheet_size": [1105, 636], "fps": 1,
        "loop": False, "pixels_per_unit": 56, "pivot_normalized_bottom_left": [0.5, 0.5],
        "frames": [{"name": "SuppliedStage", "rect_unity_bottom_left": rect}],
        "source_sha256": hashlib.sha256(source).hexdigest(),
        "source_rect_top_left": [left, top, right, bottom],
        "floor_row_in_slice": 270,
    }
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "sheet.png").write_bytes(source)
    (OUT / "animation.json").write_text(json.dumps(metadata, indent=2) + "\n")
    print(f"Registered original PNG with {size[0]}x{size[1]} Unity source rectangle")


if __name__ == "__main__":
    main()
