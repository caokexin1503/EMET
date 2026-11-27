#!/usr/bin/env python3
"""把 AI 生成的“假像素图”还原成真正对齐网格、限定调色板的像素图。

用法示例：
  # 生成图是 1024x1024、目标是 32x32 小人：按格子取众数色，再映射到 EMET 24 色
  python Tools/ArtPipeline/pixelize.py in.png out.png --size 32x32

  # 镜子特写 96x128，保留 2 级半透明以外的 alpha 全部二值化
  python Tools/ArtPipeline/pixelize.py mirror_raw.png mirror_young.png --size 96x128

  # 已经是正确尺寸、只做调色板量化
  python Tools/ArtPipeline/pixelize.py tile.png tile_q.png --palette-only

步骤：
  1. 按目标尺寸把原图切成格子，每格取出现最多的颜色（mode），比最近邻更抗 AI 的杂色边缘。
  2. alpha 低于阈值的格子变成完全透明，其余完全不透明（像素画不要半透明杂边）。
  3. 每个颜色映射到调色板里最近的颜色（在近似感知的加权 RGB 空间里比较），不做抖动。
输出的 PNG 仍需在 Aseprite / LibreSprite 里逐像素修边，这一步只负责把它变成“可修”的状态。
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
        sys.exit(f"调色板为空：{path}")
    return np.array(cols, dtype=np.float32)


def cell_mode(img, w, h):
    """把 img 切成 w×h 个格子，每格取众数 RGBA。"""
    src = np.asarray(img.convert("RGBA"))
    H, W = src.shape[:2]
    out = np.zeros((h, w, 4), dtype=np.uint8)
    ys = np.linspace(0, H, h + 1).astype(int)
    xs = np.linspace(0, W, w + 1).astype(int)
    for j in range(h):
        for i in range(w):
            cell = src[ys[j]:ys[j + 1], xs[i]:xs[i + 1]].reshape(-1, 4)
            # 只看格子中间 60%，避开 AI 图里格子边界上的过渡色
            n = len(cell)
            if n > 9:
                ch, cw = ys[j + 1] - ys[j], xs[i + 1] - xs[i]
                y0, y1 = int(ch * 0.2), max(int(ch * 0.8), int(ch * 0.2) + 1)
                x0, x1 = int(cw * 0.2), max(int(cw * 0.8), int(cw * 0.2) + 1)
                cell = src[ys[j] + y0:ys[j] + y1, xs[i] + x0:xs[i] + x1].reshape(-1, 4)
            # 颜色先粗量化到 5 bit 再统计，避免噪点让每个颜色都只出现一次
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
    out[~opaque] = 0  # 透明像素统一为 (0,0,0,0)，避免导入后边缘出色
    return out


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("input")
    p.add_argument("output")
    p.add_argument("--size", help="目标尺寸 WxH，例如 32x32、96x128、320x180")
    p.add_argument("--palette", default=DEFAULT_PALETTE, help="每行一个 hex 色的调色板文件")
    p.add_argument("--alpha-threshold", type=int, default=128)
    p.add_argument("--palette-only", action="store_true", help="不缩放，只量化")
    p.add_argument("--preview", type=int, default=0, help="另存一张按整数倍放大的预览图，例如 6")
    a = p.parse_args()

    img = Image.open(a.input)
    if a.palette_only:
        rgba = np.asarray(img.convert("RGBA"))
    else:
        if not a.size:
            sys.exit("需要 --size WxH，或使用 --palette-only")
        w, h = (int(v) for v in a.size.lower().split("x"))
        rgba = cell_mode(img, w, h)

    out = quantize(rgba, load_palette(a.palette), a.alpha_threshold)
    res = Image.fromarray(out, "RGBA")
    res.save(a.output)
    print(f"已保存 {a.output}（{res.width}×{res.height}）")
    if a.preview > 1:
        root, ext = os.path.splitext(a.output)
        prev = res.resize((res.width * a.preview, res.height * a.preview), Image.NEAREST)
        prev.save(f"{root}_x{a.preview}{ext}")


if __name__ == "__main__":
    main()
