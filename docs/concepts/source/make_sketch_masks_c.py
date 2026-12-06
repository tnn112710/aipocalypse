"""Cuts the layers of the second painted sketch (2026-12-06, on the terrain picture of layout 1R) into masks.

usage: python make_sketch_masks_c.py <new folder with user_sketch.png> <folder of the first sketch's masks>
Writes mountain / water / pond / lake / island / erase / oasis / meadow .png (1000 x 1500, white = painted) into the new
folder: the first sketch's layers with this sketch's paint added, so world_map_options.py reads one folder.
pond.png is this sketch's water alone: it cuts into the border rock, so a pond can sit under a waterfall.

The sketch is a 633 x 954 screenshot of world-map-layout-1R-terrain.jpg. Stretched to 996 x 1504 and moved up 2 px
it matches the 1000 x 1500 map (found by fitting the unpainted pixels). Paint colours, all flat:
grey (128 and 88) = mountains, light blue = ponds, lakes and streams, yellow = the home meadow,
dark green = the island (it replaces the old one), red = the waterfall numbers and the home mark (not a layer).
"""
import sys

import numpy as np
from PIL import Image, ImageFilter

W, H = 1000, 1500


def main():
    new, old = sys.argv[1], sys.argv[2]
    sk = Image.open(f"{new}/user_sketch.png").convert("RGB").resize((996, 1504), Image.Resampling.BICUBIC)
    a = np.zeros((H, W, 3), np.float32)
    a[:, :996] = np.asarray(sk, dtype=np.float32)[2:1502]
    grey_img = Image.fromarray(a.mean(-1).astype(np.uint8))
    flat = (np.asarray(grey_img.filter(ImageFilter.MaxFilter(5)), dtype=np.int16) - np.asarray(grey_img.filter(ImageFilter.MinFilter(5)), dtype=np.int16)) < 10

    def near(col, tol):
        return np.sqrt(((a - np.array(col, np.float32)) ** 2).sum(-1)) < tol

    def img(m):
        return Image.fromarray(m.astype(np.uint8) * 255)

    def close(m, n):
        return np.asarray(img(m).filter(ImageFilter.MaxFilter(n)).filter(ImageFilter.MinFilter(n))) > 127

    def clean(m, n=5):
        return np.asarray(img(m).filter(ImageFilter.MedianFilter(n))) > 127

    def small(m, least):
        # the parts of m that are specks: connected pieces of fewer than `least` pixels
        seen, out = np.zeros_like(m), np.zeros_like(m)
        for y0, x0 in zip(*np.nonzero(m)):
            if seen[y0, x0]:
                continue
            stack, pts = [(y0, x0)], []
            seen[y0, x0] = True
            while stack:
                y, x = stack.pop()
                pts.append((y, x))
                for ny, nx in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
                    if 0 <= ny < H and 0 <= nx < W and m[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        stack.append((ny, nx))
            if len(pts) < least:
                ys, xs = np.array(pts).T
                out[ys, xs] = True
        return out

    prev = {k: np.asarray(Image.open(f"{old}/{k}.png").convert("L")) > 127 for k in ("mountain", "water", "lake", "island", "erase", "oasis")}
    yy, xx = np.mgrid[0:H, 0:W]
    in_lake = (xx > 380) & (xx < 640) & (yy > 820) & (yy < 1420)

    red = near((228, 24, 24), 70)
    grey = clean(((near((128, 128, 128), 12) | near((88, 88, 88), 12)) & flat) | (close(near((128, 128, 128), 12) | near((88, 88, 88), 12), 9) & red))
    blue = clean(near((130, 212, 250), 34) & flat, 3)
    yellow = near((250, 228, 0), 60)
    green = clean(near((0, 130, 84), 34) & flat)

    blue &= ~small(blue, 60)
    meadow = close(clean(yellow | (close(yellow, 25) & (red | blue))), 31) & ~grey
    layers = dict(
        mountain=(prev["mountain"] | close(grey, 7)) & ~blue,
        water=(prev["water"] & ~clean(yellow, 3) & ~close(grey, 7)) | (blue & ~in_lake),
        pond=blue & ~in_lake,
        lake=prev["lake"] | (blue & in_lake),
        island=close(green & in_lake, 9),
        erase=(prev["erase"] | (clean(yellow, 3) & in_lake)) & ~blue,
        oasis=prev["oasis"],
        meadow=meadow,
    )
    layers["water"] &= ~small(layers["water"], 40)
    for name, m in layers.items():
        img(m).convert("1").save(f"{new}/{name}.png")
        print(f"{name:9s} {m.sum() * 4 / 1e6:.3f} km2")

    def blobs(m, label, least):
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
                    if 0 <= ny < H and 0 <= nx < W and m[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        stack.append((ny, nx))
            if len(pts) >= least:
                ys, xs = np.array(pts).T
                out.append((round(float(xs.mean()) * 2), round(3000 - float(ys.mean()) * 2), len(pts) * 4))
        print(label, out)

    blobs(blue & ~in_lake, "painted water (x, z, m2):", 150)
    blobs(red, "red marks (x, z, m2):", 40)
    blobs(layers["island"], "island:", 500)


if __name__ == "__main__":
    main()
