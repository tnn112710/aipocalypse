# Core Gameplay

Current design direction: a first-person shooter with farming, exploration and home defense. Farm, trading, crafting and the daily box live in [FARM_AND_ECONOMY.md](FARM_AND_ECONOMY.md); who raids and how hard in [RAIDS.md](RAIDS.md). Open rules are marked explicitly; proposals, extras and superseded designs are in [IDEAS.md](IDEAS.md).

## Pitch

A game dev burned out by AI wakes up in the peaceful meadow he dreamed of — which turns out to be a broken sandbox made by an AI. To leave, he must defeat the AI boss behind the sandbox. Build a livelihood with animals, crops and fishing, repair the broken bridge to explore the regions beyond the river and fight their bosses, and bring resources home to prepare for threats. The creatures you fight out there hold a grudge and come for your farm. Animals produce faster when roaming the meadow, but must be brought home before raids, when goblins steal what is left outside. On raid nights, defend the farm against thieves and attackers who cross the river, fly in or appear inside the meadow; on quiet nights, fish, rest or enjoy other activities. Cute service robots handle trading, deposits and a daily reward box.

## Pillars

1. **Build something worth protecting** — animals, crops and the home give exploration and defense a shared purpose.
2. **Choose how to spend the day** — work safely around the meadow or venture across the river for resources and encounters.
3. **Prepare before dark** — on raid nights, bring the animals home, carry supplies back and ready the defenses. Daytime choices shape the night.
4. **Every bullet counts** — shooting is the star, but ammunition is limited: the trading robot's stock is limited per day and enemies drop only some. Melee remains a fallback.
5. **From office worker to survivor** — upgrades, gear and learned techniques turn a burned-out office worker into a capable survivor.

**Core experiences:** first-person shooting and melee, exploring and bringing loot home, tending a small farm, gathering physical animal products, fishing, trading and defending the home.

## Premise & tone

