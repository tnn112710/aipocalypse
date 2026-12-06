# Builds the World Bestiary page from rules.py, forests.py, regions.py and the pictures in img/ and light/.
#   python -X utf8 build.py <artifact folder> <standalone html>
# The artifact folder gets index.html plus img/*.jpg (the page loads them by relative path);
# the standalone file has every picture inlined.
import base64, html, io, json, math, os, sys
from PIL import Image
import rules as R
import rules_more as X
import forests as F
import regions as G

HERE = os.path.dirname(os.path.abspath(__file__))
E = html.escape
IMG = {}  # key -> jpeg bytes
TYPES = F.TYPES + G.TYPES
REGION = {r["id"]: r for r in R.REGIONS}
TEMPER = {"Shy": "shy", "Calm": "calm", "Territorial": "terr", "Hunter": "hunt", "Relentless": "rel"}
STORE = "https://assetstore.unity.com/packages/package/"
GUNS = [("Pistol", 25), ("AK", 20), ("Shotgun", 96), ("Axe", 35)]


def img_key(key, maxw=340, q=76, folder="img"):
    if not key:
        return ""
    if key in IMG:
        return key
    path = os.path.join(HERE, folder, key + ".jpg")
    if not os.path.exists(path):
        return ""
    im = Image.open(path).convert("RGB")
    im.thumbnail((maxw, maxw))
    buf = io.BytesIO()
    im.save(buf, "JPEG", quality=q, optimize=True)
    IMG[key] = buf.getvalue()
    return key


def pic(key, alt, cls=""):
    k = img_key(key)
    if not k:
        return f'<div class="noimg {cls}">No picture</div>'
    return f'<img class="{cls}" data-k="{k}" alt="{E(alt)}" loading="lazy">'


def money(p):
    return "Owned" if p == 0 else ("$" + (f"{p:.2f}" if p != int(p) else str(int(p))))


def shots(hp):
    return " · ".join(f"{n} {math.ceil(hp / d)}" for n, d in GUNS) if hp else ""


def slot_class(s):
    s = s.lower()
    if "boss" in s:
        return "boss"
    if s.startswith("night"):
        return "night"
    if s in ("surprise", "visitor"):
        return "odd"
    return "day"


def slot_group(s):
    s = s.lower()
    if "miniboss" in s:
        return "Miniboss"
    if "boss" in s:
        return "Boss"
    for k in ("Prey", "Night", "Visitor", "Surprise"):
        if s.startswith(k.lower()):
            return k
    return "Day"


def temper_chip(t):
    return f'<span class="chip c-{TEMPER.get(t, "calm")}">{E(t)}</span>'


def model_card(t, i, m):
    badge = '<span class="tag own">Owned</span>' if m["owned"] else f'<span class="tag buy">{money(m["price"])}</span>'
    flag = f'<span class="tag flag">{E(m["flag"])}</span>' if m.get("flag") else ""
    link = f'<a href="{STORE}{m["sid"]}" target="_blank" rel="noopener">Store page</a>' if m.get("sid") else ""
    return f'''<div class="model" data-type="{t["id"]}" data-i="{i}">
  {pic(m["img"], m["name"])}
  <div class="mbody">
    <div class="mrank">{"My pick" if i == 0 else "Backup " + str(i)}</div>
    <div class="mname">{E(m["name"])}</div>
    <div class="mmeta">{E(m["pub"])} {badge} {flag}</div>
    <p class="mclips">{E(m["clips"])}</p>
    <p>{E(m["note"])}</p>
    <div class="mact"><button type="button" class="use" data-type="{t["id"]}" data-i="{i}">Use this one</button>{link}</div>
  </div>
</div>'''


def dd(label, text):
    return f"<dt>{E(label)}</dt><dd>{E(text)}</dd>" if text else ""


