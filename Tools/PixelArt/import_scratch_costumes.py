"""Pack user-supplied Scratch costumes into local pixel sprite sheets."""
from argparse import ArgumentParser
import base64
import hashlib
import io
import json
from pathlib import Path
import re
import sys
import tempfile
from zipfile import ZipFile

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "Tools/SpritePipeline"))
from build_sheet import build_sheet

PPU, FPS = 48, 10
OUT = ROOT / "Assets/Art/Generated/ScratchFighters"


def decode_costume(archive, costume):
    data = archive.read(costume["md5ext"])
    embedded = costume["dataFormat"] == "svg"
    if embedded:
        # Read the raster payload as data. Never execute an SVG or Scratch blocks.
        payloads = re.findall(rb"data:image/png;base64,([A-Za-z0-9+/=]+)", data)
        if len(payloads) != 1 or len(re.findall(rb"<image\b", data)) != 1:
            raise ValueError(f"{costume['name']}: expected one embedded PNG")
        data = base64.b64decode(payloads[0], validate=True)
    elif costume["dataFormat"] != "png":
        raise ValueError(f"Unsupported costume type: {costume['dataFormat']}")
    with Image.open(io.BytesIO(data), formats=["PNG"]) as image:
        frame = image.convert("RGBA")
    if embedded:
        # The source PNGs are exactly doubled inside their SVG wrappers.
        native = frame.resize((frame.width // 2, frame.height // 2), Image.Resampling.NEAREST)
        if native.resize(frame.size, Image.Resampling.NEAREST).tobytes() != frame.tobytes():
            raise ValueError(f"{costume['name']}: source is not exact doubled pixels")
        frame = native
    return frame


def pack_group(group, destination, stand_center_to_floor):
    size = 128 if destination.name == "ready" else 192
    floor = size * 7 // 8
    with tempfile.TemporaryDirectory() as temp:
        frames = Path(temp)
        names = []
        for index, (costume, image) in enumerate(group):
            box = image.getbbox()
            foot_center = round(costume["rotationCenterX"])
            foot_row = box[3] if destination.name == "ready" else round(
                costume["rotationCenterY"] + stand_center_to_floor)
            origin = (size // 2 - foot_center, floor - foot_row)
            translated = (origin[0] + box[0], origin[1] + box[1],
                          origin[0] + box[2], origin[1] + box[3])
            if min(translated[:2]) < 2 or max(translated[2:]) > size - 2:
                raise ValueError(f"{costume['name']}: costume would clip")
            canvas = Image.new("RGBA", (size, size))
            canvas.paste(image, origin)
            name = f"{index:03d}_{re.sub(r'[^a-zA-Z0-9]+', '_', costume['name']).strip('_')}"
            names.append(name)
            canvas.save(frames / f"{name}.png")
        metadata = build_sheet(frames, destination, size=size, fps=FPS, outline=0,
                               pixels_per_unit=PPU, preserve_colors=True)
        with Image.open(destination / "sheet.png") as sheet:
            for frame in metadata["frames"]:
                rect = frame["rect_top_left"]
                x, y = rect["x"], rect["y"]
                with Image.open(frames / frame["source"]) as expected:
                    if sheet.crop((x, y, x + size, y + size)).tobytes() != expected.tobytes():
                        raise ValueError(f"Pixel mismatch in {frame['source']}")
    metadata["loop"] = False
    metadata["usage"] = ("ordered costume catalog" if destination.name == "catalog" else
                         "one-shot entrance" if len(names) > 1 else "static standing pose")
    (destination / "animation.json").write_text(json.dumps(metadata, indent=2) + "\n")
    return names


def import_sprite(path, name):
    with ZipFile(path) as archive:
        data = json.loads(archive.read("sprite.json"))
        if data.get("name") != name:
            raise ValueError(f"Expected {name} sprite in {path.name}")
        entries = [(costume, decode_costume(archive, costume)) for costume in data["costumes"]]
    stand_name = "MarioStanding" if name == "Mario" else "LinkStand"
    stand, standing_image = next((c, im) for c, im in entries if c["name"] == stand_name)
    offset = standing_image.getbbox()[3] - stand["rotationCenterY"]
    if name == "Mario":
        ready = sorted(((c, im) for c, im in entries if re.fullmatch(r"MarioIdle\d+", c["name"])),
                       key=lambda item: int(item[0]["name"][len("MarioIdle"):]))
        if len(ready) != 8:
            raise ValueError("Expected eight authored Mario idle frames")
    else:
        ready = [(stand, standing_image)]
    dest = OUT / name
    catalog = pack_group(entries, dest / "catalog", offset)
    sequence = pack_group(ready, dest / "ready", offset)
    return {"archive": path.name, "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
            "costumes": len(catalog), "ready_frames": sequence, "ready_fps": FPS,
            "catalog_alignment": "costume registration plus standing floor offset",
            "ready_alignment": "opaque baseline planted, source horizontal registration",
            "distribution_rights": "unverified"}


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("mario", type=Path)
    parser.add_argument("link", type=Path)
    args = parser.parse_args()
    report = {name: import_sprite(path, name) for name, path in
              (("Mario", args.mario), ("Link", args.link))}
    (OUT / "source_report.json").write_text(json.dumps(report, indent=2) + "\n")
    print("Costumes packed:", {name: item["costumes"] for name, item in report.items()})


if __name__ == "__main__":
    main()
