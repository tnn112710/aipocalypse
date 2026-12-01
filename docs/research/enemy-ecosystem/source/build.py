# Builds the Forest Bestiary page from data.py and the images in img/ and light/.
#   python build.py <out page for the artifact> <out standalone html>
import base64, html, io, json, math, os, sys
from PIL import Image
import data as D
import data_more as X
from PIL import ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
E = html.escape
IMG = {}


def img_key(key, maxw=360, q=78, folder="img"):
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
    IMG[key] = "data:image/jpeg;base64," + base64.b64encode(buf.getvalue()).decode()
    return key


def pic(key, alt, cls=""):
    k = img_key(key)
    if not k:
        return f'<div class="noimg {cls}">Store page only</div>'
    return f'<img class="{cls}" data-k="{k}" alt="{E(alt)}" loading="lazy">'


def money(p):
    return "Owned" if p == 0 else ("$" + (f"{p:.2f}" if p != int(p) else str(int(p))))


def shots(hp):
    if not hp:
        return ""
    guns = [("Pistol", 25), ("AK", 20), ("Shotgun", 96), ("Axe", 35)]
    return " · ".join(f"{n} {math.ceil(hp / d)}" for n, d in guns)


SLOT_CLASS = {"Prey": "prey", "Day": "day", "Night": "night", "Surprise": "odd", "Miniboss": "boss", "Night miniboss": "boss",
              "Boss (suggestion)": "boss", "Day (bench)": "day", "Day and night": "night", "Rare patrol": "boss"}
FLAG = {"old": "Not updated since 2022", "style": "Off the chosen look", "rating": "Bundle rated 3.3 from 3", "human": "Human upper body"}


def model_card(t, i, m):
    owned = m["owned"]
    badge = '<span class="tag own">Owned</span>' if owned else f'<span class="tag buy">{money(m["price"])}</span>'
    flag = f'<span class="tag flag">{E(FLAG[m["flag"]])}</span>' if m["flag"] else ""
    link = f'<a href="{D.STORE}{m["sid"]}" target="_blank" rel="noopener">Store page</a>' if m["sid"] else ""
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


