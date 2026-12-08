"""Snow overlay candidates for the lean-to (ticket 15). One set shared by all three tiers.

The overlay is drawn only on the roof's upper surface, in the same supersampled frame as draw_f.py / draw_tiers.py:
- south: the slope polygon in slope_lengthways() (ground edge xg=1 left, eave xe=w-5, head top=rise+2, foot bot=122, the eave
  rising by rise = LIFT*w//64); north is south mirrored.
- east: the roof's top polygon, back edge (ground) at the top, eave line at ye = h-rise-2, from x0=2 to the log/bough end at
  x1-6 (the narrowest extent among the tiers, so the same overlay fits all three).
The polygon is inset so the snow clears the ink outline, and the result is finally clipped to the eroded intersection of the
three tier textures' alpha, so it can never spill past brush eaves or log ring ends. Thickness falls from the ground edge to
the eave. Light from the upper left: lit faces face up-left, the shadow is a cool blue.

Candidates: A = smooth blanket over the whole surface; B = drifts that thin to patches toward the eave, roof showing through.
Usage: python draw_snow.py <out_dir> [<textures_dir>]   writes <out_dir>/A and <out_dir>/B, plus review_snow.png and spill counts.
"""
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
S = 4
# Mirror draw_f.py's pitch without running it (it draws on import).
LIFT = int(re.search(r"^LIFT = (\d+)", (HERE / "draw_f.py").read_text(encoding="utf-8"), re.M).group(1))

SNOW_LIT = np.array([252, 253, 255], float)
SNOW_MID = np.array([228, 236, 247], float)
SNOW_SHADE = np.array([150, 174, 212], float)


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


def surface_south(w):
    """Roof upper surface and ground-closeness g (1 at the ground edge, 0 at the eave) for the south view, in S px."""
    W, H = w * S, 128 * S
    rise = LIFT * w // 64
    lift = rise * S
    xg, xe, top, bot = 1 * S, (w - 5) * S, (rise + 2) * S, 122 * S
    surf = [(xg, top), (xe, top - lift), (xe, bot - lift), (xg, bot)]
    xs = np.arange(W)[None, :].repeat(H, 0)
    g = 1 - np.clip((xs - xg) / (xe - xg), 0, 1)
    along = None
    return (W, H), surf, g


def surface_east(w_long, h_px):
    W, H = w_long * S, h_px * S
    rise = LIFT * h_px // 64
    ye = (h_px - rise - 2) * S
    x0, x1 = 2 * S, (w_long - 2) * S
    yb = 2 * S
    xr = x1 - 6 * S  # tiers' ends fill the last 6 px; the common surface stops before it
    surf = [(x0 + 2 * S, yb), (xr, yb), (xr, ye), (x0, ye)]
    ys = np.arange(H)[:, None].repeat(W, 1)
    g = np.clip((ye - ys) / (ye - yb), 0, 1)
    return (W, H), surf, g


