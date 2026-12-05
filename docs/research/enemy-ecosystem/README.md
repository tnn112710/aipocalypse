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