def row(t):
    m0 = t["models"][0]
    slot = SLOT_CLASS.get(t["slot"], "day")
    chips = f'<span class="chip {slot}">{E(t["slot"])}</span><span class="chip">{E(t["domain"])}</span><span class="chip">{E(t["temper"])}</span>'
    if t["element"]:
        chips += f'<span class="chip el">{E(t["element"])}</span>'
    pips = "".join(f'<i class="{"on" if k < t["threat"] else ""}"></i>' for k in range(5))
    atk = ""
    if t["attacks"]:
        rows = "".join(f'<tr><th>{E(a[0])}</th><td>{E(a[1])}</td><td>{E(a[2])}</td><td>{E(str(a[3]))}</td><td>{E(a[4])}</td></tr>' for a in t["attacks"])
        atk = f'<div class="scroll"><table class="atk"><thead><tr><th>Attack</th><th>Reach</th><th>Warning</th><th>Damage</th><th></th></tr></thead><tbody>{rows}</tbody></table></div>'
    extra = ""
    if t.get("variant"):
        extra += f'<dt>Variant</dt><dd>{E(t["variant"])}</dd>'
    if t.get("phases"):
        extra += "<dt>Phases</dt><dd>" + "".join(f'<div class="phase"><b>{E(a)}</b> {E(b)}</div>' for a, b in t["phases"]) + "</dd>"
    ai = "".join(f'<span class="chip">{E(x)}</span>' for x in t["ai"])
    models = "".join(model_card(t, i, m) for i, m in enumerate(t["models"]))
    owned0 = '<span class="tag own">Owned</span>' if m0["owned"] else f'<span class="tag buy">{money(m0["price"])}</span>'
    more = len(t["models"]) - 1
    return f'''<article class="type" id="t-{t["id"]}" data-region="{t["region"]}">
  <div class="trow">
    <div class="tpic">{pic(t.get("thumb") or m0["img"], t["name"])}</div>
    <div class="tname"><h3>{E(t["name"])}</h3><div class="klass">{E(t["klass"])}</div><div class="chips">{chips}</div></div>
    <div class="tdoes"><p>{E(t["does"])}</p><p class="ans"><b>Your answer</b> {E(t["answer"])}</p></div>
    <div class="tstats"><div class="num">{t["hp"]} <span>health</span></div><div class="stk">{shots(t["hp"])}</div>
      <div class="sz">{E(t["size"])}</div><div class="pips" title="Threat {t["threat"]} of 5">{pips}</div></div>
    <div class="tmodel"><div class="mname" data-pickname="{t["id"]}">{E(m0["name"])}</div><div>{E(m0["pub"])} {owned0}</div>
      <div class="more">{("+" + str(more) + (" backup" if more == 1 else " backups")) if more else "No backup needed"}</div></div>
    <div class="tpick"><div class="seg" data-type="{t["id"]}"><button type="button" data-v="keep">Keep</button><button type="button" data-v="change">Change</button><button type="button" data-v="cut">Cut</button></div>
      <button type="button" class="open" aria-expanded="false" aria-controls="d-{t["id"]}">Details</button></div>
  </div>
  <div class="tdetail" id="d-{t["id"]}" hidden>
    <dl>
      <dt>What it teaches</dt><dd>{E(t["teaches"])}</dd>
      <dt>Warnings you get</dt><dd>{E(t["tells"])}</dd>
      {"<dt>Attacks</dt><dd>" + atk + "</dd>" if atk else ""}
      <dt>Weak point</dt><dd>{E(t["weak"])}</dd>
      <dt>Works with</dt><dd>{E(t["synergy"])}</dd>
      <dt>Drops (suggested)</dt><dd>{E(t["drops"])}</dd>
      <dt>Speed</dt><dd>{E(t["speed"])}</dd>
      {extra}
      {"<dt>Clip check</dt><dd>" + E(t["motion"]) + "</dd>" if t.get("motion") else ""}
      <dt>Build state</dt><dd>{E(t["state"])}</dd>
      <dt>Shared code it needs</dt><dd class="chips">{ai}</dd>
    </dl>
    <div class="models">{models}</div>
  </div>
</article>'''


def strip(region):
    order = ["Prey", "Day", "Night", "Surprise", "Boss"]
    groups = {k: [] for k in order}
    for t in D.TYPES:
        if t["region"] != region:
            continue
        s = t["slot"]
        key = "Boss" if "boss" in s.lower() else "Night" if s.startswith("Night") or s == "Day and night" else "Day" if s.startswith("Day") else s if s in groups else "Surprise"
        groups[key].append(t)
    out = ""
    for k in order:
        if not groups[k]:
            continue
        cells = "".join(f'<a class="mini" href="#t-{t["id"]}">{pic(t.get("thumb") or t["models"][0]["img"], t["name"])}<span>{E(t["name"])}</span></a>' for t in groups[k])
        out += f'<div class="sgroup {k.lower()}"><div class="slabel">{k}</div><div class="scells">{cells}</div></div>'
    return out


def region_panel(region, title, lead):
    lessons = "".join(f'<li><b>{E(a)}</b><span>{E(b)}</span></li>' for a, b in D.LESSONS[region])
    places = "".join(f'<li><b>{E(a)}</b> <em>{E(b)}</em><span>{E(c)}</span></li>' for a, b, c in D.PLACES[region])
    return f'''<div class="region">
  <h3>{E(title)}</h3><p class="lead">{lead}</p>
  <div class="strip">{strip(region)}</div>
  <div class="two"><div><h4>What it teaches, one creature at a time</h4><ul class="lessons">{lessons}</ul></div>
  <div><h4>Where they stand (suggested places)</h4><ul class="places">{places}</ul></div></div>
</div>'''


