"""Compose the Workshop description's images in docs/images/workshop/ from the leanto-showcase and leanto-workshop captures.

Usage:
  python tools/workshop-images.py [captures_dir [out_dir]]

Run `python tools/leanto_test.py run leanto-workshop leanto-showcase --seed 1` first; both write their captures to the runner's
evidence folder, the default captures_dir. The images are drawn at twice Steam's 636 px description column:
- before-after.png: the same sleeper on a bedroll in the snow at night, without and with a lean-to.
- tiers.png: brush, wood and log lean-tos over sleepers, each with its cost, work, insulation and hit points from Defs/.
- snow.png: a lean-to under light snow and one under heavy snow.
- insulation.png: a sleeper's info card at the comfortable minimum temperature, showing the lean-to's line.
"""
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
CAPTURES = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("E:/Coding/Templates/tools/rimworld-dev-tests/work/userdata/leanto/LeanToTests")
OUT = Path(sys.argv[2]) if len(sys.argv) > 2 else ROOT / "docs" / "images" / "workshop"
FONT = ROOT.parent / "Configurable Quality" / "artifacts" / "steam-page-mockup" / "RimWordFont.ttf"
DEFS = ROOT / "Defs" / "ThingDefs" / "LeanTo.xml"
INK = (24, 20, 18, 255)
CREAM = (250, 240, 218, 255)
GOLD = (227, 176, 75, 255)  # the mod's accent, as the preview
BG = (27, 40, 56, 255)  # Steam's description background, so the margins melt into the page
WIDTH = 1272  # twice the 636 px description column


def font(size):
    return ImageFont.truetype(str(FONT), size)


def label(d, xy, text, size, fill=CREAM, anchor="mm"):
    """Text in the preview's lockup: the game's font with a dark outline and a hard offset shadow."""
    f, stroke = font(size), max(3, size // 10)
    text = text.upper().replace("O", "o")  # the font's capital O is a decorative star; its lowercase is a plain capital O
    x, y = xy
    d.text((x + stroke, y + stroke + 1), text, font=f, fill=INK, stroke_width=stroke, stroke_fill=INK, anchor=anchor)
    d.text((x, y), text, font=f, fill=fill, stroke_width=stroke, stroke_fill=INK, anchor=anchor)


def crop(name, box):
    return Image.open(CAPTURES / f"{name}.png").convert("RGBA").crop(box)


def arrow(im, cx, cy, s):
    d = ImageDraw.Draw(im)
    shape = [(-95, -28), (15, -28), (15, -70), (100, 0), (15, 70), (15, 28), (-95, 28)]
    pts = [(cx + x * s, cy + y * s) for x, y in shape]
    d.polygon([(x + 7 * s, y + 9 * s) for x, y in pts], fill=INK)
    d.polygon(pts, fill=GOLD, outline=INK, width=max(3, round(8 * s)))


def panels(pics, captions, gap=16, head=96, size=64):
    """Captures side by side on the page colour, each under its caption in the lockup."""
    h = max(p.height for p in pics)
    w = sum(p.width for p in pics) + gap * (len(pics) - 1)
    im = Image.new("RGBA", (w, head + h), BG)
    x = 0
    for p, cap in zip(pics, captions):
        im.alpha_composite(p, (x, head))
        fitted = size
        while font(fitted).getlength(cap.upper().replace("O", "o")) > p.width - 40 and fitted > 20:
            fitted -= 2
        label(ImageDraw.Draw(im), (x + p.width // 2, head // 2), cap, fitted, GOLD)
        x += p.width + gap
    return im


def fit(im, width=WIDTH):
    return im.resize((width, round(im.height * width / im.width)), Image.LANCZOS)


def tier_stats():
    """Cost, work, insulation and hit points of each single lean-to, read from the defs."""
    xml = DEFS.read_text(encoding="utf-8")
    stats = {}
    for name in ("BrushLeanTo", "LeanTo", "LogLeanTo"):
        body = re.search(rf"<defName>LeanTo_{name}</defName>(.*?)</ThingDef>", xml, re.S).group(1)
        get = lambda tag, default=None: (m.group(1) if (m := re.search(rf"<{tag}>([\d.]+)</{tag}>", body)) else default)
        stats[name] = dict(wood=get("WoodLog"), work=get("WorkToBuild"), hp=get("MaxHitPoints"), ins=get("insulationC", "5"))
    return stats


def before_after():
    # Showcase camera: 3.5 cells either side of the lean-to's centre, about 206 px a cell in the 1440 px capture.
    box = (960, 300, 1600, 1060)
    im = panels([crop("bedroll-before", box), crop("bedroll-after", box)], ["Without", "With a lean-to"])
    arrow(im, im.width // 2, 96 + (im.height - 96) // 2, 0.85)
    return fit(im)


def tiers():
    # Workshop camera: 2.6 cells either side, about 277 px a cell; lean-tos three cells apart. The bottom stops above the test
    # runner's overlay in the corner.
    stats = tier_stats()
    names = [("BrushLeanTo", "BRUSH"), ("LeanTo", "WOOD"), ("LogLeanTo", "LOG")]
    centres = [448, 1280, 2112]
    pics = [crop("workshop-tiers", (cx - 330, 420, cx + 330, 1196)) for cx in centres]
    gap, head, foot = 16, 96, 300
    top = panels(pics, [t for _, t in names], gap, head)
    im = Image.new("RGBA", (top.width, top.height + foot), BG)
    im.alpha_composite(top, (0, 0))
    d = ImageDraw.Draw(im)
    for i, ((key, title), p) in enumerate(zip(names, pics)):
        x = i * (p.width + gap)
        s = stats[key]
        lines = [f"{s['wood']} WOOD", f"{s['work']} WORK", f"{s['ins']}C INSULATION", f"{s['hp']} HIT POINTS"]
        for j, line in enumerate(lines):
            label(d, (x + p.width // 2, head + p.height + 44 + j * 66), line, 46)
    return fit(im)


def snow():
    # Lean-tos at about x 725 and 1834; the right box stops short of the test runner's overlay (x 2157 and up).
    box_l, box_r = (405, 400, 1045, 1250), (1514, 400, 2154, 1250)
    return fit(panels([crop("workshop-snow", box_l), crop("workshop-snow", box_r)], ["Light snow", "Heavy snow"]))


def insulation():
    # The info card (UI scale 1.5, window at x 378, y 100) cropped to the explanation of the selected stat, kept at the
    # capture's own scale so the game's text stays sharp.
    pane = crop("workshop-insulation", (1272, 320, 1992, 760))
    return panels([pane], ["Min comfortable temperature"], head=84, size=48)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for name, make in [("before-after", before_after), ("tiers", tiers), ("snow", snow), ("insulation", insulation)]:
        im = make().convert("RGB")
        path = OUT / f"{name}.png"
        im.save(path, optimize=True)
        print(f"{path}: {im.width}x{im.height}, {path.stat().st_size // 1024} KB")
