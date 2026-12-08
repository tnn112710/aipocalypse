# Roadmap

## Now: Mushroom Forest (exploration first)

Plan prepared 2026-12-01 from the user's answers of that day; the rules themselves are in [IDEAS.md → Regions and exploration](gdd/IDEAS.md#regions-and-exploration-user-2026-11-30-question-round-2026-12-01). It covers only what is decided. Not planned: the postponed items (extra surprises, secrets, the forest skills, the Deep Forest boss, when raids return). Creature looks and behaviour are decided next (user), so Step 5 lists only the rules already fixed. The vertical slice below is unchanged and still assumes raids; this plan comes first.

**Goal:** one complete Mushroom Forest trip on `WorldMap`: cross the bridge, gather and gamble on mushrooms, loot, get home before the night or pay for staying, die once and recover. The Deep Forest follows.

**Done means:**

1. A new player can live on the forest: food, drink and healing come from it and from the fire.
2. Every bite, every death and every night trip has a cost the player can see coming.
3. A normal trip takes 5–6 real minutes, and a new player beats the miniboss around day 3–5.
4. 60 fps at 1080p on an RTX 3060 holds at night with the forest's creatures out.

**Estimates:** rough, made before the detailed plans; hours as in the slice below (45 h weeks). About **475–740 h**, or **11–16 weeks**: mid-February to late March 2027. Step 5 is more than half of it; its number was redone on 2026-12-01 against the proposed creature roster (it was 120–190 h, and the total 305–490 h) and waits for the user's check.

**Order (user):** mushrooms and eating, then the grave, then creatures. The other steps sit where something needs them. Each step gets its own detailed plan before it is built.

### Step 0: Write the decisions into the GDD (2–4 h): waits for the user's go-ahead

- [ ] CORE.md: the region order, a guarded crossing and hazards instead of "all regions open", pursuit to the farm, the grave on the home side. Written in on 2026-12-06: the ten regions, the Mushroom Forest's boss altar (it had no boss in the 2026-12-01 answers), layout 1R and the portal rules
- [ ] FARM_AND_ECONOMY.md: forest food, the trading robot's daily buy limit, the meadow robot's workbench
- [ ] This file: the slice days rewritten without nightly raids
- [ ] `official/IDENTITY.md` says "home defense" while raids are off: the user's call

### Step 1: Mushrooms and eating (40–60 h)

Builds on what exists: consumables used from a quick slot (`ConsumableDefinition`, `HeldConsumable`), timed heals and stat buffs (`PlayerEffects`, shown by `EffectsHud`), the needs (`Need.Add`; nothing refills Hunger or Thirst yet), pickups that respawn (`SpawnArea`), the yard campfire's feed path ([EQUIPMENT.md](technicals/EQUIPMENT.md), [NEEDS.md](technicals/NEEDS.md), [SPAWNING.md](technicals/SPAWNING.md), [CAMPFIRE.md](technicals/CAMPFIRE.md)).

- [ ] Food as a consumable that restores Hunger and Thirst
- [ ] The mushroom kinds as data (5–6): per kind, raw and cooked outcome weights (death, poison, buff, nothing), its Hunger, its one buff, sale value and rarity. Brown: raw 2 / 5 / 5, about 20 Hunger, cooked can't kill. The healing kind heals on every bite
- [ ] Outcomes: the buff for 60 s (different buffs stack, the same one refreshes), poison that drains health and stops at 1 HP, death through the normal death flow
- [ ] Protections, saved: never two mushroom deaths in a row, the first bites of a new game can't kill, practice lowers a kind's risk for good
- [ ] Picking: mushroom spots with Take and Eat now; back at dawn at random spots; rarer kinds deeper in; the night kind from dusk, glowing in its own cold colour
- [ ] Roasting at the yard campfire: one item at a time, raw to cooked (death and poison chances halved)
- [ ] The field guide: outcomes seen per kind and a risk word; a death fills it in too
- [ ] Feedback: the bite reveal (a sound and a screen tint per outcome); a buff or poison as a screen-edge tint, its icon only after the stats HUD upgrade
- [ ] Berries (safe food), the water bottle (filled at home and at streams) and the antidote item (ends poison)

Checked by: EditMode tests with fixed rolls for every outcome and protection, a 10,000-bite run per kind against its weights, and a Play probe in WorldMap (pick, eat, roast, save and load).

### Step 2: The grave and rock bottom (18–28 h)

Builds on: the death flow (`DeathTimeRule`: a death costs one hour and drops nothing today, [RAIDS.md](technicals/RAIDS.md)), the inventory, the save.

- [ ] A death out in the regions drops everything carried, guns and Tokens included, into one grave where the player fell; the player wakes at home. Equipped melee and Loki's pack stay. Only the latest grave exists, with no timer; a drowned one washes ashore
- [ ] The same grave when a creature from the regions kills the player on the home side
- [ ] A mushroom death at home costs a day: the player wakes the next morning with low Hunger and Thirst
- [ ] A way to find the grave again without a minimap
- [ ] The lent pistol: a home robot hands over a worn pistol and a few rounds, once a day, when the player owns no gun

Checked by: tests for what drops and what stays, and probes for each death (in the forest, at home by mushroom, in the yard by a chaser, save and load with a grave lying).

### Step 3: Loot, selling and the first workbench (40–65 h)

Builds on: searched crates and loot tables (`LootContainer`, `LootTable`), Bolt as the shop robot with no menu yet ([ROBOTS.md](technicals/ROBOTS.md)).

