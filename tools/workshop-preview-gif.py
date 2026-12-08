"""Render docs/images/workshop/preview.gif, an animated Workshop preview: the campfire camp alternating between snow and
clear ground, with the flame moving throughout.

Usage:
  python tools/workshop-preview-gif.py <captures folder> [out.gif]

The folder holds a `python tools/leanto_test.py run leanto-campfire --seed 1` run's flame-00.png to flame-11.png (the camp
under snow) and clear-flame-00.png to clear-flame-11.png (the same camp, snow cleared): lossless stills of the paused scene,
the game clock stepped one flame state (15 ticks) between them, the same states in both. Each is composed like
About/Preview.png. The loop holds the snowy camp, melts the snow away from the bottom up, holds the clear camp, then lets the
snow fall back in from the top down, through a soft dithered edge. Its length is a whole number of flame cycles, so the flame
runs on across the seam. RimWorld's mod list reads only About/Preview.png, so the GIF is for the Workshop page alone.

Colour and size (2026-12-08). The first animated preview looked poor: its picture and flame came from the recorded clip, an
H.264 4:2:0 encode that blurred the scene and smeared the orange flame, and the flame was mapped onto a palette from one
whole frame with almost no warm shades. Here every frame is lossless, and:
- each scene has its own palette: median cut refined by k-means, plus entries from the flame alone. Median cut alone banded
  the muffalo's smooth grey and tinted it, and one palette shared by both scenes banded it again. A frame writes only the
  pixels that change, transparent elsewhere, so a wipe frame holds only the incoming scene's pixels and carries its palette;
- pixels go to their exact nearest palette colour. Pillow's quantize(palette=...) looks colours up at reduced precision,
  which on this picture nearly doubled the error;
- a light ordered (Bayer) dither breaks up the remaining bands. It depends only on a pixel's position, so a pixel that does
  not change maps to the same colour in every frame. Error-diffusion dither specked the roofs with flame orange;
- it is 896x504: the loop has to store three whole pictures (snow, clear, then snow again), which at 1280x720 pass 1 MB.
The file is assembled here, frame by frame; Pillow compresses each frame's pixels.
"""
import importlib.util
import io
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "docs" / "images" / "workshop" / "preview.gif"
FRAME_CS = 5              # each frame's delay in hundredths of a second: 20 frames a second
STATE_FRAMES = 5          # one flame state at normal speed: 15 ticks, a quarter second
HOLD, WIPE = 60, 30       # frames each scene holds and each wipe takes: 3 s and 1.5 s, the loop 9 s (three flame cycles)
SIZE = (896, 504)
EDGE = 28                 # the wipe's soft edge, in GIF pixels
GRAIN = 2                 # the edge's dither cells, in pixels: single scattered pixels between transparent ones compress poorly
FLAME_BOX = 70            # half the side of the square searched for changed pixels round the flame, in GIF pixels
CHANGED = 12              # a pixel counts as changed when any channel differs from the fixed picture by more than this
COLOURS = 255             # index 255 is transparency: the pixels a frame leaves as they were
FLAME_COLOURS = 48        # palette entries set aside for the flame; the rest come from the scene
KMEANS = 10               # k-means passes refining each median-cut palette
DITHER = 6                # the ordered dither's spread, in levels of 255: enough to hide the muffalo's bands, not to speckle
LIMIT = 1_000_000         # Steam refuses a preview over 1 MB; kept under the smaller reading of that
CLEAR = 255
BAYER4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0 - 0.5
BAYER8 = (np.kron(BAYER4 + 0.5, np.ones((2, 2))) * 0.75 + np.tile(BAYER4 + 0.5, (2, 2)) / 4)  # 0..1 thresholds for the wipe edge

spec = importlib.util.spec_from_file_location("preview", ROOT / "tools" / "workshop-preview.py")
preview = importlib.util.module_from_spec(spec)
spec.loader.exec_module(preview)


