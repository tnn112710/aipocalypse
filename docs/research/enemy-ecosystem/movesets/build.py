# Builds the Mushroom Forest movesets page as one standalone HTML file (pictures inlined).
# python -X utf8 build.py <out.html>      (pictures come from ../world/img)
import base64, html, io, os, sys
from PIL import Image
import data as D

HERE = os.path.dirname(os.path.abspath(__file__))
IMG = os.path.join(HERE, "..", "world", "img")
E = lambda s: html.escape(str(s))
_cache = {}

def pic(key, alt, w=640, cls=""):
    if not key:
        return ""
    if (key, w) not in _cache:
        im = Image.open(os.path.join(IMG, key + ".jpg")).convert("RGB")
        im.thumbnail((w, w))
        b = io.BytesIO(); im.save(b, "JPEG", quality=82)
        _cache[(key, w)] = "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()
    return f'<img src="{_cache[(key, w)]}" alt="{E(alt)}" class="{cls}" loading="lazy">'

TEMPER = {"Shy": "c-shy", "Calm": "c-calm", "Territorial": "c-terr", "Hunter": "c-hunt"}

def creature(c):
    chips = f'<span class="chip {TEMPER[c["temper"]]}">{E(c["temper"])}</span><span class="chip {"boss" if c.get("boss") else ("night" if "Night" in c["slot"] else "day")}">{E(c["slot"])}</span>'
    flow = "".join(f'<li>{E(s)}</li>' for s in c["pattern"])
    rows = "".join("<tr>" + "".join(f"<td>{E(x)}</td>" for x in m) + "</tr>" for m in c["moves"])
    phases = "".join(f'<div class="phase"><b>{E(a)}</b>{E(b)}</div>' for a, b in c.get("phases", []))
    variants = "".join(f'<li><b>{E(a)}</b><span>{E(b)}</span></li>' for a, b in c["variants"])
    needs = "".join(f'<span class="chip">{E(n)}</span>' for n in c["needs"])
    extra = pic(c.get("pic2"), c["name"], 480, "p2") if c.get("pic2") else ""
    sheet = f'<figure class="sheet">{pic(c["sheet"], c["name"] + " poses", 1600)}<figcaption>Poses from the installed model.</figcaption></figure>' if c.get("sheet") else ""
    senses = f'<p class="sense"><b>Senses</b> {E(c["senses"])}</p>' if c["senses"] != "-" else ""
    return f'''
<article class="cr" id="{c["id"]}">
  <div class="crhead">
    <div class="crpic">{pic(c["pic"], c["name"], 640)}{extra}</div>
    <div class="crtext">
      <div class="chips">{chips}<span class="chip">{c["hp"]} health</span></div>
      <h3>{E(c["name"])}</h3>
      <p class="job">{E(c["job"])}</p>
      <ol class="flow">{flow}</ol>
      {senses}
      {f'<div class="phases">{phases}</div>' if phases else ""}
      <div class="verdict" data-id="{c["id"]}">
        <button data-v="ok" aria-pressed="false">OK, build it</button><button data-v="change" aria-pressed="false">Change</button><button data-v="cut" aria-pressed="false">Cut</button>
        <input type="text" placeholder="What to change" aria-label="What to change for {E(c["name"])}">
      </div>
    </div>
  </div>
  <details>
    <summary>Moves, weak point, variants, model</summary>
    <div class="scroll"><table class="atk"><thead><tr><th>Move</th><th>Clip</th><th>Tell</th><th>Reach</th><th>Hurts</th><th>Your answer</th></tr></thead><tbody>{rows}</tbody></table></div>
    <div class="cols">
      <dl><dt>Weak point</dt><dd>{E(c["weak"])}</dd><dt>To kill</dt><dd>{E(c["kill"])}</dd><dt>Model</dt><dd>{E(c["model"])}</dd><dt>Builds</dt><dd class="chips">{needs}</dd></dl>
      <div><h4>Variants</h4><ul class="plain">{variants}</ul></div>
    </div>
    {sheet}
  </details>
</article>'''

def page():
    plan = "".join(f'<li><span class="n">{E(n)}</span><div><b>{(f"<a href=#{a}>{E(t)}</a>" if a else E(t))}</b><span>{E(d)}</span></div></li>' for n, t, d, a in D.PLAN)
    rules = "".join(f'<div class="card"><h4>{E(a)}</h4><p>{E(b)}</p></div>' for a, b in D.RULES)
    checks = "".join(f"<li>{E(x)}</li>" for x in D.CHECKS)
    strip = "".join(f'<a class="mini" href="#{c["id"]}">{pic(c["pic"], c["name"], 240)}<span>{E(c["name"])}</span></a>' for c in D.CREATURES)
    body = "".join(creature(c) for c in D.CREATURES)
    names = {c["id"]: c["name"] for c in D.CREATURES}
    import json
    return TEMPLATE.replace("{{INTRO}}", E(D.INTRO)).replace("{{STRIP}}", strip).replace("{{PLAN}}", plan).replace("{{PLANNOTE}}", E(D.PLAN_NOTE)) \
        .replace("{{RULES}}", rules).replace("{{CREATURES}}", body).replace("{{CHECKS}}", checks).replace("{{NAMES}}", json.dumps(names))

TEMPLATE = open(os.path.join(HERE, "page.html"), encoding="utf-8").read()

if __name__ == "__main__":
    out = sys.argv[1]
    s = page()
    open(out, "w", encoding="utf-8", newline="\n").write(s)
    print(out, len(s) // 1024, "KB")
