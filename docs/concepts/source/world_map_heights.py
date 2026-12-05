"""Draft terrain heights for layout 1R: a height map with contour lines and side views of four routes.

usage: python world_map_heights.py <out folder> [layout id]
Needs numpy and Pillow. Reads the layout through world_map_options.py (same regions, water and paths), so the two
always match. Heights are metres above the Great Lake. Every number that shapes a region is in REL below.

How the height is made: each region has a floor (its water level), a rise away from water, and its own relief.
Regions blend over about 50 m, so a big difference in floor becomes a scarp; along the footpaths they blend over
about 250 m, so every road is a ramp. Streams sit at the lower region's level. Mountains rise from the land next to them.
"""
import math
import os
import sys
from collections import deque

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

import world_map_options as G
from world_map_options import COL, H, H_M, KI, PX, REG, W, W_M, X, Z, cell, fbm, smooth, to_px

# kind: (floor, rise away from water, relief height, what the relief is)
REL = {
    "home": (3, 5, 7, "gentle rolls, the house on a knoll"),
    "mush": (6, 8, 17, "round hills and hollows"),
    "dark": (14, 14, 22, "gullies between steep banks"),
    "swamp": (1, 2.5, 1.5, "flat basin, the lowest land"),
    "grass": (9, 10, 27, "big rolling hills"),
    "jungle": (5, 10, 16, "terraces stepping up to the ridge"),
    "rhills": (45, 14, 33, "small mounts, tors, rocky paths"),
    "high": (95, 10, 12, "plateau above a scarp, a few tors"),
    "frozen": (135, 22, 48, "a glacier valley under the peaks"),
    "desert": (26, 6, 5, "dunes, mesas, oases in hollows"),
    "lava": (80, 18, 16, "a volcano cone with a crater"),
}
VOLCANO, PEAK, CRAG = 115, 55, 44
# deepest water of each kind, in metres. The bed never drops faster than about 30 degrees, so a narrow body stays shallower.
DEPTH = {"lake": 18, "pond": 12, "river": 8, "stream": 1.2}
WADE = 1.3    # the player wades up to this depth; deeper, the player walks on the bed under water
SEA = [(0, (190, 230, 240)), (.5, (150, 212, 234)), (1.3, (112, 188, 226)), (3, (78, 150, 212)), (6, (54, 114, 188)),
       (12, (38, 80, 150)), (20, (22, 46, 100))]
LIMIT = 40    # steepest slope counted as walkable, in degrees (the player and the enemies stop at 45)
FOOT = 14     # the land rises this much against the ridge and the border mountains
RAMP = [(0, (118, 168, 108)), (5, (150, 190, 120)), (12, (184, 208, 134)), (22, (216, 222, 150)), (35, (238, 228, 160)),
        (55, (234, 204, 138)), (80, (218, 176, 118)), (110, (198, 150, 106)), (150, (174, 130, 104)),
        (200, (158, 136, 126)), (260, (192, 186, 182)), (330, (236, 236, 236)), (460, (255, 255, 255))]
WATER = (86, 150, 204)
FONT = "C:/Windows/Fonts/"


def font(size, bold=False):
    return ImageFont.truetype(FONT + ("seguisb.ttf" if bold else "segoeui.ttf"), size)


