# Forest Bestiary (creature proposal, 2026-12-01)

A review page for the creatures of the Mushroom Forest and the Deep Forest: 22 creature sheets (what each does, the player's answer, warnings, attacks, weak points, shared code), ranked model picks with backups, a lighting test in the forest, a buy list and an outline of the later regions. A proposal, not GDD: agreed picks go to `docs/gdd/IDEAS.md` first.

- `forest-bestiary.html`: the page, self-contained (images embedded). Open it in a browser. The published copy is the artifact https://claude.ai/artifact/28yNLa64ZHd2dB3DN3Yqqe.
- Picks (Keep / Change / Cut, the model per creature, the eight questions) stay in the browser that made them. **Copy my picks** puts them on the clipboard as text to paste into a chat.
- `source/`: `data.py` (the roster, models, questions, buy list), `data_more.py` (the second pass of the same day: the Lanternfly and Patrol Machine sheets, clip checks, the map places, night and elites, one trip on paper, checked references, the spares per forest), `page.html` (the template), `build.py` (writes the page: `python build.py <artifact page> <standalone page>`).
  - `EcoMotion.cs` measures what each clip of a model does (length, body travel, limb reach); `EcoMap.cs` renders a top-down picture of part of the open map.
  - `scrape.py` reads Asset Store publisher listings and product pages (price, rating, last update, pipelines, the AI notice, clip lists).
  - `EcoShots.cs` renders portraits of installed models offscreen (`installed.txt` is its list).
  - `EcoStage.cs` stands models in the forest in Play and sets the hour (`stage_a.txt`, `stage_b.txt`). Nothing is saved to the scene.
- The builder reads portraits, store pictures and forest captures from an `img/` and a `light/` folder beside it. Those lived in a temporary session folder and are not kept, so a rebuild needs them rendered and downloaded again.

Prices and store facts were read on 2026-12-01 and change with sales.

# World Bestiary (creature proposal for all ten regions, 2026-12-06)

The Forest Bestiary above is replaced by this page, written from zero on the user's brief of 2026-12-06 (IDEAS.md → "Creatures: second brief"): every creature, miniboss and boss for the ten regions of layout 1R, the two forests in full depth and the eight later regions as shorter sheets. A proposal, not GDD.

- `world-bestiary.html`: the page, self-contained (pictures inlined). The published copy is an artifact; its link is in the session notes.
- Picks (Keep / Change / Cut, the model per creature, the questions) stay in the browser that made them. **Copy my picks** puts them on the clipboard as text.
- `world/`: the sources.
  - `rules.py` (tempers, regions, rule cards, shared AI pieces, build order), `rules_more.py` (publisher verdicts, ruled-out list, the references parser), `forests.py` (the two forests), `regions.py` (the eight later regions, families, questions).
  - `page.html` (template), `build.py` (`python -X utf8 build.py <artifact folder> <standalone html>`: writes `index.html` + `img/` for publishing and one inlined file), `sync_images.py` (copies the pictures the data names into `img/`).
  - `references.md`: 81 checked references on enemy, boss and AI design in other games, with what could not be verified.
  - `installed_models.json`: the 273 installed creature prefabs measured in the editor on 2026-12-06 (size, triangles per detail level, rig, clip names and lengths).
  - `store_facts.json`: price, rating, dates and clips of the store packs named on the page, from the sweep of 2026-12-06.
  - `img/`: portraits and pose sheets of installed models (offscreen renders) and store pictures. Kept here this time, so the page can be rebuilt. The in-game light test was stopped before review, so the page has no captures from the map.
- Moves in the forest sheets are written against the clips the installed models really have (read from the project with the Unity CLI on 2026-12-06).

## Mushroom Forest Movesets (2026-12-07)

`mushroom-forest-movesets.html` (published: https://claude.ai/artifact/HVY1P9D7mT7h58g6pHMrni): the eight creatures of the user's Mushroom Forest roster of 2026-12-07 (deer, boar, Toadstool, Mushroom, Cordyceps Ants, spider minion, Giant Mushroom, Brood Mother), each with its job, pattern, moves (clip, tell, reach, damage, the player's answer), weak point, variants and model, plus the build order for testing them on their own. A proposal; nothing is built. Sources in `movesets/` (`data.py`, `page.html`, `build.py`; pictures from `world/img`). Rebuild: `python -X utf8 build.py ../mushroom-forest-movesets.html` from `movesets/`.
