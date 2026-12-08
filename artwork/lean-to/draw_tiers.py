"""Brush and log lean-to views, approved _south masters 2026-12-08 (tickets 12 and 13). Same geometry (design F's steep pitch), poles, forks, light
and camera as draw_f.py (the wood art); only the roof differs: brush is overlapping leafy boughs, log is round logs laid
along the slope with bark and ring ends.
Outputs per tier (Brush / Log): <Tier>LeanTo_south / _north (south mirrored) / _east, Wide<Tier>LeanTo_south / _north / _east.
The roof body is painted square and sheared with the slope, so the looks match the approved masters but not pixel for pixel.
East views are drawn by painting the south roof body in a transposed frame (ground edge to eave becomes back to eave, head
to foot stays left to right), then masking it with draw_f's east roof outline.
Usage: python draw_tiers.py <out_dir>"""
import random, sys
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
out_dir = sys.argv[1]
src = (HERE / "draw_views.py").read_text(encoding="utf-8")
src = src[: src.index("OUT = Path(sys.argv[1])")]
sys.argv = [sys.argv[0], out_dir]
exec(src)  # S, colours, pole(), forks(), poly_mask(), contour(), paste_col(), lerp(), POLE_W, EAVE_H, POLE_DROP
OUT = Path(out_dir); OUT.mkdir(parents=True, exist_ok=True)
LIFT = 22  # px the eave rises above the ground edge at 64 px; must equal draw_f.py's LIFT
POLE_OUT = 2.5  # as draw_f.py
INTERIOR = (20, 14, 8)  # shade on the ground in the open end, as draw_f.py
INTERIOR_ALPHA = 150

def jit(c, rng, a=10):
    return tuple(max(0, min(255, v + rng.randint(-a, a))) for v in c)

# ---------------- body painters: return RGBA body covering the sprite ----------------
def body_brush(W, H, xg, xe, top, bot, lift, style):
    rng = random.Random(style["seed"])
    body = Image.new("RGBA", (W, H), style["base"] + (255,))
    d = ImageDraw.Draw(body)
    cols = style["leaves"]
    # thin sticks showing through (bough stems running lengthways)
    for _ in range(style["sticks"]):
        x = rng.uniform(xg, xe); y0 = rng.uniform(top - lift, bot - 20 * S)
        d.line([(x, y0), (x + rng.uniform(-2, 2) * S, y0 + rng.uniform(18, 40) * S)], fill=jit((92, 66, 40), rng, 8) + (255,), width=int(1.3 * S))
    # leaf clusters: overlapping ellipses, lit upper-left, painted far (top) to near (bottom)
    n = style["n"]
    for i in range(n):
        y = top - lift + (bot - top + lift) * (i / n) + rng.uniform(-3, 3) * S
        x = rng.uniform(xg - 2 * S, xe + 2 * S)
        wx = rng.uniform(*style["size"]) * S; wy = wx * rng.uniform(0.45, 0.8)
        ang = rng.uniform(-0.5, 0.5)
        c = jit(rng.choice(cols), rng, 8)
        shade = 0.55 * (x - xg) / (xe - xg)  # darker toward the right (light from the left)
        c = lerp(c, (30, 40, 18), shade * 0.5)
        leaf = Image.new("L", (W, H), 0)
        ImageDraw.Draw(leaf).ellipse([x - wx, y - wy, x + wx, y + wy], fill=255)
        leaf = leaf.rotate(ang * 57, center=(x, y))
        # dark underside rim then lit body, gives overlapping-bough layering
        rim = leaf.filter(ImageFilter.MaxFilter(5))
        paste_col(body, lerp(c, (20, 24, 10), 0.4), rim)
        paste_col(body, c, leaf)
        hi = Image.new("L", (W, H), 0)
        ImageDraw.Draw(hi).ellipse([x - wx * 0.7, y - wy * 0.75, x + wx * 0.2, y - wy * 0.05], fill=120)
        paste_col(body, lerp(c, (200, 200, 110), 0.35), ImageChops.multiply(hi, leaf).filter(ImageFilter.GaussianBlur(S * 0.8)))
    return body

