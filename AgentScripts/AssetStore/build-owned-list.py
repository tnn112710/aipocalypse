# Writes docs/technicals/ASSET_STORE_OWNED.md from the My Assets scrape (scrape-my-assets.js).
# Usage, from the repo root: python -I AgentScripts/AssetStore/build-owned-list.py [.playwright-mcp/owned.json]
# Prints what changed since the last version (new, now deprecated, gone) and any packs it couldn't place.
import collections, glob, json, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
SRC = os.path.join(ROOT, sys.argv[1] if len(sys.argv) > 1 else '.playwright-mcp/owned.json')
OUT = os.path.join(ROOT, 'docs', 'technicals', 'ASSET_STORE_OWNED.md')
OVERRIDES = os.path.join(HERE, 'match-overrides.json')

data = json.loads(open(SRC, encoding='utf-8').read())
if isinstance(data, str):  # browser_evaluate saves the returned JSON string as a JSON string
    data = json.loads(data)
if 'error' in data:
    sys.exit(data['error'])
items = data['items']
if data.get('stop') != 'complete' or len(items) < data.get('total', 0):
    sys.exit(f"Incomplete scrape: {len(items)} of {data.get('total')} ({data.get('stop')}). Run scrape-my-assets.js again.")


def norm(s):
    return re.sub(r'[^a-z0-9]', '', s.lower())


def core(name):
    # store titles often add a tagline after " - ", ":" or "|"
    return re.split(r'\s[-–|]\s|:|\||\(', name)[0]


# Words that appear in too many pack names to identify one
GENERIC = set(map(norm, '''animation sounds textures free pack samples shaders editor scripts demo common core tools plugins
resources nature water props stylized characters environment effects particles vfx ui gui icons fonts models materials
lowpoly polygon synty sidekick weapons audio music sfx procedural microverse vegetation localization fantasyforest
stylizedweather profiles survivalkit'''.split()))

# What is in the project: vendor folders and the pack names in ASSETS.md / PLUGINS.md
cands = []
for pattern in ['Assets/*', 'Assets/_StoreAssets/*/*', 'Assets/Synty/*', 'Assets/Synty/SidekickCharacters/Characters/*',
                'Assets/Plugins/*', 'Assets/Plugins/*/*', 'Assets/Plugins/Opsive/*/Add-Ons/*', 'Packages/*']:
    for p in glob.glob(os.path.join(ROOT, pattern)):
        if os.path.isdir(p):
            rel = os.path.relpath(p, ROOT).replace('\\', '/')
            cands.append((norm(os.path.basename(p)), rel))
for doc in ['ASSETS.md', 'PLUGINS.md']:
    for line in open(os.path.join(ROOT, 'docs', 'technicals', doc), encoding='utf-8'):
        if not line.startswith('| '):
            continue
        row = line.split('|')[1].strip().strip('*')
        if not row or row in ('Pack', 'Plugin', 'Tag') or row.startswith(('---', '[')):
            continue
        for part in re.split(r',|\(|\)|/| and | — | – ', row):
            cands.append((norm(part), 'row: ' + row))
cands = [(n, src) for n, src in cands if len(n) >= 8 and n not in GENERIC]
overrides = json.load(open(OVERRIDES, encoding='utf-8')) if os.path.exists(OVERRIDES) else {}
overrides.pop('_comment', None)

kept, deprecated, unplaced = [], [], []
for it in items:
    if it['deprecated']:
        deprecated.append(it)
        continue
    if not it.get('path'):
        unplaced.append(it)
        it['path'] = 'slug/' + it['id']
    full, c = norm(it['name']), norm(core(it['name']))
    it['match'] = overrides.get(it['id'], sorted({src for n, src in cands if n in full or (len(c) >= 8 and c == n)}))
    parts = it['path'].split('/')
    it['cat'] = parts[0] + '/' + (parts[1] if len(parts) >= 3 else 'other')
    it['url'] = 'https://assetstore.unity.com/packages/' + it['path']
    kept.append(it)