def draw_snow(size, surf, g, style, seed):
    """Return an RGBA float-free image (S frame) of snow clipped to `surf` inset."""
    W, H = size
    rng = np.random.default_rng(seed)
    base = poly(size, surf)
    inset = 2.6 * S
    # Inset by eroding the polygon (min filter), then soften so the edge can wobble.
    k = 2 * int(inset) + 1
    ero = np.asarray(Image.fromarray((base * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(k)), float) / 255
    soft = blur(ero, 1.6 * S)
    big = noise((H, W), 9 * S, rng)
    med = noise((H, W), 5 * S, rng)
    fine = noise((H, W), 2 * S, rng)
    if style == "A":
        T = 0.55 + 0.45 * g + 0.22 * big + 0.08 * med
        cov = soft + 0.35 * (0.55 * big + 0.3 * fine) * 0.4 > 0.5
        cov = cov.astype(float)
        height = cov * (0.35 + 0.65 * np.clip(T, 0, 1))
    else:
        T = 0.10 + 1.0 * g ** 0.9 + 0.55 * big + 0.28 * med + 0.10 * fine
        cov = ((soft + 0.1 * fine > 0.5) & (T > 0.5)).astype(float)
        height = cov * (0.30 + 0.70 * np.clip((T - 0.5) / 0.9, 0, 1))
    cov = blur(cov, 0.7 * S)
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
    edge = np.clip(cov - blur(cov, 2.2 * S, ) * 1.0, 0, 1)
    sh_shift = np.roll(np.roll(cov, -int(1.2 * S), 0), -int(1.2 * S), 1)  # coverage toward down-right
    rim = np.clip(cov - sh_shift, 0, 1)[..., None]
    col = col + (SNOW_SHADE - col) * rim * 0.9
    a = np.clip((cov - 0.5) * 2.2 + 0.5, 0, 1)
    rgba = np.dstack([col, a * 255]).clip(0, 255).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def common_alpha(tex_dir, name):
    """Eroded intersection of the three tiers' alpha for texture `name` (e.g. 'LeanTo_south'), at export size."""
    masks = []
    for tier in ("Brush", "", "Log"):
        stem = name.replace("LeanTo", tier + "LeanTo") if not name.startswith("Wide") else name.replace("WideLeanTo", "Wide" + tier + "LeanTo")
        im = Image.open(tex_dir / f"{stem}.png").convert("RGBA")
        a = np.asarray(im.getchannel("A"))
        masks.append(a)
    inter = np.minimum.reduce(masks)
    ero = Image.fromarray(inter).filter(ImageFilter.MinFilter(3))
    return np.asarray(ero) >= 90, masks


CONFIGS = {
    # export name: (surface fn args, export size)
    "LeanToSnow_south": (lambda: surface_south(64), (64, 128)),
    "LeanToSnow_east": (lambda: surface_east(128, 64), (128, 64)),
    "WideLeanToSnow_south": (lambda: surface_south(128), (128, 128)),
    "WideLeanToSnow_east": (lambda: surface_east(128, 128), (128, 128)),
}


def tier_name(snow_name, tier):
    return snow_name.replace("Snow", "").replace("LeanTo", tier + "LeanTo")


def build(out_dir, tex_dir):
    result = {}
    for style in ("A", "B"):
        d = out_dir / style
        d.mkdir(parents=True, exist_ok=True)
        for sname, (fn, size) in CONFIGS.items():
            sz, surf, g = fn()
            seed = 7 + (3 if "Wide" in sname else 0) + (11 if sname.endswith("east") else 0)
            big = draw_snow(sz, surf, g, style, seed)
            small = big.resize(size, Image.LANCZOS)
            tex_name = sname.replace("Snow", "")
            ok, _ = common_alpha(tex_dir, tex_name)
            arr = np.asarray(small).copy()
            arr[..., 3] = np.where(ok, arr[..., 3], 0)
            arr[arr[..., 3] == 0, :3] = 255
            small = Image.fromarray(arr, "RGBA")
            small.save(d / f"{sname}.png")
            result[(style, sname)] = small
            if sname.endswith("_south"):
                n = small.transpose(Image.FLIP_LEFT_RIGHT)
                n.save(d / f"{sname.replace('_south', '_north')}.png")
                result[(style, sname.replace("_south", "_north"))] = n
    return result


def spill_report(result, tex_dir):
    lines = []
    for style in ("A", "B"):
        for tier in ("Brush", "Wood", "Log"):
            for (st, sname), im in sorted(result.items()):
                if st != style:
                    continue
                tn = tier_name(sname, "" if tier == "Wood" else tier).replace("Snow", "")
                a = np.asarray(Image.open(tex_dir / f"{tn}.png").convert("RGBA").getchannel("A"))
                o = np.asarray(im.getchannel("A"))
                outside = int(((o > 0) & (a == 0)).sum())
                weak = int(((o > 0) & (a < 255)).sum())
                lines.append((style, tier, sname.replace("Snow", ""), outside, weak, int((o > 0).sum())))
    return lines


def composite(tex, snow, ground, scale):
    W, H = tex.size
    bg = Image.new("RGBA", (W, H), ground + (255,))
    bg.alpha_composite(tex)
    if snow is not None:
        bg.alpha_composite(snow)
    return bg.resize((W * scale, H * scale), Image.NEAREST)


def sheet(result, tex_dir, out_path):
    ground = (214, 223, 234)
    font = ImageFont.load_default()
    views = ("south", "north", "east")
    tiers = (("Brush", "Brush"), ("Wood", ""), ("Log", "Log"))
    cell = 262
    cols = 9
    label_w = 140
    rows = [(t, wide) for t in tiers for wide in (False, True)]
    top = 48
    sh = Image.new("RGBA", (label_w + cols * cell, top + len(rows) * cell + 150 + 20), ground + (255,))
    d = ImageDraw.Draw(sh)
    heads = ["no snow"] * 0
    for gi, title in enumerate(("without snow", "A: smooth blanket", "B: patchy drifts")):
        d.text((label_w + gi * 3 * cell + 6, 6), title, fill=(30, 30, 40), font=font)
        for vi, v in enumerate(views):
            d.text((label_w + (gi * 3 + vi) * cell + 6, 26), v, fill=(80, 80, 90), font=font)
    for ri, ((tn, tp), wide) in enumerate(rows):
        y = top + ri * cell
        d.text((6, y + cell // 2), f"{tn} {'wide' if wide else '1x2'}", fill=(30, 30, 40), font=font)
        for vi, v in enumerate(views):
            stem = f"{'Wide' if wide else ''}{tp}LeanTo_{v}"
            tex = Image.open(tex_dir / f"{stem}.png").convert("RGBA")
            sname = f"{'Wide' if wide else ''}LeanToSnow_{v}"
            for gi, style in enumerate((None, "A", "B")):
                im = composite(tex, result[(style, sname)] if style else None, ground, 2)
                sh.paste(im, (label_w + (gi * 3 + vi) * cell + 3, y + 3))
    # 1x strips: every tier/size/view with snow, per candidate.
    sy = top + len(rows) * cell + 8
    for style in ("A", "B"):
        x = 4
        d.text((4, sy - 2), f"1x strip, {style}", fill=(30, 30, 40), font=font)
        x = 4
        for tn, tp in tiers:
            for wide in (False, True):
                for v in views:
                    stem = f"{'Wide' if wide else ''}{tp}LeanTo_{v}"
                    tex = Image.open(tex_dir / f"{stem}.png").convert("RGBA")
                    im = composite(tex, result[(style, f"{'Wide' if wide else ''}LeanToSnow_{v}")], ground, 1)
                    sh.paste(im, (x, sy + 12))
                    x += im.width + 4
        sy += 140
    sh.convert("RGB").save(out_path)


if __name__ == "__main__":
    out = Path(sys.argv[1])
    tex_dir = Path(sys.argv[2]) if len(sys.argv) > 2 else ROOT / "Textures/Things/Building/Furniture/LeanTo"
    res = build(out, tex_dir)
    sheet(res, tex_dir, out / "review_snow.png")
    print("style tier view outside_alpha0 over_alpha<255 overlay_px")
    for line in spill_report(res, tex_dir):
        print(*line)
