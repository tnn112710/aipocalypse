# World map layout 1R

Date: 2026-12-06. Status: decided (user). The new map will be built from this layout; it is in [CORE.md](../gdd/CORE.md#day-dusk-and-exploration) and on the [roadmap](../ROADMAP.md). It is a 2D plan with approximate sizes, not a Unity scene. Today's WorldMap (about 700 × 700 m playable) does not change yet. Redrawn the same day from the user's second sketch (mountains, ponds with waterfalls, home meadow, island).

![Layout 1R: ten regions round the Great Lake, home in the south-west](world-map-layout-1R.jpg)

Without labels or footpaths: [world-map-layout-1R-terrain.jpg](world-map-layout-1R-terrain.jpg). With entrances, pros and cons, next to the user's sketch: [world-map-regions-proposal.html](world-map-regions-proposal.html) (open `#1R`).

## What it is

Layout 1, The Horseshoe, of the third round, with the changes the user painted on it. The road runs up the west shore, across the lake head and down the east shore. Design decisions and open points are in [IDEAS.md](../gdd/IDEAS.md) → "Map ideas".

- 2 × 3 km terrain, about 3.8 km² playable inside uneven border mountains. North is up; coordinates below are metres, x east and z north, from the south-west corner.
- Home in the south-west. The lake and the mountains close it in, so the only way out on foot is the Mushroom Forest.
- A ridge covers the Jungle on the lake side.
- The island holds the final boss tower, at about (1020, 1100). It is reached by its own portal only: there is no boat and no dock (user, 2026-12-06).
- The streams, ponds, lake edge, island, ridge, border mountains, home meadow and oases are the shapes the user painted (two sketches).
- Streams and rivers are drawn thin on purpose: the user will add streams and set widths later.

## Regions

Tier is the suggested order of difficulty. Walk is the path distance from home.

| Tier | Region | About | Area | Walk |
| --- | --- | --- | --- | --- |
| | Home | 580 × 290 m | 0.18 km² | |
| 1 | Mushroom Forest | 570 × 510 m | 0.30 km² | 400 m |
| 2 | Dark Forest | 620 × 530 m | 0.34 km² | 1,000 m |
| 3 | Swamp | 600 × 490 m | 0.30 km² | 1,950 m |
| 3 | Highlands | 590 × 610 m | 0.36 km² | 2,000 m |
| 4 | Green Hills | 480 × 610 m | 0.25 km² | 2,650 m |
| 4 | Rocky Hills | 630 × 500 m | 0.29 km² | 2,050 m |
| 5 | Fantasy Jungle | 460 × 640 m | 0.28 km² | 3,300 m |
| 5 | Frozen Peaks | 590 × 500 m | 0.30 km² | 2,600 m |
| 5 | Desert | 410 × 660 m | 0.27 km² | 2,750 m |
| 6 | Lava Mountains | 530 × 580 m | 0.32 km² | 2,850 m |
| | Great Lake | 530 × 830 m | 0.46 km² | |
| | Tower island | 180 × 370 m | 0.07 km² | |

## Portals

Entrance portals: small spots at forks in the road, blended into the regions, with no going back through them. The way home is an exit portal inside a region (5–6 fixed sites per region, 2–3 open, never next to a fork; their places are not drawn yet). Names are working names.

| # | Name | At (x, z) | Regions |
| --- | --- | --- | --- |
| 1 | Lake Corner | 724, 1209 | Dark Forest, Swamp (Mushroom Forest side closed by the stream) |
| 2 | Jungle Gate | 1348, 830 | Green Hills, Fantasy Jungle |
| 3 | Snowline | 735, 2265 | Highlands, Frozen Peaks (the mountains of the second sketch close the Rocky Hills side) |
| 4 | Forest Gate | 801, 1719 | Dark Forest, Highlands, Swamp, Rocky Hills |
| 5 | Lakehead | 1505, 1447 | Swamp, Green Hills, Desert |
| 6 | Ash Gate | 1473, 2119 | Rocky Hills, Desert, Lava Mountains |
| 7 | Tower Island | 1020, 790 | South end of the island; the tower is about 310 m north of it |

## Waterfalls

Eleven ponds and lakes sit against the border rock so a waterfall can drop into each (user, second sketch; numbers as painted). The white marks on the map show them. Heights are not set.

| # | Pond at (x, z) | Region |
| --- | --- | --- |
| 1 | 155, 560 | Home, west end |
| 2 | 254, 1173 | Mushroom Forest / Dark Forest border |
| 3 | 195, 1529 | Dark Forest |
| 4 | 215, 2111 | Highlands, west |
| 5 | 705, 2087 | Highlands lake |
| 6 | 1276, 2283 | Rocky Hills |
| 7 | 1697, 1368 | Green Hills, north |
| 8 | 1770, 1033 | Green Hills, south-east |
| 9 | 1860, 701 | Jungle, north-east |
| 10 | 1419, 481 | Jungle, west |
| 11 | 1825, 290 | Jungle, south-east |

## Sources

- `source/world_map_layouts.py` → `REVISED`: the data of this layout (region seeds, portals, links, tiers).
- `source/sketch_2026-12-06/`: the user's first sketch and the layers cut from it (mountain, water, lake, island, erase, oasis; 1000 × 1500 px, 2 m per pixel), made by `source/make_sketch_masks.py`.
- `source/sketch_2026-12-06c/`: the second sketch, painted on the terrain picture, and the layers the map is drawn from: the first sketch's layers plus the new paint (also meadow and pond), made by `source/make_sketch_masks_c.py`.
- Rebuild the page: `python -X utf8 docs/concepts/source/world_map_options.py docs/concepts/world-map-regions-proposal.html` (needs numpy and Pillow). The terrain picture is the preview of 1R with `NO_PATHS=1` set (add a preview folder and `1R` to the command; it writes `map_1R.jpg`).

## Open

- The final boss tower on the island against the off-map final zone in [CORE.md](../gdd/CORE.md).
- What opens the island portal. Suggested: every region boss beaten.
- The Jungle is about 460 m wide, under the 500 m asked for forests.
- The Frozen Peaks are now reached from the Highlands only (two gates 200 m apart). Whether the Snowline portal is still wanted.
- Home is 580 × 290 m, 0.18 km² (it was 0.28): enough for the farm and base?
- Whether portal 1 should also open to the Mushroom Forest, which would let the player walk round the miniboss.
- Bosses of the Mushroom Forest, Jungle, Green Hills and Rocky Hills.
- Heights, water depth and waterfalls: a draft is in [world-map-layout-1R-heights.md](world-map-layout-1R-heights.md), not decided. It was made before the second sketch and is not redrawn yet.