# Diff against the current file (ids are the number at the end of each store link)
old = set(re.findall(r'\]\(https://assetstore\.unity\.com/packages/[^)]*?(\d+)\)', open(OUT, encoding='utf-8').read())) if os.path.exists(OUT) else set()
now = {x['id'] for x in kept}
dep_ids = {x['id'] for x in deprecated}

TOP = {'3d': '3D', '2d': '2D', 'vfx': 'VFX', 'audio': 'Audio', 'tools': 'Tools', 'templates': 'Templates', 'essentials': 'Essentials'}
SUB = {'Gui': 'GUI', 'Ai ml': 'AI / ML', 'Generative ai': 'Generative AI', 'Behavior ai': 'Behavior AI', 'Sound fx': 'Sound FX',
       'Textures materials': 'Textures & materials', 'Particles effects': 'Particles & effects'}


def title(cat):
    top, sub = cat.split('/')
    sub = sub.replace('-', ' ').capitalize()
    for k, v in SUB.items():
        if sub.startswith(k):
            sub = v + sub[len(k):]
    return f"{TOP.get(top, top.capitalize())} / {sub}"


def esc(s):
    return s.replace('|', '\\|').strip()


groups = collections.defaultdict(list)
for x in kept:
    groups[x['cat']].append(x)
order = sorted(groups, key=lambda k: (list(TOP).index(k.split('/')[0]) if k.split('/')[0] in TOP else 99, k))
matched = sum(1 for x in kept if x['match'])

out = [
    '# Owned Asset Store packs\n',
    f"Every Unity Asset Store pack the studio account owns ({len(kept)} packs, read from My Assets on {data['date']}; "
    f"{len(deprecated)} deprecated packs left out). Owned packs cost nothing to use, so in ASSETS.md → \"Picking assets\" "
    "they count with the SyntyPass (step 3), ahead of buying. [ASSETS.md](ASSETS.md) and [PLUGINS.md](PLUGINS.md) list "
    "what is actually in the project; this file is what could be imported. Generated: don't edit by hand.\n",
    '- **Importing** follows the usual rule (AGENTS.md → "Ask the user first"): ask, the user imports through the '
    'Package Manager (My Assets) into `Assets/_StoreAssets/<Kind>/<Pack>`, then add the ASSETS.md or PLUGINS.md row with a tag.',
    '- **Fit is not checked here:** many packs are older, Built-in-only, 2D or off-style. Check the store page for URP '
    'and Unity 6 support and the style brief before suggesting one.',
    f'- **In project** names the folder or ASSETS / PLUGINS row a pack matched by name ({matched} packs). It is a name '
    'match: check the row before relying on it. Wrong matches are fixed in `AgentScripts/AssetStore/match-overrides.json`.',
    '- **Refresh** (after buying, or when asked): see `AgentScripts/AssetStore/README.md`.\n',
    '## Contents\n',
]
for k in order:
    anchor = re.sub(r'[^a-z0-9 -]', '', title(k).lower()).replace(' ', '-')
    out.append(f"- [{title(k)}](#{anchor}) ({len(groups[k])})")
out.append('')
for k in order:
    out += [f"## {title(k)}\n", '| Pack | Publisher | Updated | In project |', '| --- | --- | --- | --- |']
    for x in sorted(groups[k], key=lambda x: x['name'].lower()):
        m = '; '.join(s[5:] if s.startswith('row: ') else f'`{s}`' for s in x['match'])
        out.append(f"| [{esc(x['name'])}]({x['url']}) | {esc(x['publisher'].title())} | {x['updated']} | {esc(m)} |")
    out.append('')
open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(out))

print(f"Wrote {os.path.relpath(OUT, ROOT)}: {len(kept)} packs ({len(deprecated)} deprecated left out, {matched} in project)")
if old:
    by_id = {x['id']: x for x in items}
    for label, ids in [('New', now - old), ('Now deprecated', old & dep_ids), ('Gone from My Assets', old - now - dep_ids)]:
        for i in sorted(ids):
            x = by_id.get(i)
            print(f"  {label}: {x['name']} ({x['publisher']}) {x['url'] if 'url' in x else ''}" if x else f"  {label}: id {i}")
for x in unplaced:
    print(f"  No category (store lookup failed), listed under Other: {x['name']}")
