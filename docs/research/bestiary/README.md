# Bestiary (enemy ecosystem proposal, 2026-11-08)

A review page for picking enemies: 57 enemies, minibosses and bosses in eight candidate raid groups, with stats, shots-to-kill, asset options, prices and design references. A proposal, not GDD: agreed picks go to `docs/gdd/IDEAS.md` first.

- `aipocalypse-bestiary.html`: the page, self-contained (images embedded). Open it in a browser. The live copy with saved Keep / Maybe / Cut picks is the artifact https://claude.ai/artifact/2MKA2cXXDxLWVvPS3aN3mQ (picks are stored there, in its `reviews` collection, not in this file).
- Offline picks: opened from disk in Chrome or Edge, the first **Save picks** asks where to keep the file (choose `bestiary-picks.json` in this folder). After that every pick and note writes to that file, and the page reads it back when opened. After a browser restart the button reads **Reconnect bestiary-picks.json**: one click restores access. Other browsers download the file and have a **Load picks** button instead.
- `source/`: the data and builder. `data.py` holds groups, units and owned assets; `store_map.py` the pack cards, Synty-pass and Asset Store options; `refs.py` the page text, principles and questions; `page.html` the template; `build.py` writes the page. The builder reads renders and store images from a temporary session folder that is not kept, so a rebuild needs those images re-rendered (Unity offscreen renders) and re-downloaded.
- `research/`: what the research agents found: design references and principles, Synty packs and gaps, Asset Store candidates and rejects, the six named publishers.

Prices were read on 2026-11-08 and change with sales.

## N-hance roster (2026-12-10)

`nhance-roster-2026-12-10.html`: the enemy and boss roster on the owned N-hance packs (Kobolds, Creatures Bundles #1 and #2, Nature Bundle, Dragons): 45 types and 10 bosses, type first (role, size class, group, tags, what it does, the player's answer, why it's fun, colour and size variants), models ranked under each type, plus encounter recipes, the elite rule, the new systems it needs and N-hance store packs under $30. Self-contained (images and data embedded); picks are kept in the browser. The live copy is the artifact https://claude.ai/artifact/C4yLb4bZpSoDhbXGhkJL9W. A proposal, not GDD.
