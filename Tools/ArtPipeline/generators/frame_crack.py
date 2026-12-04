#!/usr/bin/env python3
"""Frame cracks (appear on the 5th zoom-out): generates pixel-level crack masks + crack edges, growing over several stages.

Cracks run inward from the picture border (the visible edge of the world), thinning as they go; the starfield shows through them via a shader.
Output (one set per stage):
  FrameCrack_mask_<n>.png  white = inside the crack (used as a shader mask to show the starfield), transparent elsewhere
  FrameCrack_edge_<n>.png  1 px bright edge on both sides of the crack (Pale Star / Paper White), layered on top
Usage:
  python Tools/ArtPipeline/generators/frame_crack.py --out Assets/Art/VFX/FrameCrack --preview
  python Tools/ArtPipeline/generators/frame_crack.py --size 1920x1080 --stages 3 --seed 11
"""
import argparse
import math
import os
import random

from PIL import Image

PALE = (0xC9, 0xD6, 0xEA, 255)
WHITE = (0xF4, 0xF1, 0xE6, 255)
MASK = (255, 255, 255, 255)


def walk(rng, x, y, angle, length, step=6, wobble=0.3):
    pts = [(x, y)]
    cx, cy, t = float(x), float(y), 0.0
    while t < length:
        angle += rng.uniform(-wobble, wobble)
        cx += math.cos(angle) * step
        cy += math.sin(angle) * step
        pts.append((cx, cy))
        t += step
    return pts


def make_cracks(rng, w, h, n_roots):
    """Return the list of cracks: each is (polyline points, starting width, birth-stage fraction)."""
    cracks = []
    edges = ["top", "bottom", "left", "right", "corner"]
    for i in range(n_roots):
        e = edges[i % len(edges)] if i < len(edges) else rng.choice(edges)
        if e == "top":
            x, y, a = rng.uniform(0.15, 0.85) * w, 0, math.pi / 2
        elif e == "bottom":
            x, y, a = rng.uniform(0.15, 0.85) * w, h - 1, -math.pi / 2
        elif e == "left":
            x, y, a = 0, rng.uniform(0.2, 0.8) * h, 0.0
        elif e == "right":
            x, y, a = w - 1, rng.uniform(0.2, 0.8) * h, math.pi
        else:
            x, y = rng.choice([(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)])
            a = math.atan2(h / 2 - y, w / 2 - x)
        length = rng.uniform(0.28, 0.45) * min(w, h)
        main = walk(rng, x, y, a + rng.uniform(-0.3, 0.3), length)
        cracks.append((main, 5.0, 0.0))
        for _ in range(rng.randint(2, 4)):
            k = rng.randint(2, len(main) - 2)
            bx, by = main[k]
            ang = a + rng.choice([-1, 1]) * rng.uniform(0.5, 1.1)
            cracks.append((walk(rng, bx, by, ang, length * rng.uniform(0.25, 0.5), step=5), 3.0, k / len(main)))
    return cracks


def raster(cracks, w, h, progress):
    mask = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    edge = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    mp, ep = mask.load(), edge.load()
    inside = set()
    for pts, w0, born in cracks:
        if progress <= born:
            continue
        frac = min(1.0, (progress - born) / max(1e-6, 1.0 - born))
        n = max(2, int(len(pts) * frac))
        total = len(pts) - 1
        for i in range(n - 1):
            (x0, y0), (x1, y1) = pts[i], pts[i + 1]
            # Width tapers linearly from w0 at the root down to 1
            width = max(1, int(round(w0 * (1 - i / max(total, 1)) + 0.5)))
            seg = max(1, int(math.hypot(x1 - x0, y1 - y0)))
            for s in range(seg + 1):
                cx = x0 + (x1 - x0) * s / seg
                cy = y0 + (y1 - y0) * s / seg
                r = (width - 1) / 2
                for dy in range(-int(math.ceil(r)), int(math.ceil(r)) + 1):
                    for dx in range(-int(math.ceil(r)), int(math.ceil(r)) + 1):
                        px, py = int(round(cx + dx)), int(round(cy + dy))
                        if 0 <= px < w and 0 <= py < h:
                            inside.add((px, py))
    for (x, y) in inside:
        mp[x, y] = MASK
    # Bright edge: pixels just outside the crack; Paper White on the top/left side, Pale Star elsewhere (simulating light)
    for (x, y) in inside:
        for dx, dy, col in ((0, -1, WHITE), (-1, 0, WHITE), (0, 1, PALE), (1, 0, PALE)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < w and 0 <= ny < h and (nx, ny) not in inside and ep[nx, ny][3] == 0:
                ep[nx, ny] = col
    return mask, edge


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default="Assets/Art/VFX/FrameCrack")
    ap.add_argument("--size", default="1920x1080", help="Art pixels on one screen at the 1x level")
    ap.add_argument("--roots", type=int, default=6, help="Number of main cracks starting from the border")
    ap.add_argument("--stages", type=int, default=3, help="Number of growth stages (the last one is the full crack)")
    ap.add_argument("--seed", type=int, default=11)
    ap.add_argument("--preview", action="store_true", help="Also save a composited preview (dark blue background)")
    a = ap.parse_args()

    w, h = (int(v) for v in a.size.lower().split("x"))
    rng = random.Random(a.seed)
    cracks = make_cracks(rng, w, h, a.roots)
    os.makedirs(a.out, exist_ok=True)
    for n in range(a.stages):
        progress = (n + 1) / a.stages
        mask, edge = raster(cracks, w, h, progress)
        mask.save(os.path.join(a.out, f"FrameCrack_mask_{n}.png"))
        edge.save(os.path.join(a.out, f"FrameCrack_edge_{n}.png"))
        if a.preview:
            bg = Image.new("RGBA", (w, h), (0x14, 0x13, 0x2A, 255))
            stars = Image.new("RGBA", (w, h), (0x07, 0x06, 0x0D, 255))
            sp = stars.load()
            srng = random.Random(1)
            for _ in range(w * h // 300):
                sp[srng.randrange(w), srng.randrange(h)] = (0xC9, 0xD6, 0xEA, 255)
            bg.paste(stars, (0, 0), mask)
            bg.alpha_composite(edge)
            bg.save(os.path.join(a.out, f"FrameCrack_preview_{n}.png"))
    print(f"Generated crack masks and edges for {a.stages} stages → {a.out}")


if __name__ == "__main__":
    main()
