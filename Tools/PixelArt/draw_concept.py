"""Draw original sprites and a stage directly on their native pixel grids."""
import json
import random
from pathlib import Path

from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parents[2] / "Assets/Art/PixelConcept"
INK = "#192335"


def fighter(shade, parts):
    canvas = Image.new("RGBA", (96, 96))
    draw = ImageDraw.Draw(canvas)
    for color, points in parts:
        draw.polygon(points, fill=shade[color], outline=INK)
    return canvas, draw


def courier():
    colors = dict(coat="#d96c38", sleeve="#a84532", gold="#f4b65b", pants="#386966",
                  boot="#463440", skin="#bb7357", hair="#382e49", scarf="#fff0bd",
                  glove="#517e78", shadow="#713b4f")
    parts = [
        ("pants", [(35,55),(50,55),(57,64),(66,77),(65,87),(52,87),(47,75),(39,70)]),
        ("boot", [(52,80),(64,79),(68,84),(75,86),(75,92),(54,92),(51,88)]),
        ("pants", [(36,56),(54,65),(48,74),(37,84),(27,82),(31,72)]),
        ("boot", [(28,78),(40,83),(35,90),(33,93),(15,93),(15,88),(23,84)]),
        ("sleeve", [(54,38),(64,38),(69,29),(77,31),(76,41),(67,51),(56,50)]),
        ("glove", [(68,26),(72,21),(80,21),(83,25),(82,33),(76,36),(69,33)]),
        ("coat", [(36,36),(53,35),(61,43),(57,54),(59,63),(50,69),(32,67),(27,61),(29,48)]),
        ("sleeve", [(30,42),(37,47),(32,57),(39,63),(34,70),(25,67),(21,58),(23,48)]),
        ("glove", [(34,62),(41,62),(45,65),(44,70),(36,73),(33,68)]),
        ("skin", [(35,18),(54,15),(63,20),(63,26),(67,30),(63,35),(53,41),(42,38),(34,32)]),
        ("hair", [(29,26),(28,18),(32,12),(39,12),(39,8),(51,9),(54,12),(61,10),
                  (64,17),(58,21),(52,20),(48,24),(44,23),(43,29),(36,29),(36,34),(32,33)]),
        ("scarf", [(35,36),(45,38),(59,36),(58,43),(48,46),(37,43),(25,47),
                   (13,44),(17,39),(28,41)]),
    ]
    image, draw = fighter(colors, parts)
    for color, points in [
        ("#f49352", [(34,45),(43,47),(53,46),(53,50),(47,58),(52,63),(36,62),(34,55)]),
        ("#f3ad83", [(52,23),(58,21),(61,25),(62,30),(57,34),(49,34),(48,30)]),
        ("#6d5364", [(31,20),(35,15),(44,14),(47,11),(56,14),(49,17),(39,18),(36,23)]),
        ("#519087", [(35,70),(42,70),(39,76),(32,79)]),
        ("#519087", [(53,66),(61,76),(57,77),(51,70)]),
    ]:
        draw.polygon(points, fill=color)
    draw.rectangle((54,24,58,28), fill="#fff2ce")
    draw.rectangle((57,25,59,28), fill=INK)
    draw.line((56,34,60,33), fill="#834b4b", width=2)
    draw.line((18,91,32,91), fill="#9b635d", width=2)
    draw.line((57,88,71,89), fill="#9b635d", width=2)
    draw.line((72,25,78,25), fill="#8cb1a2", width=2)
    for y in (49,55,61):
        draw.rectangle((48,y,50,y+1), fill=colors["gold"])
    return image


def warden():
    colors = dict(mantle="#454579", tunic="#598c91", pants="#353c5e", boot="#3b354e",
                  armor="#a4c3c4", veil="#eece9a", hair="#c7c5ce", glove="#53547a",
                  sword="#87dad0", guard="#dfad67")
    parts = [
        ("mantle", [(33,29),(47,29),(55,49),(62,69),(60,81),(48,76),(39,79),
                    (24,67),(30,53),(25,44)]),
        ("pants", [(41,55),(53,55),(61,72),(67,78),(65,86),(57,88),(50,78),(43,71)]),
        ("boot", [(57,80),(66,79),(69,84),(74,88),(74,92),(57,92),(54,87)]),
        ("pants", [(34,55),(47,62),(43,74),(38,86),(27,84),(28,74)]),
        ("boot", [(27,80),(39,81),(40,87),(36,93),(21,93),(20,89),(24,85)]),
        ("tunic", [(29,36),(45,34),(54,40),(57,55),(49,65),(37,67),(27,60),(26,48)]),
        ("armor", [(44,38),(54,38),(62,46),(59,51),(50,49),(44,46)]),
        ("glove", [(29,42),(36,43),(42,53),(49,53),(53,59),(48,64),(39,64),(30,57),(25,49)]),
        ("sword", [(54,59),(61,56),(87,66),(94,70),(87,74),(63,68),(55,65)]),
        ("guard", [(49,54),(55,53),(60,57),(58,59),(62,65),(61,70),(56,70),
                   (53,64),(46,62),(44,58)]),
        ("glove", [(46,54),(51,53),(54,57),(53,61),(46,61),(43,58)]),
        ("veil", [(31,14),(50,13),(57,23),(56,30),(51,39),(38,39),(29,32),(28,25)]),
        ("hair", [(25,29),(22,23),(25,14),(29,12),(28,8),(41,11),(43,5),(51,10),
                  (58,10),(61,16),(58,20),(51,23),(46,22),(43,29),(38,25),(34,31),(32,35)]),
        ("mantle", [(31,32),(39,34),(48,32),(54,28),(55,36),(48,42),(37,39)]),
    ]
    image, draw = fighter(colors, parts)
    draw.polygon([(27,17),(36,13),(43,14),(47,10),(55,13),(57,16),(48,18),
                  (40,17),(31,22)], fill="#eef3e6")
    draw.polygon([(31,44),(38,46),(40,53),(48,49),(48,57),(43,61),(33,59)],
                 fill="#80b5ad")
    draw.polygon([(61,59),(87,68),(91,70),(84,70),(61,64)], fill="#e3fff0")
    draw.line((62,65,84,72), fill="#43949c", width=2)
    draw.rectangle((46,24,53,27), fill=INK)
    draw.rectangle((49,24,52,25), fill="#a6ffe0")
    draw.line((24,89,35,89), fill="#71658a", width=2)
    draw.line((59,88,71,89), fill="#71658a", width=2)
    draw.line((25,66,34,71,41,70), fill="#8176a7", width=2)
    return image