def flame_box(base, frames):
    """The square centred on the strongest change across the frames."""
    change = sum(np.abs(f.astype(np.int16) - base.astype(np.int16)).max(axis=2) for f in frames)
    y, x = np.unravel_index(change.argmax(), change.shape)
    h, w = change.shape
    return max(0, x - FLAME_BOX), max(0, y - FLAME_BOX), min(w, x + FLAME_BOX), min(h, y + FLAME_BOX)


def palette(scene, crops):
    """A scene's (255, 3) palette: its picture's colours, then entries from the flame alone."""
    def colours(img, n):
        q = img.quantize(n, method=Image.Quantize.MEDIANCUT, kmeans=KMEANS, dither=Image.Dither.NONE)
        return np.array(q.getpalette()[:3 * n]).reshape(-1, 3)
    return np.concatenate([colours(Image.fromarray(scene), COLOURS - FLAME_COLOURS),
                           colours(Image.fromarray(np.concatenate(crops, axis=0)), FLAME_COLOURS)])


def nearest(rgb, colours, ys, xs):
    """Each pixel's nearest palette colour after the ordered dither, laid by the pixels' places (ys, xs) in the frame."""
    px = np.clip(rgb + BAYER4[ys % 4, xs % 4][..., None] * DITHER, 0, 255).reshape(-1, 3).astype(np.int32)
    c = colours.astype(np.int32)
    out = np.empty(len(px), np.uint8)
    for i in range(0, len(px), 65536):
        out[i:i + 65536] = ((px[i:i + 65536, None, :] - c[None]) ** 2).sum(axis=2).argmin(axis=1)
    return out.reshape(rgb.shape[:-1])


def scene_states(frames, colours, box):
    """The scene's picture in each flame state, as indices into its palette, and as the source colours those stand for:
    the first state whole, later ones changed only round the flame. Pixels of equal source are the same pixel to redraw."""
    x0, y0, x1, y1 = box
    h, w = frames[0].shape[:2]
    ys, xs = np.mgrid[0:h, 0:w]
    base = frames[0]
    fixed = nearest(base, colours, ys, xs)
    states = [(fixed, base)]
    for f in frames[1:]:
        idx, src = fixed.copy(), base.copy()
        part = f[y0:y1, x0:x1]
        changed = np.abs(part.astype(np.int16) - base[y0:y1, x0:x1].astype(np.int16)).max(axis=2) > CHANGED
        idx[y0:y1, x0:x1][changed] = nearest(part, colours, ys[y0:y1, x0:x1], xs[y0:y1, x0:x1])[changed]
        src[y0:y1, x0:x1][changed] = part[changed]
        states.append((idx, src))
    return states


