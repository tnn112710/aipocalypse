# World map layout 1R

Date: 2026-12-06. Status: decided (user). The new map will be built from this layout; it is in [CORE.md](../gdd/CORE.md#day-dusk-and-exploration) and on the [roadmap](../ROADMAP.md). It is a 2D plan with approximate sizes, not a Unity scene. Today's WorldMap (about 700 × 700 m playable) does not change yet.

![Layout 1R: ten regions round the Great Lake, home in the south-west](world-map-layout-1R.jpg)

Without labels or footpaths: [world-map-layout-1R-terrain.jpg](world-map-layout-1R-terrain.jpg). With entrances, pros and cons, next to the user's sketch: [world-map-regions-proposal.html](world-map-regions-proposal.html) (open `#1R`).

## What it is

Layout 1, The Horseshoe, of the third round, with the changes the user painted on it. The road runs up the west shore, across the lake head and down the east shore. Design decisions and open points are in [IDEAS.md](../gdd/IDEAS.md) → "Map ideas".

- 2 × 3 km terrain, about 4.2 km² playable inside uneven border mountains. North is up; coordinates below are metres, x east and z north, from the south-west corner.
- Home in the south-west. The lake and the mountains close it in, so the only way out on foot is the Mushroom Forest.
- A ridge covers the Jungle on the lake side.
- The long island holds the final boss tower, at about (1020, 940). It is reached by its own portal only: there is no boat and no dock (user, 2026-12-06).
- The streams, ponds, lake edge, island, ridge, border mountains and oases are the shapes the user painted.

## Regions

Tier is the suggested order of difficulty. Walk is the path distance from home.

| Tier | Region | About | Area | Walk |
| --- | --- | --- | --- | --- |
| | Home | 600 × 450 m | 0.28 km² | |
| 1 | Mushroom Forest | 580 × 520 m | 0.31 km² | 550 m |
| 2 | Dark Forest | 640 × 540 m | 0.35 km² | 1,150 m |
| 3 | Swamp | 590 × 490 m | 0.30 km² | 2,100 m |
| 3 | Highlands | 610 × 610 m | 0.36 km² | 2,200 m |
| 4 | Green Hills | 530 × 610 m | 0.29 km² | 2,800 m |
| 4 | Rocky Hills | 630 × 540 m | 0.34 km² | 2,250 m |
| 5 | Fantasy Jungle | 470 × 680 m | 0.32 km² | 3,500 m |
| 5 | Frozen Peaks | 590 × 510 m | 0.31 km² | 2,800 m |
| 5 | Desert | 420 × 660 m | 0.27 km² | 2,950 m |
| 6 | Lava Mountains | 550 × 580 m | 0.33 km² | 3,050 m |
| | Great Lake | 510 × 1,070 m | 0.58 km² | |
| | Tower island | 120 × 480 m | 0.06 km² | |

## Portals

Entrance portals: small spots at forks in the road, blended into the regions, with no going back through them. The way home is an exit portal inside a region (5–6 fixed sites per region, 2–3 open, never next to a fork; their places are not drawn yet). Names are working names.

| # | Name | At (x, z) | Regions |
| --- | --- | --- | --- |
| 1 | Lake Corner | 724, 1209 | Dark Forest, Swamp (Mushroom Forest side closed by the stream) |
| 2 | Jungle Gate | 1348, 830 | Green Hills, Fantasy Jungle |
| 3 | Snowline | 804, 2289 | Highlands, Frozen Peaks, Rocky Hills |
| 4 | Forest Gate | 801, 1719 | Dark Forest, Highlands, Swamp, Rocky Hills |
| 5 | Lakehead | 1505, 1447 | Swamp, Green Hills, Desert |
| 6 | Ash Gate | 1473, 2119 | Rocky Hills, Desert, Lava Mountains |
| 7 | Tower Island | 1030, 610 | South end of the island; the tower is about 330 m north of it |

## Sources

- `source/world_map_layouts.py` → `REVISED`: the data of this layout (region seeds, portals, links, tiers).
- `source/sketch_2026-12-06/`: the user's sketch and the layers cut from it (mountain, water, lake, island, erase, oasis; 1000 × 1500 px, 2 m per pixel), made by `source/make_sketch_masks.py`.
- Rebuild the page: `python -X utf8 docs/concepts/source/world_map_options.py docs/concepts/world-map-regions-proposal.html` (needs numpy and Pillow). The terrain picture is the preview of 1R with `NO_PATHS=1` set (add a preview folder and `1R` to the command; it writes `map_1R.jpg`).

## Open

- The final boss tower on the island against the off-map final zone in [CORE.md](../gdd/CORE.md).
- What opens the island portal. Suggested: every region boss beaten.
- The Jungle is about 470 m wide, under the 500 m asked for forests.
- Whether portal 1 should also open to the Mushroom Forest, which would let the player walk round the miniboss.
- Bosses of the Mushroom Forest, Jungle, Green Hills and Rocky Hills.
- Heights, water depth and waterfalls: a draft is in [world-map-layout-1R-heights.md](world-map-layout-1R-heights.md), not decided.