def stage():
    layout = json.loads((OUT / "cascade_layout.json").read_text())
    w, h = layout["width"], layout["height"]
    sky = Image.new("RGB", (w,h))
    draw = ImageDraw.Draw(sky)
    rng = random.Random(31)
    for y in range(h):
        t = min(y / 185, 1)
        draw.line((0,y,w,y), fill=tuple(round(a+(b-a)*t) for a,b in zip((31,53,89),(121,198,186))))
    draw.ellipse((365,29,419,83), fill="#f7dca2")
    for y in (61,64,69,73,77):
        draw.line((365,y,419,y), fill="#b6afa3" if y>68 else "#dfc49c", width=1)
    for idx, (start, color) in enumerate([(109,"#619caa"),(143,"#4a8498"),(175,"#396981")]):
        ridge = [(0,h),(0,start)]
        ridge += [(x, start + rng.randint(-21,16)) for x in range(8,w+8,17)]
        ridge += [(w,h)]
        draw.polygon(ridge, fill=color)
        for _ in range(30):
            x = rng.randrange(w)
            y = rng.randrange(start+18, min(h,start+65))
            draw.line((x,y,x+rng.randrange(3,16),y), fill=["#76aab2","#578fa1","#4a778d"][idx])
    for x, y, width in [(38,73,49),(329,83,43),(220,37,29),(93,102,25),(428,117,34)]:
        draw.polygon([(x,y),(x+width,y),(x+width-8,y+8),(x+width//2,y+17),(x+8,y+8)],
                     fill="#46768a")
        draw.line((x,y,x+width,y), fill="#9abcb1", width=2)
        for offset in (9,17):
            draw.rectangle((x+offset,y-9,x+offset+3,y-1), fill="#679ba1")
    for x,start,end in [(52,78,217),(336,87,252),(450,119,244),(108,106,207)]:
        draw.rectangle((x,start,x+3,end), fill="#76acb4")
        draw.line((x+1,start,x+1,end-12), fill="#a9d3ca")
        for k in range(start+9,end,18):
            draw.line((x+3,k,x+3,k+7), fill="#91c3c5")
    for y in (219,233,246,260):
        for _ in range(12):
            x=rng.randrange(w)
            draw.line((x,y,x+rng.randrange(3,22),y),fill="#568fa1",width=1)
    # Separate transparent stage layer for integration over the background.
    terrain = Image.new("RGBA", (w,h))
    d = ImageDraw.Draw(terrain)
    d.polygon([(65,191),(416,191),(396,220),(351,232),(332,241),(283,250),
               (246,265),(225,251),(196,253),(161,237),(115,231),(89,212)],
              fill="#27394a", outline=INK, width=2)
    for x,y,ex,ey in [(74,198,138,229),(122,198,190,242),(180,199,231,253),
                      (229,194,252,259),(271,192,304,249),(328,198,360,232),(379,194,397,215)]:
        d.polygon([(x,y),(ex,y+5),(ex-8,ey),(x+12,ey-4)], fill=rng.choice(["#3e5264","#334759","#46586a"]))
        d.line((x+4,y+3,x+12,ey-4),fill="#5c7080")
    for x,y in [(163,231),(221,247),(272,246),(325,226)]:
        d.polygon([(x-4,y),(x+1,y-8),(x+7,y),(x+3,y+12)],fill="#55adc0",outline="#2a536b")
        d.line((x+1,y-5,x+1,y+8), fill="#a2e2d2")
    for platform in layout["platforms"]:
        x0, x1, y = platform["left"], platform["right"] - 1, platform["top"]
        d.rectangle((x0,y,x1,y+platform["thickness"]-1),fill="#38495a",outline=INK,width=2)
        d.rectangle((x0+2,y+2,x1-2,y+5),fill="#91b694")
        d.line((x0+2,y+2,x1-2,y+2),fill="#d2d3a2")
        for x in range(x0+4,x1-4,10):
            d.line((x,y+7,x+5,y+7),fill=rng.choice(["#6a747a","#576678","#87a694"]))
            if rng.random() < .4:
                d.line((x,y+10,x+3,y+10),fill="#d4a967")
    return sky, terrain


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    a, b = courier(), warden()
    sky, terrain = stage()
    a.save(OUT / "ember_courier.png")
    b.save(OUT / "tide_warden.png")
    sky.save(OUT / "cascade_bg.png")
    terrain.save(OUT / "cascade_platforms.png")
    scene = sky.convert("RGBA")
    scene.alpha_composite(terrain)
    for sprite, x, flip in ((a,155,False),(b,330,True)):
        if flip:
            sprite = sprite.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        scene.alpha_composite(sprite, (x-48,192-94))
    scene.resize((1440,810), Image.Resampling.NEAREST).save(OUT / "concept_preview.png")


if __name__ == "__main__":
    main()
