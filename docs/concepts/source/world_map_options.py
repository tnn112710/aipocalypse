"""Builds world-map-regions-proposal.html: layout options for the 2 x 3 km map.

usage: python world_map_options.py <out.html> [preview folder]
Needs numpy and Pillow. Every layout is data in world_map_layouts.py (seeds, lake, ranges, glades, links, text):
change the data and run again. World metres: x east 0-2000, z north 0-3000.

What the script works out by itself: region borders (a stream between two lowland regions, a cliff line otherwise),
the footpaths (one per link, through the nearest point of the shared border), the entrance where a path crosses a
border, the altar spot of each region, and the walking distance from home along the paths.
"""
import base64
import heapq
import io
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

import world_map_layouts as L
from world_map_layouts import FIXED, OPTIONS

W_M, H_M = 2000, 3000
PX = 2.0
W, H = int(W_M / PX), int(H_M / PX)
XS = (np.arange(W) + 0.5) * PX
ZS = H_M - (np.arange(H) + 0.5) * PX
X, Z = np.meshgrid(XS, ZS)

KINDS = ["home", "mush", "dark", "jungle", "swamp", "high", "frozen", "desert", "lava", "rhills", "grass", "glade",
         "range", "border", "water", "island"]
KI = {k: i for i, k in enumerate(KINDS)}
COL = {
    "home": (190, 212, 128), "mush": (146, 184, 100), "dark": (58, 92, 68), "jungle": (40, 138, 126),
    "swamp": (110, 126, 90), "high": (158, 172, 148), "frozen": (228, 238, 246), "desert": (228, 198, 132),
    "lava": (88, 60, 56), "rhills": (170, 163, 140), "grass": (178, 204, 110), "glade": (208, 226, 140),
    "range": (140, 139, 134), "border": (112, 112, 110), "water": (92, 158, 206), "island": (74, 150, 116),
}
BASE_H = {"home": .2, "mush": .26, "dark": .3, "jungle": .24, "swamp": .14, "high": .55, "frozen": .8, "desert": .34,
          "lava": .62, "rhills": .44, "grass": .3, "glade": .22, "range": .85, "border": .95, "water": .05, "island": .2}
ROUGH = {"home": .05, "mush": .08, "dark": .09, "jungle": .09, "swamp": .03, "high": .2, "frozen": .34, "desert": .07,
         "lava": .3, "rhills": .24, "grass": .13, "glade": .04, "range": .5, "border": .55, "water": 0, "island": .08}
LOW = {"home", "mush", "dark", "jungle", "swamp", "grass"}

REG = {
    "home": ("home", "Home", "meadow, safe side"),
    "mf": ("mush", "Mushroom Forest", "open forest"),
    "df": ("dark", "Dark Forest", "light and camps"),
    "jg": ("jungle", "Fantasy Jungle", "glowing jungle"),
    "sw": ("swamp", "Swamp", "poison, water"),
    "gr": ("grass", "Green Hills", "meadows, grass fields"),
    "rh": ("rhills", "Rocky Hills", "hills, stones, rocky paths"),
    "hl": ("high", "Highlands", "misty plateau"),
    "fr": ("frozen", "Frozen Peaks", "peaks and glacier"),
    "de": ("desert", "Desert", "heat, sand"),
    "lv": ("lava", "Lava Mountains", "fire"),
}
ORDER = ["home", "mf", "df", "sw", "gr", "hl", "rh", "jg", "fr", "de", "lv"]
OPEN_ALTAR = {"mf", "jg", "rh", "gr"}
HOW = {"stream": "bridge over the stream", "river": "bridge over the river", "cliff": "gate in the cliff line",
       "pass": "pass through the mountains", "glade": "open path"}


STREAM_PX = 4  # a painted stream: 4 px = 8 m. A painted river keeps its painted width (about 20 m)
THIN = 3  # widest a drawn stream or river gets, in pixels (the user sets real widths later)


def noise(cell, seed):
    rng = np.random.default_rng(seed)
    small = rng.random((int(H_M / cell) + 3, int(W_M / cell) + 3)).astype(np.float32)
    return np.asarray(Image.fromarray(small).resize((W, H), Image.Resampling.BICUBIC), dtype=np.float32)


def fbm(cell, seed, octaves=3):
    total, amp, norm = 0, 1.0, 0
    for i in range(octaves):
        total = total + noise(cell / 2 ** i, seed + 31 * i) * amp
        norm += amp
        amp *= 0.5
    return total / norm