def later():
    out = ""
    for name, rule, items in D.LATER:
        cells = "".join(f'<div class="lcell">{pic(i[3], i[0])}<div><b>{E(i[0])}</b><span>{E(i[1])}</span><span class="lm">{E(i[2])} · {money(i[4])}</span></div></div>' for i in items)
        out += f'<div class="lreg"><h4>{E(name)}</h4><p>{E(rule)}</p><div class="lgrid">{cells}</div></div>'
    return out


def questions():
    out = ""
    for qid, title, opts in D.QUESTIONS:
        btns = "".join(f'<button type="button" data-i="{i}"><b>{E(o[0])}</b><span>{E(o[1])}</span></button>' for i, o in enumerate(opts))
        out += f'<div class="q" data-q="{qid}"><h4>{E(title)}</h4><div class="opts">{btns}</div></div>'
    return out


def light(key, cap):
    k = img_key(key, 1300, 80, "light")
    return f'<figure><img data-k="{k}" alt="{E(cap)}" loading="lazy"><figcaption>{cap}</figcaption></figure>'


def draw_map():
    m = X.MAP
    im = Image.open(os.path.join(HERE, "light", "map_raw.png")).convert("RGB")
    W = im.size[0]
    px = lambda x, z: ((x - m["x0"]) / m["metres"] * W, (m["z1"] - z) / m["metres"] * W)
    d = ImageDraw.Draw(im, "RGBA")
    try:
        f = ImageFont.truetype("arialbd.ttf", 26)
        fs = ImageFont.truetype("arial.ttf", 22)
    except Exception:
        f = fs = ImageFont.load_default()
    loop = [X.BRIDGE] + [(p[1], p[2]) for p in X.POIS[:6]] + [X.BRIDGE]
    length = 0.0
    for a, c in zip(loop, loop[1:]):
        length += math.hypot(c[0] - a[0], c[1] - a[1])
        (x1, y1), (x2, y2) = px(*a), px(*c)
        n = max(2, int(math.hypot(x2 - x1, y2 - y1) / 16))
        for k in range(0, n, 2):
            d.line([x1 + (x2 - x1) * k / n, y1 + (y2 - y1) * k / n, x1 + (x2 - x1) * (k + 1) / n, y1 + (y2 - y1) * (k + 1) / n], fill=(255, 255, 255, 230), width=5)
    (x1, y1), (x2, y2) = px(X.POIS[2][1], X.POIS[2][2]), px(X.POIS[6][1], X.POIS[6][2])
    d.line([x1, y1, x2, y2], fill=(255, 220, 120, 230), width=4)

    def label(x, y, text, font=fs):
        box = d.textbbox((x, y), text, font=font)
        d.rectangle([box[0] - 6, box[1] - 4, box[2] + 6, box[3] + 4], fill=(15, 21, 17, 215))
        d.text((x, y), text, fill=(255, 255, 255, 255), font=font)

    for i, p in enumerate(X.POIS):
        x, y = px(p[1], p[2])
        col = (181, 61, 44, 255) if i == 6 else (44, 106, 67, 255)
        d.ellipse([x - 22, y - 22, x + 22, y + 22], fill=col, outline=(255, 255, 255, 255), width=3)
        t = str(i + 1)
        box = d.textbbox((0, 0), t, font=f)
        d.text((x - (box[2] - box[0]) / 2, y - (box[3] - box[1]) / 2 - box[1]), t, fill=(255, 255, 255, 255), font=f)
        label(x + 30, y - 14, p[0])
    bx, by = px(*X.BRIDGE)
    label(bx + 34, by - 8, "Bridge: home is this way")
    label(W * 0.60, W * 0.335, "The stream: the border")
    label(W * 0.66, W * 0.10, "DEEP FOREST", f)
    label(W * 0.44, W * 0.90, "MUSHROOM FOREST", f)
    im.save(os.path.join(HERE, "light", "map.jpg"), quality=86)
    return round(length / 10) * 10