def wipe_mask(h, w, progress, downward):
    """Where the incoming scene shows: a band sweeping the frame with a dithered soft edge."""
    ys, xs = np.mgrid[0:h, 0:w]
    depth = ys if downward else h - 1 - ys
    return depth + EDGE * BAYER8[(ys // GRAIN) % 8, (xs // GRAIN) % 8] < progress * (h + EDGE)


def table(colours):
    """A 256-entry colour table: the palette, then the transparent entry."""
    return bytes(np.concatenate([colours, [[0, 0, 0]]]).astype(np.uint8).reshape(-1))


def compressed(idx):
    """The LZW image data for an index array, taken from a one-frame GIF that Pillow writes."""
    img = Image.fromarray(idx, "P")
    img.putpalette(list(range(256)) * 3)
    buf = io.BytesIO()
    img.save(buf, "GIF", optimize=False, interlace=False)
    data = buf.getvalue()
    flags = data[10]
    i = 13 + (3 * 2 ** ((flags & 7) + 1) if flags & 0x80 else 0)
    while data[i] == 0x21:  # skip extensions
        i += 2
        while data[i]:
            i += data[i] + 1
        i += 1
    assert data[i] == 0x2C and not data[i + 9] & 0xC0, "unexpected one-frame GIF layout"
    return data[i + 10:-1]


def main():
    folder = Path(sys.argv[1])
    out = Path(sys.argv[2]) if len(sys.argv) > 2 else OUT

    def load(pattern):
        return [np.asarray(preview.compose(p).resize(SIZE, Image.LANCZOS)) for p in sorted(folder.glob(pattern))]
    scenes = {"snow": load("flame-*.png"), "clear": load("clear-flame-*.png")}
    box = flame_box(scenes["snow"][0], scenes["snow"][1:] + scenes["clear"])
    x0, y0, x1, y1 = box
    crops = [f[y0:y1, x0:x1] for frames in scenes.values() for f in frames]
    palettes = {name: palette(frames[0], crops) for name, frames in scenes.items()}
    states = {name: scene_states(frames, palettes[name], box) for name, frames in scenes.items()}
    n_states = len(scenes["snow"])
    w, h = SIZE
    ys, xs = np.mgrid[0:h, 0:w]

    # The timeline, one entry a frame: the scene underneath, the incoming one and where it shows, the palette in use.
    full = np.ones((h, w), bool)
    timeline = [("snow", "snow", full)] * HOLD
    timeline += [("snow", "clear", wipe_mask(h, w, (i + 1) / WIPE, False)) for i in range(WIPE)]  # melts, bottom up
    timeline += [("clear", "clear", full)] * HOLD
    timeline += [("clear", "snow", wipe_mask(h, w, (i + 1) / WIPE, True)) for i in range(WIPE)]   # falls again, top down
    assert len(timeline) % (STATE_FRAMES * n_states) == 0, "the loop must hold whole flame cycles"

    frames = []  # (palette name, delay, left, top, index array) for each frame written
    shown_src = None
    for n, (under, incoming, mask) in enumerate(timeline):
        state = (n // STATE_FRAMES) % n_states
        progress = 1.0 if under == incoming else ((n % (HOLD + WIPE)) - HOLD + 1) / WIPE
        eased_mask = mask if under == incoming else wipe_mask(h, w, progress * progress * (3 - 2 * progress),
                                                              incoming == "snow")
        idx_in, src_in = states[incoming][state]
        idx_un, src_un = states[under][state]
        src = np.where(eased_mask[..., None], src_in, src_un)
        if shown_src is None:
            frames.append([incoming, FRAME_CS, 0, 0, idx_in])
            shown_src = src
            continue
        changed = (src != shown_src).any(axis=2)
        shown_src = src
        if not changed.any():
            frames[-1][1] += FRAME_CS
            continue
        # Changed pixels in the incoming scene keep their own indices; the old scene's flame, still burning under the
        # front, is mapped into the incoming palette.
        idx = np.where(eased_mask, idx_in, 0).astype(np.uint8)
        old = changed & ~eased_mask
        if old.any():
            idx[old] = nearest(src_un[old][:, None, :], palettes[incoming], ys[old][:, None], xs[old][:, None])[:, 0]
        rows, cols = np.nonzero(changed)
        t, b, l, r = rows.min(), rows.max() + 1, cols.min(), cols.max() + 1
        part = np.where(changed[t:b, l:r], idx[t:b, l:r], CLEAR).astype(np.uint8)
        frames.append([incoming, FRAME_CS, l, t, part])

    with open(out, "wb") as f:
        f.write(b"GIF89a" + struct.pack("<HHBBB", w, h, 0xF7, 0, 0) + table(palettes["snow"]))
        f.write(b"\x21\xFF\x0BNETSCAPE2.0\x03\x01\x00\x00\x00")  # loop forever
        for name, delay, left, top, idx in frames:
            local = name != "snow"
            f.write(struct.pack("<BBBBHBB", 0x21, 0xF9, 4, (1 << 2) | 1, delay, CLEAR, 0))  # keep the frame, transparency
            f.write(struct.pack("<BHHHHB", 0x2C, left, top, idx.shape[1], idx.shape[0], 0x87 if local else 0))
            if local:
                f.write(table(palettes[name]))
            f.write(compressed(idx))
        f.write(b"\x3B")
    size = out.stat().st_size
    print(f"{out}: {len(frames)} frames, {len(timeline) * FRAME_CS / 100:.1f} s loop, flame box {box}, {size // 1024} KB")
    if size > LIMIT:
        print("Warning: over 1 MB; the Workshop refuses a larger preview")


if __name__ == "__main__":
    main()
