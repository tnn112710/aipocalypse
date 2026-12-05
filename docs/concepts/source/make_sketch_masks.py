"""Cuts the layers the user painted on a map screenshot out of it, as masks for world_map_options.py.

usage: python make_sketch_masks.py <folder with user_sketch.png>
Writes mountain / water / lake / island / erase / oasis .png (1000 x 1500, white = painted) next to the sketch and
prints the portal dots and the tower star in world metres.

The sketch of 2026-12-06 is a 564 x 835 screenshot of layout 1. SCALE and OFFSET place it on the 2 x 3 km map; they
were found by matching the unpainted pixels against the rendered map (best fit: 0.2805 px per metre, 4 px, 10 px).
Paint colours: grey = mountains, light blue = streams and ponds, cyan = more lake, dark green in the lake = island,
dark green elsewhere and light green outside the Desert = water painted out, light green in the Desert = oasis,
bright green dots = portals, yellow star = tower.
"""
import sys

import numpy as np
from PIL import Image, ImageFilter

SCALE, OX, OY = 0.2805, 4.0, 10.0
W, H = 1000, 1500


def main():
    folder = sys.argv[1]
    sk = np.asarray(Image.open(f"{folder}/user_sketch.png").convert("RGB")).astype(np.float32)
    h, w, _ = sk.shape
    yy, xx = np.mgrid[0:h, 0:w]
    wx, wz = (xx - OX) / SCALE, 3000 - (yy + OY) / SCALE

    def near(col, tol):
        return np.sqrt(((sk - np.array(col, np.float32)) ** 2).sum(-1)) < tol

    def to_world(m, blur=1.6, median=0, grow=0):
        img = Image.fromarray(m.astype(np.uint8) * 255)
        if median:
            img = img.filter(ImageFilter.MedianFilter(median))
        big = img.transform((W, H), Image.Transform.AFFINE, (2 * SCALE, 0, SCALE + OX, 0, 2 * SCALE, SCALE - OY), Image.Resampling.BICUBIC)
        big = big.filter(ImageFilter.GaussianBlur(blur))
        if grow:
            big = big.filter(ImageFilter.MaxFilter(grow))
        return np.asarray(big) > 127

    green, lush = near((12, 127, 87), 32), near((164, 228, 62), 40)
    star = near((234, 220, 58), 70)
    in_lake = (wx > 880) & (wx < 1130) & (wz > 450) & (wz < 1100)
    in_desert = (wx > 1380) & (wz > 1500) & (wz < 2200)
    island = to_world((green | star) & in_lake)
    island = np.asarray(Image.fromarray(island.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(21)).filter(ImageFilter.MinFilter(21))) > 127
    layers = dict(
        mountain=to_world(near((88, 89, 91), 9), median=5),
        water=to_world(near((130, 215, 253), 32)),
        lake=to_world(near((17, 171, 202), 36)),
        island=island,
        erase=to_world((green & ~in_lake) | (lush & ~in_desert), median=5, grow=5),
        oasis=to_world(lush & in_desert),
    )
    layers["erase"] &= ~layers["water"]
    for name, m in layers.items():
        Image.fromarray(m.astype(np.uint8) * 255).convert("1").save(f"{folder}/{name}.png")
        print(f"{name:9s} {m.sum() * 4 / 1e6:.3f} km2")

    def blobs(m, label):
        seen, out = np.zeros_like(m), []
        for y0, x0 in zip(*np.nonzero(m)):
            if seen[y0, x0]:
                continue
            stack, pts = [(y0, x0)], []
            seen[y0, x0] = True
            while stack:
                y, x = stack.pop()
                pts.append((y, x))
                for ny, nx in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
                    if 0 <= ny < h and 0 <= nx < w and m[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        stack.append((ny, nx))
            if len(pts) >= 12:
                out.append((round(float(np.mean([wx[p] for p in pts]))), round(float(np.mean([wz[p] for p in pts])))))
        print(label, out)

    blobs(near((52, 228, 53), 45), "portal dots:")
    blobs(star & in_lake, "tower star:")
    blobs(lush & in_desert, "oases:")


if __name__ == "__main__":
    main()
