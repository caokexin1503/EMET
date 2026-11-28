#!/usr/bin/env python3
"""画框裂缝（第 5 次拉远时出现）：生成像素级裂缝遮罩 + 裂缝边缘，可分几个阶段逐步生长。

裂缝从画面边框（世界的可见边缘）向内延伸，越往里越细；裂缝内部由 shader 透出星空。
输出（每个阶段一组）：
  FrameCrack_mask_<n>.png  白色 = 裂缝内部（给 shader 当遮罩，显示星空），其余透明
  FrameCrack_edge_<n>.png  裂缝两侧 1 px 的亮边（Pale Star / Paper White），叠在最上层
用法：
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
    """返回裂缝列表：每条是 (折线点, 起始宽度, 出生阶段比例)。"""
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
            # 宽度从根部 w0 线性收细到 1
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
    # 亮边：裂缝外侧紧邻的像素；上/左侧用 Paper White，其余用 Pale Star（模拟受光）
    for (x, y) in inside:
        for dx, dy, col in ((0, -1, WHITE), (-1, 0, WHITE), (0, 1, PALE), (1, 0, PALE)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < w and 0 <= ny < h and (nx, ny) not in inside and ep[nx, ny][3] == 0:
                ep[nx, ny] = col
    return mask, edge


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default="Assets/Art/VFX/FrameCrack")
    ap.add_argument("--size", default="1920x1080", help="1x 档时一屏的美术像素")
    ap.add_argument("--roots", type=int, default=6, help="从边框开始的主裂缝数量")
    ap.add_argument("--stages", type=int, default=3, help="生长阶段数（最后一张是完整裂缝）")
    ap.add_argument("--seed", type=int, default=11)
    ap.add_argument("--preview", action="store_true", help="另存一张合成预览（深蓝底）")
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
    print(f"已生成 {a.stages} 个阶段的裂缝遮罩与亮边 → {a.out}")


if __name__ == "__main__":
    main()
