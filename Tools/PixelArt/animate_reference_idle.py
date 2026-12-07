"""Animate only user-supplied sprites, using nearest sampling on a native pixel grid."""
from pathlib import Path
import argparse
import json
import sys
import tempfile

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "Tools/SpritePipeline"))
from build_sheet import build_sheet

SIZE = 96
FLOOR = 84
FPS = 10
PPU = 48
# Weight load, hips, lead guard and weapon/shield angle over an 800ms loop.
POSES = [(0, 0, 0, 0), (1, 0, 1, 0), (2, 1, 2, 1), (2, 1, 1, 2),
         (1, 1, 0, 1), (0, 0, -1, 0), (-1, -1, -1, -1), (-1, -1, 0, -1)]


def ease(a, b, value):
    t = max(0, min(1, (value - a) / (b - a)))
    return t * t * (3 - 2 * t)


def source_grid(name):
    path = ROOT / "References" / f"{name}_Pixel_Reference.png"
    with Image.open(path) as original:
        image = original.convert("RGBA")
    if name == "Mario":
        # The supplied Mario art uses exact 7x7 blocks.
        cells = image.resize((34, 51), Image.Resampling.NEAREST)
    else:
        # The supplied Link image is already enlarged with some edge interpolation.
        # Sample each source cell on its roughly 10.4px grid, keeping the source colors.
        cells = Image.new("RGBA", (48, 56))
        for y in range(56):
            for x in range(48):
                rgba = image.getpixel((round((x + 0.5) * 10.4), round((y + 0.5) * 10.4)))
                cells.putpixel((x, y), (0, 0, 0, 0) if rgba == (255, 254, 254, 255) else rgba)
    bbox = cells.getbbox()
    art = cells.crop(bbox)
    # Use the stance midpoint rather than the outer extent of the sword.
    foot_center = 16 if name == "Mario" else 17
    canvas = Image.new("RGBA", (SIZE, SIZE))
    canvas.paste(art, (SIZE // 2 - foot_center, FLOOR - art.height))
    return canvas


def split_link_blade(base):
    """Trace the supplied blade at native resolution, with the grip in the body layer."""
    mask = Image.new("L", base.size)
    ImageDraw.Draw(mask).polygon(
        [(39, 66), (43, 67), (49, 69), (54, 71), (59, 73), (63, 75),
         (68, 79), (68, 80), (61, 80), (56, 78), (50, 75), (45, 72), (39, 69)],
        fill=255,
    )
    blade = Image.new("RGBA", base.size)
    blade.paste(base, (0, 0), mask)
    source_blade = blade.copy()
    # The white background shares a color with a few highlights. Fill the
    # interior gaps that background removal left between the two blade edges.
    for y in range(66, 81):
        edge_pixels = [x for x in range(39, 69) if source_blade.getpixel((x, y))[3]]
        if not edge_pixels:
            continue
        for x in range(edge_pixels[0], edge_pixels[-1] + 1):
            if not source_blade.getpixel((x, y))[3]:
                neighbor = min(edge_pixels, key=lambda u: abs(x - u))
                blade.putpixel((x, y), source_blade.getpixel((neighbor, y)))
    body = base.copy()
    # The original single pose only shows the edges of the legs behind the blade.
    # Use adjacent leg colors for the few cells revealed as the blade tilts.
    for y in range(66, 81):
        for x in range(39, 69):
            if not mask.getpixel((x, y)):
                continue
            pixel = (0, 0, 0, 0)
            if 67 <= y <= 74 and 39 <= x <= (60 if y < 71 else 55):
                neighbors = [(u, v) for v in range(max(64, y - 4), min(80, y + 5))
                             for u in range(max(37, x - 4), min(61, x + 5))
                             if not mask.getpixel((u, v)) and base.getpixel((u, v))[3]]
                if neighbors:
                    nearest = min(neighbors, key=lambda p: (p[0] - x)**2 + (p[1] - y)**2)
                    pixel = base.getpixel(nearest)
            body.putpixel((x, y), pixel)
    return body, blade


def pose_frame(base, name, pose, link_layers=None):
    depth, weight, guard, angle = pose
    image = Image.new("RGBA", base.size)
    source = (link_layers[0] if link_layers else base).load()
    for y in range(SIZE):
        # Gradually transfer the weight to bent knees. Bottom rows never move.
        upper = 1 - ease(62, 80, y)
        for x in range(SIZE):
            if name == "Mario":
                lead = ease(52, 61, x) * (1 - ease(59, 67, y)) * ease(43, 52, y)
                rear = (1 - ease(37, 46, x)) * ease(52, 62, y) * (1 - ease(66, 73, y))
                dx = weight * upper + lead * angle - rear * guard
                dy = depth * upper - lead * guard + rear * guard * 0.65
            else:
                shield = ease(55, 65, x) * ease(47, 55, y) * (1 - ease(64, 71, y))
                dx = weight * upper + shield * guard
                dy = depth * upper - shield * guard * 0.8
            sx, sy = x - round(dx), y - round(dy)
            if 0 <= sx < SIZE and 0 <= sy < SIZE:
                image.putpixel((x, y), source[sx, sy])
    if link_layers:
        grip = (39, 68)
        grip_weight = 1 - ease(62, 80, grip[1])
        offset = (round(weight * grip_weight), round(depth * grip_weight))
        rotation = 1.25 * (angle + 1) + max(0, offset[1]) * 2
        blade = link_layers[1].rotate(rotation, Image.Resampling.NEAREST,
                                     center=grip, translate=offset)
        image.alpha_composite(blade)
    foot_rows = (0, 81 if link_layers else 80, SIZE, SIZE)
    if image.crop(foot_rows).tobytes() != base.crop(foot_rows).tobytes():
        raise ValueError(f"{name}: foot plant changed")
    bounds = image.getbbox()
    if bounds is None or bounds[3] != FLOOR or min(bounds[0], bounds[1], SIZE - bounds[2]) < 2:
        raise ValueError(f"{name}: pose left its reserved canvas")
    return image


def export(name):
    base = source_grid(name)
    link_layers = split_link_blade(base) if name == "Link" else None
    frames = [pose_frame(base, name, pose, link_layers) for pose in POSES]
    if len({frame.tobytes() for frame in frames}) != len(POSES):
        raise ValueError(f"{name}: duplicate poses")
    destination = ROOT / "Assets/Art/Prototype/ReferenceIdle" / name
    with tempfile.TemporaryDirectory() as directory:
        temp = Path(directory)
        for index, frame in enumerate(frames):
            frame.save(temp / f"idle_{index:02d}.png")
        metadata = build_sheet(temp, destination, size=SIZE, fps=FPS, colors=256,
                               outline=0, columns=4, pixels_per_unit=PPU, preserve_colors=True)
    with Image.open(destination / "sheet.png") as sheet:
        for frame, data in zip(frames, metadata["frames"]):
            r = data["rect_top_left"]
            cell = sheet.crop((r["x"], r["y"], r["x"] + SIZE, r["y"] + SIZE))
            for actual, expected in zip(cell.get_flattened_data(), frame.get_flattened_data()):
                if actual[3] != expected[3] or (expected[3] and actual != expected):
                    raise ValueError(f"{name}: sheet changed source color or alpha")
    provenance = {
        "source": f"References/{name}_Pixel_Reference.png",
        "method": "nearest-pixel local pose deformation of supplied sprite",
        "status": "local_prototype_distribution_rights_unverified",
    }
    if link_layers:
        provenance["blade_motion"] = "separate rigid layer, nearest rotation around hilt"
    (destination / "provenance.json").write_text(json.dumps(provenance, indent=2) + "\n")
    bounds = [frame.getbbox() for frame in frames]
    region = (min(r[0] for r in bounds) - 3, min(r[1] for r in bounds) - 3,
              max(r[2] for r in bounds) + 3, FLOOR + 3)
    previews = []
    for frame in frames:
        crop = frame.crop(region)
        previews.append(crop.resize((crop.width * 6, crop.height * 6), Image.Resampling.NEAREST))
    previews[0].save(ROOT / "References" / f"{name}_Pixel_Idle.gif",
                     save_all=True, append_images=previews[1:], duration=100,
                     loop=0, disposal=2, optimize=False)
    print(f"{name}: 8 poses, fixed foot plant, verified exact sheet colors and alpha")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--character", choices=("Mario", "Link"))
    selected = parser.parse_args().character
    for character in [selected] if selected else ("Mario", "Link"):
        export(character)
