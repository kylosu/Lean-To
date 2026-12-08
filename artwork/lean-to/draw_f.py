"""Design F: a lengthways lean-to. One thatch slope runs the length of the bed, resting on the ground along one long side
and raised on forked poles along an eave over the bed.

Views (64 px per cell, light from the upper left, three-quarter camera so a raised point draws further up-screen):
- south / north: the slope rests on the ground along the left long side and spans the bed's full width, eave along the
  right side, poles under the eave at both ends. It covers the sleeper; the game's name label and sleep Zzz draw over it.
  North is south mirrored: turned round, the closed side moves to the other long side, so two lean-tos facing opposite
  ways open toward each other (a camp round a fire).
- east: the slope rests along the far (north) long side and spans the full width, eave toward the camera.
  West is east mirrored by the game; the design has no handed detail.
Wide lean-to: the same slope over a 2x2 bed, with a middle pole.
Usage: python draw_f.py <out_dir>
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
out_dir = sys.argv[1]
src = (HERE / "draw_views.py").read_text(encoding="utf-8")
src = src[: src.index("OUT = Path(sys.argv[1])")]
sys.argv = [sys.argv[0], out_dir]
exec(src)  # S, colours, pole(), roof(), forks(), poly_mask(), contour(), paste_col(), lerp()

OUT = Path(out_dir)
OUT.mkdir(parents=True, exist_ok=True)

LIFT = 22  # px the eave rises above the ground edge in south/north; chosen by the author over 3, 10 and 16
INTERIOR = (20, 14, 8)
POLE_OUT = 2.5  # px the eave poles stand outside the eave line, so the far ones show beside the roof edge
INTERIOR_ALPHA = 150  # the shade under the roof is translucent, so the bed and sleeper show through it


def slope_lengthways(layer, xg, xe, top, bot, lift):
    """South view: ground edge at xg (left), raised eave at xe. Straw rows run along the eave; the eave ends in ragged straw;
    the near (bottom) end of the slab shows its thickness."""
    W, H = layer.size
    end_h = 6 * S  # a thick near end gives the slab depth
    surf = [(xg, top), (xe, top - lift), (xe, bot - lift), (xg, bot)]
    end = [(xg, bot), (xe, bot - lift), (xe, bot - lift + end_h), (xg, bot + end_h * 0.5)]
    shape = ImageChops.lighter(poly_mask((W, H), surf), poly_mask((W, H), end))
    # Ragged straw ends along the eave.
    rag = shape.copy()
    rd = ImageDraw.Draw(rag)
    n = max(5, int((bot - top) / (14 * S)))
    for i in range(n):
        cy = top - lift + (i + 0.5) * (bot - top) / n
        rd.ellipse([xe - 3 * S, cy - 5.5 * S, xe + 2.6 * S, cy + 5.5 * S], fill=255)
    # Ground shadow to the right of the eave and under the near end.
    sw = max(S, min(11 * S, W - xe - S))  # keep the shadow inside the sprite so it doesn't stop at a hard cell edge
    sh = poly_mask((W, H), [(xe - 2 * S, top + 2 * S), (xe + sw, top + 6 * S), (xe + sw, bot + 8 * S), (xg + 6 * S, bot + 8 * S), (xg + 4 * S, bot)], blur=3 * S)
    shadow = Image.new("RGBA", (W, H), (20, 14, 8, 0))
    shadow.putalpha(sh.point(lambda v: v * 90 // 255))
    layer.alpha_composite(shadow)
    body = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(body)
    rows = max(3, round((xe - xg) / (18 * S)))
    col_w = (xe - xg) / rows
    for r in range(rows):
        xa = xg + r * col_w
        for x in range(int(xa), int(xa + col_w) + 1):
            t = (x - xa) / col_w
            base = lerp(THATCH_LIT, THATCH_MID, r / (rows - 1) * 0.55)
            bd.line([(x, 0), (x, H)], fill=lerp(base, THATCH_DARK, max(0.0, t - 0.6) / 0.4 * 0.8) + (255,))
    # Top-to-bottom falloff: the far (head) end is lit more.
    grad = Image.new("L", (W, H), 0)
    gd = ImageDraw.Draw(grad)
    for y in range(int(top - lift), int(bot) + 1):
        gd.line([(0, y), (W, y)], fill=int(45 * (y - top + lift) / (bot - top + lift)))
    dark = Image.new("RGBA", (W, H), (30, 20, 10, 0))
    dark.putalpha(grad)
    body.alpha_composite(dark)
    # Ground edge: the slope meets the ground in a dark strip, so the near side reads as low and the eave as raised.
    gedge = Image.new("L", (W, H), 0)
    ged = ImageDraw.Draw(gedge)
    for i in range(int(8 * S)):
        ged.line([(xg + i, 0), (xg + i, H)], fill=int(210 * (1 - i / (8 * S)) ** 1.5))
    gdark = Image.new("RGBA", (W, H), (36, 24, 12, 0))
    gdark.putalpha(gedge)
    body.alpha_composite(gdark)
    for r in range(rows):
        xa = xg + r * col_w
        for i in range(8):
            y = top + (i + 0.4 + (r % 2) * 0.5) * (bot - top) / 8.6
            bd.line([(xa + col_w * 0.25, y), (xa + col_w * 0.7, y + S)], fill=lerp(THATCH_MID, THATCH_DARK, 0.4) + (105,), width=int(S * 0.9))
    # The texture is painted square to the sprite; shear it so its courses and falloff rise with the eave like the outline.
    k = lift / (xe - xg)
    body = body.transform(body.size, Image.AFFINE, (1, 0, 0, k, 1, -k * xg), resample=Image.BICUBIC)
    body = body.filter(ImageFilter.GaussianBlur(S * 0.5))
    # The slab's near end: darker straw butts.
    em = poly_mask((W, H), end)
    paste_col(body, EAVE, em)
    # The straw and seam strokes above are drawn with a partial alpha that replaces the body's, so the roof would show the bed
    # through it. The outline mask already bounds the roof, so make the body opaque before masking.
    body.putalpha(255)
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    out.paste(body, (0, 0), rag)
    paste_col(out, (86, 66, 38), ImageChops.subtract(rag, shape))  # the straw-end scallops
    paste_col(out, INK, contour(rag, 2.5))
    j = Image.new("L", (W, H), 0)
    ImageDraw.Draw(j).line([(xg + S, bot), (xe - S, bot - lift)], fill=255, width=int(1.5 * S))
    paste_col(out, (36, 26, 16), ImageChops.multiply(j, rag))
    layer.alpha_composite(out)


def south(w):
    # The canvas reaches past the footprint's head end by the roof's rise, so the far edge keeps its slant and the roof's
    # low corner still covers the head of the bed. The defs grow drawSize to match and offset it toward the head.
    W, H = w * S, (128 + LIFT * w // 64) * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    # The roof fills the footprint: ground edge on the near side, eave and forks just inside the far side, the slab end at the
    # bottom edge. The near pole stands far enough up that its foot stays on the sprite.
    xg, xe = 1 * S, (w - 5) * S
    rise = LIFT * w // 64  # same pitch at every width: the wide roof rises twice as far over twice the run
    lift = rise * S
    top, bot = (rise + 2) * S, (rise + 122) * S
    # The open near end: shadowed ground under the roof, a triangle from the ground edge up to the eave. It is what shows
    # the pitch, since the camera looks from the near end.
    paste_col(im, INTERIOR, poly_mask((W, H), [(xg + 2 * S, bot), (xe, bot - lift), (xe, bot)]).point(lambda v: v * INTERIOR_ALPHA // 255))
    # Every pole runs from the eave to the ground: the far (and wide middle) ones alongside the eave edge, the near one in
    # the open end.
    ys = [top - lift + 7 * S] + ([(top + bot) / 2 - lift] if w > 64 else [])
    for y in ys:
        pole(im, (xe + POLE_OUT * S, y - 2 * S), (xe + POLE_OUT * S, y + lift + 1 * S), POLE_W)  # eave to ground, as the near pole
    pole(im, (xe + POLE_OUT * S, bot - lift - 2 * S), (xe + POLE_OUT * S, bot + 1 * S), POLE_W)
    slope_lengthways(im, xg, xe, top, bot, lift)
    for y in ys + [bot - lift]:
        forks(im, (xe + POLE_OUT * S) / S, y)
    return im


def east(w_long, h_cells_px):
    """Head end left; the slope rests on the ground along the far side (top) and its eave faces the camera."""
    W, H = (w_long + LIFT * h_cells_px // 64) * S, h_cells_px * S  # as long as south's canvas is tall; the extra is empty
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    # The eave stands as high above the near edge as the south view's eave does above its ground edge, so the pitch matches.
    rise = LIFT * h_cells_px // 64
    ye = (h_cells_px - rise - 2) * S  # full width: the poles stand on the bed's near edge
    x0, x1 = 2 * S, (w_long - 2) * S  # the roof fills the footprint's length
    xs = [x0 / S + 5, x1 / S - 5] + ([w_long / 2] if h_cells_px > 64 else [])
    # The open side faces the camera: shadowed ground under the roof between the eave and the near edge.
    paste_col(im, INTERIOR, poly_mask((W, H), [(x0 + S, ye), (x1 - S, ye), (x1 - S, ye + rise * S), (x0 + S, ye + rise * S)]).point(lambda v: v * INTERIOR_ALPHA // 255))
    for x in xs:
        pole(im, (x * S, ye), (x * S, ye + rise * S), POLE_W)
    roof(im, x0, x1, 2 * S, ye, 3, EAVE_H * S)
    for x in xs:
        forks(im, x, ye)
    return im


views = {
    "LeanTo_south": (south(64), (64, 128 + LIFT)),
    "LeanTo_east": (east(128, 64), (128 + LIFT, 64)),
    "WideLeanTo_south": (south(128), (128, 128 + 2 * LIFT)),
    "WideLeanTo_east": (east(128, 128), (128 + 2 * LIFT, 128)),
}
for name, (big, size) in views.items():
    small = big.resize(size, Image.LANCZOS)
    small.save(OUT / f"{name}.png")
    if name.endswith("_south"):
        small.transpose(Image.FLIP_LEFT_RIGHT).save(OUT / f"{name.replace('_south', '_north')}.png")
    print("wrote", name, size)
