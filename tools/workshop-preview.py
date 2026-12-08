"""Render About/Preview.png, the Workshop preview and in-game mod list image, from the leanto-showcase captures.

Usage:
  python tools/workshop-preview.py [captures_dir]

Styled after Better Looking Overlays' preview: two die-cut stickers on a sunburst, under the title. The first sticker is a
sleeper on a sleeping spot in the snow; the second is the same sleeper under a lean-to, with an arrow between them. The
captures come from `python tools/leanto_test.py run leanto-showcase --seed 1`, copied into work/showcase/.
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
CAPTURES = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "work" / "showcase"
OUT = ROOT / "About" / "Preview.png"
TILE = ROOT / "work" / "preview-tile.png"
FONT = Path("E:/Coding/Rimworld/Configurable Quality/artifacts/steam-page-mockup/RimWordFont.ttf")
W, H = 1280, 720
INK = (24, 20, 18, 255)
CREAM = (250, 240, 218, 255)
GOLD = (227, 176, 75, 255)  # the mod's accent
SHADOW = (10, 20, 40, 150)
# A cold night sky, so the thatch and the gold title stand out.
RAY_LIGHT, RAY_DARK = (64, 96, 140, 255), (50, 78, 120, 255)
RAYS, RAY_CENTRE = 28, (930, 300)
# The showcase frames the 1x2 spot at the centre of a 2560x1440 shot, 1440 px across 7 cells.
CELL = 1440 / 7
CENTRE = (1280, 720)
FOOTPRINT = (1, 2)
MARGIN = 0.32  # cells of snow round the footprint, inside the cut line
STICKER_HEIGHT, STICKER_OUTLINE = 400, 12
# Shot, rotation and top-left position on the canvas.
STICKERS = [
    ("spot-before", 7, (540, 22)),
    ("spot-after", -6, (900, 50)),
]
ARROW = (870, 250)
TITLE, SUBTITLE = "Lean-To", "Sleep inside, outside"
TITLE_SIZE, SUBTITLE_SIZE = 150, 62
STROKE = 12
LIMIT = 1024 * 1024  # Steam refuses a preview over 1 MB


def font(size):
    return ImageFont.truetype(str(FONT), size)


def sunburst():
    img = Image.new("RGBA", (W, H), RAY_LIGHT)
    draw = ImageDraw.Draw(img)
    cx, cy = RAY_CENTRE
    reach = 2 * W
    for i in range(0, RAYS, 2):
        a0, a1 = 2 * math.pi * i / RAYS, 2 * math.pi * (i + 1) / RAYS
        draw.polygon([(cx, cy), (cx + reach * math.cos(a0), cy + reach * math.sin(a0)),
                      (cx + reach * math.cos(a1), cy + reach * math.sin(a1))], fill=RAY_DARK)
    return img


def sticker(name, angle):
    frame = Image.open(CAPTURES / f"{name}.png").convert("RGBA")
    half_w, half_h = (FOOTPRINT[0] / 2 + MARGIN) * CELL, (FOOTPRINT[1] / 2 + MARGIN) * CELL
    box = (round(CENTRE[0] - half_w), round(CENTRE[1] - half_h), round(CENTRE[0] + half_w), round(CENTRE[1] + half_h))
    piece = frame.crop(box)
    mask = Image.new("L", piece.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, piece.width - 1, piece.height - 1], radius=round(CELL * 0.18), fill=255)
    piece.putalpha(mask)
    piece = piece.resize((STICKER_HEIGHT * piece.width // piece.height, STICKER_HEIGHT), Image.LANCZOS)
    pad = STICKER_OUTLINE * 3
    cut = Image.new("RGBA", (piece.width + 2 * pad, piece.height + 2 * pad))
    cut.paste(piece, (pad, pad), piece)
    edge = cut.getchannel("A").point(lambda p: 255 if p > 128 else 0).filter(ImageFilter.MaxFilter(STICKER_OUTLINE * 2 + 1))
    out = Image.new("RGBA", cut.size)
    out.paste(Image.new("RGBA", cut.size, INK), (0, 0), edge)
    out.alpha_composite(cut)
    return out.rotate(angle, resample=Image.BICUBIC, expand=True)


def place(img, piece, xy, offset=(10, 12)):
    shadow = Image.new("RGBA", piece.size, SHADOW)
    shadow.putalpha(ImageChops.multiply(piece.getchannel("A"), Image.new("L", piece.size, SHADOW[3])))
    img.alpha_composite(shadow, (xy[0] + offset[0], xy[1] + offset[1]))
    img.alpha_composite(piece, xy)


def arrow(img, cx, cy, scale=0.75):
    d = ImageDraw.Draw(img)
    shape = [(-95, -28), (15, -28), (15, -70), (100, 0), (15, 70), (15, 28), (-95, 28)]
    pts = [(cx + x * scale, cy + y * scale) for x, y in shape]
    d.polygon([(x + 7, y + 9) for x, y in pts], fill=INK)
    d.polygon(pts, fill=GOLD, outline=INK, width=8)


def lettering(img, xy, text, size, fill, stroke=STROKE):
    """Outlined title text with a solid drop shadow. The font's lowercase glyphs are its plain capitals."""
    fnt = font(size)
    draw = ImageDraw.Draw(img)
    text = text.lower()
    draw.text((xy[0] + 8, xy[1] + 10), text, font=fnt, fill=INK, stroke_width=stroke, stroke_fill=INK, anchor="ls")
    draw.text(xy, text, font=fnt, fill=fill, stroke_width=stroke, stroke_fill=INK, anchor="ls")


def main():
    img = sunburst()
    for name, angle, xy in STICKERS:
        place(img, sticker(name, angle), xy)
    arrow(img, *ARROW)
    lettering(img, (44, 590), TITLE, TITLE_SIZE, CREAM)
    lettering(img, (50, 680), SUBTITLE, SUBTITLE_SIZE, GOLD, stroke=9)
    img = img.convert("RGB")
    img.save(OUT, optimize=True)
    if OUT.stat().st_size > LIMIT:
        img.quantize(256, method=Image.Quantize.MEDIANCUT).save(OUT, optimize=True)
    TILE.parent.mkdir(parents=True, exist_ok=True)
    img.resize((215, 121), Image.LANCZOS).save(TILE)
    print(f"{OUT}: {OUT.stat().st_size // 1024} KB; tile {TILE}")


if __name__ == "__main__":
    main()