def dist(mask, limit, f=2):
    """Distance in metres to the nearest True pixel, capped at `limit` (octagon steps on a 1/f grid)."""
    m = mask.reshape(H // f, f, W // f, f).any(axis=(1, 3))
    d = np.zeros(m.shape, dtype=np.float32)
    for i in range(int(limit / (PX * f))):
        d += ~m
        h = m.copy()
        h[:, 1:] |= m[:, :-1]
        h[:, :-1] |= m[:, 1:]
        if i % 2:
            v = h.copy()
            v[1:] |= h[:-1]
            v[:-1] |= h[1:]
            m = v
        else:
            v = m.copy()
            v[1:] |= m[:-1]
            v[:-1] |= m[1:]
            m = h | v
    big = Image.fromarray(d * PX * f).resize((W, H), Image.Resampling.BILINEAR)
    return np.asarray(big, dtype=np.float32)


def norm(a):
    lo, hi = np.percentile(a, 2), np.percentile(a, 98)
    return np.clip((a - lo) / (hi - lo), 0, 1)


def deepest(mask):
    d = dist(~mask, 400, 4)
    k = np.unravel_index(int(np.where(mask, d, -1).argmax()), d.shape)
    return float(X[k]), float(Z[k]), float(d[k])


def heights(opt):
    ly = opt["_layers"]
    kind, lake, isl = ly["kind"], ly["great"], ly["isl"]
    s = opt["seed"] + 900
    wet = ly["water"] | ly["flow"]
    dw = np.where(wet, 0, smooth(dist(wet, 300), 3)).astype(np.float32)
    lf = 1 - np.exp(-smooth(dist(lake, 700, 4), 8) / 220)
    dp = smooth(dist(ly["path"], 160), 3)
    mt = (kind == KI["range"]) | (kind == KI["border"])
    dmt = dist(mt, 320)
    foot = np.exp(-smooth(dmt, 4) / 90)
    masks = {k: kind == KI[k] for k in REL}

    ridged = lambda c, sd, o=3: norm(1 - np.abs(2 * fbm(c, sd, o) - 1))
    rel = {
        "home": norm(fbm(190, s + 1, 2)),
        "mush": norm(fbm(150, s + 2, 2)) ** 1.2,
        "dark": norm(np.abs(2 * fbm(170, s + 3, 3) - 1)) ** .8,
        "swamp": norm(fbm(60, s + 4, 2)),
        "grass": np.clip((norm(fbm(280, s + 5, 2)) - .25) / .5, 0, 1) ** 1.3,
        "jungle": norm(fbm(150, s + 6, 3)),
        "rhills": ridged(125, s + 7) * .7 + norm(fbm(45, s + 8, 2)) * .3,
        "high": norm(fbm(210, s + 9, 2)) * .6 + np.clip((norm(fbm(75, s + 10, 2)) - .84) / .12, 0, 1) * 1.3,
        "frozen": ridged(250, s + 11, 3) ** 1.3,
        "desert": .5 + .5 * np.sin((X * .6 + Z * .28 + 90 * fbm(260, s + 12, 2)) / 21)
                  + 4 * np.clip((norm(fbm(150, s + 13, 2)) - .68) / .08, 0, 1),
        "lava": ridged(130, s + 14),
    }
    extra = {k: 0 for k in REL}
    spots = {}
    vx, vz, vr = deepest(masks["lava"])
    dv = np.hypot(X - vx, Z - vz)
    cone = np.clip(1 - dv / max(vr * 1.3, 240), 0, 1) ** 1.2
    extra["lava"] = VOLCANO * cone - 55 * np.exp(-(dv / 38) ** 2)
    spots["Volcano crater"] = (vx, vz)
    fx, fz, _ = deepest(masks["frozen"])
    extra["frozen"] = PEAK * np.exp(-(np.hypot(X - fx, Z - fz) / 130) ** 2)
    hx, hz = opt["icons"]["home"]
    extra["home"] = 6 * np.exp(-(np.hypot(X - hx, Z - hz) / 55) ** 2)
    oasis = os.path.join(os.path.dirname(os.path.abspath(__file__)), opt.get("sketch", ""), "oasis.png")
    if opt.get("sketch") and os.path.exists(oasis):
        extra["desert"] = -4 * smooth(np.asarray(Image.open(oasis).convert("L"), dtype=np.float32) / 255, 6)

    bank, bank2 = 1 - np.exp(-dw / 80), 1 - np.exp(-dw / 28)
    low = np.exp(-dw / 45)

    def blend(factor, relief, bias):
        num = np.zeros((H, W), dtype=np.float64)
        den = np.full((H, W), 1e-30, dtype=np.float64)
        cover = np.zeros((H, W), dtype=np.float32)
        for k, (floor, rise, amp, _) in REL.items():
            w = np.clip(smooth(masks[k].astype(np.float32), factor), 0, 1)
            w = np.where(w < .03, 0, w)
            cover += w
            if bias:        # at the water the lower region wins, so a border stream runs at the foot of the higher one
                w = w * np.exp(-floor * low.astype(np.float64) / 12)
            t = floor * lf + rise * bank + (amp * rel[k] * relief + extra[k] + (FOOT + .3 * amp) * foot) * bank2
            if k == "jungle":
                t = t * .65 + np.round(t / 6) * 6 * .35
            num += w * t
            den += w
        return (num / den).astype(np.float32), cover

    h, cover = blend(10, 1.0, True)
    ramp, _ = blend(64, .45, False)
    a = np.exp(-dp / 30) * ~wet
    h = h * (1 - a) + smooth(ramp, 6) * a
    h[cover < 1e-3] = 0
    # the middle of a pond is far from any region: take its level from further away, then make each pond level
    thin = wet & (cover < .2)
    for factor in (40, 120):
        fill, cov = blend(factor, 1.0, True)
        take = thin & (cov > .02)
        h[take] = fill[take]
        thin &= ~take
    im = Image.fromarray(wet.astype(np.uint8) * 255)
    for _ in range(8):
        im = im.filter(ImageFilter.MinFilter(3))
    still = G.grow(np.asarray(im) > 127, 19) & wet & ~G.grow(lake, 25)
    for rows, cols in bodies(still):
        m4 = np.zeros((H // 4, W // 4), dtype=bool)
        m4[rows // 4, cols // 4] = True
        body = m4.repeat(4, 0).repeat(4, 1) & still
        if body.any():
            h[body] = np.percentile(h[body], 25)

    # grade every footpath like a built track: averaged over about 80 m, level across a bridge, cut into the slope
    fimg, mimg = Image.new("F", (W, H), 0.0), Image.new("L", (W, H), 0)
    df_, dm_ = ImageDraw.Draw(fimg), ImageDraw.Draw(mimg)
    prof, ends = {}, {}
    for key, dense in opt["_paths"].items():
        xs, zs, ds = trace([tuple(q) for q in dense])
        _, hs, _, ws = sample(h, kind, wet, [tuple(q) for q in dense])
        if ws.any() and not ws.all():
            hs = np.interp(ds, ds[~ws], hs[~ws])
        for _ in range(3):
            hs = np.convolve(np.pad(hs, 20, mode="edge"), np.ones(41) / 41, mode="valid")
        prof[key] = (xs, zs, ds, hs)
        ends.setdefault(key[0], []).append(hs[0])
        ends.setdefault(key[1], []).append(hs[-1])
    for (na, nb), (xs, zs, ds, hs) in prof.items():
        # roads that meet at a fork meet at one height
        hs = hs + (np.mean(ends[na]) - hs[0]) * np.clip(1 - ds / 90, 0, 1) + (np.mean(ends[nb]) - hs[-1]) * np.clip(1 - (ds[-1] - ds) / 90, 0, 1)
        for i in range(0, len(xs) - 2, 2):
            seg = [to_px(xs[i], zs[i]), to_px(xs[i + 2], zs[i + 2])]
            df_.line(seg, fill=float(hs[i + 1]), width=5)
            dm_.line(seg, fill=255, width=5)
    m = smooth(np.asarray(mimg, dtype=np.float32) / 255, 5)
    road = smooth(np.asarray(fimg, dtype=np.float32), 5) / np.maximum(m, 1e-3)
    a = np.clip(1.6 * np.exp(-dp / 16), 0, 1) * (m > .02) * ~wet
    h = h * (1 - a) + road * a
    land = np.isin(kind, [KI[k] for k in REL])
    h[land] = np.maximum(h[land], .5)

    # the tower island: a low shore rising to a crag under the tower
    tx, tz = opt.get("tower", opt["island"][:2])
    di = dist(~isl, 80)
    h[isl] = (1.5 + np.minimum(di, 30) * .3 + CRAG * np.exp(-(np.hypot(X - tx, Z - tz) / 100) ** 2) + 5 * norm(fbm(60, s + 20, 2)))[isl]
    spots["Tower"] = (tx, tz)

    # ridge and border mountains rise from the land beside them
    walk = (land | isl | wet) & ~mt
    base = np.where(walk, h, 0)
    near = np.zeros((H, W), dtype=np.float32)
    done = np.zeros((H, W), dtype=bool)
    for factor in (12, 40, 120, 400):
        wsum = smooth(walk.astype(np.float32), factor)
        fill = smooth(base, factor) / np.maximum(wsum, 1e-6)
        take = ~done & (wsum > .03)
        near[take] = fill[take]
        done |= take
    dm = dist(~mt, 240)
    wall = near + 10 + .85 * dm * (.7 + .6 * norm(fbm(160, s + 21, 2))) + 45 * ridged(90, s + 22) * (1 - np.exp(-dm / 40))
    h[mt] = wall[mt]
    h[lake] = 0
    return h.astype(np.float32), dict(spots=spots, peak=(fx, fz), land=land, mt=mt, wet=wet, dmt=dmt)


def bodies(mask, f=4):
    """Connected patches of a mask, found on a 1/f grid: one (rows, columns) pair of full-size pixel indices per patch."""
    m = mask.reshape(H // f, f, W // f, f).any(axis=(1, 3))
    ww = m.shape[1]
    flat = m.ravel().tolist()
    seen, out = [False] * len(flat), []
    for start in np.flatnonzero(m.ravel()).tolist():
        if seen[start]:
            continue
        seen[start] = True
        q, cells = deque([start]), []
        while q:
            i = q.popleft()
            cells.append(i)
            c = i % ww
            for j in (i - ww, i + ww, i - 1 if c else -1, i + 1 if c < ww - 1 else -1):
                if 0 <= j < len(flat) and flat[j] and not seen[j]:
                    seen[j] = True
                    q.append(j)
        cells = np.array(cells)
        out.append(((cells // ww) * f + f // 2, (cells % ww) * f + f // 2))
    return out


def water(opt, h, info, ly):
    """Depth of every water pixel. Kinds by width: the Great Lake, ponds (over about 35 m), rivers (over about 14 m), streams."""
    wet = info["wet"]
    lake = G.grow(ly["great"], 25) & wet

    def wider(n):
        im = Image.fromarray(wet.astype(np.uint8) * 255)
        for _ in range(n):
            im = im.filter(ImageFilter.MinFilter(3))
        return G.grow(np.asarray(im) > 127, 2 * n + 3) & wet
    pond = wider(8) & ~lake
    river = wider(3) & ~lake & ~pond
    stream = wet & ~lake & ~pond & ~river
    fine = dist(~wet, 44, 1)
    din = np.where(fine < 40, fine, np.maximum(smooth(dist(~wet, 300, 4), 4), 40))
    ease = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
    depth = np.zeros((H, W), dtype=np.float32)
    rough = .85 + .15 * norm(fbm(140, opt["seed"] + 950, 2))
    depth[lake] = (1.2 * ease(0, 12, din) + (DEPTH["lake"] - 1.2) * ease(12, 120, din) * rough)[lake]
    depth[pond] = np.minimum(DEPTH["pond"], .3 + .45 * np.maximum(din - 2, 0))[pond]
    depth[river] = np.minimum(DEPTH["river"], .3 + .55 * np.maximum(din - 1, 0))[river]
    depth[stream] = np.minimum(DEPTH["stream"], .2 + .35 * din)[stream]
    ponds = []
    for rows, cols in bodies(pond):
        if depth[rows, cols].max() < 4:
            continue
        ponds.append(dict(x=float(X[rows, cols].mean()), z=float(Z[rows, cols].mean()), rows=rows, cols=cols,
                          deep=float(depth[rows, cols].max()), level=float(np.median(h[rows, cols])), size=len(rows) * 16))
    return dict(depth=depth, lake=lake, pond=pond, river=river, stream=stream, ponds=ponds)


def waterfalls(h, slope, info, ly, wat):
    """Where water falls: off the mountains into a pond at their foot, and where a river steps down between two regions."""
    out = []
    for b in wat["ponds"]:
        dm = info["dmt"][b["rows"], b["cols"]]
        k = int(dm.argmin())
        if dm[k] > 60:
            r0, r1 = max(b["rows"].min() - 30, 0), min(b["rows"].max() + 30, H)
            c0, c1 = max(b["cols"].min() - 30, 0), min(b["cols"].max() + 30, W)
            near = np.zeros((H, W), dtype=bool)
            near[b["rows"], b["cols"]] = True
            ring = G.grow(near, 55)[r0:r1, c0:c1] & info["land"][r0:r1, c0:c1] & ~info["wet"][r0:r1, c0:c1]
            if ring.any():
                hh = np.where(ring, h[r0:r1, c0:c1], -1)
                k = np.unravel_index(int(hh.argmax()), hh.shape)
                if hh[k] - b["level"] >= 45:
                    out.append(dict(x=float(X[r0 + k[0], c0 + k[1]]), z=float(Z[r0 + k[0], c0 + k[1]]), drop=float(hh[k] - b["level"]),
                                    kind="high ground", into="pond", px=b["x"], pz=b["z"]))
            continue
        sx, sz = float(X[b["rows"][k], b["cols"][k]]), float(Z[b["rows"][k], b["cols"][k]])
        n = math.hypot(sx - b["x"], sz - b["z"]) + 1e-6
        ux, uz = (sx - b["x"]) / n, (sz - b["z"]) / n
        drop = float(h[cell(sx + ux * (dm[k] + 30), sz + uz * (dm[k] + 30))]) - b["level"]
        if drop >= 12:
            out.append(dict(x=sx + ux * (dm[k] + 10), z=sz + uz * (dm[k] + 10), drop=drop, kind="mountain", into="pond", px=b["x"], pz=b["z"]))
    steep = info["wet"] & ~wat["lake"] & (slope > 25)
    rows, cols = np.nonzero(steep)
    cells = {}
    for r, c in zip((rows // 50).tolist(), (cols // 50).tolist()):
        cells[(r, c)] = cells.get((r, c), 0) + 1
    todo = {k for k, v in cells.items() if v >= 8}
    while todo:
        first = todo.pop()
        group, q = [first], deque([first])
        while q:
            r, c = q.popleft()
            for k in [(r + a, c + b) for a in (-1, 0, 1) for b in (-1, 0, 1)]:
                if k in todo:
                    todo.remove(k)
                    group.append(k)
                    q.append(k)
        m = steep & np.isin(rows_grid // 50 * 1000 + cols_grid // 50, [r * 1000 + c for r, c in group])
        k = np.unravel_index(int(np.where(m, slope, -1).argmax()), slope.shape)
        x, z = float(X[k]), float(Z[k])
        near = info["wet"] & (np.hypot(X - x, Z - z) < 60)
        drop = float(h[near].max() - h[near].min())
        if drop >= 8 and all(math.hypot(x - o["x"], z - o["z"]) > 90 for o in out):
            out.append(dict(x=x, z=z, drop=drop, kind="river", into="plunge pool"))
    return out


rows_grid, cols_grid = np.mgrid[0:H, 0:W]


def colour(h, info, ly, depth):
    stops = np.array([p[0] for p in RAMP], dtype=np.float32)
    rgb = np.stack([np.interp(h, stops, [p[1][c] for p in RAMP]) for c in range(3)], -1).astype(np.float32)
    gy, gx = np.gradient(h * 2.5, PX)
    shade = (gx + gy + 1.2) / np.sqrt(gx * gx + gy * gy + 1) / math.sqrt(3.44)   # light from the upper left
    rgb *= np.clip(.42 + .9 * shade, .45, 1.35)[..., None]
    sy, sx = np.gradient(h, PX)
    slope = np.degrees(np.arctan(np.hypot(sx, sy)))

    def lines(step):
        lv = np.floor(h / step)
        e = np.zeros((H, W), dtype=bool)
        e[:, 1:] |= lv[:, 1:] != lv[:, :-1]
        e[1:, :] |= lv[1:, :] != lv[:-1, :]
        return e
    wet = info["wet"]
    rgb[lines(5) & (slope < 32) & ~wet & ~info["mt"]] *= .86
    rgb[lines(25) & ~wet] *= .62
    stops = np.array([p[0] for p in SEA], dtype=np.float32)
    rgb[wet] = np.stack([np.interp(depth[wet], stops, [p[1][c] for p in SEA]) for c in range(3)], -1)
    return np.clip(rgb, 0, 255).astype(np.uint8), slope


def steepest(ds, hs, over=30):
    win = max(1, int(over / 2))
    if len(hs) <= win:
        return 0.0
    return math.degrees(math.atan(max(abs(hs[k + win] - hs[k]) / (ds[k + win] - ds[k] + 1e-6) for k in range(len(hs) - win))))


def access(opt, h, slope, info, ly, wade=30):
    """What can be walked to from home: slopes up to LIMIT, no mountains, no deep water. Streams are waded
    (today's game slows the player in water up to 1.3 m deep); a footpath is a graded track with bridges."""
    kind, wet, mt = ly["kind"], info["wet"], info["mt"]
    im = Image.fromarray(wet.astype(np.uint8) * 255)
    n = int(wade / PX / 2)
    for _ in range(n):
        im = im.filter(ImageFilter.MinFilter(3))
    deep = G.grow(np.asarray(im) > 127, 2 * n + 3) & wet       # water wider than `wade` metres: lakes and ponds
    road = Image.new("L", (W, H), 0)
    dr = ImageDraw.Draw(road)
    for dense in opt["_paths"].values():
        dr.line([to_px(*q) for q in dense], fill=255, width=3, joint="curve")
    road = np.asarray(road) > 127
    ok = ((info["land"] | ly["isl"] | wet) & ~mt & ~deep & (slope <= LIMIT)) | (road & ~mt)
    flat, n = ok.ravel().tolist(), ok.size
    seen = [False] * n
    q = deque()
    for at in [opt["icons"]["home"]] + [g["_at"] for g in opt["glades"]]:
        r, c = cell(*at)
        seen[r * W + c] = True
        q.append(r * W + c)
    while q:
        i = q.popleft()
        c = i % W
        for j in (i - W, i + W, i - 1 if c else -1, i + 1 if c < W - 1 else -1):
            if 0 <= j < n and flat[j] and not seen[j]:
                seen[j] = True
                q.append(j)
    seen = np.array(seen, dtype=bool).reshape(H, W)
    res = {}
    for key in opt["_keys"]:
        g = (kind == KI[REG[key][0]]) & ~wet
        res[key] = dict(reach=(seen & g).sum() / g.sum() * 100, steep=(~seen & g & (slope > LIMIT)).sum() / g.sum() * 100,
                        cut=(~seen & g & (slope <= LIMIT)).sum() / g.sum() * 100)
    roads = []
    for (a, b), dense in opt["_paths"].items():
        ds, hs, _, ws = sample(h, kind, wet, [tuple(q) for q in dense])
        if ws.any() and not ws.all():
            hs = np.interp(ds, ds[~ws], hs[~ws])
        roads.append((steepest(ds, hs), a, b))
    return dict(seen=seen, deep=deep, res=res, roads=sorted(roads, reverse=True))


def access_colour(rgb, slope, info, ly, acc):
    out = rgb.astype(np.float32) * .5 + 255 * .5
    ground = (info["land"] | ly["isl"]) & ~info["wet"]
    lost = ground & ~acc["seen"]
    out[lost & (slope > LIMIT)] = (146, 42, 34)
    out[lost & (slope <= LIMIT)] = (255, 148, 0)
    out[info["mt"]] = rgb[info["mt"]].mean(-1, keepdims=True) * .8 + 30
    out[info["wet"]] = rgb[info["wet"]]
    return np.clip(out, 0, 255).astype(np.uint8)


def water_colour(rgb, info):
    out = rgb.astype(np.float32).mean(-1, keepdims=True) * .45 + rgb * .1 + 255 * .45
    out[info["mt"]] = rgb[info["mt"]].mean(-1, keepdims=True) * .75 + 30
    out[info["wet"]] = rgb[info["wet"]]
    return np.clip(out, 0, 255).astype(np.uint8)


def text(d, xy, s, f, fill=(255, 255, 255), edge=(34, 34, 30), anchor="mm", w=4):
    d.text(xy, s, font=f, fill=fill, stroke_width=w, stroke_fill=edge, anchor=anchor)


def nice(v):
    return int(round(v)) if v < 20 else int(round(v / 5) * 5)


def draw_map(opt, h, rgb, info, stats, out, acc=None, wat=None, falls=()):
    S = 2
    img = Image.fromarray(rgb).resize((W * S, H * S), Image.Resampling.LANCZOS)
    foot = 190
    page = Image.new("RGB", (W * S, H * S + foot), (250, 249, 244))
    page.paste(img, (0, 0))
    d = ImageDraw.Draw(page)
    P = lambda x, z: (x / PX * S, (H_M - z) / PX * S)
    for dense in opt["_paths"].values():
        pts = [P(*q) for q in dense]
        d.line(pts, fill=(60, 46, 30), width=9, joint="curve")
        d.line(pts, fill=(250, 236, 190), width=5, joint="curve")
    hub = opt["_hub"]
    shift = {}
    for key in opt["_keys"]:
        k = REG[key][0]
        lx, lz = G.label_at(opt, key, hub)
        x, y = P(lx, lz)
        if not acc and not wat and any(abs(P(*t[2])[0] - x) < 330 and -50 < P(*t[2])[1] - y < 80 for t in info["tops"]):
            y += 120
        shift[key] = y
        text(d, (x, y), REG[key][1], font(40, True))
        st = stats[k]
        if not wat:
            text(d, (x, y + 44), f"{acc['res'][key]['reach']:.0f}% reachable" if acc else f"{nice(st['lo'])}–{nice(st['hi'])} m", font(34))
    lx, lz = opt["lake_label"]
    text(d, P(lx, lz - 420), "Great Lake", font(38, True))
    if wat:
        text(d, P(lx, lz - 480), f"{wat['depth'][wat['lake']].max():.0f} m deep", font(34))
    elif not acc:
        text(d, P(lx, lz - 480), "0 m", font(34))
    for g in opt["glades"]:
        x, y = P(*g["_at"])
        d.ellipse((x - 21, y - 21, x + 21, y + 21), fill=(52, 30, 92), outline=(255, 255, 255), width=4)
        text(d, (x, y - 2), g["name"].split(" ")[0], font(26, True), w=0)
    x, y = P(*opt["icons"]["home"])
    d.polygon([(x - 26, y + 4), (x, y - 24), (x + 26, y + 4), (x + 18, y + 4), (x + 18, y + 24), (x - 18, y + 24), (x - 18, y + 4)],
              fill=(179, 38, 30), outline=(255, 255, 255), width=4)
    for name, key, (px_, pz_) in ([] if acc or wat else info["tops"]):
        x, y = P(px_, pz_)
        d.polygon([(x, y - 15), (x + 13, y + 9), (x - 13, y + 9)], fill=(30, 30, 28), outline=(255, 255, 255), width=3)
        label = f"{name} {int(round(h[cell(px_, pz_)]))} m"
        ly_ = shift.get(key, -1e9)
        if abs(y - ly_ - 20) < 110 and abs(x - P(*G.label_at(opt, key, hub))[0]) < 420:
            text(d, (x, y - 22), label, font(30, True), anchor="mb")
        elif x > W * S * .8:
            text(d, (x - 20, y - 2), label, font(30, True), anchor="rm")
        else:
            text(d, (x + 20, y - 2), label, font(30, True), anchor="lm")
    for b in (wat["ponds"] if wat else []):
        text(d, P(b["x"], b["z"]), f"{b['deep']:.0f} m", font(30, True))
    for f in ([] if acc else falls):
        x, y = P(f["x"], f["z"])
        d.rounded_rectangle((x - 17, y - 24, x + 17, y + 24), 8, fill=(24, 60, 124), outline=(255, 255, 255), width=3)
        for k in (-8, 0, 8):
            d.line([(x + k, y - 15), (x + k, y + 15)], fill=(255, 255, 255), width=3)
        if "pz" in f and f["pz"] < f["z"] - 10:
            text(d, (x, y - 28), f"{nice(f['drop'])} m fall", font(28, True), anchor="mb")
        elif "pz" in f and abs(f["pz"] - f["z"]) <= 40:
            side = 1 if f["px"] < f["x"] else -1
            side = 1 if x < 230 else -1 if x > W * S - 230 else side
            text(d, (x + 24 * side, y), f"{nice(f['drop'])} m fall", font(28, True), anchor="lm" if side > 0 else "rm")
        else:
            text(d, (x, y + 28), f"{nice(f['drop'])} m fall", font(28, True), anchor="mt")
    # legend
    y0 = H * S + 28
    x0, x1 = 60, 1240
    if wat:
        stops = np.array([p[0] for p in SEA], dtype=np.float32)
        for i in range(x0, x1):
            m = 20 * ((i - x0) / (x1 - x0)) ** 2
            d.line([(i, y0), (i, y0 + 44)], fill=tuple(int(np.interp(m, stops, [p[1][c] for p in SEA])) for c in range(3)))
        d.rectangle((x0, y0, x1, y0 + 44), outline=(60, 60, 56), width=2)
        for m in (0, .5, 1.3, 3, 5, 8, 12, 20):
            i = x0 + (x1 - x0) * math.sqrt(m / 20)
            d.line([(i, y0 + 44), (i, y0 + 56)], fill=(60, 60, 56), width=2)
            d.text((i, y0 + 60), f"{m:g}", font=font(28), fill=(40, 40, 36), anchor="ma")
        d.text((x1 + 30, y0 + 22), "metres of water", font=font(30), fill=(40, 40, 36), anchor="lm")
        d.text((x0, y0 + 104), f"Up to {WADE} m the player wades (no sprint past 0.5 m). Deeper, the player walks on the bed under water.",
               font=font(28), fill=(40, 40, 36), anchor="lm")
        d.text((x0, y0 + 140), "Numbers on ponds are their deepest point. Draft, not a decision.", font=font(28), fill=(40, 40, 36), anchor="lm")
        page.save(out, quality=88)
        return
    if acc:
        x = x0
        for col, label in (((196, 214, 178), "reachable on foot from home"), ((146, 42, 34), f"too steep to walk (over {LIMIT}°)"),
                           ((255, 148, 0), "walkable but cut off"), ((150, 150, 146), "mountains, closed on purpose")):
            d.rectangle((x, y0, x + 44, y0 + 44), fill=col, outline=(60, 60, 56), width=2)
            d.text((x + 58, y0 + 22), label, font=font(28), fill=(40, 40, 36), anchor="lm")
            x += 58 + d.textlength(label, font=font(28)) + 50
        d.text((x0, y0 + 104), "Streams and rivers are waded; lakes and ponds count as closed. Footpaths are graded tracks with bridges.",
               font=font(28), fill=(40, 40, 36), anchor="lm")
        d.text((x0, y0 + 140), "The island is reached by its portal. Draft, not a decision.", font=font(28), fill=(40, 40, 36), anchor="lm")
        page.save(out, quality=88)
        return
    stops = np.array([p[0] for p in RAMP], dtype=np.float32)
    top = 330
    for i in range(x0, x1):
        v = (i - x0) / (x1 - x0)
        m = top * v ** 2
        d.line([(i, y0), (i, y0 + 44)], fill=tuple(int(np.interp(m, stops, [p[1][c] for p in RAMP])) for c in range(3)))
    d.rectangle((x0, y0, x1, y0 + 44), outline=(60, 60, 56), width=2)
    for m in (0, 5, 20, 50, 100, 150, 200, 260, 330):
        i = x0 + (x1 - x0) * math.sqrt(m / top)
        d.line([(i, y0 + 44), (i, y0 + 56)], fill=(60, 60, 56), width=2)
        d.text((i, y0 + 60), str(m), font=font(28), fill=(40, 40, 36), anchor="ma")
    d.text((x1 + 30, y0 + 22), "metres above the Great Lake", font=font(30), fill=(40, 40, 36), anchor="lm")
    d.text((x0, y0 + 104), "Contour lines every 5 m, bold every 25 m. Footpaths are graded ramps; a jump in height off the path is a scarp.",
           font=font(28), fill=(40, 40, 36), anchor="lm")
    d.text((x0, y0 + 140), "Water is tinted by depth. Blue signs are waterfalls. Draft, not a decision.", font=font(28), fill=(40, 40, 36), anchor="lm")
    page.save(out, quality=88)


def trace(pts):
    """Points every 2 m along a polyline, and the distance walked at each."""
    xs, zs, ds = [], [], [0.0]
    for p, q in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(q[0] - p[0], q[1] - p[1]) / 2))
        for i in range(n):
            t = i / n
            xs.append(p[0] + (q[0] - p[0]) * t)
            zs.append(p[1] + (q[1] - p[1]) * t)
    xs.append(pts[-1][0])
    zs.append(pts[-1][1])
    for i in range(1, len(xs)):
        ds.append(ds[-1] + math.hypot(xs[i] - xs[i - 1], zs[i] - zs[i - 1]))
    return np.array(xs), np.array(zs), np.array(ds)


def sample(h, kind, wet, pts):
    xs, zs, ds = trace(pts)
    r = np.clip(((H_M - zs) / PX).astype(int), 0, H - 1)
    c = np.clip((xs / PX).astype(int), 0, W - 1)
    return ds, h[r, c], kind[r, c], wet[r, c]


def walk_points(opt, nodes):
    pts, marks, total = [], [], 0.0
    for a, b in zip(nodes, nodes[1:]):
        dense = opt["_paths"].get((a, b))
        if dense is None:
            dense = opt["_paths"][(b, a)][::-1]
        seg = [tuple(q) for q in dense]
        total += sum(math.hypot(q[0] - p[0], q[1] - p[1]) for p, q in zip(seg, seg[1:]))
        pts += seg if not pts else seg[1:]
        marks.append((total, b))
    return pts, marks


def draw_walks(opt, h, info, ly, routes, out):
    kind, wet = ly["kind"], info["wet"]
    names = {KI[REG[k][0]]: REG[k][1] for k in REG}
    names.update({KI["island"]: "Tower island", KI["range"]: "Ridge", KI["border"]: "Border mountains", KI["water"]: "Water"})
    portal = {g["id"]: g["name"] for g in opt["glades"]}
    data = []
    for title, nodes, line in routes:
        if nodes:
            pts, marks = walk_points(opt, nodes)
        else:
            pts, marks = line, []
        data.append((title, marks, *sample(h, kind, wet, pts), bool(nodes)))
    longest = max(d[2][-1] for d in data)
    Wp, left, right = 2400, 110, 60
    sx = (Wp - left - right) / longest
    sy = sx * 3
    blocks = []
    for title, marks, ds, hs, ks, ws, is_walk in data:
        top = 150
        ch = max(120, float(hs.max()) * sy + 40)
        im = Image.new("RGB", (Wp, int(top + ch + 70)), (250, 249, 244))
        d = ImageDraw.Draw(im)
        base = top + ch
        Xp = lambda v: left + v * sx
        Yp = lambda v: base - v * sy
        lake_w = (ks == KI["water"]) & (hs < .01)
        hw = hs
        if is_walk and ws.any() and not ws.all():
            hs = np.interp(ds, ds[~ws], hs[~ws])
        i = 0
        while i < len(ds):
            j = i
            key = (int(ks[i]), bool(ws[i]))
            while j + 1 < len(ds) and (int(ks[j + 1]), bool(ws[j + 1])) == key:
                j += 1
            col = WATER if key[1] else COL[G.KINDS[key[0]]]
            top_ = hw if key[1] else hs
            poly = [(Xp(ds[i]), base)] + [(Xp(ds[k]), Yp(top_[k])) for k in range(i, min(j + 2, len(ds)))] + [(Xp(ds[min(j + 1, len(ds) - 1)]), base)]
            d.polygon(poly, fill=col)
            i = j + 1
        lab = [("Great Lake" if lake_w[k] else names[int(ks[k])]) if (lake_w[k] or not ws[k]) else None for k in range(len(ds))]
        for k in range(1, len(lab)):
            lab[k] = lab[k] or lab[k - 1]
        i = 0
        while i < len(ds):
            j = i
            while j + 1 < len(ds) and lab[j + 1] == lab[i]:
                j += 1
            if lab[i] and ds[j] - ds[i] > 110:
                x = min(max(Xp((ds[i] + ds[j]) / 2), left + 90), Wp - right - 90)
                y = base - 30 if lab[i] == "Great Lake" else min(Yp(float(hs[i:j + 1].max())) - 26, base - 34)
                text(d, (x, y), lab[i], font(27, True), fill=(40, 40, 36), edge=(250, 249, 244), w=3)
            i = j + 1
        d.line([(Xp(ds[k]), Yp(hs[k])) for k in range(len(ds))], fill=(40, 40, 36), width=3)
        d.line([(left, base), (Xp(ds[-1]), base)], fill=(40, 40, 36), width=2)
        tick = 50 if hs.max() > 120 else 10
        for v in range(0, int(hs.max()) + 1, tick):
            d.line([(left - 8, Yp(v)), (left, Yp(v))], fill=(40, 40, 36), width=2)
            d.text((left - 14, Yp(v)), f"{v} m", font=font(24), fill=(40, 40, 36), anchor="rm")
        for v in range(0, int(ds[-1]) + 1, 500):
            d.line([(Xp(v), base), (Xp(v), base + 8)], fill=(40, 40, 36), width=2)
            d.text((Xp(v), base + 12), f"{v / 1000:g} km", font=font(24), fill=(40, 40, 36), anchor="ma")
        for (at, node) in marks:
            if node in portal:
                k = int(np.searchsorted(ds, at).clip(0, len(ds) - 1))
                x, y = Xp(at), Yp(hs[k])
                d.line([(x, y), (x, y - 58)], fill=(52, 30, 92), width=3)
                d.ellipse((x - 17, y - 92, x + 17, y - 58), fill=(52, 30, 92), outline=(255, 255, 255), width=3)
                text(d, (x, y - 76), portal[node].split(" ")[0], font(22, True), w=0)
        up = float(np.clip(np.diff(hs), 0, None).sum())
        note = f"{ds[-1] / 1000:.1f} km · lowest {hs.min():.0f} m, highest {hs.max():.0f} m"
        if is_walk:
            note += f" · climbs {nice(up)} m in total · steepest 30 m stretch {steepest(ds, hs):.0f}°"
        d.text((left, 34), title, font=font(40, True), fill=(30, 30, 28), anchor="lm")
        d.text((left, 84), note, font=font(28), fill=(70, 70, 64), anchor="lm")
        blocks.append(im)
        print(f"   walk: {title}: {note}")
    foot = 70
    sheet = Image.new("RGB", (Wp, sum(b.height for b in blocks) + foot), (250, 249, 244))
    y = 0
    for b in blocks:
        sheet.paste(b, (0, y))
        y += b.height
    ImageDraw.Draw(sheet).text((left, y + 24), "All four use the same scale. Heights are drawn 3 times taller than distances. Purple pins are entrance portals.",
                               font=font(26), fill=(70, 70, 64), anchor="lm")
    sheet.save(out, quality=90)


def main():
    folder = sys.argv[1]
    oid = sys.argv[2] if len(sys.argv) > 2 else "1R"
    opt = next(o for o in G.OPTIONS if o["id"] == oid)
    G.build(opt)
    ly = opt["_layers"]
    h, info = heights(opt)
    wat = water(opt, h, info, ly)
    rgb, slope = colour(h, info, ly, wat["depth"])
    falls = waterfalls(h, slope, info, ly, wat)
    print("   water:", ", ".join(f"{k} {wat[k].mean() * 100:.1f}% of the map, deepest {wat['depth'][wat[k]].max():.1f} m, "
                                 f"median {np.median(wat['depth'][wat[k]]):.1f} m" for k in ("lake", "pond", "river", "stream")))
    print("   ponds:", ", ".join(f"({b['x']:.0f},{b['z']:.0f}) {b['deep']:.0f} m deep, level {b['level']:.0f} m" for b in wat["ponds"]))
    print("   waterfalls:", ", ".join(f"({f['x']:.0f},{f['z']:.0f}) {f['drop']:.0f} m {f['kind']}" for f in falls))
    kind = ly["kind"]
    stats, tops = {}, []
    print(f"== heights {oid}: highest walkable {h[info['land']].max():.0f} m, highest mountain {h.max():.0f} m")
    for key in opt["_keys"]:
        k = REG[key][0]
        m = (kind == KI[k]) & ~info["wet"]
        v, sl = h[m], slope[m]
        stats[k] = dict(lo=np.percentile(v, 5), hi=np.percentile(v, 95), top=v.max(), steep=(sl > 45).mean() * 100, mid=((sl > 30) & (sl <= 45)).mean() * 100,
                        mean_slope=sl.mean())
        print(f"   {REG[key][1]:16s} {stats[k]['lo']:5.0f}-{stats[k]['hi']:3.0f} m, top {v.max():3.0f} m, mean slope {sl.mean():4.1f} deg, "
              f"30-45 deg {stats[k]['mid']:4.1f}%, over 45 deg {stats[k]['steep']:4.1f}%  ({REL[k][3]})")
    for key, label in (("gr", "Hilltop"), ("rh", "Tor"), ("hl", "Tor"), ("fr", "Summit"), ("lv", "Rim")):
        m = kind == KI[REG[key][0]]
        m &= dist(~m, 80) > 60
        k = np.unravel_index(int(np.where(m, h, -1).argmax()), h.shape)
        tops.append((label, key, (float(X[k]), float(Z[k]))))
    tops.append(("Tower crag", None, info["spots"]["Tower"]))
    info["tops"] = tops
    draw_map(opt, h, rgb, info, stats, os.path.join(folder, f"world-map-layout-{oid}-heights.jpg"), falls=falls)
    draw_map(opt, h, water_colour(rgb, info), info, stats, os.path.join(folder, f"world-map-layout-{oid}-water.jpg"), wat=wat, falls=falls)
    acc = access(opt, h, slope, info, ly)
    print(f"   access (slopes up to {LIMIT} deg):")
    for key in opt["_keys"]:
        r = acc["res"][key]
        print(f"   {REG[key][1]:16s} reachable {r['reach']:5.1f}%, too steep {r['steep']:4.1f}%, cut off {r['cut']:4.1f}%")
    strict = access(opt, h, slope, info, ly, wade=14)
    print("   if rivers wider than 14 m cannot be waded:", ", ".join(f"{REG[k][1]} {strict['res'][k]['reach']:.0f}%" for k in opt["_keys"]))
    print("   steepest 30 m of each road:", ", ".join(f"{a}-{b} {v:.0f}" for v, a, b in acc["roads"]))
    draw_map(opt, h, access_colour(rgb, slope, info, ly, acc), info, stats, os.path.join(folder, f"world-map-layout-{oid}-access.jpg"), acc)
    tz = info["spots"]["Tower"][1]
    routes = [
        ("Walk: home to the Frozen Peaks", ["home", "mf", "df", "p4", "hl", "fr"], None),
        ("Walk: Forest Gate to the Lava Mountains", ["p4", "rh", "p6", "lv"], None),
        ("Walk: Dark Forest round the lake head to the Jungle", ["df", "p1", "sw", "p5", "gr", "jg"], None),
        (f"Cut west to east through the tower (z = {tz:.0f} m)", None, [(0, tz), (W_M, tz)]),
    ]
    draw_walks(opt, h, info, ly, routes, os.path.join(folder, f"world-map-layout-{oid}-walks.jpg"))
    print("written", folder)


if __name__ == "__main__":
    main()
