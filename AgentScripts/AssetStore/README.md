# Owned Asset Store list

Regenerates `docs/technicals/ASSET_STORE_OWNED.md` from the account's Asset Store **My Assets** page. Run it after the user buys packs, or when they ask to refresh the list ("refresh the owned assets", "I bought new assets").

## Steps (agent with the Playwright MCP)

1. `browser_navigate` to `https://assetstore.unity.com/account/assets`. If it lands on `login.unity.com`, ask the user to sign in in that browser window (they type their own credentials; never handle them) and wait until they say so. The Playwright profile usually stays signed in.
2. `browser_evaluate` with the whole content of `scrape-my-assets.js` as `function` and `filename: ".playwright-mcp/owned.json"`. About a minute.
3. From the repo root: `python -I AgentScripts/AssetStore/build-owned-list.py`. It refuses an incomplete scrape, rewrites the doc and prints what's **New**, **Now deprecated** or **Gone** since the last version.
4. Report the new packs to the user. For each one that could serve the game, suggest an ASSETS.md / PLUGINS.md tag; importing still needs their OK (AGENTS.md → "Ask the user first").

## Notes

- Purchases can take a few minutes to appear in My Assets; if a pack the user just bought is missing, run steps 2–3 again later.
- Deprecated packs (the store's "Deprecated" badge) are left out of the doc.
- **In project** is a name match against vendor folders and ASSETS.md / PLUGINS.md rows. When it's wrong, add the pack id (the number at the end of its store link) to `match-overrides.json` with the right cell (`[]` for none) and rerun step 3; no new scrape needed.
- If the scrape breaks, the store page changed: the script relies on `[data-test^="asset-item-"]` items, `[data-test="package-name"]`, the "Next" button, the page-size combobox and `/packages/slug/<id>` redirecting to the category URL.
- `.playwright-mcp/` is git-ignored; the scrape holds no purchase dates or account details, and the doc keeps only names, publishers, update dates and store links.
