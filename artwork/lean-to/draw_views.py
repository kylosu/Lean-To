"""Lean-to D (short roof), all views and both sizes, from one plan.

Plan (cells, lean-to 1x2; wide doubles the width): the roof's back edge rests on the ground at the head end; the roof runs
ROOF_DEPTH px toward the foot and its front eave is raised on forked poles. Camera: vanilla three-quarter, so a raised
point appears RAISE px further up the screen than its ground point. Light from the upper left in every view.
Usage: python draw_views.py <out_dir>
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HELPERS = Path(__file__).with_name("draw_leanto2.py").read_text(encoding="utf-8")
HELPERS = HELPERS[: HELPERS.index("def candidate(")]
sys.argv = [sys.argv[0], sys.argv[1], sys.argv[1]]
exec(HELPERS)  # S, colours, pole(), roof(), poly_mask(), contour(), paste_col(), lerp()

ROOF_DEPTH = 24  # px at 64 ppc, ground edge to eave along the bed
EAVE_H = 5
POLE_DROP = 12
POLE_W = 4.6
FORK_W = 3.4


def south(w):
    """Head end at the top. Eave faces the camera: its thickness and the pole drop show below it."""
    W, H = w * S, 128 * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ye = (2 + ROOF_DEPTH) * S
    xs = pole_xs(w)
    for x in xs:
        pole(im, (x * S, ye), (x * S, ye + (EAVE_H + POLE_DROP) * S), POLE_W)
    roof(im, 2 * S, (w - 2) * S, 2 * S, ye, 2, EAVE_H * S)
    for x in xs:
        forks(im, x, ye)
    return im


def north(w):
    """Head end at the bottom. The roof slopes down toward the camera; the eave faces away, so only the fork tips show above it."""
    W, H = w * S, 128 * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    y_ground = 126 * S
    ye = y_ground - ROOF_DEPTH * S - 4 * S  # raised eave reads a little further up-screen
    xs = pole_xs(w)
    for x in xs:
        forks(im, x, ye + 2 * S)
    # Roof surface: rows run from the eave (top, furthest) to the ground edge (bottom, nearest). Reuse roof() with a thin
    # band as the visible ground-edge straw ends instead of a raised eave.
    roof(im, 2 * S, (w - 2) * S, ye, y_ground - 3 * S, 2, 3 * S)
    return im


def east(w_cells_long=128, depth=64):
    """Head end at the left (128 x 64 for the lean-to). The eave runs along the right edge of the roof, raised, with the
    near (south) pole's drop visible below the roof; the far pole is hidden behind it. Mirrors cleanly to west."""
    W, H = w_cells_long * S, depth * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    x_ground = 2 * S
    x_eave = (2 + ROOF_DEPTH) * S
    lift = 3 * S
    top, bot = 4 * S, (depth - 10) * S
    # Near pole, drawn first so the roof covers its top.
    pole(im, (x_eave - 2 * S, bot - lift), (x_eave - 2 * S, bot - lift + (EAVE_H + POLE_DROP - 4) * S), POLE_W)
    roof_side(im, x_ground, x_eave, top, bot, lift)
    forks(im, (x_eave - 2 * S) / S, bot - lift + 1 * S)
    forks(im, (x_eave - 2 * S) / S, top - lift + 5 * S)
    if depth > 64:  # the wide lean-to has a middle pole, as in its south and north views
        forks(im, (x_eave - 2 * S) / S, (top + bot) / 2 - lift)
    return im


def roof_side(layer, xg, xe, top, bot, lift):
    """East view of the roof: a slab from the ground edge (left) to the raised eave (right), straw rows running top to bottom."""
    W, H = layer.size
    surf = [(xg, top), (xe, top - lift), (xe, bot - lift), (xg, bot)]
    eave = [(xe, top - lift), (xe + EAVE_H * S * 0.7, top - lift + 1 * S), (xe + EAVE_H * S * 0.7, bot - lift + EAVE_H * S), (xe, bot - lift + EAVE_H * S * 0.6)]
    full = ImageChops.lighter(poly_mask((W, H), surf), poly_mask((W, H), eave))
    sh = poly_mask((W, H), [(xe, top + 2 * S), (xe + 10 * S, top + 6 * S), (xe + 10 * S, bot + 8 * S), (xe, bot + 4 * S)], blur=5 * S)
    shadow = Image.new("RGBA", (W, H), (20, 14, 8, 0))
    shadow.putalpha(sh.point(lambda v: v * 95 // 255))
    layer.alpha_composite(shadow)
    body = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(body)
    rows = 2
    col_w = (xe - xg) / rows
    for r in range(rows):
        xa = xg + r * col_w
        for x in range(int(xa), int(xa + col_w) + 1):
            t = (x - xa) / col_w
            c = lerp(lerp(THATCH_LIT, THATCH_MID, r * 0.5), THATCH_DARK, max(0.0, t - 0.55) / 0.45 * 0.85)
            bd.line([(x, 0), (x, H)], fill=c + (255,))
    grad = Image.new("L", (W, H), 0)
    gd = ImageDraw.Draw(grad)
    for y in range(int(top - lift), int(bot) + 1):
        gd.line([(0, y), (W, y)], fill=int(60 * (y - top + lift) / (bot - top + lift)))
    dark = Image.new("RGBA", (W, H), (30, 20, 10, 0))
    dark.putalpha(grad)
    body.alpha_composite(dark)
    for r in range(rows):
        xa = xg + r * col_w
        for i in range(5):
            y = top + (i + 0.5 + (r % 2) * 0.5) * (bot - top) / 5.5
            bd.line([(xa + col_w * 0.3, y), (xa + col_w * 0.7, y + S * 0.8)], fill=lerp(THATCH_MID, THATCH_DARK, 0.35) + (110,), width=int(S * 0.9))
    body = body.filter(ImageFilter.GaussianBlur(S * 0.5))
    ed = ImageDraw.Draw(body)
    for x in range(int(xe), int(xe + EAVE_H * S * 0.7) + 1):
        t = (x - xe) / (EAVE_H * S * 0.7)
        ed.line([(x, 0), (x, H)], fill=lerp(EAVE, (70, 52, 30), t) + (255,))
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    out.paste(body, (0, 0), full)
    paste_col(out, INK, contour(full, 2.5))
    j = Image.new("L", (W, H), 0)
    ImageDraw.Draw(j).line([(xe, top - lift + S), (xe, bot - lift)], fill=255, width=int(1.5 * S))
    paste_col(out, (36, 26, 16), ImageChops.multiply(j, full))
    layer.alpha_composite(out)


def pole_xs(w):
    return (9, w - 9) if w <= 64 else (9, w // 2, w - 9)


def forks(im, x, y):
    pole(im, ((x - 2) * S, y - 5 * S), (x * S, y + 2 * S), FORK_W)
    pole(im, ((x + 2) * S, y - 5 * S), (x * S, y + 2 * S), FORK_W)


OUT = Path(sys.argv[1])
OUT.mkdir(parents=True, exist_ok=True)
views = {
    "LeanTo_south": (south(64), (64, 128)),
    "LeanTo_north": (north(64), (64, 128)),
    "LeanTo_east": (east(128, 64), (128, 64)),
    "WideLeanTo_south": (south(128), (128, 128)),
    "WideLeanTo_north": (north(128), (128, 128)),
    "WideLeanTo_east": (east(128, 128), (128, 128)),
}
for name, (big, size) in views.items():
    big.resize(size, Image.LANCZOS).save(OUT / f"{name}.png")
    print("wrote", OUT / f"{name}.png", size)