def body_log(W, H, xg, xe, top, bot, lift, style):
    rng = random.Random(style["seed"])
    body = Image.new("RGBA", (W, H), (60, 40, 24, 255))
    d = ImageDraw.Draw(body)
    k = style["logs"]; w = (xe - xg) / k
    for i in range(k):
        xa = xg + i * w
        base = jit(style["bark"][i % len(style["bark"])], rng, 6)
        for x in range(int(xa), int(xa + w) + 1):
            t = (x - xa) / w  # 0 left .. 1 right
            if style["split"]:  # split face: pale flat top with a bark rim at both sides
                if 0.16 < t < 0.84:
                    c = lerp(style["face"], (150, 112, 70), abs(t - 0.4) * 1.2)
                else:
                    c = lerp(base, (40, 28, 16), 0.2)
            else:  # round log: bright crown left of centre, falling off to a dark right flank
                c = lerp(lerp(base, (190, 150, 100), 0.35), (46, 32, 20), max(0.0, t - 0.3) / 0.7 * 0.9)
            d.line([(x, 0), (x, H)], fill=c + (255,))
        # bark furrows / grain running lengthways, broken
        for _ in range(style["furrows"]):
            x = xa + rng.uniform(0.15, 0.85) * w; y0 = rng.uniform(top - lift, bot - 12 * S); ln = rng.uniform(8, 26) * S
            d.line([(x, y0), (x + rng.uniform(-0.7, 0.7) * S, y0 + ln)], fill=lerp(base, (30, 20, 12), 0.6) + (210,), width=int(1.1 * S))
        # dark seam between logs (ink)
        if i:
            d.line([(xa, 0), (xa, H)], fill=INK + (255,), width=int(1.6 * S))
    # far-to-near falloff
    grad = Image.new("L", (W, H), 0); gd = ImageDraw.Draw(grad)
    for y in range(int(top - lift), int(bot) + 1):
        gd.line([(0, y), (W, y)], fill=int(40 * (y - top + lift) / (bot - top + lift)))
    dark = Image.new("RGBA", (W, H), (24, 16, 8, 0)); dark.putalpha(grad); body.alpha_composite(dark)
    return body.filter(ImageFilter.GaussianBlur(S * 0.35))

# ---------------- shared roof assembly ----------------
LOG_W = 14.5  # px per log across the slope at the 1x2 size; wider or deeper roofs get more logs, not fatter ones
REF_AREA = 58 * 115  # brush leaf count is per this slope area

def style_for(style, across, along, w64):
    st = dict(style)
    if not w64:
        st["logs"] = max(2, round(across / S / LOG_W))
        st["n"] = max(20, round(style.get("n", 0) * across * along / (S * S * REF_AREA)))
    return st

def tier_body(W, H, xg, xe, top, bot, lift, end, kind, style):
    """Roof body in the south frame (ground edge xg, eave xe, head top, foot bot), with ground-edge darkening and the near end."""
    # Painted square to the sprite (lift 0), then sheared so its courses and falloff rise with the eave like the outline,
    # as draw_f.py does for the wood thatch.
    body = (body_brush if kind == "brush" else body_log)(W, H, xg, xe, top, bot, 0, style)
    ge = Image.new("L", (W, H), 0); gd = ImageDraw.Draw(ge)
    for i in range(int(8 * S)):
        gd.line([(xg + i, 0), (xg + i, H)], fill=int(190 * (1 - i / (8 * S)) ** 1.5))
    gdk = Image.new("RGBA", (W, H), (30, 22, 10, 0)); gdk.putalpha(ge); body.alpha_composite(gdk)
    if lift:
        k = lift / (xe - xg)
        body = body.transform(body.size, Image.AFFINE, (1, 0, 0, k, 1, -k * xg), resample=Image.BICUBIC)
    em = poly_mask((W, H), end)
    if kind == "brush":
        paste_col(body, (52, 54, 28), em)  # shaded underside of the bough bundle
        e = ImageDraw.Draw(body)
        for i in range(6):
            t = (i + 0.5) / 6; x = xg + t * (xe - xg); y = bot + (-lift * t) + 2.5 * S
            e.ellipse([x - 1.6 * S, y - 1.4 * S, x + 1.6 * S, y + 1.4 * S], fill=(138, 104, 64, 255))
    else:
        paste_col(body, (62, 44, 26), em)
        k = style["logs"]; w = (xe - xg) / k
        for i in range(k):
            t = (i + 0.5) / k; cx = xg + t * (xe - xg); cy = bot - lift * t + 2.2 * S
            rx, ry = w * 0.46, 3.3 * S
            ring = Image.new("L", (W, H), 0); ImageDraw.Draw(ring).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=255)
            paste_col(body, (92, 64, 38), ring)  # bark ring
            core = Image.new("L", (W, H), 0); ImageDraw.Draw(core).ellipse([cx - rx * 0.68, cy - ry * 0.62, cx + rx * 0.68, cy + ry * 0.62], fill=255)
            paste_col(body, style["end"], core)
            ImageDraw.Draw(body).ellipse([cx - rx * 0.28, cy - ry * 0.25, cx + rx * 0.28, cy + ry * 0.25], outline=lerp(style["end"], (90, 60, 30), 0.6) + (255,), width=max(1, int(S * 0.7)))
    return body

