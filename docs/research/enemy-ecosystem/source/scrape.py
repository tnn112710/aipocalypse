"""Asset Store scraper: publisher listings + product details.
usage: python scrape.py list <publisher name> [...]   -> listing_<slug>.json
       python scrape.py detail <id> [...]            -> store/<id>.json
       python scrape.py detail-from <listing json> [...]
"""
import sys, re, json, html, os, time, urllib.request, urllib.parse
from concurrent.futures import ThreadPoolExecutor

UA = ("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
      "(KHTML, like Gecko) Chrome/126.0 Safari/537.36")
HERE = os.path.dirname(os.path.abspath(__file__))
STORE = os.path.join(HERE, "store")
os.makedirs(STORE, exist_ok=True)


def get(url, tries=3):
    for i in range(tries):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA, "Accept-Language": "en-US,en"})
            with urllib.request.urlopen(req, timeout=60) as r:
                return r.read().decode("utf-8", "replace")
        except Exception as ex:  # noqa
            err = ex
            time.sleep(2 + 3 * i)
    raise err


def text(h):
    h = re.sub(r"<br\s*/?>|</p>|</li>|</h\d>", "\n", h or "")
    h = re.sub(r"<li[^>]*>", "- ", h)
    h = re.sub(r"<[^>]+>", "", h)
    h = html.unescape(h)
    return re.sub(r"\n\s*\n+", "\n", h).strip()


def parse_listing(s):
    out = []
    parts = re.split(r'<article data-test="search-results-product-card-(\d+)"', s)
    for i in range(1, len(parts), 2):
        pid, body = parts[i], parts[i + 1]
        body = body.split("</article>")[0]
        name = re.search(r'data-test="product-card-name"[^>]*>\s*<span[^>]*>(.*?)</span>', body, re.S)
        img = re.search(r'<img[^>]*src="([^"]+)"', body)
        rating = re.search(r'data-test="product-rating">([\d.]+)<', body)
        count = re.search(r'data-test="product-rating-count">\(<!-- -->(\d+)<', body)
        price = re.search(r'data-test="product-card-current-price">([^<]+)<', body)
        orig = re.search(r'data-test="product-card-original-price">([^<]+)<', body)
        pub = re.search(r'data-test="product-card-publisher"[^>]*>([^<]+)<', body)
        pubid = re.search(r'href="/publishers/(\d+)"', body)
        out.append({
            "id": pid,
            "name": html.unescape(name.group(1)) if name else "",
            "img": img.group(1) if img else "",
            "rating": float(rating.group(1)) if rating else None,
            "ratings": int(count.group(1)) if count else 0,
            "price": html.unescape(price.group(1)) if price else "",
            "price_orig": html.unescape(orig.group(1)) if orig else "",
            "publisher": html.unescape(pub.group(1)) if pub else "",
            "publisher_id": pubid.group(1) if pubid else "",
        })
    return out


def listing(query, extra=""):
    allc, first = [], 0
    while True:
        url = "https://assetstore.unity.com/search?" + query + f"&firstResult={first}" + extra
        cards = parse_listing(get(url))
        new = [c for c in cards if c["id"] not in {x["id"] for x in allc}]
        allc += new
        if len(cards) < 90 or not new or first > 2000:
            break
        first += len(cards)
        time.sleep(0.5)
    return allc


def detail(pid):
    fn = os.path.join(STORE, f"{pid}.json")
    if os.path.exists(fn):
        return json.load(open(fn, encoding="utf-8"))
    s = get(f"https://assetstore.unity.com/packages/package/{pid}")
    a = s.find("ReactDOMrender(")
    e = s.rfind(',document.getElementById("Product/ProductDetailController")')
    if a < 0 or e < 0:
        raise RuntimeError("no state " + pid)
    d = json.loads(s[a + len("ReactDOMrender("):e])
    E = d["data"]["ENTITY"]
    p = E["Product"][str(pid)]
    ver = E["ProductVersion"].get(p["currentVersion"]["id"][1], {}) if p.get("currentVersion") else {}
    pub = E["ProductPublisher"].get(p["publisher"]["id"][1], {}) if p.get("publisher") else {}
    cat = E["Category"].get(p["category"]["id"][1], {}) if p.get("category") else {}
    op = p.get("originalPrice") or {}
    out = {
        "id": str(pid),
        "slug": p.get("slug"),
        "name": p.get("name"),
        "publisher": pub.get("name"),
        "publisher_id": pub.get("id"),
        "category": cat.get("longName") or cat.get("name"),
        "price": op.get("finalPrice"),
        "price_orig": op.get("originalPrice"),
        "free": op.get("isFree"),
        "rating": (p.get("rating") or {}).get("average"),
        "ratings": (p.get("rating") or {}).get("count"),
        "reviews": p.get("reviewCount"),
        "version": ver.get("name"),
        "updated": (ver.get("publishedDate") or "")[:10],
        "first_published": (p.get("firstPublishedDate") or "")[:10],
        "unity": p.get("supportedUnityVersions"),
        "srps": [t for x in (p.get("srps") or []) for t in x.get("types", [])],
        "size_mb": round(int(p.get("downloadSize") or 0) / 1e6, 1),
        "assets": p.get("assetCount"),
        "pitch": p.get("elevatorPitch"),
        "ai": text(p.get("aiDescription")),
        "description": text(p.get("description")),
        "tech": text(p.get("keyFeatures")),
        "compat": text(p.get("compatibilityInfo")),
        "main_image": (p.get("mainImage") or {}).get("big"),
        "images": [i.get("imageUrl") for i in (p.get("images") or []) if i.get("type") == "screenshot"],
        "videos": [i.get("imageUrl") for i in (p.get("images") or []) if i.get("type") != "screenshot"],
        "state": p.get("state"),
    }
    json.dump(out, open(fn, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    return out


def details(ids, workers=6):
    ok, bad = 0, []

    def one(pid):
        try:
            detail(pid)
            return pid, None
        except Exception as ex:  # noqa
            return pid, str(ex)

    with ThreadPoolExecutor(workers) as ex:
        for pid, err in ex.map(one, ids):
            if err:
                bad.append((pid, err))
            else:
                ok += 1
    print(f"details ok={ok} bad={bad}")


if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "list":
        for name in sys.argv[2:]:
            cards = listing("f-publisher_name=" + urllib.parse.quote(name))
            slug = re.sub(r"[^a-z0-9]+", "_", name.lower()).strip("_")
            json.dump(cards, open(os.path.join(HERE, f"listing_{slug}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
            print(name, len(cards))
    elif cmd == "query":
        # query <outname> <raw query string>
        cards = listing(sys.argv[3])
        json.dump(cards, open(os.path.join(HERE, f"listing_{sys.argv[2]}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(sys.argv[2], len(cards))
    elif cmd == "detail":
        details(sys.argv[2:])
    elif cmd == "detail-from":
        ids = []
        for fn in sys.argv[2:]:
            ids += [c["id"] for c in json.load(open(os.path.join(HERE, fn), encoding="utf-8"))]
        details(list(dict.fromkeys(ids)))