def second_pass():
    length = draw_map()
    k = img_key("map", 1280, 82, "light")
    out = {}
    cap = ("The near half of the forest you have today, north up, 320 m across. The white loop from the bridge through places 1 to 6 and back is about "
           + str(length) + " m: at a walk, with a stop at each place, that is your 5 to 6 minute trip. The Crossing (7) is a spur from the fire pit. "
           "Positions are a proposal placed on trails and clearings; nothing is in the scene.")
    out["{{MAP}}"] = f'<figure><img data-k="{k}" alt="Top-down map of the near forest with the seven places marked" loading="lazy"><figcaption>{E(cap)}</figcaption></figure>'
    out["{{POIS}}"] = "".join(f'<tr><th>{i + 1}. {E(p[0])}</th><td>{E(p[3])}</td><td>{E(p[4])}</td></tr>' for i, p in enumerate(X.POIS))
    out["{{ELITES}}"] = "".join(f'<tr><th>{E(a)}</th><td>{E(c)}</td><td>{E(n)}</td></tr>' for a, c, n in X.ELITES)
    out["{{TRIP}}"] = "".join(f'<tr><th>{E(a)}</th><td>{E(c)}</td><td class="r">{E(r)}</td><td class="r">{E(h)}</td></tr>' for a, c, r, h in X.TRIP)
    refs = ""
    for game, facts in X.REFS:
        refs += f'<li><b>{E(game)}</b>' + "".join(f'<span>{E(t)} <a href="{u}" target="_blank" rel="noopener">source</a></span>' for t, u in facts) + "</li>"
    out["{{REFS}}"] = refs
    out["{{CHANGED}}"] = "".join(f'<li><b>{E(a)}</b><span>{E(c)}</span></li>' for a, c in X.CHANGED)
    out["{{ANSWERED}}"] = "".join(f'<li><b>{E(a)}</b><span>{E(c)}</span></li>' for a, c in X.ANSWERED)
    note = f'<p class="sub">{E(X.SWEEP_NOTE)}</p>'
    if X.SWEEP:
        cells = "".join(f'<div class="lcell">{pic(s[5], s[0])}<div><b>{E(s[0])}</b><span>{E(s[1])} · {money(s[2])}</span><span class="lm">{E(s[3])}</span><span>{E(s[4])}</span></div></div>' for s in X.SWEEP)
        note += f'<div class="lgrid wide">{cells}</div>'
    out["{{SWEEP}}"] = note
    for reg in ("mf", "df"):
        out["{{BENCH_" + reg.upper() + "}}"] = "".join(
            f'<div class="lcell">{pic(s[4], s[0])}<div><b>{E(s[0])}</b><span>{E(s[1])}</span><span>Steps in for: {E(s[2])}</span><span class="lm">{E(s[3])} · {money(s[5])}</span></div></div>' for s in X.BENCH[reg])
    out["{{KEEPERS}}"] = "".join(f'<li><b>{E(a)}</b><span>{E(c)}</span></li>' for a, c in X.KEEPERS)
    out["{{NMF}}"] = str(sum(1 for t in D.TYPES if t["region"] == "mf"))
    out["{{NDF}}"] = str(sum(1 for t in D.TYPES if t["region"] == "df"))
    out["{{NBUY}}"] = str(len(D.BUY))
    return out


