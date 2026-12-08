"""Snow overlays for the lean-to (ticket 15): one set per tier and size, in two levels.

Light snow (>= 0.4 depth) is style B, patchy drifts that thin toward the eave with the roof showing through. Heavy snow
(>= 0.75, vanilla's thick-snow boundary) is style A, a smooth blanket over the whole surface. Each tier has its own overlays,
clipped only to that tier's own roof, so the snow reaches the eave line and the east foot end instead of stopping short of
them as the old shared overlay did.

Geometry is the roof's upper surface in the same supersampled frame as draw_f.py / draw_tiers.py:
- south: the slope polygon (ground edge xg=1 left, eave xe=w-5, head top=rise+2, foot bot=122, the eave rising by
  rise = LIFT*w//64); north is south mirrored. The near end slab below the foot edge is not snowed, so the ring ends and bough
  butts stay visible.
- east: the roof's top polygon from the ground edge (top) to the eave line at ye = h-rise-2, from x0=2 to the foot end x1=w-2.
The surface is clipped to the tier's own alpha (eroded 1.5 px, so about 1 px of its 2.5 px ink outline stays visible) and to
the polygon inset 1 px (so the eave seam line stays visible), and the forks standing on the eave are carved out. Thickness
falls from the ground edge to the eave. Light from the upper left: lit faces face up-left, the shadow is a cool blue.

Usage: python draw_snow.py <out_dir> [<textures_dir>]
Writes <out_dir>/Snow/<TierTex>Snow_<Light|Heavy>_<south|north|east>.png (36 files), review_levels.png (every tier and size,
south/north/east, none/light/heavy, 2x on a snowy ground colour) and prints the spill check.
"""
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
# Mirror the roof geometry and helpers (S, pole(), forks(), ...) from the art recipes without running them.
ARGS = list(sys.argv)  # the helper recipes below overwrite sys.argv
sys.argv = [sys.argv[0], sys.argv[1] if len(sys.argv) > 1 else "."]
_src = (HERE / "draw_views.py").read_text(encoding="utf-8")
exec(_src[: _src.index("OUT = Path(sys.argv[1])")])
LIFT = int(re.search(r"^LIFT = (\d+)", (HERE / "draw_f.py").read_text(encoding="utf-8"), re.M).group(1))
POLE_OUT = float(re.search(r"^POLE_OUT = ([\d.]+)", (HERE / "draw_f.py").read_text(encoding="utf-8"), re.M).group(1))

SNOW_LIT = np.array([252, 253, 255], float)
SNOW_MID = np.array([228, 236, 247], float)
SNOW_SHADE = np.array([150, 174, 212], float)
CLIP_ALPHA_PX = 1.5  # snow stops this far inside the tier's silhouette; its ink outline is 2.5 px
CLIP_POLY_PX = 1.0   # and this far inside the surface polygon, which leaves the eave and foot seam lines showing
LEVELS = {"Light": "B", "Heavy": "A"}
TIERS = [("", "Wood"), ("Brush", "Brush"), ("Log", "Log")]


def poly(size, pts):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    return np.asarray(m, float) / 255


def blur(a, sigma):
    if sigma <= 0:
        return a
    r = int(sigma * 3) + 1
    k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2)
    k /= k.sum()
    p = np.pad(a, r, mode="edge")
    p = np.apply_along_axis(lambda v: np.convolve(v, k, "valid"), 0, p)
    return np.apply_along_axis(lambda v: np.convolve(v, k, "valid"), 1, p)


