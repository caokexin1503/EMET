#!/usr/bin/env python3
"""玻璃碎裂 6 帧序列 + 碎片精灵（像素级，帧间严格连续）。

阶段五结尾：主角走到玻璃前，每前进 1 个美术像素推进一帧（见 GlassWall.cs 的 crackFrames）。
所以第 k 帧必须包含第 k-1 帧的全部裂纹，只在外面继续生长；第 6 帧（index 5）碎开。

用法：
  python Tools/ArtPipeline/generators/glass_shatter.py --out Assets/Art/VFX/GlassShatter
  python Tools/ArtPipeline/generators/glass_shatter.py --seed 7 --size 64x96 --impact 6,58 --preview 6

输出：GlassCrack_00.png … GlassCrack_05.png、Shard_0.png … Shard_3.png、
      可选 *_preview.png（整数倍放大的横排预览）。
颜色取自 EMET 24：裂纹 Pale Star、高光 Paper White、阴影 Starlight。
"""
import argparse
import math
import os
import random

from PIL import Image

PALE = (0xC9, 0xD6, 0xEA, 255)
WHITE = (0xF4, 0xF1, 0xE6, 255)
SHADOW = (0x6F, 0x86, 0xB0, 255)
HOLE_EDGE = (0x3E, 0x4A, 0x72, 255)


def line_points(x0, y0, x1, y1):
    """Bresenham，返回整数像素点列表。"""
    pts = []
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        pts.append((x0, y0))
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy
    return pts


def jagged_path(rng, x, y, angle, length, step=4, wobble=0.35):
    """从 (x,y) 沿 angle 生长一条折线裂纹，返回按生长顺序排列的像素点。"""
    pts = [(x, y)]
    cx, cy = float(x), float(y)
    travelled = 0.0
    while travelled < length:
        angle += rng.uniform(-wobble, wobble)
        nx, ny = cx + math.cos(angle) * step, cy + math.sin(angle) * step
        seg = line_points(int(round(cx)), int(round(cy)), int(round(nx)), int(round(ny)))
        pts.extend(seg[1:])
        cx, cy = nx, ny
        travelled += step
    return pts


