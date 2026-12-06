"""Cuts the rivers and streams the user painted on the terrain picture of layout 1R (third sketch, 2026-12-06).

usage: python make_sketch_masks_rivers.py <folder with user_sketch_rivers.png> <terrain picture the sketch was painted on>
Writes river.png and stream.png (1000 x 1500, white = painted) into the folder, next to the layers of the second
sketch, and prints where the painted white waterfall strips are.

The sketch is a 631 x 956 screenshot. Stretched to 994 x 1506 and moved 2 px left and 4 px up it matches the map
(found by fitting the unpainted pixels). Paint: dark blue = river, light blue = stream or pond, white = waterfall.
"""
import sys

import numpy as np
from PIL import Image, ImageFilter

W, H = 1000, 1500


def main():
    folder, terrain = sys.argv[1], sys.argv[2]
    sk = np.asarray(Image.open(f"{folder}/user_sketch_rivers.png").convert("RGB").resize((994, 1506), Image.Resampling.BICUBIC), dtype=np.float32)
    a = np.zeros((H, W, 3), np.float32)
    a[:, :992] = sk[4:1504, 2:994]
    ref = np.asarray(Image.open(terrain).convert("RGB"), dtype=np.float32)
    changed = np.abs(a - ref).sum(-1)

    def near(col, tol):
        return np.sqrt(((a - np.array(col, np.float32)) ** 2).sum(-1)) < tol

    def tidy(m, n):
        im = Image.fromarray(m.astype(np.uint8) * 255).filter(ImageFilter.MaxFilter(n)).filter(ImageFilter.MinFilter(n))
        return np.asarray(im.filter(ImageFilter.MedianFilter(3))) > 127

    river = tidy(near((0, 76, 228), 70), 5)
    stream = tidy(near((130, 212, 250), 30) & (changed > 45), 3) & ~river
    for name, m in (("river", river), ("stream", stream)):
        Image.fromarray(m.astype(np.uint8) * 255).convert("1").save(f"{folder}/{name}.png")
        print(f"{name:7s} {m.sum() * 4 / 1e6:.3f} km2")
    white = near((255, 255, 255), 40) & (changed > 120)
    ys, xs = np.nonzero(white)
    print("white paint (x, z):", sorted({(round(x / 25) * 50, round((H - y) / 25) * 50) for y, x in zip(ys, xs)}))


if __name__ == "__main__":
    main()
