# Layout 1R: heights, water depth, waterfalls

**Out of date (2026-12-06):** the layout was redrawn from the user's second sketch (more border mountains, eleven ponds with waterfalls, a smaller home meadow, a new island, thin streams). The pictures and numbers below show the map before that.

Date: 2026-12-06. Status: draft, nothing here is decided. It adds a third dimension to [layout 1R](world-map-layout-1R.md); the regions, water shapes, roads and portals are the ones of that layout, unchanged. Asked for by the user: ups and downs instead of a flat map, every region still reachable, water depths, waterfalls from the mountains into ponds.

All heights are metres above the Great Lake. Coordinates are metres, x east and z north.

![Heights of layout 1R, with contour lines, water tinted by depth, and waterfalls](world-map-layout-1R-heights.jpg)

## Heights per region

"Most ground" leaves out the lowest and highest 5%. "Too steep" is ground over 40°; the player and the enemies stop at 45°.

| Region | Shape | Most ground | Highest | Too steep |
| --- | --- | --- | --- | --- |
| Home | gentle rolls, the house on a knoll | 3–20 m | 27 m | 1% |
| Mushroom Forest | round hills and hollows | 4–25 m | 37 m | 1% |
| Dark Forest | gullies between steep banks | 11–44 m | 83 m | 5% |
| Swamp | flat basin, the lowest land | 1–11 m | 45 m | 3% |
| Green Hills | big rolling hills | 5–45 m | 64 m | 6% |
| Fantasy Jungle | terraces stepping up to the ridge | 6–34 m | 44 m | 9% |
| Rocky Hills | small mounts, tors, rocky paths | 46–90 m | 142 m | 9% |
| Desert | dunes, mesas, oases in hollows | 25–57 m | 86 m | 11% |
| Highlands | plateau above a scarp, a few tors | 84–118 m | 169 m | 11% |
| Lava Mountains | a volcano cone with a crater | 96–184 m | 197 m | 5% |
| Frozen Peaks | a glacier valley under the peaks | 150–233 m | 254 m | 13% |

- The tower stands on a 55 m crag on the island. The border mountains and the ridge rise 100–200 m above the land beside them; the highest point of the terrain is about 465 m.
- Three bands: lowlands round the lake (under 60 m), a middle step (Rocky Hills, Desert), and the high north (Highlands, Lava Mountains, Frozen Peaks).
- A big difference in height between two regions is a scarp, which is the cliff line of the layout. The roads go through it on ramps.

## Can every region be reached?

![What can be walked to from home](world-map-layout-1R-access.jpg)

The check floods outward from home over ground under 40°, with no mountains, lakes or ponds. Streams and rivers are waded. Roads count as graded tracks with bridges.

| Region | Ground reachable | Region | Ground reachable |
| --- | --- | --- | --- |
| Home | 99% | Rocky Hills | 91% |
| Mushroom Forest | 99% | Fantasy Jungle | 91% |
| Dark Forest | 95% | Desert | 89% |
| Swamp | 97% | Highlands | 88% |
| Green Hills | 94% | Frozen Peaks | 86% |
| Lava Mountains | 95% | | |

- No region is cut off. What is not reachable is the steep ground itself (scarps, tors, mesa walls, peaks); walkable ground behind it is 1% or less everywhere.
- No road is steeper than 27° over any 30 m. The three steepest: Snowline to the Frozen Peaks 27°, Forest Gate to the Highlands 23°, Ash Gate to the Lava Mountains 23°.
- If rivers wider than 14 m cannot be waded, only the Dark Forest changes (95% to 90%: the strip west of its river).
- The check found one real problem on the way, now fixed in the draft: sharp terrace walls cut off 30% of the Jungle. Terraces need soft risers or ramps.

![Side views of three walks and one cut through the tower](world-map-layout-1R-walks.jpg)

## Water depth

![Depth of every lake, pond, river and stream](world-map-layout-1R-water.jpg)

Today the player has no swimming: up to 1.3 m the player wades (slower, no sprint past 0.5 m), deeper the player walks on the bed under water.

| Water | Asked (user) | Drawn | Why it differs |
| --- | --- | --- | --- |
| Great Lake | 15–20 m | 18 m, with a 12 m wading shelf round the shore | |
| Ponds | 7–12 m | 8–12 m by size | |
| Rivers | 4–8 m | 3–5 m, up to 8 m where wider than about 30 m | the painted rivers are 14–20 m wide; a deeper bed would be steeper than 30° |
| Streams | 1–2 m, passable | up to 1.2 m | at 2 m the player's head is under water |

Suggested rules on top of the numbers:

- Under water no bed steeper than 30°, so the player can always walk out. This ties depth to width.
- Where the player should cross at a run, 0.5 m or less.

## Waterfalls

Ten, marked with a blue sign on the maps. The drop is to the water below.

| At (x, z) | Falls from | Into | Drop |
| --- | --- | --- | --- |
| 535, 2833 | the peaks | Frozen Peaks pond | 80 m |
| 709, 2223 | the high ground under the Snowline | the lake under the Highlands | 65 m |
| 1223, 2369 | the high ground under the central range | Rocky Hills pond | 50 m |
| 166, 2159 | west border mountains | Highlands west lake | 45 m |
| 329, 1787 | the Highlands scarp (the west river) | the river in the Dark Forest; needs a plunge pool | 75 m |
| 145, 1568 | west border mountains | Dark Forest pond | 65 m |
| 1874, 1052 | east border mountains | Green Hills pond | 80 m |
| 99, 555 | west border mountains | the pond between home and the Mushroom Forest | 40 m |
| 1370, 517 | the Jungle ridge | Jungle pond | 55 m |
| 1866, 380 | east border mountains | Jungle south-east pond | 50 m |

## Open

- Because the player walks on the bed, the player can walk under the Great Lake to the tower island, about 250 m from the west shore. The island is meant to be reached by its portal only, so deep water needs a rule (user).
- Ten waterfalls may be too many; five or six of the tallest would still give most regions one.
- Water sits at many levels here (ponds from 2 m to 129 m). Today's map keeps lake, river and pond at one level for the underwater rendering; to check when building.
- Not checked: enemy pathfinding, sight lines to the tower, performance.

## Sources

- `source/world_map_heights.py`: makes the four pictures and prints the numbers above. Region shapes are the `REL` table, depths the `DEPTH` table. Run: `python -X utf8 docs/concepts/source/world_map_heights.py docs/concepts` (needs numpy and Pillow, about a minute).
- It reads the layout through `source/world_map_options.py`, so it follows any change to layout 1R.
