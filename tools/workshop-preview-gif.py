"""Render docs/images/workshop/preview.gif, an animated Workshop preview: the campfire preview with only the flame moving.

Usage:
  python tools/workshop-preview-gif.py <build.mp4>

The clip is a `python tools/leanto_test.py run leanto-campfire --seed 1 --record` recording, framed like the still. One frame
of it, with the preview's shade and title, is the fixed picture; only a box round the flame changes from frame to frame, so the
GIF stays small. The loop is about a second long, cut where the flame's last frame matches its first, so it repeats without a
jump. RimWorld's mod list reads only About/Preview.png, so the GIF is for the Workshop page alone, uploaded as the preview file.
"""
import importlib.util
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "docs" / "images" / "workshop" / "preview.gif"
FFMPEG = Path("E:/Coding/Rimworld/RimWorldDevTests/work/ffmpeg/ffmpeg.exe")
START, SECONDS = 2.0, 3.0          # the part of the clip searched for a loop; the camera has settled by then
FPS, STEP = 60, 2                  # the clip's rate, and every second frame kept: 30 frames a second
LOOP_RANGE = range(50, 72, STEP)   # loop lengths tried, in clip frames, near one second
FLAME_BOX = 80                     # half the side of the animated square round the flame, in preview pixels
LIMIT = 1024 * 1024

spec = importlib.util.spec_from_file_location("preview", ROOT / "tools" / "workshop-preview.py")
preview = importlib.util.module_from_spec(spec)
spec.loader.exec_module(preview)


def frames(clip, folder):
    subprocess.run([str(FFMPEG), "-v", "error", "-ss", str(START), "-t", str(SECONDS), "-i", str(clip),
                    "-vf", f"scale={preview.W}:{preview.H}:flags=lanczos", str(folder / "f%04d.png")], check=True)
    return [Image.open(p).convert("RGB") for p in sorted(folder.glob("f*.png"))]


def flame_box(stack):
    """The brightest point of the frame-to-frame change in the middle of the picture is the flame."""
    change = stack.std(axis=0).mean(axis=2)
    h, w = change.shape
    middle = np.zeros_like(change)
    middle[h // 6: h * 2 // 3, w // 3: w * 2 // 3] = change[h // 6: h * 2 // 3, w // 3: w * 2 // 3]
    y, x = np.unravel_index(middle.argmax(), middle.shape)
    return (int(x) - FLAME_BOX, int(y) - FLAME_BOX, int(x) + FLAME_BOX, int(y) + FLAME_BOX)


def best_loop(stack, box):
    x0, y0, x1, y1 = box
    flame = stack[:, y0:y1, x0:x1].astype(np.int16)
    best = None
    for length in LOOP_RANGE:
        for start in range(0, len(flame) - length, STEP):
            seam = np.abs(flame[start] - flame[start + length]).mean()
            if best is None or seam < best[0]:
                best = (seam, start, length)
    return best


def main():
    clip = Path(sys.argv[1])
    with tempfile.TemporaryDirectory() as tmp:
        shots = frames(clip, Path(tmp))
    stack = np.stack([np.asarray(f) for f in shots])
    box = flame_box(stack)
    seam, start, length = best_loop(stack, box)
    picked = shots[start:start + length:STEP]

    # The fixed picture: the loop's first frame with the preview's shade and title, reduced to one palette that every frame
    # shares, so the pixels outside the flame box are the same in each frame and the GIF stores them once.
    base = preview.titled(preview.shaded(picked[0].convert("RGBA"))).convert("RGB")
    palette = base.quantize(256, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.FLOYDSTEINBERG)
    out = []
    for shot in picked:
        frame = palette.copy()
        flame = shot.crop(box).quantize(palette=palette, dither=Image.Dither.NONE)
        frame.paste(flame, box[:2])
        out.append(frame)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    out[0].save(OUT, save_all=True, append_images=out[1:], duration=round(1000 * STEP / FPS), loop=0, optimize=False)
    size = OUT.stat().st_size
    print(f"{OUT}: {len(out)} frames, {length / FPS:.2f} s loop, seam {seam:.1f}, flame box {box}, {size // 1024} KB")
    if size > LIMIT:
        print("Warning: over 1 MB; the Workshop refuses a larger preview")


if __name__ == "__main__":
    main()