def build(size, impact, seed, n_rays):
    rng = random.Random(seed)
    w, h = size
    ix, iy = impact
    max_len = math.hypot(w, h)

    # 主裂纹：从撞击点放射。主角从左边撞上来，所以偏向右半平面。
    rays = []
    for i in range(n_rays):
        base = -math.pi / 2 + math.pi * (i + rng.uniform(0.15, 0.85)) / n_rays
        rays.append(jagged_path(rng, ix, iy, base, max_len * rng.uniform(0.7, 1.0)))
    # 少量向左后方的短裂纹
    for _ in range(2):
        rays.append(jagged_path(rng, ix, iy, math.pi + rng.uniform(-0.6, 0.6), rng.uniform(4, 9)))

    # 分叉：挂在主裂纹中段，按出生位置决定出现的帧
    branches = []
    for r in rays[:n_rays]:
        for _ in range(rng.randint(1, 2)):
            k = rng.randint(len(r) // 4, max(len(r) // 4 + 1, int(len(r) * 0.7)))
            bx, by = r[min(k, len(r) - 1)]
            ang = math.atan2(by - iy, bx - ix) + rng.choice([-1, 1]) * rng.uniform(0.5, 1.0)
            branches.append((k / max(len(r), 1), jagged_path(rng, bx, by, ang, rng.uniform(6, 18), step=3)))

    # 环形裂纹：两圈，按半径决定出现的帧
    rings = []
    for radius in (rng.uniform(9, 12), rng.uniform(18, 24)):
        pts = []
        steps = 48
        prev = None
        for s in range(steps + 1):
            a = -math.pi / 2 + math.pi * s / steps
            rr = radius * rng.uniform(0.9, 1.1)
            p = (int(round(ix + math.cos(a) * rr)), int(round(iy + math.sin(a) * rr)))
            if prev:
                pts.extend(line_points(*prev, *p)[1:])
            prev = p
        rings.append((radius, pts))
    return rays, branches, rings, rng


def render(size, impact, rays, branches, rings, rng, frames=6):
    w, h = size
    ix, iy = impact
    out = []
    # 每帧主裂纹可见比例：前 5 帧逐步生长，第 6 帧碎开
    grow = [0.10, 0.25, 0.45, 0.70, 1.00]
    for f in range(frames):
        img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        px = img.load()

        def put(p, c):
            x, y = p
            if 0 <= x < w and 0 <= y < h:
                px[x, y] = c

        g = grow[min(f, len(grow) - 1)]
        for r in rays:
            n = max(1, int(len(r) * g))
            for i, p in enumerate(r[:n]):
                put(p, PALE)
                # 裂纹右下侧 1 px 阴影，让线有厚度
                if i % 2 == 0:
                    put((p[0] + 1, p[1] + 1), SHADOW)
        for born, b in branches:
            if g > born:
                n = max(1, int(len(b) * min(1.0, (g - born) / 0.3)))
                for p in b[:n]:
                    put(p, PALE)
        for radius, ring in rings:
            # 半径小的环在第 3 帧出现，大的在第 4 帧
            show_from = 2 if radius < 15 else 3
            if f >= show_from:
                for p in ring:
                    put(p, PALE)
        # 撞击点高光：随帧变大
        rad = 1 + min(f, 4) // 2
        for dy in range(-rad, rad + 1):
            for dx in range(-rad, rad + 1):
                if abs(dx) + abs(dy) <= rad:
                    put((ix + dx, iy + dy), WHITE)

        if f == frames - 1:
            # 碎开：撞击点周围一块区域变成洞（透明），洞边一圈暗色；碎片由粒子接手
            hole_r = 13
            # 洞的轮廓：按角度变化的半径（平滑的锯齿边），不是逐像素随机
            lobes = [(rng.uniform(1.5, 3.5), rng.randint(3, 7), rng.uniform(0, math.tau)) for _ in range(3)]
            for y in range(h):
                for x in range(w):
                    ang = math.atan2(y - iy, x - ix)
                    rr = hole_r + sum(amp * math.sin(k * ang + ph) for amp, k, ph in lobes)
                    d = math.hypot(x - ix, y - iy) * hole_r / max(rr, 4)
                    if d < hole_r:
                        px[x, y] = (0, 0, 0, 0)
                    elif d < hole_r + 1.5 and px[x, y][3] == 0:
                        px[x, y] = HOLE_EDGE
        out.append(img)
    return out


def shards(seed):
    rng = random.Random(seed + 99)
    res = []
    for size in (4, 4, 6, 6):
        img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
        px = img.load()
        # 随机三角形碎片
        a = (rng.randint(0, size - 1), 0)
        b = (size - 1, rng.randint(0, size - 1))
        c = (rng.randint(0, size // 2), size - 1)
        for y in range(size):
            for x in range(size):
                def side(p, q, r):
                    return (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])
                s1, s2, s3 = side(a, b, (x, y)), side(b, c, (x, y)), side(c, a, (x, y))
                if (s1 >= 0 and s2 >= 0 and s3 >= 0) or (s1 <= 0 and s2 <= 0 and s3 <= 0):
                    px[x, y] = SHADOW
        for p in line_points(*a, *b):
            px[p] = PALE
        px[a] = WHITE
        res.append(img)
    return res


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default="Assets/Art/VFX/GlassShatter")
    ap.add_argument("--size", default="64x96", help="裂纹画布 WxH（美术像素），覆盖玻璃上主角撞击的那一块")
    ap.add_argument("--impact", default="6,58", help="撞击点 x,y（左上为原点；默认在左缘、约主角胸口高度）")
    ap.add_argument("--rays", type=int, default=7)
    ap.add_argument("--seed", type=int, default=5)
    ap.add_argument("--preview", type=int, default=0, help="另存横排预览，放大倍数")
    a = ap.parse_args()

    size = tuple(int(v) for v in a.size.lower().split("x"))
    impact = tuple(int(v) for v in a.impact.split(","))
    os.makedirs(a.out, exist_ok=True)
    rays, branches, rings, rng = build(size, impact, a.seed, a.rays)
    frames = render(size, impact, rays, branches, rings, rng)
    for i, im in enumerate(frames):
        im.save(os.path.join(a.out, f"GlassCrack_{i:02d}.png"))
    for i, im in enumerate(shards(a.seed)):
        im.save(os.path.join(a.out, f"Shard_{i}.png"))
    if a.preview > 1:
        w, h = size
        sheet = Image.new("RGBA", (w * len(frames) + 2 * (len(frames) - 1), h), (0x14, 0x13, 0x2A, 255))
        for i, im in enumerate(frames):
            sheet.alpha_composite(im, (i * (w + 2), 0))
        sheet = sheet.resize((sheet.width * a.preview, sheet.height * a.preview), Image.NEAREST)
        sheet.save(os.path.join(a.out, "GlassCrack_preview.png"))
    print(f"已生成 {len(frames)} 帧裂纹 + 4 个碎片 → {a.out}")


if __name__ == "__main__":
    main()