def smooth(a, factor):
    im = Image.fromarray(a.astype(np.float32))
    small = im.resize((max(2, W // factor), max(2, H // factor)), Image.Resampling.BILINEAR)
    return np.asarray(small.resize((W, H), Image.Resampling.BICUBIC), dtype=np.float32)


def grow(mask, size):
    # square dilation by `size` (odd), as repeated small max filters: much faster than one big one
    im = Image.fromarray(mask.astype(np.uint8) * 255)
    n = (size - 1) // 2
    while n >= 2:
        im = im.filter(ImageFilter.MaxFilter(5))
        n -= 2
    if n:
        im = im.filter(ImageFilter.MaxFilter(3))
    return np.asarray(im) > 127


def seg_dist(px, pz, a, b):
    ax, az = a
    bx, bz = b
    vx, vz = bx - ax, bz - az
    t = np.clip(((px - ax) * vx + (pz - az) * vz) / (vx * vx + vz * vz + 1e-9), 0, 1)
    return np.hypot(px - (ax + t * vx), pz - (az + t * vz))


def line_dist(px, pz, pts):
    d = np.full(px.shape, 1e9, dtype=np.float32)
    for a, b in zip(pts, pts[1:]):
        d = np.minimum(d, seg_dist(px, pz, a, b))
    return d


def catmull(pts, n=14):
    p = [pts[0]] + list(pts) + [pts[-1]]
    out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = (np.array(q, dtype=float) for q in p[i - 1:i + 3])
        for t in np.linspace(0, 1, n, endpoint=False):
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(np.array(pts[-1], dtype=float))
    return out


def to_px(x, z):
    return x / PX, (H_M - z) / PX


def cell(x, z):
    return int(np.clip((H_M - z) / PX, 0, H - 1)), int(np.clip(x / PX, 0, W - 1))


def snap(rid, guess, join):
    """The point near `guess` that is closest to every region in `join` (their meeting point)."""
    f = 8
    r8, x8, z8 = rid[::f, ::f], X[::f, ::f], Z[::f, ::f]
    win = (np.abs(x8 - guess[0]) < 300) & (np.abs(z8 - guess[1]) < 300)
    cx, cz = x8[win & (r8 >= 0)], z8[win & (r8 >= 0)]
    worst = np.zeros(cx.shape, dtype=np.float32)
    for j in join:
        m = win & (r8 == j)
        if not m.any():
            print("   !! glade: region not near", j, guess)
            continue
        d = np.hypot(cx[:, None] - x8[m][None, :], cz[:, None] - z8[m][None, :]).min(1)
        worst = np.maximum(worst, d)
    worst += 0.1 * np.hypot(cx - guess[0], cz - guess[1])
    k = int(worst.argmin())
    return float(cx[k]), float(cz[k])


def thin_streams(water, wide=3, parts=False):
    """Painted water with its streams cut down to a centre line `wide` pixels across; ponds keep their shape."""
    im = Image.fromarray(water.astype(np.uint8) * 255)
    ponds = grow(np.asarray(im.filter(ImageFilter.MinFilter(13))) > 127, 15) & water
    depth, cur = np.zeros((H, W), dtype=np.int16), im
    for _ in range(8):
        depth += np.asarray(cur) > 127
        cur = cur.filter(ImageFilter.MinFilter(3))
    top = np.asarray(Image.fromarray(depth.astype(np.uint8)).filter(ImageFilter.MaxFilter(3)), dtype=np.int16)
    spine = water & (depth >= top)
    lines = grow(spine, wide) & water
    return (ponds, lines & ~ponds) if parts else ponds | lines


def build(opt):
    s = opt["seed"]
    dx = (fbm(300, s + 1, 2) - .5) * 2 * 115 + (fbm(80, s + 2, 2) - .5) * 2 * 30
    dz = (fbm(300, s + 3, 2) - .5) * 2 * 115 + (fbm(80, s + 4, 2) - .5) * 2 * 30
    xw, zw = X + dx, Z + dz

    keys = [k for k in ORDER if any(sd[0] == k for sd in opt["seeds"])]
    glades = opt.get("glades", [])
    nodes = keys + [g["id"] for g in glades]
    ni = {k: i for i, k in enumerate(nodes)}
    nk = len(keys)
    best = np.full((H, W), 1e12, dtype=np.float32)
    rid = np.zeros((H, W), dtype=np.int16)
    for key, sx, sz, r in opt["seeds"]:
        sc = (xw - sx) ** 2 + (zw - sz) ** 2 - math.copysign(r * r, r)
        m = sc < best
        best[m] = sc[m]
        rid[m] = ni[key]

    wob = fbm(120, s + 5, 2)
    range_m = np.zeros((H, W), dtype=bool)
    passes = []
    for rg in opt.get("ranges", []):
        d = line_dist(xw, zw, rg["pts"])
        taper = np.ones((H, W), dtype=np.float32)
        for (cx, cz, cr) in rg.get("passes", []):
            taper = np.minimum(taper, np.clip((np.hypot(X - cx, Z - cz) - cr * .3) / (cr * 1.3), 0, 1))
            passes.append((cx, cz, cr))
        range_m |= d < rg["hw"] * (0.7 + 0.6 * wob) * taper

    depth = np.full((H, W), -1e9, dtype=np.float32)
    for (a, b, lr) in opt["lake"]:
        depth = np.maximum(depth, lr - seg_dist(X + dx * .45, Z + dz * .45, a, b))
    great = depth > 0
    lake2 = np.zeros((H, W), dtype=bool)
    if opt.get("lake2"):
        d2 = np.full((H, W), -1e9, dtype=np.float32)
        for (a, b, lr) in opt["lake2"]["caps"]:
            d2 = np.maximum(d2, lr - seg_dist(X + dx * .4, Z + dz * .4, a, b))
        lake2 = d2 > 0
        depth = np.maximum(depth, d2)
    water = depth > 0
    if opt.get("island_caps"):
        isl = np.zeros((H, W), dtype=bool)
        for (a, b, r) in opt["island_caps"]:
            isl |= seg_dist(X + dx * .3, Z + dz * .3, a, b) < r * (.85 + .3 * wob)
    else:
        ix, iz, ir = opt["island"]
        isl = np.hypot(X + dx * .3 - ix, Z + dz * .3 - iz) < ir
    # layers cut out of a painted sketch (make_sketch_masks.py): they replace the shapes above where they are painted
    sk = {}
    if opt.get("sketch"):
        folder = os.path.join(os.path.dirname(os.path.abspath(__file__)), opt["sketch"])
        for name in ("mountain", "water", "lake", "island", "erase", "oasis"):
            sk[name] = np.asarray(Image.open(os.path.join(folder, name + ".png")).convert("L")) > 127
        if os.path.exists(os.path.join(folder, "meadow.png")):  # painted home meadow: that land is home, whatever the seeds say
            sk["meadow"] = np.asarray(Image.open(os.path.join(folder, "meadow.png")).convert("L")) > 127
            rid[sk["meadow"]] = ni["home"]
            sk["pond"] = np.asarray(Image.open(os.path.join(folder, "pond.png")).convert("L")) > 127
            sk["water"] = thin_streams(sk["water"])
        if os.path.exists(os.path.join(folder, "river.png")):  # third sketch: the rivers and streams as painted
            river = np.asarray(Image.open(os.path.join(folder, "river.png")).convert("L")) > 127
            stream = np.asarray(Image.open(os.path.join(folder, "stream.png")).convert("L")) > 127
            ponds, old = thin_streams(np.asarray(Image.open(os.path.join(folder, "water.png")).convert("L")) > 127, parts=True)
            new = thin_streams(stream, STREAM_PX) | river
            # an older thin line running beside a repainted one is the same stream: drop it
            sk["water"] = ponds | (old & ~grow(new, 41)) | new
            sk["river"], sk["pond"], sk["new"] = river, sk["pond"] | new, new
        for pts, wid in opt.get("dry", []):
            sk["water"] &= line_dist(X, Z, pts) > wid / 2
        great = (great | sk["lake"]) & ~sk["erase"]
        depth = np.maximum(depth, np.where(sk["water"] | sk["lake"], 25.0, -1e9))
        depth[sk["erase"]] = -1e9
        water = depth > 0
        isl = sk["island"]
    edge = np.minimum(np.minimum(X, W_M - X), np.minimum(Z, H_M - Z))
    bd = opt.get("border", {})
    reach = bd.get("base", 125) + (fbm(200, s + 6, 3) - .5) * 2 * bd.get("amp", 75)
    if bd.get("big"):
        reach = reach + (fbm(520, s + 7, 2) - .5) * 2 * bd["big"]
    border = edge < np.maximum(reach, 45)
    if sk:
        border |= sk["mountain"]
        if "meadow" in sk:  # second sketch: painted water cuts into the border rock (ponds under a waterfall)
            border &= ~sk["pond"] | (edge < 45)
            # land specks left between paint strokes become rock: keep only land joined to a body at least 24 m wide
            core = np.asarray(Image.fromarray((~border).astype(np.uint8) * 255).filter(ImageFilter.MinFilter(13))) > 127
            border |= ~grow(core, 21)
    range_m &= ~water
    rid[range_m | water | border] = -1

    over = {frozenset(k): v for k, v in opt.get("bounds", {}).items()}

    def btype(a, b):
        if a >= nk or b >= nk:
            return "glade"
        if frozenset((nodes[a], nodes[b])) in over:
            return over[frozenset((nodes[a], nodes[b]))]
        return "stream" if REG[nodes[a]][0] in LOW and REG[nodes[b]][0] in LOW else "cliff"

    def pair_codes(r):
        code = np.full((H, W), -1, dtype=np.int32)
        for sa, sb in (((slice(None), slice(None, -1)), (slice(None), slice(1, None))),
                       ((slice(None, -1), slice(None)), (slice(1, None), slice(None)))):
            a, b = r[sa].astype(np.int32), r[sb].astype(np.int32)
            m = (a != b) & (a >= 0) & (b >= 0)
            code[sa][m] = (np.minimum(a, b) * 64 + np.maximum(a, b))[m]
        return code

    line = {t: np.zeros((H, W), dtype=bool) for t in ("stream", "river", "cliff", "ridge")}
    code = pair_codes(rid)
    ridge_px = {}
    for c in np.unique(code[code >= 0]):
        a, b = divmod(int(c), 64)
        line[btype(a, b)] |= code == c
        if btype(a, b) == "ridge":
            ridge_px[(a, b)] = (X[code == c], Z[code == c])

    # a ridge border is a wall of rock along the border, open only where a linked path goes through
    ridge_pass = {}
    for link in opt["links"]:
        pair = (min(ni[link[0]], ni[link[1]]), max(ni[link[0]], ni[link[1]]))
        if pair in ridge_px:
            ex, ez = ridge_px[pair]
            (ax, az), (bx, bz) = ((float(X[rid == i].mean()), float(Z[rid == i].mean())) for i in pair)
            k = int((np.hypot(ex - ax, ez - az) + np.hypot(ex - bx, ez - bz)).argmin())
            ridge_pass[pair] = (float(ex[k]), float(ez[k]))
    points = bool(opt.get("portal_points"))
    gids = {g["id"] for g in glades}
    for i, g in enumerate(glades):
        gx, gz = g["at"] if g.get("exact") else snap(rid, g["at"], [ni[j] for j in g["join"]])
        g["_at"] = (gx, gz)
        if points:
            continue
        gm = (np.hypot(X + dx * .2 - gx - dx[cell(gx, gz)] * .2, Z + dz * .2 - gz - dz[cell(gx, gz)] * .2) < g.get("r", 90) * (.85 + .3 * wob)) & (rid >= 0)
        rid[gm] = nk + i
    ridge_m = (grow(line["ridge"], 23) | (grow(line["ridge"], 39) & (wob > .5))) & (rid >= 0) & ~grow(rid >= nk, 21)
    for (px_, pz_) in ridge_pass.values():
        ridge_m &= np.hypot(X - px_, Z - pz_) > 44
    range_m |= ridge_m
    rid[ridge_m] = -1

    # ---- which regions touch, and with what
    line["cliff"] &= ~grow(rid >= nk, 9)
    code = pair_codes(rid)
    adj, edge_px = {}, {}
    for c in np.unique(code[code >= 0]):
        a, b = divmod(int(c), 64)
        m = code == c
        adj[(a, b)] = (int(m.sum() * PX), btype(a, b))
        edge_px[(a, b)] = (X[m], Z[m])

    # ---- footpaths and entrances
    hub = {}
    for i, key in enumerate(keys):
        m = rid == i
        hx, hz = float(X[m].mean()), float(Z[m].mean())
        if key in opt.get("hubs", {}):
            hx, hz = opt["hubs"][key]
        elif rid[cell(hx, hz)] != i:
            k = int(np.hypot(X[m] - hx, Z[m] - hz).argmin())
            hx, hz = float(X[m][k]), float(Z[m][k])
        hub[key] = (hx, hz)
    hub["home"] = opt["icons"]["home"]
    for g in glades:
        hub[g["id"]] = g["_at"]

    mx, mz = (fbm(170, s + 40, 2) - .5) * 2 * 85, (fbm(170, s + 41, 2) - .5) * 2 * 85
    paths, ents, graph = [], [], {n: [] for n in nodes}
    for link in opt["links"]:
        a, b = link[0], link[1]
        via = link[2] if len(link) > 2 else None
        pair = (min(ni[a], ni[b]), max(ni[a], ni[b]))
        if via:
            pts = [hub[a], *via, hub[b]]
        elif points and (a in gids or b in gids):
            pts = [hub[a], hub[b]]
        elif pair in ridge_pass:
            pts = [hub[a], ridge_pass[pair], hub[b]]
        elif pair in edge_px:
            ex, ez = edge_px[pair]
            k = int((np.hypot(ex - hub[a][0], ez - hub[a][1]) + np.hypot(ex - hub[b][0], ez - hub[b][1])).argmin())
            pts = [hub[a], (float(ex[k]), float(ez[k])), hub[b]]
        else:
            print(f"   !! {a}-{b}: no shared border, give via points")
            pts = [hub[a], hub[b]]
        dense = catmull(pts, 60)
        for q in dense:
            t = min(1.0, min(math.hypot(q[0] - c[0], q[1] - c[1]) for c in pts) / 110)
            q += t * np.array((mx[cell(q[0], q[1])], mz[cell(q[0], q[1])]))
        last, bad, seq, gap, done = None, 0, [], 0, set()
        for q in dense:
            r = int(rid[cell(q[0], q[1])])
            if r < 0:
                bad += 1
                gap += 1
                continue
            if last is not None and r != last:
                t = btype(last, r)
                near = [p for p in passes if math.hypot(q[0] - p[0], q[1] - p[1]) < p[2] * 1.6]
                if t == "ridge":
                    t = "pass"
                    q = np.array(ridge_pass.get((min(last, r), max(last, r)), q), dtype=float)
                elif near and t != "glade":
                    t = "pass"
                    q = np.array(near[0][:2], dtype=float)
                at_p = None
                for g in glades if points else []:
                    if g["id"] in (a, b) and math.hypot(q[0] - g["_at"][0], q[1] - g["_at"][1]) < 120:
                        at_p = g["name"]
                if frozenset((last, r)) not in done:
                    done.add(frozenset((last, r)))
                    ents.append(dict(a=nodes[last], b=nodes[r], type=t, x=float(q[0]), z=float(q[1]), portal=at_p))
                seq.append(nodes[r])
            last, gap = r, 0
        length = sum(math.hypot(q[0] - p[0], q[1] - p[1]) for p, q in zip(dense, dense[1:]))
        graph[a].append((b, length))
        graph[b].append((a, length))
        paths.append(dense)
        opt.setdefault("_paths", {})[(a, b)] = dense
        allowed = {a, b}
        for g in glades:
            if g["id"] in (a, b):
                allowed |= set(g["join"])
        odd = [n for n in seq if n not in allowed]
        if bad > 3 or odd or (not seq and not (points and (a in gids or b in gids))):
            print(f"   !! path {a}-{b}: {bad} samples on rock or water, crosses {seq}")
    for e in ents:
        if e["type"] == "cliff":
            line["cliff"] &= np.hypot(X - e["x"], Z - e["z"]) > 22
    for g in glades if points else []:
        line["cliff"] &= np.hypot(X - g["_at"][0], Z - g["_at"][1]) > 45

    walk = {"home": 0.0}
    heap = [(0.0, "home")]
    while heap:
        d, n = heapq.heappop(heap)
        if d > walk.get(n, 1e18):
            continue
        for (m_, ln) in graph[n]:
            if d + ln < walk.get(m_, 1e18):
                walk[m_] = d + ln
                heapq.heappush(heap, (d + ln, m_))

    # ---- ponds: a quiet spot inside the region, off the paths; most drain to the nearest stream or lake
    pth = Image.new("L", (W, H), 0)
    dp = ImageDraw.Draw(pth)
    for dense in paths:
        dp.line([to_px(*p) for p in dense], fill=255, width=4, joint="curve")
    pm = (np.asarray(pth) > 128) & (rid >= 0)
    f = 4
    x4, z4 = X[::f, ::f], Z[::f, ::f]
    near4 = grow(pm, 61)[::f, ::f] | (rid[::f, ::f] >= nk)
    for g in glades if points else []:
        near4 |= np.hypot(x4 - g["_at"][0], z4 - g["_at"][1]) < 130
    sink = (grow(line["stream"] | line["river"], 3) | great | lake2)[::f, ::f]
    sx4, sz4 = x4[sink], z4[sink]
    rng = np.random.default_rng(s + 77)
    brooks, placed = [], []
    for pond in opt.get("ponds", []):
        if isinstance(pond[0], str):
            key, pr = pond
            cur = Image.fromarray(((rid[::f, ::f] == ni[key]) & ~near4).astype(np.uint8) * 255)
            for _ in range(7):
                cur = cur.filter(ImageFilter.MinFilter(3))
            cand = (np.asarray(cur) > 127) & (np.hypot(x4 - hub[key][0], z4 - hub[key][1]) > 140)
            if not cand.any():
                print("   !! no room for a pond in", key)
                continue
            ys, xs = np.nonzero(cand)
            k = int(rng.integers(len(ys)))
            px_, pz_ = float(x4[ys[k], xs[k]]), float(z4[ys[k], xs[k]])
        else:
            px_, pz_, pr = pond
            key = None
        placed.append((round(px_), round(pz_), pr))
        pond_m = (pr * (.8 + .4 * wob) - np.hypot(X - px_, Z - pz_)) > 0
        depth = np.maximum(depth, np.where(pond_m, pr * 1.2 - np.hypot(X - px_, Z - pz_), -1e9))
        rid[pond_m] = -1
        near4 |= grow(pond_m, 81)[::f, ::f]
        if key and REG[key][0] not in ("desert", "lava"):
            d = np.hypot(sx4 - px_, sz4 - pz_)
            k = int(d.argmin())
            if d[k] < 430:
                tx, tz = float(sx4[k]), float(sz4[k])
                side = 1 if rng.random() < .5 else -1
                mid = ((px_ + tx) / 2 - (tz - pz_) * .2 * side, (pz_ + tz) / 2 + (tx - px_) * .2 * side)
                brooks.append(catmull([(px_, pz_), mid, (tx, tz)], 16))
                opt.setdefault("_brook_ctrl", []).append([(round(px_), round(pz_)), (round(mid[0]), round(mid[1])), (round(tx), round(tz))])

    # ---- oases: small springs spread over a region, each in a ring of palms
    oases = []
    if opt.get("oases"):
        key, n = opt["oases"]
        cur = Image.fromarray(((rid[::f, ::f] == ni[key]) & ~near4).astype(np.uint8) * 255)
        for _ in range(5):
            cur = cur.filter(ImageFilter.MinFilter(3))
        ys, xs = np.nonzero(np.asarray(cur) > 127)
        for k in rng.permutation(len(ys)):
            px_, pz_ = float(x4[ys[k], xs[k]]), float(z4[ys[k], xs[k]])
            if all(math.hypot(px_ - a, pz_ - b) > 115 for a, b in oases):
                oases.append((px_, pz_))
            if len(oases) == n:
                break
        if len(oases) < n:
            print(f"   !! only {len(oases)} oases fit")
        for (px_, pz_) in oases:
            om = (15 * (.8 + .4 * wob) - np.hypot(X - px_, Z - pz_)) > 0
            depth = np.maximum(depth, np.where(om, 18 - np.hypot(X - px_, Z - pz_), -1e9))
            rid[om] = -1
    if sk:
        depth[sk["erase"]] = -1e9
    water = depth > 0
    opt["_ponds"] = placed

    kind = np.zeros((H, W), dtype=np.int16)
    for i, key in enumerate(keys):
        kind[rid == i] = KI[REG[key][0]]
    kind[rid >= nk] = KI["glade"]
    kind[range_m] = KI["range"]
    kind[water] = KI["water"]
    kind[isl & great] = KI["island"]
    kind[border] = KI["border"]

    # ---- colour
    rgb = np.zeros((H, W, 3), dtype=np.float32)
    for k, c in COL.items():
        rgb[kind == KI[k]] = c
    n_mid = fbm(70, s + 10, 3)
    n_lo = fbm(260, s + 11, 2)
    trees = noise(9, s + 12)
    specks = noise(7, s + 13)
    rgb *= (0.9 + 0.2 * n_mid)[..., None]

    def mask(k):
        return kind == KI[k]

    def tint(m, colour, amount):
        rgb[m] = rgb[m] * (1 - amount) + np.array(colour, dtype=np.float32) * amount

    tint(mask("mush") & (trees > .62), (96, 140, 70), .55)
    tint(mask("mush") & (specks > .9), (232, 132, 104), .85)
    tint(mask("home") & (specks > .92), (250, 232, 150), .8)
    tint(mask("home") & (trees > .8), (150, 186, 100), .5)
    tint(mask("glade") & (specks > .86), (255, 238, 150), .85)
    tint(mask("glade") & (specks < .1), (244, 176, 204), .8)
    tint(mask("dark") & (trees > .42), (34, 62, 46), .6)
    tint(mask("dark") & (specks > .955), (150, 220, 190), .6)
    tint(mask("jungle") & (trees > .5), (24, 100, 96), .55)
    tint(mask("jungle") & (specks > .86), (150, 255, 226), .85)
    tint(mask("island") & (trees > .5), (40, 112, 90), .5)
    pools = fbm(46, s + 14, 2)
    tint(mask("swamp") & (pools < .4), (66, 104, 112), .8)
    tint(mask("swamp") & (trees > .7), (74, 96, 62), .5)
    tint(mask("grass") & (fbm(110, s + 22, 2) > .56), (200, 214, 122), .5)
    tint(mask("grass") & (trees > .88), (112, 160, 80), .6)
    tint(mask("grass") & (specks > .93), (252, 244, 180), .8)
    tint(mask("rhills") & (fbm(64, s + 23, 2) > .56), (150, 172, 112), .5)
    tint(mask("rhills") & (specks > .8), (112, 108, 100), .75)
    tint(mask("rhills") & (specks < .08), (214, 208, 190), .7)
    mist = np.clip((fbm(170, s + 15, 2) - .45) * 4, 0, 1)
    m = mask("high")
    rgb[m] = rgb[m] * (1 - .3 * mist[m, None]) + 240 * .3 * mist[m, None]
    tint(mask("high") & (fbm(38, s + 16, 2) > .62), (138, 140, 134), .6)
    ridged = 1 - np.abs(2 * fbm(80, s + 17, 3) - 1)
    tint(mask("frozen") & (ridged > .93), (150, 192, 224), .8)
    tint(mask("frozen") & (fbm(60, s + 18, 2) > .62), (196, 214, 230), .6)
    dunes = np.sin((X * .6 + Z * .28 + 90 * n_lo) / 21)
    tint(mask("desert") & (dunes > .72), (204, 170, 106), .55)
    cracks = 1 - np.abs(2 * fbm(64, s + 19, 3) - 1)
    tint(mask("lava") & (cracks > .9), (255, 122, 30), .95)
    tint(mask("lava") & (cracks > .82) & (cracks <= .9), (170, 70, 40), .6)
    lumpy = fbm(22, s + 30, 2)
    for (px_, pz_) in oases:
        d = np.hypot(X - px_, Z - pz_)
        grove = (d < 44 * (.55 + .9 * lumpy)) & mask("desert")
        tint(grove, (150, 176, 96), .55)
        tint(grove & (trees > .5), (58, 110, 56), .85)
    for kind_, pts, wid in opt.get("paint", []):
        d = line_dist(X, Z, pts) if len(pts) > 1 else np.hypot(X - pts[0][0], Z - pts[0][1])
        m = (d < wid / 2 * (.55 + .9 * fbm(40, s + 31, 2))) & ~mask("water") & ~mask("range") & ~mask("border") & ~mask("island")
        if kind_ == "woods":
            tint(m, (40, 70, 50), .45)
            tint(m & (trees > .4), (24, 48, 34), .7)
        else:
            tint(m, (198, 220, 134), .7)
            tint(m & (specks > .9), (252, 240, 170), .8)
    if sk:
        grove = sk["oasis"] & mask("desert")
        tint(grove, (150, 176, 96), .6)
        tint(grove & (trees > .5), (58, 110, 56), .85)
    if opt.get("tower"):
        tint(mask("island"), (34, 80, 58), .55)
        tint(mask("island") & (specks > .85), (120, 118, 110), .7)
    for g in glades if points else []:
        soft = np.clip((70 - np.hypot(X - g["_at"][0], Z - g["_at"][1])) / 45, 0, 1) * (~mask("water") & ~mask("range") & ~mask("border"))
        rgb[:] = rgb * (1 - .38 * soft[..., None]) + np.array((214, 228, 150), dtype=np.float32) * .38 * soft[..., None]

    # ---- relief
    hb = np.zeros((H, W), dtype=np.float32)
    rough = np.zeros((H, W), dtype=np.float32)
    for k in KINDS:
        m = mask(k)
        hb[m] = BASE_H[k]
        rough[m] = ROUGH[k]
    detail = (1 - np.abs(2 * fbm(95, s + 20, 4) - 1)) * .7 + fbm(30, s + 21, 2) * .3
    height = smooth(hb, 10) * .6 + smooth(rough, 6) * detail
    gy, gx = np.gradient(height)
    shade = np.clip(1 + 13 * (gx + gy), .5, 1.4)
    rgb *= shade[..., None]
    peaks = (mask("range") | mask("border")) & (detail > .78)
    tint(peaks, (176, 176, 172), .5)

    # ---- outlines, water, streams, cliffs, paths
    idx = kind.astype(np.int32) * 100 + rid
    e = np.zeros((H, W), dtype=bool)
    e[:, 1:] |= idx[:, 1:] != idx[:, :-1]
    e[1:, :] |= idx[1:, :] != idx[:-1, :]
    e2 = e.copy()
    e2[:, :-1] |= e[:, 1:]
    e2[:-1, :] |= e[1:, :]
    wm = mask("water")
    rgb[e2 & ~wm] *= .72

    shore = np.clip(depth / 70, 0, 1)
    if sk:
        soft = np.asarray(Image.fromarray(wm.astype(np.uint8) * 255).filter(ImageFilter.GaussianBlur(17)), dtype=np.float32) / 255
        shore = np.clip((soft - .5) * 2.3, 0, 1)
    rgb[wm] = np.array((150, 204, 232), dtype=np.float32) * (1 - shore[wm, None]) + np.array((70, 136, 196), dtype=np.float32) * shore[wm, None]
    rgb[wm] *= (0.96 + 0.08 * n_mid[wm, None])
    rgb[e2 & wm] *= .86

    land = ~mask("border") & ~wm & ~mask("range") & ~mask("island")
    riv = Image.new("L", (W, H), 0)
    dr = ImageDraw.Draw(riv)
    for pts, wid in opt.get("rivers", []):
        dr.line([to_px(*p) for p in catmull(pts)], fill=255, width=min(wid, THIN), joint="curve")
    for dense in brooks:
        dr.line([to_px(*p) for p in dense], fill=255, width=3, joint="curve")
    flow = ((np.asarray(riv) > 128) | grow(line["stream"], 3) | grow(line["river"], 5)) & land
    if "river" in sk:  # the painted network replaces the lines drawn along borders next to it
        flow &= ~grow(sk["new"], 41)
        rv = sk["river"] & wm
        rgb[rv] = np.array((46, 104, 188), dtype=np.float32) * (0.96 + 0.08 * n_mid[rv, None])
        rgb[e2 & rv] *= .86
    if sk:
        flow &= ~sk["erase"]
    tint(grow(flow, 3) & land & ~flow, (52, 96, 132), .55)
    tint(flow, (104, 170, 218), .96)

    # waterfalls: a white streak down the border rock into the pond below it
    falls = []
    for (fx, fz) in opt.get("waterfalls", []):
        bm = mask("border") & (np.hypot(X - fx, Z - fz) < 160)
        if not bm.any():
            print(f"   !! waterfall ({fx}, {fz}): no border rock within 160 m")
            continue
        k = int(np.hypot(X[bm] - fx, Z[bm] - fz).argmin())
        bx, bz = float(X[bm][k]), float(Z[bm][k])
        n = max(1.0, math.hypot(bx - fx, bz - fz))
        tx, tz = bx + (bx - fx) / n * 44, bz + (bz - fz) / n * 44
        fall = (seg_dist(X, Z, (bx, bz), (tx, tz)) < 5) & ~wm
        tint(grow(fall, 3) & ~fall & ~wm, (60, 92, 120), .6)
        tint(fall, (236, 246, 252), .95)
        falls.append(dict(x=bx, z=bz, pond=(fx, fz), gap=round(n)))
    opt["_falls"] = falls

    cl = grow(line["cliff"], 7) & land & ~flow
    tint(cl, (116, 108, 98), .9)
    tint(grow(line["cliff"], 3) & cl, (72, 66, 60), .85)

    pm &= ~mask("border") & ~mask("range") & ~wm
    if not os.environ.get("NO_PATHS"):  # NO_PATHS=1: leave the footpaths off the picture (the terrain-only map)
        tint(grow(pm, 3) & ~pm & ~wm, (70, 54, 34), .6)
        tint(pm, (240, 220, 168), .95)

    img = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))

    # ---- numbers
    def extent(m):
        xs, zs = X[m], Z[m]
        return dict(area=m.sum() * PX * PX / 1e6,
                    w=round((np.percentile(xs, 97) - np.percentile(xs, 3)) / 10) * 10,
                    h=round((np.percentile(zs, 97) - np.percentile(zs, 3)) / 10) * 10,
                    cx=float(xs.mean()), cz=float(zs.mean()))

    stats = {}
    for i, key in enumerate(keys):
        stats[key] = extent(rid == i)
        stats[key]["walk"] = walk.get(key)
        stats[key]["hub"] = hub[key]
    opt["_lake"] = extent(great & ~border)
    opt["_lake2"] = extent(lake2 & ~border) if lake2.any() else None
    opt["_island"] = extent(isl & great)
    opt["_oases"] = oases
    playable = (~mask("border") & ~mask("range")).sum() * PX * PX / 1e6
    fr = rid == ni["fr"]
    lv = rid == ni["lv"]
    fp = np.stack([X[fr][::97], Z[fr][::97]], 1)
    lp = np.stack([X[lv][::97], Z[lv][::97]], 1)
    opt["_gap"] = float(np.sqrt(((fp[:, None, :] - lp[None, :, :]) ** 2).sum(-1)).min())

    # ---- altar spot: deep inside the region, off the paths and the label, on the side away from home
    near_path = grow(pm, 41)[::f, ::f] | grow(flow | cl | wm, 21)[::f, ::f]
    hx, hz = hub["home"]
    altars = {}
    for i, key in enumerate(keys):
        if key == "home":
            continue
        cur = Image.fromarray(((rid[::f, ::f] == i) & ~near_path).astype(np.uint8) * 255)
        dep = np.zeros(x4.shape, dtype=np.float32)
        for _ in range(9):
            cur = cur.filter(ImageFilter.MinFilter(3))
            dep += np.asarray(cur) > 127
        lx, lz = label_at(opt, key, hub)
        boxed = (np.abs(x4 - lx) < 300) & (z4 > lz - 110) & (z4 < lz + 170)
        score = dep + 0.004 * np.hypot(x4 - hx, z4 - hz) - 100 * boxed - 100 * (dep < 3)
        k = np.unravel_index(int(score.argmax()), score.shape)
        altars[key] = (float(x4[k]), float(z4[k]))

    home_touch = sorted({nodes[b if a == ni["home"] else a] for (a, b) in adj if ni["home"] in (a, b)})
    opt.update(_stats=stats, _playable=playable, _keys=keys, _ents=ents, _altars=altars, _hub=hub, _walk=walk,
               _home_touch=home_touch, _adj={(nodes[a], nodes[b]): v for (a, b), v in adj.items()})
    opt["_rid_at"] = lambda x, z: (lambda r: nodes[r] if r >= 0 else None)(int(rid[cell(x, z)]))
    # read by world_map_heights.py
    opt["_layers"] = dict(kind=kind, water=wm, great=great & wm, flow=flow, path=pm, isl=isl & great)
    return img


def label_at(opt, key, hub):
    if key in opt.get("label_at", {}):
        return opt["label_at"][key]
    if key == "home":
        return hub["home"][0] + 30, hub["home"][1] - 120
    return hub[key][0], hub[key][1] + 100


# ---------------------------------------------------------------- overlay
def y(z):
    return H_M - z


ICONS = {
    "home": '<path d="M-26 4 L0 -24 L26 4 L18 4 L18 24 L-18 24 L-18 4 Z" fill="#b3261e" stroke="#fff" stroke-width="5" stroke-linejoin="round"/>',
    "portal": '<circle r="25" fill="#2b1a4f" stroke="#fff" stroke-width="5"/><circle r="15" fill="none" stroke="#c9a6ff" stroke-width="5"/><circle r="5" fill="#f1e6ff"/>',
    "altar": '<circle r="27" fill="#2a2135" stroke="#f2c94c" stroke-width="5"/><path d="M0 -17 L5 -5 L18 -5 L8 3 L12 16 L0 8 L-12 16 L-8 3 L-18 -5 L-5 -5 Z" fill="#f2c94c"/>',
    "altar_open": '<circle r="27" fill="#2a2135" stroke="#f2c94c" stroke-width="5" stroke-dasharray="9 7"/><text y="13" font-size="38" font-weight="700" text-anchor="middle" fill="#f2c94c">?</text>',
    "mini": '<path d="M0 -27 L25 0 L0 27 L-25 0 Z" fill="#c0392b" stroke="#fff" stroke-width="5" stroke-linejoin="round"/><circle r="7" fill="#fff"/>',
    "bridge": '<circle r="24" fill="#fff" stroke="#1f4a66" stroke-width="5"/><path d="M-15 6 Q0 -16 15 6" fill="none" stroke="#1f4a66" stroke-width="5.5" stroke-linecap="round"/><path d="M-16 7 H16" stroke="#1f4a66" stroke-width="5" stroke-linecap="round"/>',
    "gate": '<circle r="24" fill="#fff" stroke="#5a3d22" stroke-width="5"/><path d="M-11 13 V-6 Q0 -18 11 -6 V13" fill="none" stroke="#5a3d22" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"/>',
    "pass": '<rect x="-30" y="-16" width="60" height="32" rx="16" fill="#fff" stroke="#3a3a36" stroke-width="4"/><path d="M-18 0 H18 M-18 0 l9 -8 M-18 0 l9 8 M18 0 l-9 -8 M18 0 l-9 8" stroke="#3a3a36" stroke-width="4.5" fill="none" stroke-linecap="round"/>',
    "cave": '<path d="M-24 20 L-24 0 A24 24 0 0 1 24 0 L24 20 Z" fill="#1c1c1c" stroke="#fff" stroke-width="5" stroke-linejoin="round"/>',
    "ruins": '<g fill="#eceae2" stroke="#3a3a36" stroke-width="4"><rect x="-24" y="-18" width="12" height="36"/><rect x="-5" y="-6" width="12" height="24"/><rect x="14" y="-22" width="12" height="40"/></g>',
    "closed": '<rect x="-30" y="-20" width="60" height="40" rx="6" fill="#3a3a36" stroke="#fff" stroke-width="4"/><path d="M-16 -20 V20 M0 -20 V20 M16 -20 V20" stroke="#f2c94c" stroke-width="5"/>',
    "tower": '<path d="M-13 26 L-9 -12 L-16 -12 L-16 -26 L-9 -26 L-9 -20 L-3 -20 L-3 -26 L3 -26 L3 -20 L9 -20 L9 -26 L16 -26 L16 -12 L9 -12 L13 26 Z" fill="#2a1d24" stroke="#f2c94c" stroke-width="4" stroke-linejoin="round"/><circle cy="-3" r="5" fill="#ff5a36"/>',
    "boat": '<path d="M-24 4 H24 L15 20 H-15 Z" fill="#fff" stroke="#1f4a66" stroke-width="4.5" stroke-linejoin="round"/><path d="M0 4 V-24 L17 -2 Z" fill="#1f4a66"/>',
}
ENT_ICON = {"stream": "bridge", "river": "bridge", "cliff": "gate", "pass": "pass"}


def icon(name, x, z, scale=1.0, title=""):
    t = f"<title>{title}</title>" if title else ""
    return f'<g transform="translate({x:.0f} {y(z):.0f}) scale({scale})">{t}{ICONS[name]}</g>'


def nm(opt, key):
    if key in REG:
        return opt.get("names", {}).get(key, REG[key][1])
    return next(g["name"] for g in opt["glades"] if g["id"] == key)


def overlay(opt):
    st, hub = opt["_stats"], opt["_hub"]
    o = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W_M} {H_M}" class="ov" font-family="Segoe UI, system-ui, sans-serif">']
    for pts in opt.get("boats", []):
        pts = list(pts)
        d = "M" + " L".join(f"{p[0]:.0f} {y(p[1]):.0f}" for p in (catmull(pts, 10) if len(pts) > 2 else pts))
        o.append(f'<path class="way" d="{d}" stroke="#12384f" stroke-width="6" stroke-dasharray="16 12" fill="none"/>')
    ic = opt["icons"]
    boxes = []
    for key in opt["_keys"]:
        kind, name, sub = REG[key]
        name = opt.get("names", {}).get(key, name)
        cx, cz = label_at(opt, key, hub)
        dark = kind in ("dark", "lava", "jungle", "swamp")
        fill, halo, plate = ("#fff", "#10140f", "rgba(14,18,13,.62)") if dark else ("#15190f", "#fff", "rgba(255,255,255,.72)")
        tier = opt["tiers"].get(key)
        fs = 38 if key == "home" else 46
        yy = y(cz)
        w = max(len(name) * fs * .55, len(sub) * 30 * .5) + 36
        top, hgt = yy - fs * .98, fs * 1.25 + (38 if sub else 0)
        boxes.append((cx - w / 2, top - (60 if tier else 0), cx + w / 2, top + hgt))
        o.append(f'<rect class="plate" x="{cx - w / 2:.0f}" y="{top:.0f}" width="{w:.0f}" height="{hgt:.0f}" rx="14" fill="{plate}"/>')
        if tier:
            o.append(f'<g class="tier" style="transform-origin:{cx:.0f}px {yy - 72:.0f}px"><circle cx="{cx:.0f}" cy="{yy - 72:.0f}" r="26" fill="#15190f" stroke="#fff" stroke-width="4"/>'
                     f'<text x="{cx:.0f}" y="{yy - 60:.0f}" font-size="34" font-weight="700" fill="#fff" text-anchor="middle">{tier}</text></g>')
        o.append(f'<text class="nm" x="{cx:.0f}" y="{yy:.0f}" font-size="{fs}" font-weight="700" fill="{fill}" stroke="{halo}" stroke-width="7" stroke-opacity=".55" paint-order="stroke" stroke-linejoin="round" text-anchor="middle">{name}</text>')
        if sub:
            o.append(f'<text class="sb" x="{cx:.0f}" y="{yy + 36:.0f}" font-size="30" fill="{fill}" text-anchor="middle">{sub}</text>')

    def clear(x, z):
        py, own = y(z), opt["_rid_at"](x, z)
        for (x0, y0, x1, y1) in boxes:
            if x0 - 40 < x < x1 + 40 and y0 - 40 < py < y1 + 40:
                cands = [(x, y1 + 55), (x, y0 - 55), (x1 + 60, py), (x0 - 60, py)]
                for (nx, ny) in cands:
                    if opt["_rid_at"](nx, H_M - ny) == own:
                        return nx, H_M - ny
                return cands[0][0], H_M - cands[0][1]
        return x, z

    lx, lz = opt["lake_label"]
    lake_txt = 'font-weight="700" font-style="italic" fill="#0f3550" stroke="#dff0fa" stroke-width="7" stroke-opacity=".7" paint-order="stroke" text-anchor="middle"'
    o.append(f'<text class="lk" x="{lx:.0f}" y="{y(lz):.0f}" font-size="42" {lake_txt}>Great Lake</text>')
    if opt.get("lake2"):
        l2 = opt["_lake2"]
        o.append(f'<text class="lk" x="{l2["cx"]:.0f}" y="{y(l2["cz"]) + 12:.0f}" font-size="32" {lake_txt}>{opt["lake2"]["name"]}</text>')
    for e in opt["_ents"]:
        if e["type"] in ENT_ICON and not e.get("portal"):
            o.append(f'<g class="sm">{icon(ENT_ICON[e["type"]], e["x"], e["z"], .8, f"{nm(opt, e["a"])} to {nm(opt, e["b"])}: {HOW[e["type"]]}")}</g>')
    for name in ("cave", "ruins", "closed", "boat"):
        for p in ic.get(name, []):
            px, pz = clear(p[0], p[1]) if name in ("cave", "ruins") else p
            o.append(f'<g class="sm">{icon(name, px, pz, .9)}</g>')
    if opt.get("tower"):
        tx, tz = opt["tower"]
        o.append(f'<g class="big">{icon("tower", tx, tz, 1.3, "Final boss tower")}</g>')
        o.append(f'<text class="sb" x="{tx:.0f}" y="{y(tz) + 76:.0f}" font-size="28" font-weight="700" fill="#fff" stroke="#2a1d24" stroke-width="7" paint-order="stroke" text-anchor="middle">Final boss</text>')
    else:
        ix, iz, ir = opt["island"]
        o.append(f'<g class="sm">{icon("ruins", ix, iz, .8)}</g>')
    if opt.get("mini"):
        e = next((e for e in opt["_ents"] if {e["a"], e["b"]} == set(opt["mini"])), None)
        if e:
            bx, bz = hub[opt["mini"][1]]
            d = math.hypot(bx - e["x"], bz - e["z"]) or 1
            o.append(f'<g class="big">{icon("mini", e["x"] + (bx - e["x"]) / d * 62, e["z"] + (bz - e["z"]) / d * 62, .9, "Miniboss guarding the crossing")}</g>')
    for key, (ax, az) in opt["_altars"].items():
        kind_ = "altar_open" if key in OPEN_ALTAR else "altar"
        o.append(f'<g class="big">{icon(kind_, ax, az, 1.0, "Boss altar: " + nm(opt, key))}</g>')
    pt = opt.get("portal_points")
    for g in opt.get("glades", []):
        gx, gz = g["_at"]
        o.append(f'<g class="big">{icon("portal", gx, gz, .85 if pt else 1.0, g["name"] + ": portal")}</g>')
        o.append(f'<text class="sb" x="{gx:.0f}" y="{y(gz) + (58 if pt else 68):.0f}" font-size="{26 if pt else 30}" font-weight="700" font-style="italic" fill="#fff" stroke="#2b1a4f" stroke-width="7" paint-order="stroke" text-anchor="middle">{g["name"]}</text>')
    o.append(icon("home", ic["home"][0], ic["home"][1], 1.25))
    o.append('<g transform="translate(1905 150)"><path d="M0 -70 L24 10 L0 -8 L-24 10 Z" fill="#fff" stroke="#15190f" stroke-width="5" stroke-linejoin="round"/>'
             '<text y="52" font-size="44" font-weight="700" fill="#fff" stroke="#15190f" stroke-width="7" paint-order="stroke" text-anchor="middle">N</text></g>')
    o.append('<g transform="translate(1380 2952)"><path d="M0 0 H500 M0 -14 V14 M500 -14 V14 M250 -9 V9" stroke="#fff" stroke-width="7" fill="none"/>'
             '<text x="250" y="-20" font-size="38" font-weight="700" fill="#fff" stroke="#15190f" stroke-width="7" paint-order="stroke" text-anchor="middle">500 m</text></g>')
    o.append("</svg>")
    return "".join(o)


