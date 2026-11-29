// Reads the signed-in account's Asset Store "My Assets" list. Pass this whole function to the Playwright MCP
// browser_evaluate tool on https://assetstore.unity.com/account/assets with filename ".playwright-mcp/owned.json",
// then run build-owned-list.py. Takes about a minute (9 pages + one category lookup per pack).
async () => {
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const itemSel = '[data-test^="asset-item-"]';
  const firstId = () => { const f = document.querySelector(itemSel); return f ? f.getAttribute('data-test') : null; };
  const waitChange = async prev => { for (let i = 0; i < 120; i++) { await sleep(250); const f = firstId(); if (f && f !== prev) return true; } return false; };
  const button = text => [...document.querySelectorAll('button')].find(b => b.innerText.trim() === text);

  for (let i = 0; i < 120 && !firstId(); i++) await sleep(250);
  if (!firstId()) return JSON.stringify({ error: 'No assets on the page: sign in to My Assets first (' + location.href + ')' });

  // 100 per page (the page often comes back at 25), starting from page 1
  const size = [...document.querySelectorAll('[role=combobox]')].find(b => /^(25|50|100)$/.test(b.innerText.trim()));
  if (size && size.innerText.trim() !== '100') {
    const prev = firstId(); size.click(); await sleep(500);
    const opts = [...document.querySelectorAll('[role=option], li, button')].filter(o => o !== size && o.innerText && o.innerText.trim() === '100');
    if (opts.length) { opts[opts.length - 1].click(); await waitChange(prev); await sleep(1500); }
  }
  const one = button('1');
  if (one && !one.className.includes('ZQFsR')) { const prev = firstId(); one.click(); await waitChange(prev); await sleep(800); }

  const total = +((document.body.innerText.match(/of (\d+) items/) || [])[1] || 0);
  const all = new Map();
  let stop = 'page limit';
  for (let page = 1; page <= 60; page++) {
    for (const it of document.querySelectorAll(itemSel)) {
      const id = it.getAttribute('data-test').replace('asset-item-', '');
      const pub = it.querySelector('a[href^="/publishers/"]');
      const name = it.querySelector('[data-test="package-name"]');
      all.set(id, {
        id,
        name: name ? name.innerText.trim() : '',
        publisher: pub ? pub.innerText.trim() : '',
        updated: ((it.innerText.match(/Last updated:\s*([^•\n]+)/) || [])[1] || '').trim(),
        // the badge is a leaf element; release notes can also contain the word
        deprecated: [...it.querySelectorAll('*')].some(e => e.children.length === 0 && e.textContent.trim() === 'Deprecated'),
      });
    }
    if (total && all.size >= total) { stop = 'complete'; break; }
    const next = button('Next');
    if (!next) { stop = 'no Next button'; break; }
    const prev = firstId(); next.click();
    if (!(await waitChange(prev))) { stop = 'page ' + page + ' did not change'; break; }
    await sleep(800);
  }

  // The category is in the URL that /packages/slug/<id> redirects to; abort once the headers arrive (pages are ~1.4 MB)
  const items = [...all.values()];
  let next = 0;
  const worker = async () => {
    while (next < items.length) {
      const item = items[next++];
      for (let attempt = 0; attempt < 3 && !item.path; attempt++) {
        const ac = new AbortController();
        try {
          const r = await fetch('/packages/slug/' + item.id, { signal: ac.signal });
          if (r.status === 200) item.path = r.url.replace('https://assetstore.unity.com/packages/', '');
          ac.abort();
        } catch (e) { await sleep(1000); }
      }
    }
  };
  await Promise.all(Array.from({ length: 6 }, worker));

  return JSON.stringify({ date: new Date().toISOString().slice(0, 10), total, stop, items });
}