def row(t):
    m0 = t["models"][0]
    chips = f'<span class="chip {slot_class(t["slot"])}">{E(t["slot"])}</span><span class="chip">{E(t["domain"])}</span>' + temper_chip(t["temper"])
    if t.get("temper_night") and t["temper_night"] != t["temper"]:
        chips += f'<span class="chip night">Night:</span>' + temper_chip(t["temper_night"])
    if t.get("element"):
        chips += f'<span class="chip el">{E(t["element"])}</span>'
    pips = "".join(f'<i class="{"on" if k < t["threat"] else ""}"></i>' for k in range(5))
    atk = ""
    if t.get("attacks"):
        rows = "".join(f'<tr><th>{E(a[0])}</th><td>{E(a[1])}</td><td>{E(a[2])}</td><td>{E(str(a[3]))}</td><td>{E(a[4])}</td></tr>' for a in t["attacks"])
        atk = f'<dt>Attacks</dt><dd><div class="scroll"><table class="atk"><thead><tr><th>Move</th><th>Reach</th><th>Warning</th><th>Damage</th><th></th></tr></thead><tbody>{rows}</tbody></table></div></dd>'
    moods = ""
    if t.get("moods"):
        moods = "<dt>How it treats you</dt><dd>" + "".join(f'<div class="mood"><b>{E(a)}</b>{E(b)}</div>' for a, b in t["moods"]) + "</dd>"
    phases = ""
    if t.get("phases"):
        phases = "<dt>Phases</dt><dd>" + "".join(f'<div class="phase"><b>{E(a)}</b> {E(b)}</div>' for a, b in t["phases"]) + "</dd>"
    ai = ('<dt>Shared pieces</dt><dd class="chips">' + "".join(f'<span class="chip">{E(x)}</span>' for x in t["ai"]) + "</dd>") if t.get("ai") else ""
    models = "".join(model_card(t, i, m) for i, m in enumerate(t["models"]))
    sheet = ""
    if t.get("sheet") and img_key(t["sheet"], 1400, 78):
        sheet = f'<figure class="sheet"><img data-k="{t["sheet"]}" alt="Key poses of {E(m0["name"])}" loading="lazy"><figcaption>{E(t.get("sheet_cap", ""))}</figcaption></figure>'
    owned0 = '<span class="tag own">Owned</span>' if m0["owned"] else f'<span class="tag buy">{money(m0["price"])}</span>'
    more = len(t["models"]) - 1
    stats = f'<div class="num">{t["hp"]} <span>health</span></div><div class="stk">{shots(t["hp"])}</div>' if t.get("hp") else ""
    return f'''<article class="type" id="t-{t["id"]}" data-region="{t["region"]}">
  <div class="trow">
    <div class="tpic">{pic(t.get("thumb") or m0["img"], t["name"])}</div>
    <div class="tname"><h3>{E(t["name"])}</h3><div class="klass">{E(t["klass"])}</div><div class="chips">{chips}</div></div>
    <div class="tdoes"><p>{E(t["does"])}</p><p class="ans"><b>Your answer</b> {E(t["answer"])}</p></div>
    <div class="tstats">{stats}<div class="sz">{E(t["size"])}</div><div class="pips" title="Threat {t["threat"]} of 5">{pips}</div></div>
    <div class="tmodel"><div class="mname" data-pickname="{t["id"]}">{E(m0["name"])}</div><div>{E(m0["pub"])} {owned0}</div>
      <div class="more">{("+" + str(more) + (" backup" if more == 1 else " backups")) if more else "No backup"}</div></div>
    <div class="tpick"><div class="seg" data-type="{t["id"]}"><button type="button" data-v="keep">Keep</button><button type="button" data-v="change">Change</button><button type="button" data-v="cut">Cut</button></div>
      <button type="button" class="open" aria-expanded="false" aria-controls="d-{t["id"]}">Details</button></div>
  </div>
  <div class="tdetail" id="d-{t["id"]}" hidden>
    <dl>
      {moods}
      {dd("Warnings you get", t.get("tells"))}
      {atk}
      {phases}
      {dd("Armour and weak point", t.get("weak"))}
      {dd("In a group", t.get("group"))}
      {dd("In the food chain", t.get("eco"))}
      {dd("At night", t.get("night"))}
      {dd("Elite", t.get("elite"))}
      {dd("The arena", t.get("arena"))}
      {dd("Summoned with", t.get("offering"))}
      {dd("What it teaches", t.get("teaches"))}
      {dd("Drops (suggested)", t.get("drops"))}
      {dd("Clip check", t.get("clips"))}
      {dd("Build state", t.get("state"))}
      {ai}
    </dl>
    <div class="models">{models}</div>
    {sheet}
  </div>
</article>'''