- [ ] Forest containers: at new random spots each dawn, rarer ones slower (a small chance the next day); tables of basics with a tiny jackpot, better deeper in
- [ ] One or two locked chests; their key comes with a later region
- [ ] Bolt's shop menu: selling (mushrooms priced by rarity) and buying, with a set amount he buys per kind of goods each day
- [ ] The robot found in the meadow and its first workbench: the antidote and the glow-cap lantern; the forest's two materials as items (one gathered by day, one dropped at night)

### Step 4: The forest itself (40–65 h)

- [ ] An asset shortlist for the mushroom look (BK Fantasy Forest is installed and unused); the picks wait for the user ([ASSETS.md](technicals/ASSETS.md) → Picking assets)
- [ ] The near half of today's forest dressed on the existing terrain, the stream as its far border
- [ ] 5–6 places of interest, the miniboss's crossing and the side crossing its first kill opens
- [ ] Fire pits out there: wood, Sanity and roasting, never safety
- [ ] The dusk clock: scenery caps and ordinary mushrooms glow warm from late afternoon
- [ ] Home seen from the forest: smoke by day, a lit lantern on the house at dusk

### Step 5: Creatures (290–440 h): looks and behaviour are decided first

Estimate redone 2026-12-01 for the ten creatures proposed in the Forest Bestiary ([docs/research/enemy-ecosystem/](research/enemy-ecosystem/README.md)), which the user chose to keep in full: shared pieces 175–270 h (the guardian's fight 40–60, hearing and pursuit 25–40, flying 20–30, the dart, charge and tunnel moves 20–30, clouds and puddles 16–24, the rest 55–85), the ten creatures' own content 100–150 h, sounds 15–25 h. Rough until each creature has its detailed plan.

**Enemy reset (user, 2026-12-09):** the old enemies (the goblin raiders and the Mushroom Forest creatures built so far) were deleted to rebuild the enemy system from its foundation; three Kobolds (Knight, Warrior, Thief) are wired into the current system to test fights ([ARCHITECTURE.md → AI](technicals/ARCHITECTURE.md#ai)). The rework comes next; a proposal for their own behaviours goes to the user first.

- [ ] Two prey animals, one small and one big: meat and hide; raw meat risky, roasted meat the best plain meal
- [ ] Three day types (two defensive, one aggressive) and two night types (aggressive); elites rare by day and common at night; killed ones back every dawn; drops are their own parts and a few Tokens
- [ ] The night: arrivals grow through the whole night, most day creatures hide; better drops and night-only loot spots for staying out
- [ ] A sound per type, heard before it is seen; gunshots draw creatures and scare prey (2026-12-09: the Kobolds have their own voices and hear gunshots and near misses, EnemyHearing; prey not yet)
- [ ] Pursuit: a creature gives up after a distance once it loses the track and follows home while it has it; at the farm it goes only for the player; crossing the river depends on its type; no sleeping while hunted
- [ ] Monster mushrooms and rattling chests: a chance by rarity, the late shake, one small creature, a reward chest when it dies
- [ ] The miniboss at the crossing: can be outrun, beatable around day 3–5, a gun or gun part on its first kill, back some days later with a weaker reward

### Step 6: Quests (30–50 h)

- [ ] The guide drone with the Mushroom Forest's one main quest: beat the miniboss
- [ ] Robot sub quests: one-time requests that unlock services or recipes, and one small daily job. The first request teaches food: bring three brown mushrooms and roast one
- [ ] Tracking for the main quest and three sub quests

### Step 7: Tune the trip (15–25 h)

- [ ] The risky kinds' odds first, then the Hunger numbers (five brown mushrooms a day), the trip length, the lost day as the brake on practising at home, the miniboss by day 3–5
- [ ] One outside playtest of the whole trip

### Added 2026-12-05 (user): not planned or estimated yet

Recorded in [IDEAS.md → Forests, ruins, a cave, the island and the misty plateau](gdd/IDEAS.md#forests-ruins-a-cave-the-island-and-the-misty-plateau-user-2026-12-05). None of it is in the steps or the hours above.

- Ruins and a cave come first; where they sit is open. The cave is the first interior (holes in the terrain, paths underground, shutting out the sky and weather)
- An island in the middle of the Great Lake, hard to reach in the early and mid game. Decided 2026-12-06: it holds the final boss's tower and is reached only by its portal (below)
- The Highlands as a misty plateau
- A third fantasy forest, a glowing jungle built from BK's Pure Nature 2: Fantasy Jungle (imported 2026-12-05). It sits in the south-east on layout 1R; its creatures and its boss are open
- An abandoned, creepy castle: left for later

### Decided 2026-12-06 (user): the new world map and the portals

These are decisions and will be built. They are not ideas. They are not scheduled or estimated yet: the Mushroom Forest steps above still run on today's `WorldMap`, and this work starts when the new map does (Phase 1 below). The rules are in [CORE.md → Day, dusk and exploration](gdd/CORE.md#day-dusk-and-exploration); the map is [world-map-layout-1R.md](concepts/world-map-layout-1R.md).

**The map**

- [ ] Build the new map from layout 1R: 2 × 3 km, about 4.2 km² playable inside uneven border mountains, home in the south-west
- [ ] Ten regions: Mushroom Forest, Dark Forest, Swamp, Highlands, Green Hills, Rocky Hills, Fantasy Jungle, Frozen Peaks, Desert, Lava Mountains
- [ ] On foot, home leads only to the Mushroom Forest: the Great Lake and the mountains close the rest
- [ ] Region borders are streams, rivers and cliff lines, crossed at bridges and gates; the streams, ponds, lakes, the Jungle ridge and the Desert oases follow the user's sketch
- [ ] The Great Lake has a long island with the final boss's castle or tower
- [ ] No boat and no dock: the island is reached only by its portal
- [ ] Every region has a boss altar, the Mushroom Forest included

**The portals**

- [ ] Seven entrance portals: six at the forks where regions meet, one on the island. Small spots blended into the regions; entrances only, with no going back through them
- [ ] Exit portals inside each region: 5–6 fixed sites, 2–3 of them open, each open one marked by a column of light, never next to a fork
- [ ] Leaving is a fight: trigger the exit, then defend for 1 minute against the enemies that come while it activates
- [ ] An upgrade that shortens the 1 minute
- [ ] Beating a region's boss opens an exit at its altar

**Still to decide before it is built (user):** whether exits close at dusk; when the open exits are re-picked; whether the Mushroom Forest, reached on foot, has exits; how the player leaves home; what opens the island's portal; whether the tower replaces the off-map final zone or is its entrance.

**Not decided:** the suggestions in [IDEAS.md → Map ideas](gdd/IDEAS.md#map-ideas-for-the-map-redesign-phase-1-postponed) (the layout 1R review, the extras on the exit portals). Nothing there is built without the user's word.

### After: Dark Forest

The Deep Forest of the 2026-12-01 answers, renamed on 2026-12-05 (user). Decided, planned in detail once the Mushroom Forest trip works: goblin camps with a horn lookout and a camp chest, two or three lone trolls, bigger spiders at night while the goblins stay in their lit camps, a dim forest that drains Sanity (answered by the glow-cap lantern), mushrooms there too, and the first region boss, summoned with offerings at an altar.

### Needs a word from the user before its step starts

- **Healing items already exist.** A bandage, a first aid kit, adrenaline and a stamina shot are in the game as placeholder consumables, and enemies drop the first aid kit. "No medkit at first" was answered without that fact. Keep them in the loot tables, or take them out? (Step 1)
- **Searching pauses the game** except during a raid, which makes looting in the forest safe. Keep the pause, or none across the river? (Step 3)
- **`EffectsHud` already shows running effects.** With "tint first, icon after the upgrade" it gets hidden until the stats HUD upgrade. (Step 1)
- **Earlier item and crafting picks (2026-11-27 / 28) that these answers replace:** no robot requests (now robot sub quests), crafting only at home (now roasting at fire pits too), eating effects later (now first), the robot buys everything (now a daily limit). The rest of that proposal still waits for approval; Step 3 needs only two recipes from it.
- **Asset picks:** the mushroom look (Step 4) and the creature models (Step 5).

## Current milestone: Vertical slice

Goal (user, 2026-11-09; re-scoped 2026-11-29): stop prototyping and build a **5-day vertical slice** (about 1.5 hours of play in a build) where the whole loop (farm → explore → prepare → defend → sleep) is at final quality, in a small area: Day 1 wake-up/farm/food/trade/first HUD node → Day 2 bridge/Pine Forest/first thief raid → Day 3 Home/Prep Day + quiet night → Day 4 deeper outing + 2-period raid → Day 5 Blood Moon climax. It is used for the Steam page, a trailer and outside playtests.

**Estimates:**

- Hours include +15% for making the systems work together.
- Weeks assume about 45 h of work a week: 4–6 h on weekdays, 8–12 h on weekend days.
- Counting from 2026-11-09, the slice was about **585–875 h (about 730)**, or **13–19 weeks**: early to mid-March 2027.
- Re-estimated 2026-11-22, with Phase 1 postponed (below): about **375–580 h left**, or **9–13 weeks**: late January to late February 2027. The new map comes on top of that when it is picked up again.
- 2026-11-28: item collecting and crafting (Phase 3) and fence upgrades (Phase 5) moved into the slice (user), adding about **60–95 h** (1.5–2 weeks): about **435–675 h left** from 2026-11-22.
- 2026-11-28, later: the daily box (Phase 3), 1–2 regions, 1–2 region bosses and boss rings (Phase 4) moved into the slice (user), adding about **90–195 h** (2–4 weeks): about **525–870 h left** from 2026-11-22.
- 2026-11-29: the skill tree and the upgrade bench merged into one upgrade tree (user), about **18–25 h** less.
- 2026-11-29, later: vertical slice re-scoped to **5 in-game days**, capped at **1 Pine Forest area + Day-5 Blood Moon climax** (saving ~100–160 h by moving Swamps, 1–2 region bosses and Boss Rings back to post-slice Early Access); food, drink and basic cooking stay in the slice to support Hunger & Thirst; close the playable core loop first before polishing extra content (user).
- Early Access follows in about late June 2027.

**Status (2026-11-22):** the first two weeks went to shooting (gun parts and optics, 11 guns, arms with retargeted reloads), inventory and loot, save and menus, sleep, animals, ranged goblins, localization, weather rules and the UI look. Phase 1 has not started. What the loop still lacks is anything that spends Tokens (trading, repair costs, upgrades) and a cost for losing a night.

**Built 2026-11-28 (user's request, uncommitted):** survival stats: hunger, thirst and sanity meters with tiers, carried-weight slowdown, HUD rings and bag gauge, the campfire as sanity's light, Loki's comfort, sanity's screen looks (swappable backend, SC Screen Effects) and lying HUD, every player stat upgradeable as a `StatId` ([NEEDS.md](technicals/NEEDS.md)). This is ahead of the roadmap: the slice had left hunger and sanity out. Next for it: nightmare enemies at zero sanity (own design), then food, drink and sleep refilling the meters.

**Decided (user, 2026-11-22):**

- **Keep the current map.** The slice work happens on `WorldMap`; the map redesign (Phase 1) waits until all the basic mechanics are done.
- **Keep the current guns:** all 11 stay in the game and the slice.
- **Raids on hold (user, 2026-11-30):** the nightly raids and the forecast board are switched off (`RaidSettings.Enabled`, `ForecastSettings.Enabled`), not removed, while exploring the regions comes first. The slice days below still assume raids and get rewritten in Step 0 of the Mushroom Forest plan above.

**Done means:**

1. A new player plays days 1–5 in a build, from waking up to the morning after the Blood Moon (night 5), with no help and no blocking bugs.
2. Shooting and the inner zone are at final quality. Every other area in the slice is at its polish level (below).
3. Nothing seen in the slice comes from `_Placeholder`.
4. It runs at 60 fps at 1080p on an RTX 3060, in a build.
5. Five outside players have played it, and there is footage for a trailer and the Steam page.

**Open decisions (user):**

- **Map size**, for when Phase 1 comes back: 2 × 3 km, longer north to south, home in the south, room to grow north, ringed by impassable cliffs so the playable area is a little smaller; forests of 500–750 m and a 400 × 1,000 m Great Lake (user, 2026-12-06; 2 × 2 km was assumed before, and Phase 1's hours were estimated for that size with three regions). The layout is chosen (user, 2026-12-06): layout 1R, saved for the later map build in [world-map-layout-1R.md](concepts/world-map-layout-1R.md); today's map does not change yet. The page it came from: [world-map-regions-proposal.html](concepts/world-map-regions-proposal.html). The layout and a travel-time check come next: a game hour is 45 s, so daylight is about 10 min. Until then the slice uses `WorldMap` (700 × 700 m playable).
- **The farm animal:** decided 2026-11-12: cows and sheep first (built, below); chickens or goats later if wanted.
- **Crops:** in the slice, or stretch only.
- **Blood Moon on night 5** (decided user, 2026-11-29). This is a slice-only cadence; the full game has it every 10 days.
- **Upgrade tree design** (user, 2026-11-29: the skill tree and upgrades are the same thing, one system in the slice; the HUD comes back through the same menu). Paid with Tokens, no XP or levels (assumed from the GDD, to confirm). Before building, design it in `docs/gdd/IDEAS.md`: the node list (gear, home, techniques that remove novice penalties, HUD elements), branches, costs and where it is bought.
- **Gun animation scope.** The estimate was made for floating hands and five re-keyed guns. Since 2026-11-16 the hands are Sidekick arms, reloads are retargeted from the KINEMATION pack and jam clearing is generated or a procedural shake (HANDS.md), on 11 guns. Phase 6 is re-estimated below for that route.

**Building rules for this milestone:**

- Items taken from the GDD (thieves, Tokens, drone, Blood Moon…) are still confirmed with the user before each is built (AGENTS.md → "Prompt first, GDD second").
- Core feel leftovers not listed in a phase get built when a phase needs them.

### Phase 0: Close Core feel (2–3 h, to about Nov 10)

- [x] Crouch (2–3 h)

### Phase 1: New world map (114–175 h) — postponed

**Postponed (user, 2026-11-22):** the current `WorldMap` stays the game map until all the basic mechanics are done; this phase is planned again after that. Phases 2–7 build on `WorldMap`.

A bigger map replaces the prototype WorldMap as the game scene. WorldMap stays as the test scene.

The whole map gets generator quality. Only the home side and one corner of the Pine Forest get final art in the slice; the other regions stay rough until their updates.

- [ ] Layout for the whole game: decided 2026-12-06, layout 1R with ten regions ([world-map-layout-1R.md](concepts/world-map-layout-1R.md)). Left: a travel-time check with the portal rules. The hours of this phase were estimated for 2 × 2 km and three regions and need redoing (12–17 h)
- [ ] Generator for a bigger, tiled map (the current one assumes a single 1 km terrain) (29–46 h)
- [ ] Build heights, water, textures, vegetation and boundary (35–52 h)
- [ ] Home base, fence, raid spawn zone, A* navmesh at the new size (12–17 h)
- [ ] Move the gameplay setups over: spawn areas, goblin camp, fish, bridge, landmarks (9–14 h)
- [ ] Performance on the bigger map: terrain tiles, draw distances, navmesh memory (17–29 h)

### Phase 2: From prototype to game (about 15–23 h left)

- [ ] Start-up flow into the game map, `DevStartConfig` (6–9 h). The main menu already loads `WorldMap`
- [ ] Main menu, pause menu, basic settings: sensitivity, FOV, volume (12–17 h). Main and pause menus built 2026-11-11 with the save system ([SAVE.md](technicals/SAVE.md)). Left: the settings menu (5–8 h; the pause menu's Settings button waits for it)
- [ ] Sleep in bed → skip to morning → morning report (10–15 h). Built 2026-11-11: the bed in the WorldMap house, a wake-up clock (whole hours, never past a raid that hasn't run), lie down / time skip / get up ([SLEEP.md](technicals/SLEEP.md)). Left: the morning report, what sleeping gives

### Phase 3: The day, farm, economy and progression (about 155–230 h left)

- [x] Inventory (built 2026-11-10, ~55–80 h with the loot below; uncommitted): Duckov-style slots, 2 active guns + melee (V) + quick slots 3–9, backpack sized by the worn bag, gear slots, item weights (no slowdown yet), Tokens and ammo as items, the Token magnet, pickups with a feed, throwing, a paused drag-and-drop inventory screen ([EQUIPMENT.md](technicals/EQUIPMENT.md), [UI.md](technicals/UI.md#inventory-screen)). Produce items come with the animals
- [ ] One animal species: roams, drops produce, comes home at the bell (17–23 h). Built 2026-11-12 with two species: cows and a sheep flock in a pen in the WorldMap yard, released by the pen gate to a pasture (double rate), called home by the bell, hurried with E, asleep at night; E sends one home and lets it out, they earn Tokens the player collects with C on the animal, they look up at the player and scatter from gunshots, saved; chickens and pigs added the same day ([ANIMALS.md](technicals/ANIMALS.md)). Left: physical produce items (milk = Thirst/Hunger, eggs = Hunger, wool = meds/warm bedding, roaming truffles = high Tokens) instead of raw Tokens, the separate inner paddock, tuning by hand
- [ ] Tokens + trading robot: sell produce, buy ammo and fence repairs (23–32 h). Robots pass 1 built 2026-11-22 (uncommitted, [ROBOTS.md](technicals/ROBOTS.md)): two service robots at home (placeholder Shop and Upgrades), idle and strolls, E greeting, the Q whistle, reactions, night standby, beeps; no menus yet. Polish above Medium approved by the user
- [ ] Guide drone (18–28 h; the debt bar and billing jokes were cut on 2026-11-29, re-estimate)
- [ ] Fence repair costs Tokens (3–5 h)
- [ ] Upgrade tree (35–55 h; the upgrade bench and the skill tree merged, user 2026-11-29; re-estimate once designed):
  - upgrade data: about 10–15 nodes in a few branches, with unlock rules, paid with Tokens
  - one tree screen at home, which also gives back the HUD elements (crosshair, ammo counter, clock, minimap…)
  - effects through the shared stat-modifier layer (`StatId`, built with the needs)
- [ ] Item collecting and crafting (user, 2026-11-28; 45–70 h). The design waits for approval (proposal artifact, full item scope first); the slice's item list gets cut from it once approved:
  - gathering: scrap piles and wrecks searched like crates, plants and mushrooms to pick; junk and basic materials in the loot tables
  - a workbench at home with tiers: instant recipes (ammo, meds, gun parts, backpacks, armour), dismantling anything into basic materials
  - a cooking spot with tiers: food and drink recipes (refilling Hunger, Thirst and Sanity, plus sleep Sanity recovery; part of closing the playable core loop in the slice)
  - the stash the bench draws from, with limited slots
  - item icons rendered from the models
- [ ] Daily box (user, 2026-11-28; 8–12 h): a free reward box at home each day; what it holds and how it improves are designed first
- [ ] *Stretch:* 1–2 crops (12–17 h), rod fishing (`Proto_Fishing`, 23–35 h)

### Phase 4: Explore (about 115–230 h left)

- [ ] Bridge repair (9–14 h)
- [ ] Points of interest in one corner of the Pine Forest (17–26 h)
- [x] Loot containers and loot tables: searched crates (`LootContainer`), lootable goblin bodies (`LootTable`, 20 at most, gone at dawn), Take all (built with the inventory above). Left: loot tables for crates and points of interest
- [ ] Wandering goblins with caps (6–9 h)
- [ ] 1 region on `WorldMap` (user, 2026-11-29; ~20–35 h): Pine Forest with its own enemy mix, region materials and rare parts (for crafting), points of interest and loot tables. *(Swamps moved back to post-slice Early Access, user 2026-11-29)*
- *(Moved back to post-slice Early Access, user 2026-11-29)* 1–2 region bosses (35–55 h each) and Boss Rings (10–18 h; [IDEAS.md](gdd/IDEAS.md#boss-rings-user-2026-11-28))

### Phase 5: Defend (about 63–105 h left)

- [ ] Thieves steal animals (14–21 h)
- [ ] Raids get harder over the 5 nights, driven by the 3-period Forecast Board (directional waves, diegetic night cues, separate inner paddock); losing a raid has physical farm costs including a ransacked next-morning Daily Box (13–21 h)
- [x] Spear thrower, a second goblin unit (9–14 h). Built 2026-11-11 with an archer as well: stand-off distances, straight throws and lobs over the fence, a wind-up, trails, landing rings and a fly-by whistle ([ARCHITECTURE.md → AI](technicals/ARCHITECTURE.md#ai)). Left: tuning by hand, checking the weapons in the hands up close. Both deleted with the enemy reset (2026-12-09); the ranged code stays
- [ ] Fence upgrades (user, 2026-11-28; 12–25 h): buy the next fence tier with Tokens and crafting materials, its own look per tier (the tiers already exist as data with a console upgrade, [DEFENSE.md](technicals/DEFENSE.md#upgrades-and-new-kinds)); the tier list and costs are designed first
- [ ] Raid HUD (7–9 h)
- [ ] Blood Moon countdown on the forecast board (user, 2026-11-29; 4–8 h): how it shows the days left is designed first
- [ ] Blood Moon on night 5: red sky, multi-flank swarm, one elite leader instead of a full miniboss, full night to dawn (17–29 h)

### Phase 6: Gun animation rework (about 30–50 h left)

This comes before the sound and VFX pass, because impact sounds are timed by markers inside the clips.

- [ ] Clips on every gun (the 11 current guns, user 2026-11-22): equip, idle, fire, reload, empty reload, jam clearing, cycle
  - [x] Trial on the AK47 (2026-11-16): arms, retargeted reload and empty reload, shake for jam clearing
  - [x] The other guns (2026-11-16 to 11-21): reloads retargeted and Reseat / Rack repairs generated for MP5, pistol, M4, SCAR, Glock 17, Desert Eagle (AK-74M shares the AK47's); block-outs animated; sprint poses and grip turns on all 11 ([HANDS.md](technicals/HANDS.md))
  - [ ] Left: Rack repair wrists on M4 / SCAR / Desert Eagle, hand-keyed shotgun reloads, the double barrel's ADS and reload hands, underbarrel grips moving the support hand, the Glock slide, SCAR on the Weapons Test tables
- [ ] Replace the procedural holster, axe swing and hammer knocks with clips (12–17 h)

### Phase 7: Quality pass (144–223 h, to about Mar 3)

- [ ] Shooting leftovers: crosshair polish, damageable targets in the scene (12–17 h; ammo pickups came with the inventory)
- [ ] Shooting to Very High: real gun sounds instead of the `_Placeholder` clips, muzzle and impact VFX, feel passes (15–28 h). First feel pass 2026-11-11 ([WEAPONS.md → Feel pass](technicals/WEAPONS.md#feel-pass)): view punch, shells, shot tails, last-rounds click, surfaces, enemy hit flash, kill and melee feedback, Token burst, low-health warning, sprint view. Not tuned by hand yet
- [ ] Inner zone to Very High: yard, house and farm dressing, lighting, the cozy feel (35–52 h)
- [ ] Goblins easy to read at night; hit reactions (12–17 h)
- [ ] Final HUD style; audio and music pass (21–31 h)
- [ ] Short wake-up intro: the drone and a few lines, not the full tutorial (9–14 h)
- [ ] Performance in a build (17–29 h)
- [ ] Two rounds of outside playtests, with fixes (23–35 h)

**If a phase slips by more than a week, cut rather than add hours.** Cuts in order:

1. Crops and other stretch items
2. ~~A 1.5 × 1.5 km map~~ (no longer needed: the slice keeps `WorldMap`, user 2026-11-22)
3. Polish only 3 guns' animation in the slice (AK-47, pistol, pump), the rest after it; all 11 stay in the game (about 0.5 week)
4. A smaller upgrade tree: 1 branch of 4 nodes, the rest after the slice (about 0.5 week)
5. A shorter intro

## After the vertical slice

Milestones to Early Access (about late June 2027): **Ten days** (save/load polish, Swamps region, first region bosses & Boss Rings, more upgrades, the second enemy type, sanity tuning) → **Thirty days** (eclipse, tutorial, balance, the Steam build) → **Early Access** (Final Zone Unleashed Loadout gauntlet deferred to post-EA-launch updates).

Left out of the slice on purpose:

- Systems: save/load polish (first version built early, 2026-11-10: five slots, morning autosave, pause and main menus, [SAVE.md](technicals/SAVE.md); a settings menu still to come), rescued robots beyond basics.
- Enemies: grudge (angry / calm types) and Threat level.
- World: Swamps, Highlands, region bosses & Boss Rings, eclipse (Final Zone Unleashed Loadout gauntlet post-EA-launch).
- Story: endings, the dog.

## Core feel (prototype milestone, closing)

The mechanics are tested together in `Scenes/Prototypes/WorldMap.unity`; each mechanic is planned to get its own `Proto_*` scene under `Assets/_Game/Scenes/Prototypes/` (see [ARCHITECTURE.md](technicals/ARCHITECTURE.md#prototypes--main-game)). What is built so far:

- [ ] Foundation
  - [ ] Asmdefs (Core / Features / Experimental / Tests) — Core + EditMode tests done
  - [ ] Root `ProjectLifetimeScope` prefab, `GameLifetimeScope` (installers, strict mode), `DevStartConfig` — root prefab + VContainerSettings, MessagePipe, `InputService` done; `GameLifetimeScope` done (strict flag, installs the `SceneInstaller` components on its GameObject and reports installer problems and, when strict, missing installers), with `WorldTimeInstaller`, `EnvironmentInstaller`, `EnemyInstaller` and `RaidInstaller`. Left: `DevStartConfig`
  - [ ] `EntityScope`, `EntityInjector`, `EntityRegistry` + spatial grid, `_Common` Combat / Events / Stats / `IChanceRoll` — `EntityScope`, `Health`/`IDamageable`/`DamageInfo`, `DamageDealt`/`PlayerDied`, `IStatProvider`, `ITargetable` done
  - [ ] HUD — standalone `_Core/UI/Prefabs/HUD.prefab` with its own `HudScope` (canvas 1920×1080, corner regions; placed in the scene, not in the Player prefab), widgets + style assets ([UI.md](technicals/UI.md)); done: health and stamina bars, hotbar, crosshair (with spread ticks), interact prompt, hit feedback, hurt feedback (directional edge flash), QTE, clock, death screen
  - [x] Dev console (backquote key): commands and cheats registered per system (`ConsoleCommands`), Unity logs, on-screen log (`ScreenLog`); editor and dev builds ([CONSOLE.md](technicals/CONSOLE.md), [DEBUG.md](technicals/DEBUG.md)). Later: key binds, live watches
  - [x] PlayMode smoke test — `Tests/PlayMode/WorldMapSmokeTests` (WorldMap scene: injection, enemy system, pick up, fire, reload, no errors; its raid check went with the goblins on 2026-12-09)
- [x] `Proto_Movement` — walk, sprint, crouch, jump, look. Done in `Scenes/Prototypes/WorldMap.unity`: walk, sprint + stamina/exhaustion, jump (coyote, buffer), look, steep-slope slide, fall damage, head bob + landing dip, interact (look cast + HUD prompt, used by pickups), footstep / jump / landing sounds (BroAudio), crouch (toggle; works with sprint, jump, low ceilings, aiming and respawn)
- [ ] `Proto_Shooting` — fire, recoil, hit feedback, reload, gun jammed, (entity defaults: limited/infinite ammo, base stats, gun feel). Done in `Scenes/Prototypes/WorldMap.unity` (shooting range ahead of the table): AK-47 + pistol + MP5 + double-barrel and pump shotguns, fire modes, pellets, pump action, travelling pooled bullets (muzzle or camera origin), damage, impacts + bullet holes, magazine + shared ammo by type (limited or infinite), magazine / per-round reload, jams with auto clear and a QTE repair (clear early), clip-driven reload and repair animations on all five guns (cycle clips on MP5, pistol and both shotguns; AK-47 doesn't cycle), recoil, hip / aim / sprint poses, ammo on the hotbar, gun sounds (BroAudio, placeholder clips), aim zoom, hit marker + hit / kill sounds + damage numbers (through `DamageService` / `DamageDealt`), crosshair dot with spread ticks ([WEAPONS.md](technicals/WEAPONS.md)). Left: crosshair polish, damageable targets in the scene, ammo pickups
- [ ] `Proto_Equipment` — hotbar, switch among guns, melee, fishing rod, axe, farm tools (Previous / Next, number keys); equip / unequip animation, primary / secondary use per item. Done in `Scenes/Prototypes/WorldMap.unity`: 3-slot hotbar (any weapon in any slot; up to 9) with HUD, weapon pickup (E, first free slot) / swap with the held weapon when full / drop (G), keys 1–9 + mouse wheel, timed holster → equip with a temporary procedural animation, five guns (AK-47, pistol, MP5, double-barrel and pump shotguns) + fire axe (melee swings: hold to repeat, sphere-cast hit, knockback), gun animations partly done (clip-driven equip, reload, repair and cycle clips on the guns; holster and melee still procedural). Left: real animations (the rest), fishing rod, tools, use actions
- [ ] `Proto_Enemies` — A* `FollowerEntity`, one archetype as a BD Subtree (Manual mode, ticked by `EnemyManager`), `EnemyBrain` (injected, self-registering in `EnemyRegistry`), attack, health, pooling. **Enemy count (user, 2026-11-09):** a raid has at most 50 raiders alive at once, usually 20–30. This is not a cap on the whole map. Enemies out of sight or far from the player can be hidden (parked or asleep), and non-raid enemies can be hidden during a raid. Done in `Scenes/Prototypes/WorldMap.unity`: `FollowerEntity` movement (`EnemyMover`), the shared Wander BD subtree, Manual trees ticked by `EnemyManager`, `EnemyBrain`, `EnemyRegistry`. Health, knockback, hit reactions and death done (`EnemyStats`, `EnemyBody`; goblins have 100 HP). Goblins hunt their target (`TargetRegistry` / `TargetSelector`: the player for now), close in at most three at a time (`AttackSlots`), swing a sword and hurt (`AttackDamage` 15 through `DamageService`); code spawning and pooling through the generic SpawnSystem (`EnemySpawnCard`, `SpawnService`, `PrefabPool` with warm prewarm, formations, air / water placement, open-world `SpawnArea`s with a first goblin camp by the lake, fish in rivers, pool trimming, per-card caps; [SPAWNING.md](technicals/SPAWNING.md)), enemy sounds (`EnemySoundSet`, central footsteps), raid nights ([RAIDS.md](technicals/RAIDS.md)). 300 already ran in the editor, at a 13.7 ms PlayerLoop median ([SPAWNING.md](technicals/SPAWNING.md)). **The scene exists (2026-12-07):** the Creature Lab (DEBUG.md → Creature Lab): armoury, showcase pedestals, arena, lab commands; since 2026-12-08 in `Scenes/Prototypes/Prototype_Functionalities.unity` (user: Proto_Enemies and WeaponsTest merged, the firing range behind the spawn, for testing guns, enemies and later other interactions together); the Mushroom Forest creatures follow docs/superpowers/plans/2026-12-07-mushroom-forest-enemies.md
- [ ] `Proto_Fishing` — rod: cast, bite, reel, catch into Inventory; gun fishing: shoot jumping fish (weapon on-hit "catch fish"); fish as crowd entities
- [ ] `Proto_Crafting` — workbench, recipe data, materials → ammo (crafting rules are still [TBD] in the GDD; this tests only the interaction)

- [x] Day/night cycle (Core) — world clock (45 s per game hour, master + per-phase speed, jumps, skips, freeze, N / M cheats), time-of-day look (sun / moon, ambient, fog, painted sky + stars and moon phases, grades), reactors (window glow, door light, particles, tints), ambience (dawn chorus, wind, owls), Duckov-style HUD clock. world map only ([DAYNIGHT.md](technicals/DAYNIGHT.md))
- [x] Raid nights (Core) — every night at 20:00 a fixed raid of 18 goblins in three waves from 60–80 m in front of the home base, at most 12 alive; ends Cleared, at Dawn (06:00) or in Defeat; a death during a raid wakes the player at the next 07:00, any other death costs an hour; arrival horn, hurt feedback (edge flash, grunt, flinch), test ammo crate, `cheat.*` / `raid.*` / `enemy.*` commands, `RaidSoak` autopilot run. World map only ([RAIDS.md](technicals/RAIDS.md)). Later: quiet nights, the difficulty ladder and stat scaling, Blood Moon and eclipse, the 3-period forecast schedule, losses on death, closing the fence and fence targeting, crops and animals as targets, spear throwers, raid HUD and morning report, enemy ammo drops
- [x] Fences and gates (Core) — the home fence is 52 breakable segments (about 2 m, too tall to jump) and a double gate, shut by default; E opens / closes the gate, with the hammer (a hotbar item, on the yard table) R repairs a segment and E repairs all of them, damaged segments glow through walls while it's held, free for now; raiders with no path break the weakest of their 5 nearest segments; once a gap opens most go through it while a third (and anyone the gap is far from) break a second one; breach alert, wood sounds and effects; upgrade tiers as data (spiked fence with thorns) ([DEFENSE.md](technicals/DEFENSE.md)). Later: repair costs with currency, own looks for upgrade tiers, damage while away on a raid night, the paddock fence.

## Later (Features — after the core feels good)

- Enemy liveliness backlog (user, 2026-11-01; design each before building): **wounded goblins** limp (slower, hunched walk) or sometimes flee below ~30% health; **group reactions**: nearby goblins flinch or hesitate when one dies, duck at a headshot kill, taunt when the player retreats (Synty Emotes taunts are imported).
- DayNight rules (dusk warning, sleeping with `SkipTo`, night enemies), Weather effects on play (the weather and its rules are built: phases A and B in WEATHER.md), Progression, Persistence (save, death, rewind), Activities, Economy — scope follows the GDD

## Polish levels

How much effort and polish each area gets (user, 2026-10-31). Scale work to the level: don't polish a Low area past working and readable, and ask before raising an area's level.

| Level | Meaning | Done looks like |
| --- | --- | --- |
| **Very High** | The reason to buy the game | Tuned by feel over many passes; custom feedback on every action (sound, VFX, animation, camera); playtested again and again |
| **High** | Used every day in the loop | Complete, clear feedback, polished main paths; store assets adapted to fit; a couple of tuning passes |
| **Medium** | Supports the loop | Works and reads clearly; store assets with light setup; one tuning pass; edge cases handled simply |
| **Low** | Needed but rarely noticed | Works without bugs; defaults and placeholders that read fine; no tuning pass |

| Area | Covers | Level |
| --- | --- | --- |
| Shooting | Guns, recoil, hit feedback, first-person hands, gun audio, muzzle and impact VFX | Very High |
| Inner zone | The yard and meadow (the home side of the river): layout, dressing, house and farm look, the cozy feel | Very High |
| Day/night | Clock, sky, time-of-day looks, the night look | High |
| Enemies & bosses | AI, behaviours, theft, roster and looks, raid spawns, Blood Moon minibosses, the eclipse boss | High |
| Fishing | Rod, gun fishing, fish variety | High |
| Animals | Roaming, drops, the bell, theft, sleep | High |
| Dog | Loki: following, home life, fighting, herding, reactions (user, 2026-11-23) | High |
| Environment | The whole map: terrain, water, vegetation, boundary, atmosphere | High |
| Outer-zone content | Points of interest, loot spots, landmarks, secrets | High |
| Movement & camera | Walk, sprint, jump, look, head bob | High |
| Level balancing | Raid difficulty and schedule tuning, economy numbers, progression pacing | High |
| Tutorial | Wake-up intro, teaching the loop, the bridge repair, the first raid | High |
| Performance | 60 fps at 1080p on an RTX 3060 (here the level means reliability) | High |
| Save/load | Progress across days, never lost (here the level means reliability) | High |
| Crafting | Recipes, workbench | Medium |
| Trading | The trading robot, buy and sell, daily stock, the robots' look and personality | Medium |
| Audio | Everything outside shooting: ambience, music, farm, enemy and UI sounds | Medium |
| VFX | Everything outside shooting: atmosphere, farm, enemy and UI effects | Medium |
| Melee | Axe and fallback weapons | Medium |
| Defense | Fences, barricades, repair | Medium |
| Player upgrades | All player and home growth | Medium |
| Sanity & the Dark | Effects, drain, warnings | Medium |
| Inventory | Hotbar, backpack, carrying | Medium |
| Sleep | Sleeping, time skip, sanity recovery | Medium |
| Crops & plants | Planting, growth, harvest | Medium |
| Daily box | The pick, rarity, the opening moment | Medium |
| Interaction | Pickups, prompts | Medium |
| Looting | Searching, containers, loot tables | Medium |
| HUD | Bars, clock, prompts, the progress bar | Medium |
| Menus | Main and pause menus, settings (FOV, sensitivity, key rebinding, graphics) | Medium |
| Writing | Drone, robots, AI Lord, item names, humor | Medium |
| Swimming | River crossing, drowning | Low |
| Tree chopping | Felling, regrowth | Low |
| Cooking | Food & drink recipes, eating (upgraded user 2026-11-29 to support the 4-meter survival loop) | Medium |
| Deposit | The safe stash | Low |

Not set yet (suggestions until the user decides): weapon roster & mods Medium, survival meters (HP, hunger, stamina) Medium, death, knockout & losses Medium, guide drone Medium, weather Low, Steam features (achievements, cloud saves) Low, accessibility Low, controller / Steam Deck Low, localization Later (English only at launch; the system is built since 2026-11-13 with Vietnamese and French to test it, LOCALIZATION.md; which languages ship is still open).

## Done

- Project setup, URP, store assets imported