def build():
    mf = "".join(row(t) for t in D.TYPES if t["region"] == "mf")
    df = "".join(row(t) for t in D.TYPES if t["region"] == "df")
    ai = "".join(f'<tr><th>{E(a)}</th><td>{E(b)}</td><td>{E(c)}</td><td>{E(d)}</td><td class="sz{e}">{e}</td></tr>' for a, b, c, d, e in D.AI)
    order = "".join(f'<li><b>{E(a)}</b><span>{E(b)}</span></li>' for a, b in D.ORDER)
    buy = "".join(f'<tr class="{"first" if f else ""}"><th><a href="{D.STORE}{sid}" target="_blank" rel="noopener">{E(n)}</a></th><td>{E(p)}</td><td>{E(u)}</td><td class="r">{money(c)}</td></tr>' for n, p, c, u, sid, f in D.BUY)
    total = sum(b[2] for b in D.BUY)
    first = sum(b[2] for b in D.BUY if b[5])
    ruled = "".join(f'<li><b>{E(a)}</b><span>{E(b)}</span></li>' for a, b in D.RULED_OUT)
    names = json.dumps({t["id"]: {"name": t["name"], "models": [m["name"] for m in t["models"]]} for t in D.TYPES})
    qs = json.dumps({q[0]: {"title": q[1], "opts": [o[0] for o in q[2]]} for q in D.QUESTIONS})
    n_types = len(D.TYPES)
    body = open(os.path.join(HERE, "page.html"), encoding="utf-8").read()
    rep = {
        "{{MF}}": mf, "{{DF}}": df, "{{AI}}": ai, "{{ORDER}}": order, "{{BUY}}": buy, "{{TOTAL}}": money(total), "{{FIRST}}": money(first),
        "{{RULED}}": ruled, "{{LATER}}": later(), "{{QUESTIONS}}": questions(), "{{BUILT}}": E(D.BUILT), "{{NTYPES}}": str(n_types),
        "{{PANEL_MF}}": region_panel("mf", "Mushroom Forest", "Easy by day, deadly at night. Two of the three day creatures only defend a spot, so a careful player can walk the whole forest without a fight. The night belongs to things that come for you."),
        "{{PANEL_DF}}": region_panel("df", "Deep Forest", "The first region that fights as a group. Goblins hold lit camps with a lookout, shooters, a caster and a shield; a few trolls walk alone; at night the goblins stay by their fires and bigger spiders take the dark."),
        "{{L_A12}}": light("a_12", "Noon, Mushroom Forest candidates. From the left: rabbit, the three Desk Dragons spiders (red one at 1.5 times size), N-hance Plant, the mosquito, the moss Giant at 2.2 times size, Stump Ent, boar."),
        "{{L_A18}}": light("a_18", "The same line-up at dusk in rain. The spider's markings and the Giant's and the stump's eyes glow on their own."),
        "{{L_A22}}": light("a_22", "The same line-up at 22:00. The game's night highlight draws creatures as bright shapes, so the outline is what you fight. Spider, stump, giant and rabbit all read at once."),
        "{{L_B12}}": light("b_12", "Noon under cloud, Deep Forest candidates. From the left: Sidekick goblin, Cyclops at 1.8 times size, Treant at 2 times size, Ent, Forest Imp, a swamp monster, deer."),
        "{{L_B17}}": light("b_17", "The same line-up in late afternoon light."),
        "{{NAMES}}": names, "{{QS}}": qs,
    }
    rep.update(second_pass())
    for k, v in rep.items():
        body = body.replace(k, v)
    body = body.replace("{{IMG}}", json.dumps(IMG))
    return body


if __name__ == "__main__":
    page = build()
    open(sys.argv[1], "w", encoding="utf-8").write(page)
    standalone = ('<!doctype html>\n<html lang="en">\n<head>\n<meta charset="utf-8">\n<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">\n'
                  '<style>body{margin:0;font:14px system-ui,sans-serif}img{max-width:100%}[hidden]{display:none!important}</style>\n</head>\n<body>\n' + page + "\n</body>\n</html>\n")
    os.makedirs(os.path.dirname(os.path.abspath(sys.argv[2])), exist_ok=True)
    open(sys.argv[2], "w", encoding="utf-8", newline="\n").write(standalone)
    print("page", len(page) // 1024, "KB; images", len(IMG))