def of_region(rid):
    return [t for t in TYPES if t["region"] == rid]


def strip(rid):
    order = ["Prey", "Day", "Night", "Visitor", "Surprise", "Miniboss", "Boss"]
    groups = {k: [] for k in order}
    for t in of_region(rid):
        groups[slot_group(t["slot"])].append(t)
    out = ""
    for k in order:
        if not groups[k]:
            continue
        cells = "".join(f'<a class="mini" href="#t-{t["id"]}" data-open="{t["id"]}">{pic(t.get("thumb") or t["models"][0]["img"], t["name"])}<span>{E(t["name"])}</span></a>' for t in groups[k])
        out += f'<div class="sgroup {k.lower()}"><div class="slabel">{k}</div><div class="scells">{cells}</div></div>'
    return out


def temper_bar(rid):
    ts = [t for t in of_region(rid) if "boss" not in t["slot"].lower() and slot_group(t["slot"]) != "Night"]
    if not ts:
        return ""
    order = ["Shy", "Calm", "Territorial", "Hunter", "Relentless"]
    return '<div class="tbar" role="img" aria-label="Tempers by day">' + "".join(
        f'<i class="t-{TEMPER[k]}" style="width:{100 * sum(1 for t in ts if t["temper"] == k) / len(ts):.1f}%" title="{k}"></i>' for k in order) + "</div>"


def region_panel(r, full):
    meta = (f'<div><b>Main rule</b>{E(r["rule"])}</div><div><b>The hazard</b>{E(r["hazard"])}</div>'
            f'<div><b>Your answer comes from</b>{E(r["answer"])}</div><div><b>Size on layout 1R</b>{E(r["size"])}</div>')
    extra = ""
    if full:
        lessons = "".join(f'<li><b>{E(a)}</b><span>{E(b)}</span></li>' for a, b in r.get("lessons", []))
        eco = "".join(f'<li><b>{E(a)}</b><span>{E(b)}</span></li>' for a, b in r.get("eco", []))
        extra = f'<div class="two"><div><h4>What a trip teaches</h4><ul class="plain">{lessons}</ul></div><div><h4>Who does what to whom</h4><ul class="plain">{eco}</ul></div></div>'
    return f'''<div class="region" id="r-{r["id"]}">
  <div class="rhead"><h3>{E(r["name"])}</h3><span class="tier">Tier {r["tier"]}</span></div>
  <p class="lead">{E(r["lead"])}</p>
  {temper_bar(r["id"])}
  <div class="rmeta">{meta}</div>
  <div class="strip">{strip(r["id"])}</div>
  {extra}
</div>'''


def region_extra(r):
    out = ""
    if r.get("recipes"):
        out += '<div class="panel" style="margin-top:.8rem"><h4>Fights this roster makes</h4><ul class="plain">' + "".join(
            f'<li><b>{E(a)}</b><span>{E(b)}</span></li>' for a, b in r["recipes"]) + "</ul></div>"
    if r.get("bench"):
        cells = "".join(f'<div class="lcell">{pic(s[4], s[0])}<div><b>{E(s[0])}</b><span>{E(s[1])}</span><span>Steps in for: {E(s[2])}</span><span class="lm">{E(s[3])} · {money(s[5])}</span></div></div>' for s in r["bench"])
        out += f'<details class="fold"><summary>Spares, if something is cut ({len(r["bench"])})</summary><div><div class="lgrid">{cells}</div></div></details>'
    return out