LEGEND = [("home", "Home"), ("portal", "Portal at a fork in the road"), ("tower", "Final boss tower on the island"), ("bridge", "Entrance: bridge over a stream or river"),
          ("gate", "Entrance: gate in a cliff line"), ("pass", "Entrance: pass through the mountains"),
          ("mini", "Miniboss guarding the crossing"), ("altar", "Boss altar"), ("altar_open", "Boss altar, boss not decided"),
          ("cave", "Cave"), ("ruins", "Ruins"), ("closed", "Closed pass: the map grows north from here later"),
          ("boat", "Boat landing (suggested, late)")]
SWATCH = [("#68aada", "Stream or river: a region border"), ("#746c62", "Cliff line: a region border"),
          ("#f0dca8", "Footpath"), ("#76a650", "Oasis"), ("#8c8b86", "Mountains: impassable")]


def data_uri(img):
    buf = io.BytesIO()
    img.save(buf, "JPEG", quality=86, optimize=True)
    return "data:image/jpeg;base64," + base64.b64encode(buf.getvalue()).decode()


def r50(v):
    return f"{round(v / 50) * 50:,}"


def page(opts, uris):
    n = len(opts)
    word = {2: "two", 3: "three", 4: "four", 5: "five", 6: "six"}.get(n, str(n))
    title = getattr(L, "TITLE", f"Region positions: {word} layouts to pick from")
    sub = getattr(L, "SUB", "")
    fixed_title = getattr(L, "FIXED_TITLE", f"The same in all {word}")
    all_btn = "Side by side" if n <= 3 else f"Compare all {word}"
    cols = n if n <= 5 else math.ceil(n / 2)

    def li(items, o):
        return "".join(f"<li>{t.replace('{gap}', r50(o['_gap']))}</li>" for t in items)

    secs, tabs = [], []
    rows = {k: [] for k in ("se", "mid", "lake", "island", "lake2", "portals", "ents", "forest", "far", "gap", "play")}
    for o, uri in zip(opts, uris):
        st = o["_stats"]
        far_key = max((k for k in st if k != "home"), key=lambda k: st[k]["walk"] or 0)
        size_rows = "".join(
            f'<tr><td>{o["tiers"].get(k, "")}</td><td>{nm(o, k)}</td><td>{st[k]["w"]:,} × {st[k]["h"]:,} m</td><td>{st[k]["area"]:.2f} km²</td>'
            f'<td>{"" if k == "home" else r50(st[k]["walk"]) + " m"}</td></tr>' for k in sorted(o["_keys"], key=lambda k: (k != "home", o["tiers"].get(k, 9), ORDER.index(k))))
        lk = o["_lake"]
        size_rows += f'<tr><td></td><td>Great Lake</td><td>{lk["w"]:,} × {lk["h"]:,} m</td><td>{lk["area"]:.2f} km²</td><td></td></tr>'
        if o.get("tower"):
            il = o["_island"]
            size_rows += f'<tr><td>7</td><td>Tower island</td><td>{il["w"]:,} × {il["h"]:,} m</td><td>{il["area"]:.2f} km²</td><td></td></tr>'
        if o["_lake2"]:
            l2 = o["_lake2"]
            size_rows += f'<tr><td></td><td>{o["lake2"]["name"]}</td><td>{l2["w"]:,} × {l2["h"]:,} m</td><td>{l2["area"]:.2f} km²</td><td></td></tr>'
        seen, ent_rows = set(), ""
        for e in o["_ents"]:
            k = (frozenset((e["a"], e["b"])), e["type"])
            if k in seen:
                continue
            seen.add(k)
            how = HOW[e["type"]] + (f', at the {e["portal"]} portal' if e.get("portal") else "")
            ent_rows += f'<tr><td>{nm(o, e["a"])}</td><td>{nm(o, e["b"])}</td><td>{how}</td></tr>'
        hard = sum(1 for (_, t) in seen if t != "glade")
        pick = '<span class="pick">My pick</span>' if o.get("pick") else ""
        glade_txt = "".join(f"<li><b>{g['name']}</b>: {g['note']}</li>" for g in o["glades"])
        secs.append(f'''<section class="opt" id="opt{o["id"]}" data-id="{o["id"]}">
<div class="fig" data-open="{o["id"]}"><img src="{uri}" alt="Layout {o["id"]}: {o["name"]}">{overlay(o)}</div>
<div class="txt"><h2><span class="letter">{o["id"]}</span>{o["name"]}{pick}</h2>
<p class="idea">{o["idea"]}</p>
<div class="details">
<h3>Why it reads as natural</h3><ul>{li(o["natural"], o)}</ul>
<h3>The way through</h3><p>{o["path"]}</p>
<h3>{'Portals' if o.get('portal_points') else 'Crossroads glades and portals'}</h3><ul>{glade_txt}</ul>
<div class="pc"><div><h3>For</h3><ul class="pro">{li(o["pros"], o)}</ul></div><div><h3>Against</h3><ul class="con">{li(o["cons"], o)}</ul></div></div>
<details open><summary>Sizes</summary><div class="wrap"><table><tr><th>Tier</th><th>Region</th><th>About</th><th>Area</th><th>Walk from home</th></tr>{size_rows}</table></div></details>
<details><summary>Entrances ({len(seen)})</summary><div class="wrap"><table><tr><th>From</th><th>To</th><th>How</th></tr>{ent_rows}</table></div></details>
</div></div></section>''')
        tabs.append(f'<button data-show="{o["id"]}">{o["id"]} · {o["name"]}</button>')
        rows["se"].append(o["across"])
        rows["mid"].append(o["centre"])
        rows["lake"].append(f'{lk["w"]:,} × {lk["h"]:,} m')
        rows["lake2"].append(f'{o["lake2"]["name"]}, {o["_lake2"]["w"]} × {o["_lake2"]["h"]} m' if o["_lake2"] else "none")
        rows["portals"].append(f'{len(o["glades"])} ' + ("at forks" if o.get("portal_points") else "glades"))
        il = o["_island"]
        rows["island"].append(f'{il["w"]} × {il["h"]} m, final boss tower' if o.get("tower") else f'{il["w"]} × {il["h"]} m, ruins')
        rows["ents"].append(f'{hard}')
        rows["forest"].append(", ".join(f'{st[k]["w"]}×{st[k]["h"]}' for k in ("mf", "df", "jg")))
        rows["far"].append(f'{nm(o, far_key)}, {r50(st[far_key]["walk"])} m')
        rows["gap"].append(f'{r50(o["_gap"])} m')
        rows["play"].append(f'{o["_playable"]:.1f} km²')
    head = "".join(f'<th>{o["id"]} · {o["name"]}</th>' for o in opts)
    if getattr(L, "SKETCH", None):
        raw = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), L.SKETCH), "rb").read()
        secs.insert(1, f'''<section class="opt" id="optS" data-id="S">
<div class="fig" data-open="S"><img src="data:image/png;base64,{base64.b64encode(raw).decode()}" alt="Your annotated sketch"></div>
<div class="txt"><h2><span class="letter">S</span>Your sketch</h2><p class="idea">{L.SKETCH_NOTE}</p></div></section>''')
        tabs.insert(1, '<button data-show="S">Your sketch</button>')
        cols += 1

    def tr(label, key):
        return f"<tr><td>{label}</td>" + "".join(f"<td>{v}</td>" for v in rows[key]) + "</tr>"

    legend = "".join(f'<li><svg viewBox="-34 -34 68 68" width="26" height="26">{ICONS[k]}</svg>{t}</li>' for k, t in LEGEND)
    legend += "".join(f'<li><span class="key" style="background:{c}"></span>{t}</li>' for c, t in SWATCH)
    lk0, il0 = opts[0]["_lake"], opts[0]["_island"]
    fixed = "".join("<li>" + t.replace("{lake}", f'{r50(lk0["w"])} × {r50(lk0["h"])} m').replace("{island}", f'{r50(il0["w"])} × {r50(il0["h"])} m') + "</li>"
                    for t in FIXED)
    return f'''<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><title>{title}</title>
<meta name="viewport" content="width=device-width, initial-scale=1">
<style>
:root{{--ink:#1b1f18;--mute:#5d6257;--line:#d5d6c8;--bg:#f4f3ec;--card:#fffefa;--accent:#2f6b4f}}
*{{box-sizing:border-box}}
body{{margin:0;background:var(--bg);color:var(--ink);font:15px/1.5 "Segoe UI",system-ui,sans-serif}}
header,nav,main,footer{{max-width:1640px;margin:0 auto;padding:0 20px}}
header{{padding-top:22px}} h1{{font-size:24px;margin:0 0 4px;text-wrap:balance}} .sub{{margin:0;color:var(--mute);max-width:95ch}}
nav{{display:flex;flex-wrap:wrap;gap:8px;padding-top:14px;padding-bottom:14px;position:sticky;top:0;background:var(--bg);z-index:5}}
nav button{{font:inherit;padding:7px 14px;border:1px solid var(--line);border-radius:999px;background:var(--card);color:var(--ink);cursor:pointer}}
nav button:hover{{border-color:var(--accent)}} nav button[aria-pressed=true]{{background:var(--accent);border-color:var(--accent);color:#fff}}
nav button:focus-visible,.fig:focus-visible,summary:focus-visible{{outline:3px solid #1f4f8f;outline-offset:2px}}
.fig{{position:relative;line-height:0;border-radius:8px;overflow:hidden;border:1px solid #6d6f68;background:#777}}
.fig img{{width:100%;height:auto;display:block}} .fig .ov{{position:absolute;inset:0;width:100%;height:100%}}
h2{{font-size:19px;margin:0 0 4px;display:flex;align-items:center;gap:10px;flex-wrap:wrap}}
.letter{{display:inline-grid;place-items:center;width:30px;height:30px;border-radius:50%;background:var(--ink);color:#fff;font-size:16px}}
.pick{{font-size:12px;font-weight:600;background:#f2c94c;color:#3b2f00;padding:2px 9px;border-radius:999px}}
.idea{{margin:0 0 6px}} h3{{font-size:14px;margin:16px 0 4px}} ul{{margin:0;padding-left:18px}} li{{margin:3px 0}}
.pc{{display:grid;grid-template-columns:1fr 1fr;gap:18px}} .pro li::marker{{color:#2f6b4f}} .con li::marker{{color:#a8501c}}
table{{border-collapse:collapse;width:100%;font-size:14px}} th,td{{text-align:left;padding:5px 12px 5px 0;border-bottom:1px solid var(--line);vertical-align:top}} th{{font-weight:600}}
.wrap{{overflow-x:auto}} details{{margin-top:14px}} summary{{font-weight:600;font-size:14px;cursor:pointer;padding:3px 0}}
main.compare{{display:grid;grid-template-columns:repeat({cols},minmax(0,1fr));gap:14px}}
main.compare .details{{display:none}} main.compare .fig{{cursor:pointer}} main.compare .txt{{padding-top:10px}}
main.compare .sb,main.compare .way,main.compare .sm,main.compare .lk,main.compare .plate{{display:none}}
main.compare .nm{{font-size:74px;stroke-width:11px;stroke-opacity:.85}} main.compare .tier{{transform:translateY(-30px) scale(1.5)}}
main.single .opt{{display:none}} main.single .opt.on{{display:grid;grid-template-columns:minmax(300px,720px) minmax(0,1fr);gap:28px;align-items:start}}
footer{{padding-top:26px;padding-bottom:48px}} footer h2{{margin-top:22px}}
.legend{{list-style:none;padding:0;display:flex;flex-wrap:wrap;gap:6px 22px;margin:6px 0 0}} .legend li{{display:flex;align-items:center;gap:8px;margin:0}}
.key{{display:inline-block;width:30px;height:8px;border-radius:4px;border:1px solid #55574f}}
.note{{color:var(--mute);max-width:95ch}} .fixed{{columns:2;column-gap:40px;max-width:1200px}} .fixed li{{break-inside:avoid}}
@media(max-width:1250px){{main.compare{{grid-template-columns:repeat(3,minmax(0,1fr))}}}}
@media(max-width:760px){{main.compare{{grid-template-columns:repeat(2,minmax(0,1fr))}} main.single .opt.on{{grid-template-columns:1fr}} .pc{{grid-template-columns:1fr}} .fixed{{columns:1}}}}
</style></head><body>
<header><h1>{title}</h1>
<p class="sub">{sub}</p></header>
<nav><button data-show="all">{all_btn}</button>{"".join(tabs)}</nav>
<main class="compare">{"".join(secs)}</main>
<footer>
<h2>Legend</h2>
<ul class="legend">{legend}
<li><span class="key" style="background:none;border:0;border-top:4px dashed #12384f;height:0"></span>Boat (suggested, late)</li></ul>
<h2>{fixed_title}</h2>
<ul class="fixed">{fixed}</ul>
<h2>Side by side</h2>
<div class="wrap"><table><tr><th></th>{head}</tr>
{tr("Across the lake from home", "se")}{tr("Centre of the map", "mid")}{tr("Great Lake", "lake")}{tr("Island", "island")}{tr("Second lake", "lake2")}
{tr("Portals", "portals")}{tr("Marked entrances (bridges, gates, passes)", "ents")}{tr("Forests: Mushroom, Dark, Jungle (m)", "forest")}
{tr("Longest walk from home", "far")}{tr("Ice to fire, nearest edges", "gap")}{tr("Playable area", "play")}</table></div>
<p class="note">Sizes and walking distances are measured from these pictures; they are targets for a sketch, not a survey. At today's speeds a day trip on foot reaches about 800 m, so the portals carry the mid and late game in every layout.</p>
</footer>
<script>
const main=document.querySelector('main'),btns=[...document.querySelectorAll('nav button')];
function show(id){{
  main.className=id==='all'?'compare':'single';
  document.querySelectorAll('.opt').forEach(s=>s.classList.toggle('on',s.dataset.id===id));
  btns.forEach(b=>b.setAttribute('aria-pressed',b.dataset.show===id));
  if(id!=='all')window.scrollTo({{top:0}});
}}
btns.forEach(b=>b.addEventListener('click',()=>show(b.dataset.show)));
document.querySelectorAll('.fig').forEach(f=>{{f.tabIndex=0;f.setAttribute('role','button');
  f.addEventListener('click',()=>{{if(main.className==='compare')show(f.dataset.open)}});
  f.addEventListener('keydown',e=>{{if(e.key==='Enter'&&main.className==='compare')show(f.dataset.open)}});}});
const ids=btns.map(b=>b.dataset.show);
show(ids.includes(location.hash.slice(1))?location.hash.slice(1):'all');
</script></body></html>'''


