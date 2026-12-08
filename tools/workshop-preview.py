"""Render About/Preview.png, the Workshop preview and in-game mod list image, from the leanto-campfire still.

Usage:
  python tools/workshop-preview.py [still.png]

Styled after Better Looking Overlays' preview: one die-cut sticker on a sunburst, under the title. The sticker is the forest
camp at night: a lit campfire with a sleeper under a lean-to on either side and a muffalo asleep above it. The still comes from
`python tools/leanto_test.py run leanto-campfire --seed 1`, copied to work/campfire/campfire.png.
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
STILL = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "work" / "campfire" / "campfire.png"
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
# The camp in the 2560x1440 still: the fire at the centre, the muffalo above it, a lean-to either side.
SCENE_BOX = (480, 150, 2080, 1250)
STICKER_HEIGHT, STICKER_OUTLINE, STICKER_RADIUS = 440, 12, 32
STICKER_ANGLE, STICKER_AT = -4, (555, 14)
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


def sticker(angle):
    piece = Image.open(STILL).convert("RGBA").crop(SCENE_BOX)
    piece = piece.resize((STICKER_HEIGHT * piece.width // piece.height, STICKER_HEIGHT), Image.LANCZOS)
    mask = Image.new("L", piece.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, piece.width - 1, piece.height - 1], radius=STICKER_RADIUS, fill=255)
    piece.putalpha(mask)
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


def lettering(img, xy, text, size, fill, stroke=STROKE):
    """Outlined title text with a solid drop shadow. The font's lowercase glyphs are its plain capitals."""
    fnt = font(size)
    draw = ImageDraw.Draw(img)
    text = text.lower()
    draw.text((xy[0] + 8, xy[1] + 10), text, font=fnt, fill=INK, stroke_width=stroke, stroke_fill=INK, anchor="ls")
    draw.text(xy, text, font=fnt, fill=fill, stroke_width=stroke, stroke_fill=INK, anchor="ls")


def main():
    img = sunburst()
    place(img, sticker(STICKER_ANGLE), STICKER_AT)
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