def world():
    out = ""
    for r in R.REGIONS:
        ts = of_region(r["id"])
        thumbs = "".join(pic(t.get("thumb") or t["models"][0]["img"], t["name"], "big" if "boss" in t["slot"].lower() else "") for t in ts)
        href = "#" + (r["id"] if r["id"] in ("mf", "df") else "r-" + r["id"])
        out += f'''<a class="rcard" href="{href}"><div class="rhead"><h3>{E(r["name"])}</h3><span class="tier">Tier {r["tier"]}</span></div>
  <div class="rrule"><b>{E(r["rule"])}</b> {E(r["short"])}</div>{temper_bar(r["id"])}<div class="rthumbs">{thumbs}</div></a>'''
    return out


def bosses():
    out = ""
    for t in TYPES:
        if "boss" not in t["slot"].lower():
            continue
        ph = "".join(f"<li>{E(a)}</li>" for a, _ in t.get("phases", []))
        out += f'''<a class="bcard" href="#t-{t["id"]}" data-open="{t["id"]}">{pic(t.get("thumb") or t["models"][0]["img"], t["name"])}
  <div><h3>{E(t["name"])}</h3><small>{E(REGION[t["region"]]["name"])} · {E(t["slot"])}</small><small>{E(t["klass"])}</small>{"<ol>" + ph + "</ol>" if ph else ""}</div></a>'''
    return out


def families():
    head = "".join(f'<th class="c">{E(r["abbr"])}</th>' for r in R.REGIONS) + "<th>What changes away from home</th>"
    body = ""
    for f in R.FAMILIES:
        cells = "".join('<td class="c">' + ("<b>●</b>" if r["id"] == f["home"] else "<i>○</i>" if r["id"] in f["visits"] else "") + "</td>" for r in R.REGIONS)
        body += f'<tr><th>{E(f["name"])}<small>{E(f["model"])}</small></th>{cells}<td>{E(f["note"])}</td></tr>'
    return head, body


def questions():
    out = ""
    for q in R.QUESTIONS:
        pics = "".join(pic(k, "") for k in q.get("pics", []))
        btns = "".join(f'<button type="button" data-i="{i}"><b>{E(o[0])}</b><span>{E(o[1])}</span></button>' for i, o in enumerate(q["opts"]))
        out += f'<div class="q" data-q="{q["id"]}"><h4>{E(q["title"])}</h4>{"<p class=sub>" + E(q["why"]) + "</p>" if q.get("why") else ""}{"<div class=qpics>" + pics + "</div>" if pics else ""}<div class="opts">{btns}</div></div>'
    return out


def light():
    out = ""
    for key, cap in R.LIGHT:
        k = img_key(key, 1300, 80, "light")
        if k:
            out += f'<figure><img data-k="{k}" alt="{E(cap)}" loading="lazy"><figcaption>{E(cap)}</figcaption></figure>'
    return out


def ul(items):
    return "".join(f'<li><b>{E(a)}</b><span>{E(b)}</span></li>' for a, b in items)


