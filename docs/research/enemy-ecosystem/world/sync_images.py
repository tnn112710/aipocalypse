# Copies the pictures the page uses from the research folders into img/ and light/ (480 px JPEG).
#   python -X utf8 sync_images.py <unity folder> <store folder>
import os, re, sys, glob
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
unity, store = sys.argv[1], sys.argv[2]
keys = set()
for f in ("forests.py", "regions.py", "rules.py", "rules_more.py"):
    keys |= set(re.findall(r'"((?:r|s|sheet|lineup)_[A-Za-z0-9_]+)"', open(os.path.join(HERE, f), encoding="utf-8").read()))
keys |= {"s_" + m for m in re.findall(r'S\("(\d+)"', open(os.path.join(HERE, "regions.py"), encoding="utf-8").read())}
done, missing = 0, []
for k in sorted(keys):
    src = None
    cands = [os.path.join(unity, "img", k + ".jpg"), os.path.join(unity, "png", k + ".png"), os.path.join(store, "img", k + ".jpg"), os.path.join(store, "shots", k + ".jpg")]
    for c in cands:
        if os.path.exists(c):
            src = c
            break
    if not src:
        missing.append(k)
        continue
    im = Image.open(src).convert("RGB")
    im.thumbnail((1600, 1600) if k.startswith(("sheet", "lineup")) else (480, 480))
    im.save(os.path.join(HERE, "img", k + ".jpg"), "JPEG", quality=84)
    done += 1
print("copied", done, "missing", len(missing), missing)
