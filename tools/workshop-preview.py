"""Render About/Preview.png, the Workshop preview and in-game mod list image, from the leanto-campfire still.

Usage:
  python tools/workshop-preview.py [still.png [out.png]]

The snowy forest camp at night fills the frame: a lit campfire with a brush lean-to on its left, a wide log lean-to on its right
and a muffalo asleep above it. The title and subtitle sit over a darkened band at the bottom. The still comes from
`python tools/leanto_test.py run leanto-campfire --seed 1`, copied to work/campfire/campfire.png.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
STILL = Path(sys.argv[1]) if __name__ == "__main__" and len(sys.argv) > 1 else ROOT / "work" / "campfire" / "campfire.png"
# A candidate goes elsewhere first, so the approved preview is only replaced once the author approves the new one.
OUT = Path(sys.argv[2]) if __name__ == "__main__" and len(sys.argv) > 2 else ROOT / "About" / "Preview.png"
TILE = ROOT / "work" / "preview-tile.png"
FONT = Path("E:/Coding/Rimworld/Configurable Quality/artifacts/steam-page-mockup/RimWordFont.ttf")
W, H = 1280, 720
INK = (24, 20, 18, 255)
CREAM = (250, 240, 218, 255)
GOLD = (227, 176, 75, 255)  # the mod's accent
# The whole 2560x1440 still; the batch frames the camp high, clear of the title.
SCENE_BOX = (0, 0, 2560, 1440)
SHADE_FROM, SHADE_ALPHA = 0.55, 190  # the bottom band darkens from this height down, for the title
TITLE, SUBTITLE = "Lean-To", "Sleep inside, outside"
TITLE_SIZE, SUBTITLE_SIZE = 150, 62
STROKE = 12
LIMIT = 1024 * 1024  # Steam refuses a preview over 1 MB


def font(size):
    return ImageFont.truetype(str(FONT), size)


def shaded(img):
    """The bottom band darkened for the title."""
    shade = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(shade)
    start = int(H * SHADE_FROM)
    for y in range(start, H):
        d.line([(0, y), (W, y)], fill=int(SHADE_ALPHA * (y - start) / (H - start)))
    dark = Image.new("RGBA", (W, H), INK)
    dark.putalpha(shade)
    img.alpha_composite(dark)
    return img


def titled(img):
    lettering(img, (44, 590), TITLE, TITLE_SIZE, CREAM)
    lettering(img, (50, 680), SUBTITLE, SUBTITLE_SIZE, GOLD, stroke=9)
    return img


def lettering(img, xy, text, size, fill, stroke=STROKE):
    """Outlined title text with a solid drop shadow. The font's lowercase glyphs are its plain capitals."""
    fnt = font(size)
    draw = ImageDraw.Draw(img)
    text = text.lower()
    draw.text((xy[0] + 8, xy[1] + 10), text, font=fnt, fill=INK, stroke_width=stroke, stroke_fill=INK, anchor="ls")
    draw.text(xy, text, font=fnt, fill=fill, stroke_width=stroke, stroke_fill=INK, anchor="ls")


def compose(still):
    """A capture as the preview: scaled to the frame, shaded and titled."""
    img = Image.open(still).convert("RGBA").crop(SCENE_BOX).resize((W, H), Image.LANCZOS)
    return titled(shaded(img)).convert("RGB")


def main():
    img = compose(STILL)
    img.save(OUT, optimize=True)
    if OUT.stat().st_size > LIMIT:
        img.quantize(256, method=Image.Quantize.MEDIANCUT).save(OUT, optimize=True)
    TILE.parent.mkdir(parents=True, exist_ok=True)
    img.resize((215, 121), Image.LANCZOS).save(TILE)
    print(f"{OUT}: {OUT.stat().st_size // 1024} KB; tile {TILE}")


if __name__ == "__main__":
    main()