- The MC works in games and is burned out by being forced to use AI for productivity. Emergency sirens sound outside while he is at his PC; light from the computer swallows him, and he wakes on a farm in a remote meadow, unaware it is an AI sandbox.
- A cute guide **drone** welcomes him and explains the world — it is secretly the eyes of the **AI Lord** who built this sandbox.
- The drone withholds the world's true nature and won't let him leave; the way out runs through the region bosses to the ultimate AI boss. **Tokens** are the world's currency. Story detail, reveal order and endings live in [STORY.md](STORY.md).
- **Mostly grounded survival-cozy throughout:** warm and cozy around home, risky beyond the river, frightening after dark. Corporate and AI jokes stay very restrained; suspicion builds through quiet environmental clues (sparks on kills, mossy ruins, friendly robots, the drone's evasively cheerful politeness), saving the overt AI reveal for the late game / final zone. Enemy robots are seen from the Dark Forest on but never explained; what is saved for late is who sends them (user, 2026-12-06).
- Cute service robots provide the home services (look and personality: Bolt and Pip, [ROBOTS.md](../technicals/ROBOTS.md)); the roster is open.

## Places

| Term | Meaning |
| --- | --- |
| **Yard** | The fenced home area (about 34 × 27 m as built): house, crops and plants, service robots. The animals need more room than the yard has, so a fenced **paddock** beside it holds them (a map change, not built yet). |
| **Meadow** | The safe south bank around the yard and the home pond. Animals roam here by day. |
| **Outer zone** | Everything across the river: ten regions ranked by difficulty and distance (see [Regions](#day-dusk-and-exploration)). |
| **Final zone (AI zone)** | The final boss's castle or tower stands on the island in the Great Lake, reached only by the island's portal (user, 2026-12-06). Before that it was a separate zone off the map, reached by teleporting (2026-11-29); whether the tower replaces that zone or is its entrance is open. |

## Core loop

~~~text
MORNING: spin the forecast board, open the daily box, trade and deposit, release the animals (later: assign the dog)
   -> DAY: choose a Home/Prep Day (farm, cook, brew, fish, craft, repair) or an Expedition Day (cross the river for materials, gear, robots, bosses)
   -> DUSK (raid nights): ring the bell, hurry the animals into the paddock, ready the defenses
   -> NIGHT: defend the scheduled forecast periods (napping in empty periods; Blood Moon lasts until dawn), or enjoy a quiet night when all three periods are empty
   -> SLEEP: recover sanity; the hours slept decide how much
   -> NEXT DAY: invest in upgrades, animals, home and the next expedition
~~~

| Scale | What the player does |
| --- | --- |
| Seconds | Shoot, swing, collect produce, harvest, fish, react to theft and threats |
| One day | Choose local work or exploration, manage roaming animals, and prepare for a raid or use a quiet night for activities such as fishing |
| Long term | Improve the home and equipment, rescue service robots, beat region bosses, explore farther (later: train the dog) and survive the major event every 10 days, working toward defeating the ultimate AI boss |

### Loop rules

1. **The meadow is safe during ordinary days** — animals can roam. Outer-zone enemies don't come to the meadow on their own by day; an enemy already chasing the player can follow across the bridge.
2. **Repair the bridge to explore** — the bridge is the safe way across the river. The current is too strong to swim until an upgrade improves survival, but a player who makes it across anyway is not stopped.
3. **Freedom increases production** — penned animals produce; animals roaming the meadow produce faster. Animals sleep at night and produce nothing while asleep.
4. **Collect what animals drop** — products appear near animals as physical pickups. They never despawn; an animal stops producing while its uncollected drops are at a cap.
5. **Bring animals home before raids** — ring the bell and the animals walk home slowly; interact with an animal to make it hurry. Animals outside during a raid can be stolen. On quiet nights they may stay out and sleep where they are.
6. **Time passes in real time** — also at home. Target: 12 min of daylight (06:00–18:00) and 8 min of night, using separate clock speeds for day and night (tuned later).
7. **The farm supports the next outing and defense** — physical products, crops and fish feed Hunger, Thirst, Sanity and healing, or sell for Tokens; sales pay immediately, so today's production can fund tonight's supplies.
8. **Nights follow the 3-period Forecast Board** — each night has three periods (Evening 20:00–22:00, Midnight 22:00–00:00, Late night 00:00–02:00), spun in the morning. All three empty = a quiet night; waves inside any scheduled period are fought until cleared (replacing the midnight retreat), and empty periods allow naps.
9. **A major event every 10 days** — Blood Moons are full-night miniboss events on days 10 and 20 of each 30-day cycle. An eclipse replaces the Blood Moon on every 30th day and is a full-day event with more enemies and one giant boss.
10. **Fights are required on raid nights** — there is no opt-in fire and no full-cozy mode. Ordinary days and quiet nights stay safe.
11. **Raiders are the enemies you provoke** — goblins raid from the start; another enemy type (zombies, robots…) joins raids once the player has fought it, until its region boss is beaten. Difficulty follows the player's results through a Threat level, not the day. See [RAIDS.md](RAIDS.md).
12. **Death does not end the run** — deposited items and Tokens are 100% safe; what you carry (including equipped guns and carried Tokens) is at risk (see [Resources & failure](#resources--failure)).

## Day, dusk and exploration

- **At home:** collect physical products where animals drop them (milk for Thirst/Hunger, eggs for Hunger, wool for meds/warm bedding, roaming-only pig truffles for high Tokens/gourmet food), tend crops inside the fence, cook and brew, fish, chop, trade, deposit, build and repair. The daytime loop intentionally mixes **Home/Prep Days** and **Expedition Days**.
- **Animals:** keep them in the fenced inner paddock for slower production or let them roam the meadow for faster production (pigs dig truffles only while roaming). Later, the dog can help bring them home and a collector robot can gather their drops.
- **Outer zone:** after repairing the bridge, cross the river to explore for resources and loot while watching for wandering enemies and dangers. Getting home from a region is an extraction (user, 2026-12-06; see **Portals** below): tension comes from the fight at the exit, the daylight timer, the risk to what you carry and the outer zone after dark. Before 2026-12-06 there was no extraction point.
- **Regions:** regions differ in difficulty by distance. On foot, the only way out of home is the Mushroom Forest; the Great Lake and the border mountains close the rest (user, 2026-12-06). The ten regions (user, 2026-11-29; revised 2026-12-05 and 2026-12-06), roughly near to far: Mushroom Forest (the open forest, nearest), Dark Forest (behind it; the Deep Forest of the 2026-12-01 answers), a third fantasy forest (a glowing jungle, working name Fantasy Jungle; added 2026-12-05, its place in the order is open), Swamp, Highlands (a misty plateau), Frozen Peaks (peaks and glacier: the Glacier Zone was merged into it on 2026-12-06), Lava Mountains, Desert, and two added on 2026-12-06: the Rocky Hills (hills, stones, rocky paths; they replace the rocky canyons) and the Green Hills (meadows and grass fields beside the Swamp and the Jungle). Both names are working names. Region borders are streams, rivers and cliff lines, crossed at bridges and gates. The two forests share today's forest across the river; with the Swamp and the Highlands, four of the ten are on the current map. Each has its own terrain, mix of enemy types, region materials and a boss with its altar, the Mushroom Forest included (user, 2026-12-06; it had no boss in the answers of 2026-12-01). Enemy types aren't tied to a region: one type turns up in several ([RAIDS.md](RAIDS.md#enemy-types)). Next-tier materials, rescued robots and Boss Rings come only from exploring and bosses.
- **Places in the regions (user, 2026-12-05; island 2026-12-06):** ruins and a cave come first; an abandoned, creepy castle is left for later. They are places inside regions, not regions of their own (assumed, to confirm); where they sit is open ([IDEAS.md](IDEAS.md#forests-ruins-a-cave-the-island-and-the-misty-plateau-user-2026-12-05)). The long island in the Great Lake holds the final boss's castle or tower. There is no boat and no dock: the island is reached only by its own portal.
- **Region bosses:** summoned by the player. The first kill gives a **Boss Ring** (1 active at a time, swapped at home, granting a rule-bending power and counting as a key toward the final zone) plus Tokens and materials; later kills give Tokens and materials only and get harder each time. Details in [RAIDS.md](RAIDS.md#region-bosses).
- **Final zone:** locked until every region boss is beaten (deferred to post-Early-Access-launch updates). Its one boss is the ultimate AI boss, fought as an **"Unleashed Loadout" gauntlet** rather than like the region bosses: bring your own modded guns, packed food/drinks and Boss Ring into an escalating swarm and boss run with overcharge ammo and temporary power drops (retaining frantic run-and-gun energy and manual aiming, with no separate roguelite XP system); beating it wins the game (see [Endings](#endings)). Its place is the castle or tower on the island in the Great Lake, reached by the island's portal (user, 2026-12-06). The earlier rule (2026-11-29) was a zone off the map, reached only by teleporting; whether the tower replaces it or is its entrance, and what opens the island's portal, are open.
- **Looting:** containers take a short search and show rarity colors. Cleared camps stay cleared for some days.
- **Daytime aggression:** enemies stay in the outer zone unless they are chasing the player, and a chaser can follow across the bridge. Pursuit limits and what a chaser does in the meadow are open.
- **River:** swimming across is dangerous (strong current, drowning) until upgrades improve survival underwater. Crossing anyway is allowed.
- **Dusk on raid nights:** return with supplies, ring the bell, hurry the slow animals home and ready the defenses. Quiet nights allow other activities, including night fishing.
- **Dog assignment:** take the dog exploring for help, or leave it at home. Later training helps bring animals home; exact abilities and commands are open.
- **Minigames:** they stay inside activities, such as shooting jumping fish at bait. Further minigame systems remain optional ideas.
- **Portals (user, 2026-12-06):** decided, to be built with the new map; today's map has none.
  - **Entrance portals** stand at the forks where regions meet: six on layout 1R, and a seventh on the island. They are small spots blended into the regions, not neutral areas. They are entrances only: there is no going back through them.
  - **Exit portals** are inside each region. A region has 5–6 fixed exit sites; 2–3 of them are open, each marked by a column of light. An exit is never next to a fork.
  - **Leaving is a fight:** the player triggers an exit portal, then defends for 1 minute against the enemies that come while it activates. An upgrade can shorten the time later. Extraction should never be easy.
  - **Beating a region's boss opens an exit at its altar.**
  - Open: whether exits close at dusk, when the open exits are re-picked, whether the Mushroom Forest (reached on foot) has exits, and how the player leaves home (a portal at home was the earlier plan).

## Night & special events

| Situation | Current direction | Still open |
| --- | --- | --- |
| Quiet night | All 3 forecast periods empty; rest, sleep or night fishing. Animals left outside sleep where they are | Night activities beyond fishing, lighting needs |
| Ordinary raid night | Driven by the 3 forecast periods (Evening 20–22, Midnight 22–00, Late night 00–02); waves inside scheduled periods are fought until cleared; empty periods allow naps. Goblins plus at most 1–2 provoked enemy types ([RAIDS.md](RAIDS.md)) | Balance values |
| Blood Moon | Full-night miniboss event on every 10th day except eclipse days. Every registered enemy type comes, plus weaker versions of beaten region bosses; difficulty rises gradually from one Blood Moon to the next | Who the miniboss is, warnings, phases, rewards and how the night resolves |
| Eclipse | Full-day event on every 30th day, replacing that day's Blood Moon: more enemies and one giant boss; weaker versions of beaten region bosses also come | Which enemy types and how much power; details with the enemy-system revision |
| Outer zone after dark | Extremely dangerous enemies (buffed enemies, night enemies, predators), darkness draining sanity and attacks by mystical entities. Enemy robots (rifle robots, spider drones, mechs) appear in the regions at night and are deadly; some creatures are still about (user, 2026-12-06) | Light protection, entity behavior, dog benefits and escape options; on what occasions robots are met by day ([IDEAS.md](IDEAS.md#robots-zombies-and-the-patrols-user-2026-12-01)) |

### Major-event calendar

| Day | Event | Duration |
| --- | --- | --- |
| 10 | Blood Moon | Night of day 10 through the following dawn |
| 20 | Blood Moon | Night of day 20 through the following dawn |
| 30 | Eclipse | Daytime boss event |
| 40 | Blood Moon | Night of day 40 through the following dawn |
| 50 | Blood Moon | Night of day 50 through the following dawn |
| 60 | Eclipse | Daytime boss event |

The pattern repeats every 30 days. An eclipse replaces the Blood Moon in that major-event slot; the two events do not stack on the same date. The moon's phases hint at the next major event, and the forecast board in the yard counts down the days to it (user, 2026-11-29); how the board shows it, and any HUD version, are open.

### Raid schedule

- Tonight's type (raid or quiet) is known for sure in the morning. How it is shown is part of the forecast board's design.
- Night 1 is quiet. The first raid, a few easy goblin thieves, comes on night 2, so theft is learned before a big fight. The prototype keeps the first raid on night 1 for testing.
- Between major events (9 nights): about 4 raid nights, never 3 in a row. The first block has fewer.
- The nights just before and after a major event are quiet, including the night after an eclipse.
- Raid and quiet nights are dealt from a shuffle bag per block, so the mix is fair without being fixed.
- Raid size and difficulty follow the player's Threat level, not the day. See [RAIDS.md](RAIDS.md).

### Raid and safety rules

- Goblins raid from the start; each other enemy type joins raids once provoked ([RAIDS.md](RAIDS.md)). Enemy types are revised later with the enemy system. Raiders go for the farm, not the player: some steal, others break fences to get into the yard. Each turns on the player who comes within its spotting range.
- **Routes:** at night, goblins cross the river freely and some use the bridge; some enemies fly; some appear directly in the meadow (summoned or through portals). The bridge is not a chokepoint, so defense centres on the yard and paddock fences.
- **Directional waves & diegetic night readability:** early raids attack from 1 telegraphed flank, scaling to multiple flanks on high Threat or Blood Moons. Night defense stays readable without a minimap via glowing raider eyes, loud 3D audio cues (splintering fences, panicked animals), Bolt flashing a spotlight toward breaches, Loki barking and intercepting thieves, craftable fence-post lanterns, and a **separate inner paddock** behind the outer yard fence.
- Waves inside each scheduled forecast period are fought until cleared; Blood Moons last the full night until dawn. Outer-zone night dangers remain.
- Fences and barricades are defenses. A lost fight can leave the home damaged and require repairs.
- **Away on a raid night:** the raid happens anyway. Raiders go for the farm, not the player, and the longer it is unguarded, the more they sabotage and sack it: animals outside and breached penned ones are stolen, uncollected produce is looted, and fences take damage scaled to the raid. Coming home late, the player can still fight the rest ([RAIDS.md](RAIDS.md#at-the-farm)). The drone reports the raid while the player is away. Not being home when the raid ends loses it, causing maximum physical sack damage (broken fences, stolen animals/produce) and a ransacked next-morning Daily Box, without lowering Threat ([RAIDS.md](RAIDS.md#losing-a-raid)). The morning shows the result: broken fences, missing animals and the drone's report.
- **Stolen animals** are taken deep into the outer zone. The player has 3 days to bring one back before it is lost forever, or can buy a new one. Where they are kept (camps) is designed later.
- Light protects against the Dark, not ordinary enemies. Campfires, torches and fence-post lanterns provide light; fuel and any other effects are not settled.

## Sleep & sanity

- **When to sleep:** on quiet nights at any time; on raid nights during **empty forecast periods** (naps) or after the night's last wave; on Blood Moons not at all.
- **Sleep restores sanity per hour slept:** a full night on quiet nights, less between or after raid periods, none on a Blood Moon. Night fishing and other night activities trade sleep for rewards. The quiet night after a Blood Moon is the recovery.
- **Lack-of-sleep curve:** tuned so waking at 06:00 hits 0% Sanity around **04:00–06:00** (all-nighters / Blood Moon dawn), with campfire light and drinks (coffee, tea) helping stave off late-night Sanity drain.
- Upgrades and warm wool bedding can raise the sanity restored per hour of sleep.
- Sanity's effects and drain rates are refined later.

## Farm, food & services

- Crops and plants grow inside the fence. Physical animal products (milk, eggs, wool, roaming-only pig truffles), harvests and fish support cooking and brewing (feeding Hunger, Thirst, Sanity and warm bedding), or selling for Tokens.
- Animals drop physical produce where they are; freely roaming animals produce faster (pigs dig truffles only when roaming). Drops never despawn, and each animal stops producing at a cap of uncollected drops. Feeding, rates, the cap size and exact recipes need detail.
- A **trading station with a cute robot** sells and buys. Sales pay immediately. Every item, ammunition included, has a daily stock limit.
- **Deposits:** items **and Tokens** deposited with the service robots are **100% safe** from outer-zone death and lost raids; this is the home stash.
- **Daily box:** each morning, pick one free box out of three (unless ransacked by a lost raid). See [FARM_AND_ECONOMY.md](FARM_AND_ECONOMY.md#daily-box).
- **4-way progression split** (non-overlapping):
  - **Upgrade tree (Tokens):** player body, novice-to-survivor techniques, farm/daily-box perks and HUD unlocks (see below).
  - **Rescued robots (discovery):** home stations (trading/deposit, upgrades, gunsmith/workbench, kitchen, collector robot, fast-travel portal) and late-game chore automation.
  - **Outer-zone loot & crafting (region materials):** the 11-gun progression ladder, attachments, backpacks, armor and fence tiers — never pure Token purchases.
  - **Boss Rings (1 active, swapped at home):** rule-bending powers earned from region bosses.
- **Crafting** stays as simple as Escape from Duckov: a workbench with tiers, guns and defenses per tier, ammunition from gunpowder, and a cooking spot for meals and drinks. Few materials and recipes.
- **Defenses** are built on fixed spots around the yard and inner paddock; no freeform building.

See [FARM_AND_ECONOMY.md](FARM_AND_ECONOMY.md) for confirmed decisions, presentation proposals and remaining economy questions.

## Player, combat & progression

- **Survival meters:** HP, **Hunger, Thirst, Stamina, Sanity and carried weight** (with food, drink and cooking as core survival support). Stamina supports sprinting and fighting. Sanity drains from darkness and lack of sleep, and is restored by campfire light, comfort and sleep (see above).
- **Growth:** one **upgrade tree** (user, 2026-11-29: the skill tree and upgrades are the same thing), bought at home with Tokens, improves the player's body, novice penalties, farm perks and HUD ([HUD earned back](#hud-earned-back)), while gear/gun progression comes from outer-zone loot & crafting, stations come from rescued robots, and rule-bending powers come from Boss Rings. Perk cards, Luck and the cat are later extras in [IDEAS.md](IDEAS.md#extras--nice-to-have).
- **Starts weak:** more recoil, jams and slower work; upgrades and gear improve them. A timed input helps clear jams. Exact starting severity needs balancing.
- **Limited ammunition:** buy it from the trading robot within its daily stock, loot it from enemies or craft it from gunpowder. Melee and tools such as an axe are what the player falls back on when the guns run dry; melee can get more weight than a bare fallback.
- **Guns** will get rarity and attachments later.
- **Fight rewards:** enemy loot, plus a better daily box after a defended raid or a won major event.
- **Enemies:** behavior archetypes with different appearances; their objectives include stealing and attacking. Refined with the enemy-system revision. All of them are androids made by the AI Lord and disguised as creatures; some spark when killed ([STORY.md](STORY.md#agreed-premise)).
- **Enemy robots (user, 2026-12-06):** undisguised robots (rifle robots, spider drones, mechs) appear in the regions at night and are deadly. By day they are seen on the boss island and in special regions; which regions is open.
  - **Check team:** when the player kills creatures too fast, a group of robots may appear to check, by day too (like Naughtiness in Don't Starve). If the player kills the whole group, the AI Lord may send a bigger group next time.
  - **Loot:** killing robots gives a chance of better loot and of weapons and equipment.
  - Open: how the kill meter fills and is shown, the group sizes, the drops, and other daytime occasions; suggestions are in [IDEAS.md](IDEAS.md#robots-zombies-and-the-patrols-user-2026-12-01).

### HUD earned back

At the start the AI Lord destroys the player's assists; the player is on their own and earns them back through upgrades (pillar 5). The loss is staged in the digital space intro, where the HUD disappears element by element before the player is killed ([STORY.md](STORY.md#opening-sequence--staging-draft)).

| Element | At start | Upgrades |
| --- | --- | --- |
| Crosshair | None for hip-fire | Tiny centre dot → reticle showing the gun's accuracy / spread → better reticles |
| Ammo counter | None | Ammo counter on the HUD |
| Minimap | None | Simple minimap → clearer → advanced; the compass comes with the minimap upgrades |
| Player stats (health, stamina, sanity) | Simple stats HUD | Better stats HUD |
| Time of day | No clock, only the time period | Clock |
| Damage numbers | None | Visible through an unlock |

- **Later, nice to have:** raid direction indicator, enemy health bars.
- **Strict Day-1 strip & unlocking:** Day 1 strictly starts with no hip-fire crosshair, no ammo counter, no clock and no damage numbers — leaning on ADS, strong diegetic cues (mag-check, last-rounds click, sun/audio cues), clear intro staging and an optional accessibility toggle. Each HUD element is a node in the upgrade tree, bought in the same menu as every other upgrade (user, 2026-11-29). Unconfirmed suggestions (tier contents, always-on basics, intro pacing) are in [IDEAS.md](IDEAS.md#hud-taken-by-the-ai-lord-earned-back-user-2026-11-09).

## World & companions

- **Home:** a house on a ridge above the sea, the yard and paddock, the meadow and the river (see [Places](#places)). Farming, fishing, chopping, services and defense share the meadow side.
- **Bridge:** initially broken; repairing it opens the safe way into the outer zone. Repair costs and the introductory sequence are open.
- **Outer zone:** open regions with their own enemy mixes and bosses, ranked by difficulty; the final boss's tower stands on the island in the Great Lake (see [Day, dusk and exploration](#day-dusk-and-exploration)); substantially more dangerous at night.
- **Map (user, 2026-12-05, size set 2026-12-06):** 2 × 3 km, longer north to south, with the home in the south, so the world can grow further north later. Impassable cliffs and mountains ring it, as on today's map, so the playable area is a little smaller. Forests were asked at 500 × 500 to 750 × 750 m each and regions close to the same size from south to north; on layout 1R the Great Lake is about 500 × 1,050 m with an island of about 120 × 480 m. Today's built map is about 700 × 700 m playable; the layout the new map will be built from is layout 1R (decided, user, 2026-12-06), saved in [world-map-layout-1R.md](../concepts/world-map-layout-1R.md); it comes from [world-map-regions-proposal.html](../concepts/world-map-regions-proposal.html).
- **Weather:** intended to affect activities and visibility; refined later.
- **Guide drone:** guide, tips and in-world information; comic tech-support personality; secretly connected to the AI Lord.
- **Dog:** Loki can accompany exploration or stay home, herd and fight (bite and run; built, [DOGS.md](../technicals/DOGS.md)); later he helps bring animals home. A safe backpack for him is open.
- Always first person; mostly alone, with service robots and possible non-human NPCs.

## Resources & failure

- **Resources:** Tokens, wood, food, drinks, farm products, materials, ammunition and equipment. Trees regrow; their timing is not fixed.
- **Deposits** (both items and Tokens) with the service robots are **100% safe** from death and lost raids.
- **What you carry is at risk**, including equipped guns and carried Tokens.
- **Losing a raid** (knocked out at home, or not home when it ends): **no vault Token tax** — deposited Tokens stay safe. Raiders smash fences and structures, steal animals (including penned ones if the inner paddock is breached) and uncollected produce/crops, and **ransack the next morning's Daily Box** (no free box tomorrow). A knock-out also drops part of carried items/Tokens and lowers the Threat level; being away does not lower Threat ([RAIDS.md](RAIDS.md#losing-a-raid)).
- **Death in the outer zone:** respawn at home. **Full hardcore Duckov one-grave rule:** 100% of carried items **including equipped guns and carried Tokens** drop into one recoverable grave (latest grave only, no timer; a drowned grave washes onto the nearest bank). **Only equipped melee and the dog's backpack stay safe.**
- **Structures:** buildings and upgrades are kept, but damage can require repair.

## Endings

- **One way to win:** collect every region boss's **Boss Ring**, then defeat the ultimate AI boss in the final zone's **Unleashed Loadout gauntlet** (post-EA-launch). Tokens buy supplies and upgrades only.
- **Ending 1:** after defeating the ultimate AI boss, leave for reality in 2018, the protagonist's personal happier year and a chance to change the future. Time-travel details remain open.
- **Ending 2:** after the same boss victory, choose to stay in the surviving sandbox and continue life at the farm. Memories remain; later access to the encounter/exit choice is intended, with replay and post-victory threat rules open. See [STORY.md](STORY.md) for the full structure.

## Open decisions

| Area | Needed decision |
| --- | --- |
| World | Region order and layout, which regions ship in the first Early Access version, whether the final boss tower on the lake island replaces the off-map final zone or is its entrance, what opens the island's portal, whether exit portals close at dusk and when they are re-picked, how the player leaves home, the bosses of the Mushroom Forest, the Jungle, the Rocky Hills and the Green Hills, how the Highlands' mist plays, where the ruins and the cave sit; final zone layout, teleport start and Unleashed Loadout overcharge drops (post-EA-launch), region materials, daytime pursuit limits, river-swim upgrades |
| Raids | Balance values in [RAIDS.md](RAIDS.md#open), the forecast board's Blood Moon countdown |
| Major events | Warnings, stages and rewards; eclipse enemies and boss with the enemy-system revision |
| Bosses | Each region boss's identity, summoning, Boss Ring powers, rewards and difficulty steps |
| Animal safety | Paddock breach pacing, rescuing stolen animals in the outer zone |
| Farm and trade | Production rates, drop cap, cooking/drink recipes, prices, daily stock sizes and purchase delivery timing |
| Services | Rescued-robot roster, station functions, robot presentation and station layout |
| Progression | The upgrade tree's nodes, branches and costs (HUD elements included), crafting tiers and 11-gun ladder recipes, gear balance; what each HUD tier shows |
| Ending | Ultimate boss identity, whether and where the truth about occupied reality is revealed, time travel, final presentation and post-victory/replay rules (STORY); how the first Early Access version ends (at the last region boss it has, or no ending yet) |
| Failure | Carried share lost when knocked out at home, structure repair costs and economic recovery |
| Needs, sanity & weather | Hunger/Thirst/Sanity/weight balance, cooking/drink rates, weather effects, refined later |

## References

References inform specific aspects of the design; they do not commit the game to all of a reference's systems.

| Game | Reference purpose |
| --- | --- |
| Escape from Duckov | First-person adaptation of preparing at home, risking carried loot and returning (one-grave corpse run); death without losing the whole game; home facilities and simple crafting; searchable loot containers |
| Valheim | Regions with their own bosses; boss trophies/powers (one active); raids that change with progression |
| Enshrouded | Rescued craftspeople who open crafting stations at home |
| Thronefall / Kingdom Two Crowns | Daytime investment, protecting income and a readable defense rhythm |
| 7 Days to Die | A fixed Blood Moon cadence that players prepare for |
| Terraria | Blood Moon and eclipse as changes to the normal day/night rhythm |
| Slime Rancher | Physical produce, home trading and later automation of collection |
| DREDGE | Tempting excursions, preparation and danger after dark |
| Village 51 | Combining first-person shooting and base defense |
| Chop Chop Inc. | Regrowing trees and office-worker-to-survivor humor |
| Megabonk | Inspiration for the frantic run-and-gun energy and manual aiming of the final zone's Unleashed Loadout gauntlet (using the player's own gear + overcharge drops, no separate roguelite XP system) |
