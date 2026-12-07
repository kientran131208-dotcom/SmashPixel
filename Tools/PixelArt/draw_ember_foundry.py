"""Draw the original Ember Foundry stage on its 480x270 sprite grid."""
import json
import math
from pathlib import Path
import random

from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[2] / "Assets/Art/PixelConcept"
RNG = random.Random(53)
SKY = [(0, (15, 21, 49)), (48, (39, 25, 61)), (105, (105, 33, 46)),
       (154, (220, 63, 29)), (184, (254, 127, 42)), (270, (40, 21, 37))]


def sky_color(y):
    for (y0, a), (y1, b) in zip(SKY, SKY[1:]):
        if y <= y1:
            t = (y - y0) / (y1 - y0)
            return tuple(round(x + (z - x) * t) for x, z in zip(a, b))
    return SKY[-1][1]


def background(w, h):
    image = Image.new("RGB", (w, h))
    paint = ImageDraw.Draw(image)
    for y in range(h):
        paint.line((0, y, w, y), fill=sky_color(y))
    for _ in range(78):
        x, y = RNG.randrange(-70, w), RNG.randrange(28, 159)
        length = RNG.randrange(18, 125)
        color = tuple(max(0, val - RNG.randrange(3, 19)) for val in sky_color(y))
        paint.polygon([(x, y), (x + length, y - 7), (x + length + 12, y - 5),
                       (x + 22, y + 5)], fill=color)
    paint.ellipse((311, 91, 377, 157), fill="#ffb04a")
    paint.ellipse((315, 95, 373, 153), fill="#ffc264")
    for y in (110, 120, 128, 132, 139, 142, 146):
        x0 = round(344 - math.sqrt(max(0, 33**2 - (y - 124)**2)))
        paint.line((x0, y, 688-x0, y), fill=sky_color(y), width=2)
    for baseline, colors in ((153, "#502742"), (182, "#292238"), (212, "#1b233b")):
        points = [(0, h), (0, baseline)]
        points.extend((x, baseline + RNG.randrange(-26, 18)) for x in range(8, w, 12))
        points += [(w, baseline - 7), (w, h)]
        paint.polygon(points, fill=colors)
    # Background refinery silhouettes, a broken ring and drifting embers.
    for x, y, height in ((32, 178, 36), (109, 173, 24), (276, 160, 34), (424, 178, 55)):
        paint.polygon([(x, y), (x+3,y-height), (x+15,y-height-7), (x+24,y-5), (x+37,y)],
                      fill="#201f38")
        paint.line((x+6,y-height+1,x+10,y-10), fill="#44334a", width=2)
        for k in range(6, height-7, 6):
            paint.line((x+12,y-k,x+15,y-k),fill="#8c4f51")
    paint.arc((53, 64, 206, 190), 194, 327, fill="#34485f", width=11)
    paint.arc((58, 70, 200, 184), 203, 315, fill="#207f8d", width=5)
    paint.arc((58, 70, 200, 184), 215, 311, fill="#44e0d4", width=2)
    for _ in range(95):
        x, y = RNG.randrange(w), RNG.randrange(45, 177)
        paint.point((x,y), fill=RNG.choice(["#765060","#c65c53","#ffc377","#714464"]))
    return image


def platform(w, h, spec):
    image = Image.new("RGBA", (w, h))
    p = ImageDraw.Draw(image)
    left, right, top, lip = (spec[k] for k in ("left", "right", "top", "thickness"))
    p.polygon([(left+6,top+9),(right-7,top+9),(right-24,211),(393,223),(357,237),
               (319,243),(284,255),(268,265),(204,258),(171,248),(128,244),
               (92,225),(62,214)], fill="#1a2238", outline="#111622", width=2)
    for x in range(57, 415, 38):
        span = RNG.randrange(23, 33)
        bottom = min(253 - int(abs(x-240)*.18), RNG.randrange(231, 264))
        p.polygon([(x,194),(x+span,194),(x+span-8,bottom-9),(x+5,bottom),(x-4,207)],
                  fill=RNG.choice(["#3b4761","#373d56","#495069"]), outline="#22293d")
        p.line((x+4,198,x+9,bottom-8),fill="#647088",width=2)
        p.line((x+span-4,200,x+span-9,bottom-13),fill="#292d46",width=3)
    # Two bright energy conduits near the lower corners.
    for points in [[(52,211),(83,224),(115,226),(147,242),(176,242)],
                   [(306,245),(327,235),(368,235),(401,216),(425,214)]]:
        for color, width in [("#173d5d",9),("#267c8f",5),("#52e4d4",2),("#b8ffe2",1)]:
            p.line(points,fill=color,width=width)
    # Asymmetric twin furnace windows, distinct from the reference's round reactor.
    for x, y in [(197,219),(253,226)]:
        p.polygon([(x-22,y),(x-11,y-12),(x+13,y-12),(x+22,y),(x+13,y+17),(x-13,y+17)],
                  fill="#7f5457", outline="#141a2e", width=2)
        p.polygon([(x-15,y),(x-7,y-7),(x+9,y-7),(x+15,y),(x+8,y+11),(x-8,y+11)],
                  fill="#f26b35", outline="#a0353b", width=2)
        p.polygon([(x-13,y),(x-5,y-5),(x+9,y-5),(x+13,y),(x+6,y+6),(x-5,y+7)],
                  fill="#ffc065")
        p.line((x-7,y,x+7,y),fill="#fff1aa",width=2)
    p.rectangle((left,top,right-1,top+lip-1), fill="#2c3145", outline="#171a29",width=2)
    p.line((left+1,top,right-2,top), fill="#dcb58f")
    p.rectangle((left+2,top+1,right-3,top+5),fill="#947671")
    p.line((left+3,top+5,right-4,top+5),fill="#655665")
    for x in range(left+6,right-8,13):
        p.line((x,top+8,x+7,top+8), fill=RNG.choice(["#92828b","#535465","#b38774"]))
        p.rectangle((x,top+11,x+8,top+13),fill="#1e283d")
    for x in (left+9,left+22,right-23,right-10):
        p.rectangle((x-4,top+2,x+4,top+3),fill="#8ff2ce")
    return image


def main():
    layout = json.loads((ART / "ember_foundry_layout.json").read_text())
    w, h = layout["width"], layout["height"]
    background(w,h).save(ART / "ember_foundry_bg.png")
    platform(w,h,layout["platforms"][0]).save(ART / "ember_foundry_platforms.png")


if __name__ == "__main__":
    main()