def main():
    out = sys.argv[1]
    preview = sys.argv[2] if len(sys.argv) > 2 else None
    only = sys.argv[3].split(",") if len(sys.argv) > 3 else None
    opts = [o for o in OPTIONS if not only or o["id"] in only]
    uris = []
    for o in opts:
        print(f"== {o['id']} {o['name']}")
        img = build(o)
        if preview:
            img.save(f"{preview}/map_{o['id']}.jpg", quality=86)
        uris.append(data_uri(img))
        st = o["_stats"]
        print(f"   playable {o['_playable']:.2f} km2, ice-fire gap {o['_gap']:.0f} m, lake {o['_lake']['w']}x{o['_lake']['h']} {o['_lake']['area']:.2f} km2")
        for k in o["_keys"]:
            print(f"   {k:5s} {st[k]['area']:.2f} km2  {st[k]['w']}x{st[k]['h']}  centre ({st[k]['cx']:.0f},{st[k]['cz']:.0f})  walk {st[k]['walk'] or -1:.0f}")
        print("   home touches:", o["_home_touch"], "| fr-lv touch:", ("fr", "lv") in o["_adj"] or ("lv", "fr") in o["_adj"])
        print("   borders:", ", ".join(f"{a}-{b} {t} {n}m" for (a, b), (n, t) in sorted(o["_adj"].items()) if t != "glade"))
        print("   glades:", [(g["id"], round(g["_at"][0]), round(g["_at"][1])) for g in o["glades"]])
        print("   ponds:", o["_ponds"])
        print("   brooks:", o.get("_brook_ctrl", []))
        print("   hubs:", {k: (round(v[0]), round(v[1])) for k, v in o["_hub"].items()})
        print("   entrances:", ", ".join(f"{e['a']}>{e['b']} {e['type']}{'@' + e['portal'] if e.get('portal') else ''}" for e in o["_ents"]))
        print(f"   island {o['_island']['w']}x{o['_island']['h']} {o['_island']['area']:.2f} km2, oases {len(o['_oases'])}")
    open(out, "w", encoding="utf-8", newline="\n").write(page(opts, uris))
    print("written", out)


if __name__ == "__main__":
    main()
