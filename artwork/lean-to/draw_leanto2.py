"""Lean-to candidates, round 2: a single-slope thatch roof over the head end, smooth banded shading, short front poles.

South view, head end at top. The roof's back edge rests on the ground at the head end; its front eave is raised on two
forked poles, so the camera sees the roof's top surface, the eave's thickness and the poles' short drop below it.
Drawn at 4x, reduced to 64 px per cell. Usage: python draw_leanto2.py <out_dir> <ref_dir>
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

S = 4
OUT = Path(sys.argv[1])
REF = Path(sys.argv[2])
OUT.mkdir(parents=True, exist_ok=True)
INK = (14, 12, 10)
POLE = [(84, 58, 36), (118, 84, 52), (152, 114, 74)]  # dark, mid, light: vanilla wood-log hue
THATCH_LIT = (190, 160, 98)
THATCH_MID = (160, 130, 76)
THATCH_DARK = (112, 88, 50)
EAVE = (96, 74, 42)


def lerp(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def poly_mask(size, poly, blur=0):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).polygon(poly, fill=255)
    return m.filter(ImageFilter.GaussianBlur(blur)) if blur else m


def contour(mask, width_px):
    """Ink band inside the silhouette, width_px at export (S source px per export px)."""
    k = 2 * int(round(width_px * S)) + 1
    return ImageChops.subtract(mask, mask.filter(ImageFilter.MinFilter(k)))


def paste_col(layer, color, mask):
    c = Image.new("RGBA", layer.size, color + (255,))
    tmp = Image.new("RGBA", layer.size, (0, 0, 0, 0))
    tmp.paste(c, (0, 0), mask)
    layer.alpha_composite(tmp)


def pole(layer, p0, p1, w):
    """Round pole with an ink contour about 1.5 px at export and a lit left side."""
    W, H = layer.size
    m = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(m)
    r = w * S / 2
    d.line([p0, p1], fill=255, width=int(w * S))
    for p in (p0, p1):
        d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=255)
    paste_col(layer, POLE[0], m)
    lit = Image.new("L", (W, H), 0)
    ImageDraw.Draw(lit).line([(p0[0] - r * 0.35, p0[1]), (p1[0] - r * 0.35, p1[1])], fill=255, width=max(2, int(w * S * 0.45)))
    paste_col(layer, POLE[1], ImageChops.multiply(lit, m))
    hi = Image.new("L", (W, H), 0)
    ImageDraw.Draw(hi).line([(p0[0] - r * 0.5, p0[1]), (p1[0] - r * 0.5, p1[1])], fill=200, width=max(2, int(w * S * 0.18)))
    paste_col(layer, POLE[2], ImageChops.multiply(hi, m).filter(ImageFilter.GaussianBlur(S * 0.4)))
    paste_col(layer, INK, contour(m, 1.5))


def roof(layer, x0, x1, y_back, y_eave, rows, eave_h):
    """Thatch slope from y_back (ground, head end) to y_eave (raised front edge), then the eave's thickness below it."""
    W, H = layer.size
    # Slight taper: the back edge reads a touch narrower, as it is further from the camera's eye line.
    top = [(x0 + 2 * S, y_back), (x1 - 2 * S, y_back), (x1, y_eave), (x0, y_eave)]
    eave = [(x0, y_eave), (x1, y_eave), (x1 - 1 * S, y_eave + eave_h), (x0 + 1 * S, y_eave + eave_h)]
    full = ImageChops.lighter(poly_mask((W, H), top), poly_mask((W, H), eave))
    # Soft ground shadow under the eave, falling toward the foot (light from upper left).
    sh = poly_mask((W, H), [(x0 + 4 * S, y_eave), (x1 + 3 * S, y_eave), (x1 + 2 * S, y_eave + eave_h + 12 * S), (x0 + 6 * S, y_eave + eave_h + 12 * S)], blur=5 * S)
    shadow = Image.new("RGBA", (W, H), (20, 14, 8, 0))
    shadow.putalpha(sh.point(lambda v: v * 95 // 255))
    layer.alpha_composite(shadow)
    # Thatch: a few horizontal bundle rows. Each row lit at its top, shaded at its lower lip, overlapping the next.
    body = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(body)
    row_h = (y_eave - y_back) / rows
    for r in range(rows):
        ya = y_back + r * row_h
        for y in range(int(ya), int(ya + row_h) + 1):
            t = (y - ya) / row_h
            base = lerp(THATCH_LIT, THATCH_MID, r / max(1, rows - 1) * 0.5)
            c = lerp(base, THATCH_DARK, max(0.0, t - 0.55) / 0.45 * 0.85)
            bd.line([(x0, y), (x1, y)], fill=c + (255,))
    # Light from the upper left: darken toward the right edge.
    grad = Image.new("L", (W, H), 0)
    gd = ImageDraw.Draw(grad)
    for x in range(int(x0), int(x1) + 1):
        gd.line([(x, 0), (x, H)], fill=int(60 * (x - x0) / (x1 - x0)))
    dark = Image.new("RGBA", (W, H), (30, 20, 10, 0))
    dark.putalpha(grad)
    body.alpha_composite(dark)
    # A few long straw strands per row, low contrast, so the surface reads as thatch without noise.
    for r in range(rows):
        ya = y_back + r * row_h
        for i in range(9):
            x = x0 + (i + 0.5 + (r % 2) * 0.5) * (x1 - x0) / 9.5
            bd.line([(x, ya + row_h * (0.3 + 0.2 * ((i * 7 + r * 3) % 3) / 2)), (x + S * 0.8, ya + row_h * 0.7)], fill=lerp(THATCH_MID, THATCH_DARK, 0.35) + (110,), width=int(S * 0.9))
    body = body.filter(ImageFilter.GaussianBlur(S * 0.5))
    # Eave: the bundled straw ends, darker, with a ragged lower edge.
    ed = ImageDraw.Draw(body)
    for y in range(int(y_eave), int(y_eave + eave_h) + 1):
        t = (y - y_eave) / eave_h
        ed.line([(x0, y), (x1, y)], fill=lerp(EAVE, (70, 52, 30), t) + (255,))
    rag = poly_mask((W, H), top)
    rag = ImageChops.lighter(rag, poly_mask((W, H), eave))
    rd = ImageDraw.Draw(rag)
    n = 11
    for i in range(n):
        cx = x0 + (i + 0.5) * (x1 - x0) / n
        rd.ellipse([cx - 3 * S, y_eave + eave_h - 2.5 * S, cx + 3 * S, y_eave + eave_h + 1.5 * S], fill=255)
    # The straw and seam strokes above are drawn with a partial alpha that replaces the body's, so the roof would show the bed
    # through it. The outline mask already bounds the roof, so make the body opaque before masking.
    body.putalpha(255)
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    out.paste(body, (0, 0), rag)
    # Recolour the scallops below the eave band to match the eave.
    scal = ImageChops.subtract(rag, full)
    paste_col(out, (70, 52, 30), scal)
    paste_col(out, INK, contour(rag, 2.5))
    # Ink line where the eave thickness meets the roof surface (material join, ~1.5 px).
    j = Image.new("L", (W, H), 0)
    ImageDraw.Draw(j).line([(x0 + S, y_eave), (x1 - S, y_eave)], fill=255, width=int(1.5 * S))
    paste_col(out, (36, 26, 16), ImageChops.multiply(j, rag))
    layer.alpha_composite(out)


def candidate(name, y_eave, rows):
    W, H = 64 * S, 128 * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    eave_h = 5 * S
    pole_drop = 12 * S
    # Front poles first (behind the eave), dropping from the eave to the ground.
    for x in (9, 55):
        pole(im, (x * S, y_eave), (x * S, y_eave + eave_h + pole_drop), 4.6)
    roof(im, 2 * S, 62 * S, 2 * S, y_eave, rows, eave_h)
    # Pole tops poking through the eave: the forks that hold the ridge pole.
    for x in (9, 55):
        pole(im, ((x - 2) * S, y_eave - 5 * S), (x * S, y_eave + 2 * S), 3.4)
        pole(im, ((x + 2) * S, y_eave - 5 * S), (x * S, y_eave + 2 * S), 3.4)
    im.save(OUT / f"LeanTo_south_{name}_4x.png")
    return im.resize((64, 128), Image.LANCZOS)


def preview(sprite, label):
    bed = Image.open(REF / "Bedroll_south.png").convert("RGBA")
    bed = ImageChops.multiply(bed, Image.new("RGBA", bed.size, (120, 140, 110, 255)))
    spot = Image.open(REF / "SleepSpot_south.png").convert("RGBA").resize((64 * 3 // 1, 64 * 4 // 1), Image.LANCZOS)
    head = Image.open(REF / "Male_Average_Normal_south.png").convert("RGBA").resize((48, 48), Image.LANCZOS)
    head = ImageChops.multiply(head, Image.new("RGBA", head.size, (230, 190, 150, 255)))
    cols = [("bedroll", True, False), ("bedroll + lean-to", True, True), ("sleep spot + lean-to", "spot", True), ("bare lean-to", False, True)]
    base = Image.new("RGBA", (64 * 2 * len(cols), 128 + 64), (112, 92, 66, 255))
    for i, (_, b, lt) in enumerate(cols):
        ox, oy = i * 128 + 32, 32
        if b is True:
            base.alpha_composite(bed, (ox, oy))
        elif b == "spot":
            base.alpha_composite(spot, (ox - 64, oy - 64))
        if b:
            base.alpha_composite(head, (ox + 8, oy + 8))
        if lt:
            base.alpha_composite(sprite, (ox, oy))
    big = base.resize((base.width * 2, base.height * 2), Image.NEAREST)
    sheet = Image.new("RGBA", (big.width, big.height + 30), (24, 24, 28, 255))
    sheet.alpha_composite(big, (0, 30))
    d = ImageDraw.Draw(sheet)
    d.text((8, 8), label, fill=(235, 235, 235, 255))
    for i, (t, _, _) in enumerate(cols):
        d.text((i * 256 + 20, sheet.height - 18), t, fill=(235, 235, 235, 255))
    return sheet


cands = [("D_short_roof", 26 * S, 2), ("E_deep_roof", 44 * S, 3)]
sheets = []
for name, ye, rows in cands:
    small = candidate(name, ye, rows)
    small.save(OUT / f"LeanTo_south_{name}.png")
    sheets.append(preview(small, f"{name} - 64x128, shown at 64 px per cell x2"))
sheet = Image.new("RGBA", (max(s.width for s in sheets), sum(s.height for s in sheets)), (24, 24, 28, 255))
y = 0
for s in sheets:
    sheet.alpha_composite(s, (0, y))
    y += s.height
sheet.save(OUT / "candidates_sheet.png")
print("wrote", OUT / "candidates_sheet.png")