def roof_tier(layer, xg, xe, top, bot, lift, kind, style):
    W, H = layer.size
    end_h = 6 * S
    surf = [(xg, top), (xe, top - lift), (xe, bot - lift), (xg, bot)]
    end = [(xg, bot), (xe, bot - lift), (xe, bot - lift + end_h), (xg, bot + end_h * 0.5)]
    shape = ImageChops.lighter(poly_mask((W, H), surf), poly_mask((W, H), end))
    rag = shape.copy(); rd = ImageDraw.Draw(rag); rng = random.Random(style["seed"] + 5)
    if kind == "brush":
        # irregular boughs: many small tufts of varying size along the eave and a few bites out of the ground edge
        y = top - lift
        while y < bot - lift + 4 * S:
            r = rng.uniform(2.5, 5.5) * S
            rd.ellipse([xe - rng.uniform(2, 5) * S, y - r, xe + rng.uniform(1.5, 3.2) * S, y + r], fill=255)
            y += r * rng.uniform(0.9, 1.6)
        for _ in range(7):
            y = rng.uniform(top, bot); r = rng.uniform(1.4, 2.4) * S
            rd.ellipse([xg - r * 0.6, y - r, xg + r * 0.6, y + r], fill=0)
    sw = max(S, min(11 * S, W - xe - S))
    sh = poly_mask((W, H), [(xe - 2 * S, top + 2 * S), (xe + sw, top + 6 * S), (xe + sw, bot + 8 * S), (xg + 6 * S, bot + 8 * S), (xg + 4 * S, bot)], blur=3 * S)
    shadow = Image.new("RGBA", (W, H), (20, 14, 8, 0)); shadow.putalpha(sh.point(lambda v: v * 90 // 255)); layer.alpha_composite(shadow)
    body = tier_body(W, H, xg, xe, top, bot, lift, end, kind, style)
    body.putalpha(255)  # furrow strokes carry a partial alpha that replaces the body's; the outline mask bounds the roof
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0)); out.paste(body, (0, 0), rag)
    paste_col(out, INK, contour(rag, 2.5))
    layer.alpha_composite(out)

