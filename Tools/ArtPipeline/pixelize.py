#!/usr/bin/env python3
"""Turn AI-generated "fake pixel art" back into real pixel art aligned to a grid and limited to a palette.

Examples:
  # Source is 1024x1024 and the target is a 32x32 sprite: take the most common color per cell, then map to the EMET 24 palette
  python Tools/ArtPipeline/pixelize.py in.png out.png --size 32x32

  # Mirror close-up at 96x128; all alpha beyond 2 semi-transparent levels is binarized
  python Tools/ArtPipeline/pixelize.py mirror_raw.png mirror_young.png --size 96x128

  # Already the right size, palette quantization only
  python Tools/ArtPipeline/pixelize.py tile.png tile_q.png --palette-only

Steps:
  1. Split the source into cells of the target size and take the most frequent color (mode) per cell; this handles noisy AI edges better than nearest neighbour.
  2. Cells with alpha below the threshold become fully transparent, the rest fully opaque (pixel art should have no semi-transparent fringes).
  3. Map each color to the nearest palette color (compared in a roughly perceptual weighted RGB space), without dithering.
The output PNG still needs pixel-by-pixel cleanup in Aseprite / LibreSprite; this step only makes it "fixable".
"""
import argparse
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
DEFAULT_PALETTE = os.path.join(HERE, "palettes", "emet24.hex")


def load_palette(path):
    cols = []
    with open(path, encoding="utf-8") as f:
        for line in f:
            line = line.strip().lstrip("#")
            if len(line) == 6:
                cols.append([int(line[i:i + 2], 16) for i in (0, 2, 4)])
    if not cols:
        sys.exit(f"Palette is empty: {path}")
    return np.array(cols, dtype=np.float32)


def cell_mode(img, w, h):
    """Split img into w×h cells and take the mode RGBA of each cell."""
    src = np.asarray(img.convert("RGBA"))
    H, W = src.shape[:2]
    out = np.zeros((h, w, 4), dtype=np.uint8)
    ys = np.linspace(0, H, h + 1).astype(int)
    xs = np.linspace(0, W, w + 1).astype(int)
    for j in range(h):
        for i in range(w):
            cell = src[ys[j]:ys[j + 1], xs[i]:xs[i + 1]].reshape(-1, 4)
            # Only look at the middle 60% of each cell, avoiding transition colors on cell borders in AI images
            n = len(cell)
            if n > 9:
                ch, cw = ys[j + 1] - ys[j], xs[i + 1] - xs[i]
                y0, y1 = int(ch * 0.2), max(int(ch * 0.8), int(ch * 0.2) + 1)
                x0, x1 = int(cw * 0.2), max(int(cw * 0.8), int(cw * 0.2) + 1)
                cell = src[ys[j] + y0:ys[j] + y1, xs[i] + x0:xs[i] + x1].reshape(-1, 4)
            # Coarsely quantize colors to 5 bits before counting, so noise doesn't make every color appear only once
            key = (cell >> 3).astype(np.int32)
            packed = (key[:, 0] << 15) | (key[:, 1] << 10) | (key[:, 2] << 5) | key[:, 3]
            vals, counts = np.unique(packed, return_counts=True)
            winner = vals[np.argmax(counts)]
            out[j, i] = cell[packed == winner].mean(axis=0).astype(np.uint8)
    return out


def quantize(rgba, palette, alpha_threshold):
    rgb = rgba[..., :3].astype(np.float32)
    weights = np.array([0.30, 0.59, 0.11], dtype=np.float32) ** 0.5
    d = (((rgb[..., None, :] - palette[None, None, :, :]) * weights) ** 2).sum(-1)
    idx = d.argmin(-1)
    out = np.zeros_like(rgba)
    out[..., :3] = palette[idx].astype(np.uint8)
    opaque = rgba[..., 3] >= alpha_threshold
    out[..., 3] = np.where(opaque, 255, 0)
    out[~opaque] = 0  # all transparent pixels become (0,0,0,0) to avoid colored edges after import
    return out


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("input")
    p.add_argument("output")
    p.add_argument("--size", help="Target size WxH, e.g. 32x32, 96x128, 320x180")
    p.add_argument("--palette", default=DEFAULT_PALETTE, help="Palette file with one hex color per line")
    p.add_argument("--alpha-threshold", type=int, default=128)
    p.add_argument("--palette-only", action="store_true", help="Quantize only, no resizing")
    p.add_argument("--preview", type=int, default=0, help="Also save a preview upscaled by an integer factor, e.g. 6")
    a = p.parse_args()

    img = Image.open(a.input)
    if a.palette_only:
        rgba = np.asarray(img.convert("RGBA"))
    else:
        if not a.size:
            sys.exit("--size WxH is required, or use --palette-only")
        w, h = (int(v) for v in a.size.lower().split("x"))
        rgba = cell_mode(img, w, h)

    out = quantize(rgba, load_palette(a.palette), a.alpha_threshold)
    res = Image.fromarray(out, "RGBA")
    res.save(a.output)
    print(f"Saved {a.output} ({res.width}×{res.height})")
    if a.preview > 1:
        root, ext = os.path.splitext(a.output)
        prev = res.resize((res.width * a.preview, res.height * a.preview), Image.NEAREST)
        prev.save(f"{root}_x{a.preview}{ext}")


if __name__ == "__main__":
    main()