def noise(shape, cell, rng):
    """Smooth value noise in [-1, 1] with features about `cell` px across."""
    h, w = shape
    g = rng.uniform(-1, 1, (h // cell + 3, w // cell + 3)).astype(np.float32)
    im = Image.fromarray(g, "F").resize(((w // cell + 3) * cell, (h // cell + 3) * cell), Image.BICUBIC)
    return np.asarray(im)[:h, :w]


def erode(mask, px):
    """Erode a 0..1 float mask by `px` export pixels."""
    k = 2 * int(round(px * S)) + 1
    return np.asarray(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(k)), float) / 255


def surface_south(w):
    """South view: size, surface polygon, ground-closeness g (1 at the ground edge, 0 at the eave) and the fork positions."""
    W, H = w * S, (128 + LIFT * w // 64) * S  # as draw_f.south()
    rise = LIFT * w // 64
    lift = rise * S
    xg, xe, top, bot = 1 * S, (w - 5) * S, (rise + 2) * S, (rise + 122) * S
    surf = [(xg, top), (xe, top - lift), (xe, bot - lift), (xg, bot)]
    xs = np.arange(W)[None, :].repeat(H, 0)
    g = 1 - np.clip((xs - xg) / (xe - xg), 0, 1)
    ys = [top - lift + 7 * S] + ([(top + bot) / 2 - lift] if w > 64 else []) + [bot - lift]
    forks_at = [((xe + POLE_OUT * S) / S, y) for y in ys]
    return (W, H), surf, g, forks_at


def surface_east(w_long, h_px):
    """East view: the roof from the ground edge (top) to the eave line, the whole length to the foot end."""
    W, H = (w_long + LIFT * h_px // 64) * S, h_px * S  # as draw_f.east()
    rise = LIFT * h_px // 64
    ye = (h_px - rise - 2) * S
    x0, x1 = 2 * S, (w_long - 2) * S
    yb = 2 * S
    surf = [(x0 + 2 * S, yb), (x1, yb), (x1, ye), (x0, ye)]
    ys = np.arange(H)[:, None].repeat(W, 1)
    g = np.clip((ye - ys) / (ye - yb), 0, 1)
    xs = [x0 / S + 5, x1 / S - 5] + ([w_long / 2] if h_px > 64 else [])
    return (W, H), surf, g, [(x, ye) for x in xs]


def clip_mask(size, surf, forks_at, tier_alpha):
    """Where snow may lie: the surface polygon inset, inside the tier's own roof, clear of the forks."""
    W, H = size
    a = Image.fromarray(tier_alpha).resize((W, H), Image.BILINEAR)
    own = erode(np.asarray(a, float) >= 250, CLIP_ALPHA_PX)
    fk = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for x, y in forks_at:
        forks(fk, x, y)
    carve = np.asarray(fk.getchannel("A").filter(ImageFilter.MaxFilter(2 * int(0.6 * S) + 1)), float) > 0
    return (erode(poly(size, surf), CLIP_POLY_PX) > 0.5) & (own > 0.5) & ~carve


def draw_snow(size, mask, g, style, seed):
    """Return the snow as an RGBA image in the S frame, only inside `mask`."""
    W, H = size
    rng = np.random.default_rng(seed)
    soft = blur(mask.astype(float), 1.0 * S)
    big = noise((H, W), 9 * S, rng)
    med = noise((H, W), 5 * S, rng)
    fine = noise((H, W), 2 * S, rng)
    if style == "A":
        T = 0.55 + 0.45 * g + 0.22 * big + 0.08 * med
        cov = (soft + 0.35 * (0.55 * big + 0.3 * fine) * 0.4 > 0.5).astype(float)
        height = cov * (0.35 + 0.65 * np.clip(T, 0, 1))
    else:
        # Drifts thin toward the eave but still reach it in places, so the strip along the eave isn't bare.
        T = 0.22 + 1.0 * g ** 0.9 + 0.55 * big + 0.28 * med + 0.10 * fine
        cov = ((soft + 0.1 * fine > 0.5) & (T > 0.5)).astype(float)
        height = cov * (0.30 + 0.70 * np.clip((T - 0.5) / 0.9, 0, 1))
    cov = cov * mask
    height = height * mask
    cov = blur(cov, 0.7 * S) * mask
    h = blur(height, 1.3 * S)
    gy, gx = np.gradient(h)
    lit = np.clip((gx + gy) * 14 * S, -1, 1)  # >0 faces up-left, toward the light
    col = SNOW_MID + (SNOW_LIT - SNOW_MID) * np.clip(lit, 0, 1)[..., None]
    shade = np.clip(-lit, 0, 1)[..., None]
    col = col + (SNOW_SHADE - col) * shade
    # Thin snow reads a touch bluer; thick snow whiter.
    thin = np.clip(1 - h * 1.6, 0, 1)[..., None] * 0.28
    col = col + (SNOW_SHADE - col) * thin
    # Cool shadow band just inside the lower-right edge of each patch (the lip's underside).
    sh_shift = np.roll(np.roll(cov, -int(1.2 * S), 0), -int(1.2 * S), 1)
    rim = np.clip(cov - sh_shift, 0, 1)[..., None]
    col = col + (SNOW_SHADE - col) * rim * 0.9
    a = np.clip((cov - 0.5) * 2.2 + 0.5, 0, 1) * mask
    rgba = np.dstack([col, a * 255]).clip(0, 255).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def tier_tex(prefix, wide, view):
    return f"{'Wide' if wide else ''}{prefix}LeanTo_{view}"


def build(out_dir, tex_dir):
    """Returns {(prefix, wide, level, view): RGBA image at export size}; writes the 36 PNGs under <out_dir>/Snow."""
    snow_dir = out_dir / "Snow"
    snow_dir.mkdir(parents=True, exist_ok=True)
    result = {}
    for prefix, _ in TIERS:
        for wide in (False, True):
            w = 128 if wide else 64
            grow = LIFT * w // 64
            for view, (fn, size) in {"south": (lambda w=w: surface_south(w), (w, 128 + grow)),
                                     "east": (lambda w=w: surface_east(128, 128 if wide else 64), (128 + grow, 128 if wide else 64))}.items():
                sz, surf, g, forks_at = fn()
                tex = Image.open(tex_dir / f"{tier_tex(prefix, wide, view)}.png").convert("RGBA")
                tier_alpha = np.asarray(tex.getchannel("A"))
                mask = clip_mask(sz, surf, forks_at, tier_alpha)
                seed = 7 + (3 if wide else 0) + (11 if view == "east" else 0)
                for level, style in LEVELS.items():
                    small = draw_snow(sz, mask.astype(float), g, style, seed).resize(size, Image.LANCZOS)
                    arr = np.asarray(small).copy()
                    arr[..., 3] = np.where(tier_alpha > 0, arr[..., 3], 0)  # never past the tier's own roof
                    arr[arr[..., 3] == 0, :3] = 255
                    small = Image.fromarray(arr, "RGBA")
                    stem = f"{'Wide' if wide else ''}{prefix}LeanToSnow_{level}"
                    small.save(snow_dir / f"{stem}_{view}.png")
                    result[(prefix, wide, level, view)] = small
                    if view == "south":
                        north = small.transpose(Image.FLIP_LEFT_RIGHT)
                        north.save(snow_dir / f"{stem}_north.png")
                        result[(prefix, wide, level, "north")] = north
    return result


def spill_report(result, tex_dir):
    """Per overlay: pixels with overlay alpha over zero roof alpha (must be 0), over alpha < 255, and the overlay's pixel count."""
    rows = []
    for (prefix, wide, level, view), im in sorted(result.items()):
        a = np.asarray(Image.open(tex_dir / f"{tier_tex(prefix, wide, view)}.png").convert("RGBA").getchannel("A"))
        o = np.asarray(im.getchannel("A"))
        rows.append((f"{'Wide' if wide else ''}{prefix}LeanToSnow_{level}_{view}", int(((o > 0) & (a == 0)).sum()),
                     int(((o > 0) & (a < 255)).sum()), int((o > 0).sum())))
    return rows


def composite(tex, snow, ground, scale):
    W, H = tex.size
    bg = Image.new("RGBA", (W, H), ground + (255,))
    bg.alpha_composite(tex)
    if snow is not None:
        bg.alpha_composite(snow)
    return bg.resize((W * scale, H * scale), Image.NEAREST)


def sheet(result, tex_dir, out_path):
    """Every tier and size as a row; south, north and east, each with none / light / heavy, at 2x on a snowy ground colour."""
    ground = (214, 223, 234)
    font = ImageFont.load_default()
    views = ("south", "north", "east")
    states = (None, "Light", "Heavy")
    cell, label_w, top = 350, 150, 50
    rows = [(prefix, name, wide) for prefix, name in TIERS for wide in (False, True)]
    sh = Image.new("RGBA", (label_w + 9 * cell, top + len(rows) * cell), ground + (255,))
    d = ImageDraw.Draw(sh)
    for vi, v in enumerate(views):
        for si, s in enumerate(states):
            d.text((label_w + (vi * 3 + si) * cell + 6, 8), v, fill=(30, 30, 40), font=font)
            d.text((label_w + (vi * 3 + si) * cell + 6, 26), s.lower() if s else "no snow", fill=(80, 80, 90), font=font)
    for ri, (prefix, name, wide) in enumerate(rows):
        y = top + ri * cell
        d.text((6, y + cell // 2), f"{name} {'wide 2x2' if wide else '1x2'}", fill=(30, 30, 40), font=font)
        for vi, v in enumerate(views):
            tex = Image.open(tex_dir / f"{tier_tex(prefix, wide, v)}.png").convert("RGBA")
            for si, s in enumerate(states):
                im = composite(tex, result[(prefix, wide, s, v)] if s else None, ground, 2)
                sh.paste(im, (label_w + (vi * 3 + si) * cell + 3, y + 3))
    sh.convert("RGB").save(out_path)


if __name__ == "__main__":
    out = Path(ARGS[1])
    tex_dir = Path(ARGS[2]) if len(ARGS) > 2 else ROOT / "Textures/Things/Building/Furniture/LeanTo"
    res = build(out, tex_dir)
    sheet(res, tex_dir, out / "review_levels.png")
    rows = spill_report(res, tex_dir)
    print("overlay  alpha>0_over_roof_alpha0  alpha>0_over_roof_alpha<255  overlay_px")
    for r in rows:
        print(*r)
    print("textures:", len(rows), "total spill px:", sum(r[1] for r in rows))