def south(kind, style, w=64):
    # The canvas reaches past the footprint's head end by the roof's rise, so the far edge keeps its slant and the roof's
    # low corner still covers the head of the bed. The defs grow drawSize to match and offset it toward the head.
    W, H = w * S, (128 + LIFT * w // 64) * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    xg, xe = 1 * S, (w - 5) * S
    rise = LIFT * w // 64  # draw_f.south(): same pitch at every width
    lift = rise * S
    top, bot = (rise + 2) * S, (rise + 122) * S
    st = style_for(style, xe - xg, bot - top, w == 64)
    # Supports, open near end and interior are the wood art's exactly (POLE_W, forks(), INTERIOR), so the shared snow overlay
    # and silhouette match across tiers.
    paste_col(im, INTERIOR, poly_mask((W, H), [(xg + 2 * S, bot), (xe, bot - lift), (xe, bot)]).point(lambda v: v * INTERIOR_ALPHA // 255))
    ys = [top - lift + 7 * S] + ([(top + bot) / 2 - lift] if w > 64 else [])
    for y in ys:
        pole(im, (xe + POLE_OUT * S, y - 2 * S), (xe + POLE_OUT * S, y + lift + 1 * S), POLE_W)  # eave to ground, as the near pole
    pole(im, (xe + POLE_OUT * S, bot - lift - 2 * S), (xe + POLE_OUT * S, bot + 1 * S), POLE_W)
    roof_tier(im, xg, xe, top, bot, lift, kind, st)
    for y in ys + [bot - lift]:
        forks(im, (xe + POLE_OUT * S) / S, y)
    return im

def east(kind, style, w_long, h_px):
    """Head end left, slope on the ground along the far (top) side, eave toward the camera. Geometry of draw_f.east()."""
    W, H = (w_long + LIFT * h_px // 64) * S, h_px * S  # as draw_f.east()
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rise = LIFT * h_px // 64  # draw_f.east(): eave as high above the near edge as the south eave above its ground edge
    ye = (h_px - rise - 2) * S
    x0, x1 = 2 * S, (w_long - 2) * S
    yb = 2 * S
    eave_h = EAVE_H * S
    xs = [x0 / S + 5, x1 / S - 5] + ([w_long / 2] if h_px > 64 else [])
    paste_col(im, INTERIOR, poly_mask((W, H), [(x0 + S, ye), (x1 - S, ye), (x1 - S, ye + rise * S), (x0 + S, ye + rise * S)]).point(lambda v: v * INTERIOR_ALPHA // 255))
    for x in xs:
        pole(im, (x * S, ye), (x * S, ye + rise * S), POLE_W)
    # Slope in a transposed south frame: virtual x is back-to-eave, virtual y is head-to-foot.
    end_h = 6 * S
    xr = x1 - end_h  # the log or bough ends fill the last 6 px at the foot end
    top_poly = [(x0 + 2 * S, yb), (xr, yb), (xr, ye), (x0, ye)]
    end_poly = [(xr, yb), (x1, yb + end_h * 0.5), (x1, ye), (xr, ye)]
    eave_poly = [(x0, ye), (x1, ye), (x1 - 1 * S, ye + eave_h), (x0 + 1 * S, ye + eave_h)]
    full = ImageChops.lighter(ImageChops.lighter(poly_mask((W, H), top_poly), poly_mask((W, H), end_poly)), poly_mask((W, H), eave_poly))
    rag = full.copy(); rd = ImageDraw.Draw(rag); rng = random.Random(style["seed"] + 6)
    if kind == "brush":
        x = x0
        while x < x1:
            r = rng.uniform(2.5, 5.5) * S
            rd.ellipse([x - r, ye + eave_h - rng.uniform(2.5, 4.5) * S, x + r, ye + eave_h + rng.uniform(1.0, 2.6) * S], fill=255)
            x += r * rng.uniform(0.9, 1.6)
    st = style_for(style, ye - yb, xr - x0, False)
    # Painted in the south frame on a canvas of (H, W), then transposed into the east frame.
    # south-frame end polygon: foot end of the slab (virtual y from xr to x1)
    vend = [(yb, xr), (ye, xr), (ye, xr + end_h), (yb, xr + end_h * 0.5)]
    vbody = tier_body(H, W, yb, ye, x0, xr, 0, vend, kind, st)
    body = vbody.transpose(Image.TRANSPOSE)
    # Eave band: the slope's near edge, in the tier's underside colour.
    if kind == "brush":
        band = lerp((70, 78, 36), (40, 44, 22), 0.0)
        ed = ImageDraw.Draw(body)
        for y in range(int(ye), int(ye + eave_h) + 1):
            t = (y - ye) / eave_h
            ed.line([(x0, y), (x1, y)], fill=lerp((78, 84, 40), (44, 46, 24), t) + (255,))
        for i in range(8):
            xx = x0 + (i + 0.5) * (x1 - x0) / 8
            ed.ellipse([xx - 1.4 * S, ye + 1.6 * S, xx + 1.4 * S, ye + 4.2 * S], fill=(138, 104, 64, 255))
    else:
        ed = ImageDraw.Draw(body)
        for y in range(int(ye), int(ye + eave_h) + 1):
            t = (y - ye) / eave_h
            ed.line([(x0, y), (x1, y)], fill=lerp((120, 84, 50), (58, 40, 24), t) + (255,))
    body.putalpha(255)  # as in roof_tier()
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0)); out.paste(body, (0, 0), rag)
    paste_col(out, INK, contour(rag, 2.5))
    j = Image.new("L", (W, H), 0)
    ImageDraw.Draw(j).line([(x0 + S, ye), (x1 - S, ye)], fill=255, width=int(1.5 * S))
    paste_col(out, (36, 26, 16), ImageChops.multiply(j, rag))
    im.alpha_composite(out)
    for x in xs:
        forks(im, x, ye)
    return im

GREENS = [(88, 112, 48), (104, 128, 56), (74, 98, 42), (120, 138, 66)]
TIERS = {
 "Brush": ("brush", dict(seed=1, base=(70, 92, 40), leaves=GREENS, n=170, size=(3.5, 6), sticks=14)),
 "Log": ("log", dict(seed=11, logs=4, split=False, bark=[(140, 100, 60), (128, 90, 54), (148, 108, 66)], face=None, furrows=34, end=(190, 150, 98))),
}
for tier, (kind, st) in TIERS.items():
    views = {
        f"{tier}LeanTo_south": (south(kind, st, 64), (64, 128 + LIFT)),
        f"{tier}LeanTo_east": (east(kind, st, 128, 64), (128 + LIFT, 64)),
        f"Wide{tier}LeanTo_south": (south(kind, st, 128), (128, 128 + 2 * LIFT)),
        f"Wide{tier}LeanTo_east": (east(kind, st, 128, 128), (128 + 2 * LIFT, 128)),
    }
    for name, (big, size) in views.items():
        small = big.resize(size, Image.LANCZOS)
        small.save(OUT / f"{name}.png")
        if name.endswith("_south"):
            small.transpose(Image.FLIP_LEFT_RIGHT).save(OUT / f"{name.replace('_south', '_north')}.png")
        print("wrote", name, size)
