"""Lengthways lean-to drafts: the roof runs along the bed, sloping from the ground on one long side up to an eave on poles.

South view only (64 x 128, head end at top), two coverage lengths, previewed over the vanilla bedroll with a sleeper.
Usage: python draw_lengthways.py <out_dir> <ref_dir>
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

HERE = Path(__file__).resolve().parent
out_dir, ref_dir = sys.argv[1], sys.argv[2]
src = (HERE / "draw_views.py").read_text(encoding="utf-8")
src = src[: src.index("OUT = Path(sys.argv[1])")]
sys.argv = [sys.argv[0], out_dir]
exec(src)  # helpers from draw_leanto2.py plus roof_side(), forks(), pole()

OUT = Path(out_dir)
REF = Path(ref_dir)
OUT.mkdir(parents=True, exist_ok=True)


def lengthways(width_frac, length_px):
    """Ground edge along the left long side, eave raised over the bed toward the right, poles under the eave's ends."""
    W, H = 64 * S, 128 * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    xg = 2 * S
    xe = int((2 + 60 * width_frac) * S)
    lift = 3 * S
    top, bot = 4 * S, (4 + length_px) * S
    for y in (top - lift + 6 * S, bot - lift - 2 * S):
        pole(im, (xe + 1 * S, y), (xe + 1 * S, y + (EAVE_H + POLE_DROP - 2) * S), POLE_W)
    roof_side(im, xg, xe, top, bot, lift)
    for y in (top - lift + 6 * S, bot - lift - 2 * S):
        forks(im, (xe + 1 * S) / S, y)
    return im.resize((64, 128), Image.LANCZOS)


def preview(sprite, label):
    bed = Image.open(REF / "Bedroll_south.png").convert("RGBA")
    bed = ImageChops.multiply(bed, Image.new("RGBA", bed.size, (120, 140, 110, 255)))
    head = Image.open(REF / "Male_Average_Normal_south.png").convert("RGBA").resize((48, 48), Image.LANCZOS)
    head = ImageChops.multiply(head, Image.new("RGBA", head.size, (230, 190, 150, 255)))
    base = Image.new("RGBA", (128 * 3, 128 + 64), (112, 92, 66, 255))
    for i, (b, lt) in enumerate([(True, False), (True, True), (False, True)]):
        ox, oy = i * 128 + 32, 32
        if b:
            base.alpha_composite(bed, (ox, oy))
            base.alpha_composite(head, (ox + 8, oy + 8))
        if lt:
            base.alpha_composite(sprite, (ox, oy))
    big = base.resize((base.width * 2, base.height * 2), Image.NEAREST)
    sheet = Image.new("RGBA", (big.width, big.height + 30), (24, 24, 28, 255))
    sheet.alpha_composite(big, (0, 30))
    ImageDraw.Draw(sheet).text((8, 8), label, fill=(235, 235, 235, 255))
    return sheet


drafts = [("F_full_length", 0.5, 104), ("G_head_two_thirds", 0.5, 76)]
sheets = []
for name, wf, ln in drafts:
    s = lengthways(wf, ln)
    s.save(OUT / f"LeanTo_south_{name}.png")
    sheets.append(preview(s, f"{name}: bedroll+sleeper | with lean-to | bare (64 ppc x2)"))
sheet = Image.new("RGBA", (max(x.width for x in sheets), sum(x.height for x in sheets)), (24, 24, 28, 255))
y = 0
for x in sheets:
    sheet.alpha_composite(x, (0, y))
    y += x.height
sheet.save(OUT / "lengthways_sheet.png")
print("wrote", OUT / "lengthways_sheet.png")