def build():
    caps = json.load(open(os.path.join(HERE, "sheets.json"), encoding="utf-8"))
    for t in TYPES:
        k = X.SHEETS.get(t["id"])
        if k:
            t["sheet"] = k
            t["sheet_cap"] = "Key poses from the installed model, left to right, top row first: " + ", ".join(caps.get(k[6:], [])) + "."
    counts = {}
    for t in TYPES:
        for a in t.get("ai", []):
            counts[a] = counts.get(a, 0) + 1
    ai = "".join(f'<tr><th>{E(a)}</th><td>{E(b)}</td><td>{E(c)}</td><td class="sz{d}">{d}</td><td class="r">{counts.get(a, 0)}</td></tr>' for a, b, c, d in R.AI)
    unknown = sorted(set(counts) - {a[0] for a in R.AI})
    if unknown:
        print("AI pieces used but not listed:", unknown)
    # the buy list is every first pick that is not owned, in region order
    BUY, seen = [], {}
    for t in TYPES:
        m = t["models"][0]
        if m["owned"] or not m.get("sid"):
            continue
        if m["sid"] in seen:
            seen[m["sid"]]["plays"] += ", " + t["name"]
            continue
        b = dict(name=m["name"], pub=m["pub"], plays=t["name"], price=m["price"], sid=m["sid"],
                 when="The two forests" if t["region"] in ("mf", "df") else REGION[t["region"]]["name"])
        seen[m["sid"]] = b
        BUY.append(b)
    buy = "".join(f'<tr><th><a href="{STORE}{b["sid"]}" target="_blank" rel="noopener">{E(b["name"])}</a></th><td>{E(b["pub"])}</td><td>{E(b["plays"])}</td><td>{E(b["when"])}</td><td class="r">{money(b["price"])}</td></tr>' for b in BUY)
    steps = []
    for b in BUY:
        if b["when"] not in steps:
            steps.append(b["when"])
    foot = "".join(f'<tr><th colspan="4">{E(st)}</th><td class="r">{money(sum(b["price"] for b in BUY if b["when"] == st))}</td></tr>' for st in steps)
    total = sum(b["price"] for b in BUY)
    forests_cost = sum(b["price"] for b in BUY if b["when"] == "The two forests")
    foot += f'<tr><th colspan="4">Everything, {len(BUY)} packs</th><td class="r">${total:.2f}</td></tr>'
    pubs = "".join(f'<div class="panel"><h4>{E(p["name"])}</h4><p><b>{E(p["verdict"])}</b></p><ul class="plain">{ul(p["points"])}</ul></div>' for p in R.PUBLISHERS)
    refs = ""
    for title, items in R.REFS:
        lis = "".join(f'<li><b>{E(g)}</b><span>{E(tx)} ' + " ".join(f'<a href="{u}" target="_blank" rel="noopener">source</a>' for u in urls) + "</span></li>" for g, tx, urls in items)
        refs += f'<details class="fold"><summary>{E(title)} ({len(items)})</summary><div><ul class="plain">{lis}</ul></div></details>'
    ladder = "".join(f'<div style="border-top-color:var(--{TEMPER[n]})"><b>{E(n)}</b><span>{E(a)}</span><em>{E(b)}</em></div>' for n, a, b in R.TEMPERS)
    legend = "".join(f'<span><i class="t-{TEMPER[n]}"></i>{E(n)}</span>' for n, _, _ in R.TEMPERS)
    rules = "".join(f'<div class="card"><h4>{E(a)}</h4><p>{E(b)}</p>' + (f'<div class="ref">{E(c)}</div>' if c else "") + "</div>" for a, b, c in R.RULES)
    later = ""
    for r in R.REGIONS:
        if r["id"] in ("mf", "df"):
            continue
        later += region_panel(r, False) + "".join(row(t) for t in of_region(r["id"])) + region_extra(r)
    fam_head, fam_body = families()
    names = json.dumps({t["id"]: {"name": t["name"], "region": REGION[t["region"]]["name"], "models": [m["name"] for m in t["models"]]} for t in TYPES})
    qs = json.dumps({q["id"]: {"title": q["title"], "opts": [o[0] for o in q["opts"]]} for q in R.QUESTIONS})
    n_boss = sum(1 for t in TYPES if "boss" in t["slot"].lower())
    n_owned = sum(1 for t in TYPES if t["models"][0]["owned"])
    facts = "".join(f"<div><b>{E(a)}</b><span>{E(b)}</span></div>" for a, b in [
        (f"{len(TYPES) - n_boss} creatures", f"across ten regions, 5 or 6 roaming in each, plus {n_boss} minibosses and bosses"),
        (f"{n_owned} of {len(TYPES)} on models you own", "my first pick is already installed or owned for these"),
        (f"${total:.0f} to buy", f"{len(BUY)} packs for the whole map, every one under your price limits; ${forests_cost:.0f} of it for the two forests"),
        (f"{sum(1 for a in R.AI)} shared pieces", "every creature is built from them, so a new one is mostly new numbers"),
    ])
    body = open(os.path.join(HERE, "page.html"), encoding="utf-8").read()
    rep = {
        "{{INTRO}}": E(R.INTRO), "{{FACTS}}": facts, "{{WORLD}}": world(), "{{TLEGEND}}": legend, "{{LADDER}}": ladder, "{{RULES}}": rules,
        "{{MF_PANEL}}": region_panel(REGION["mf"], True), "{{MF}}": "".join(row(t) for t in of_region("mf")), "{{MF_EXTRA}}": region_extra(REGION["mf"]),
        "{{DF_PANEL}}": region_panel(REGION["df"], True), "{{DF}}": "".join(row(t) for t in of_region("df")), "{{DF_EXTRA}}": region_extra(REGION["df"]),
        "{{LATER}}": later, "{{BOSS_LEAD}}": E(R.BOSS_LEAD), "{{BOSSES}}": bosses(), "{{FAM_HEAD}}": fam_head, "{{FAMILIES}}": fam_body,
        "{{LIGHT_LEAD}}": E(R.LIGHT_LEAD), "{{LIGHT}}": light(), "{{LIGHT_NOTES}}": "".join(f'<div class="panel"><h4>{E(a)}</h4><ul class="plain">{ul(b)}</ul></div>' for a, b in R.LIGHT_NOTES),
        "{{PUBLISHERS}}": pubs, "{{BUY}}": buy, "{{BUY_FOOT}}": foot, "{{BUY_NOTE}}": E(R.BUY_NOTE), "{{RULED}}": ul(R.RULED_OUT),
        "{{AI_LEAD}}": E(R.AI_LEAD), "{{AI}}": ai, "{{BUILT}}": E(R.BUILT), "{{AI_LAYERS}}": ul(R.AI_LAYERS),
        "{{ORDER}}": "".join(f'<li><b>{E(a)}</b><span>{E(b)}</span></li>' for a, b in R.ORDER),
        "{{REFS_LEAD}}": E(R.REFS_LEAD), "{{REFS}}": refs, "{{ANSWERED}}": ul(R.ANSWERED), "{{QUESTIONS}}": questions(), "{{FOOTER}}": E(R.FOOTER),
        "{{NAMES}}": names, "{{QS}}": qs,
    }
    for k, v in rep.items():
        body = body.replace(k, v)
    return body


if __name__ == "__main__":
    page = build()
    out_dir, standalone = sys.argv[1], sys.argv[2]
    os.makedirs(os.path.join(out_dir, "img"), exist_ok=True)
    for old in os.listdir(os.path.join(out_dir, "img")):
        os.remove(os.path.join(out_dir, "img", old))
    for k, data in IMG.items():
        open(os.path.join(out_dir, "img", k + ".jpg"), "wb").write(data)
    open(os.path.join(out_dir, "index.html"), "w", encoding="utf-8", newline="\n").write(page.replace("{{IMG}}", json.dumps({k: f"img/{k}.jpg" for k in IMG})))
    inline = {k: "data:image/jpeg;base64," + base64.b64encode(v).decode() for k, v in IMG.items()}
    os.makedirs(os.path.dirname(os.path.abspath(standalone)), exist_ok=True)
    open(standalone, "w", encoding="utf-8", newline="\n").write(page.replace("{{IMG}}", json.dumps(inline)))
    print(f"types {len(TYPES)}; images {len(IMG)}, {sum(len(v) for v in IMG.values()) // 1024} KB; page {len(page) // 1024} KB")
