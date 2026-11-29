# Raids

Who raids the farm, how hard, and how that grows. Agreed 2026-11-07. [CORE.md](CORE.md) owns the night schedule (raid or quiet night, Blood Moon, eclipse) and the failure rules; this file owns what a raid contains. Numbers are placeholders to tune unless stated otherwise. Unconfirmed suggestions are listed under [Proposals](#proposals--not-confirmed).

## Summary

- Raids hit the farm wherever the player is. Raiders go for the farm and its resources, not the player, unless the player comes close.
- Goblins raid from the start, easy at first, and grow slowly with the days.
- Other enemy types (zombies, robots…) raid only after the player has fought them: **grudge** decides *who* can come.
- A **Threat level** that follows the player's results decides *how hard* raids are, not the day.
- Beating a region boss calms its enemy type and wakes the type of the next region's boss; once killed, bosses return as weaker versions on Blood Moons and eclipses.

## First raid

- Night 1 is quiet. The first raid, a few easy goblins, comes on night 2. The player usually wins it.
- **Prototype:** the first raid stays on night 1 for testing.

## Enemy types

- **All enemies are androids in disguise**, built by the AI Lord ([STORY.md](STORY.md#agreed-premise)); some show electric sparks when killed.
- Raids are triggered **per enemy type**, a kind of enemy such as goblins, zombies or robots, not per region faction, so the asset budget sets how many there are. Goblins may be swapped for another enemy later.
- **Units:** each type has a few units (e.g. thieves, fence-breakers, fighters, shooters) and elite variants.
- **Not tied to a region:** one type turns up in several regions, in different mixes ([CORE.md](CORE.md#day-dusk-and-exploration)).
- Goblins are in every raid; their share grows slowly with the days, so nights get harder even for a player who rarely fights in the outer zone.
- **Registering:** hitting an enemy, or being chased by one, registers its type as a possible raider (no kill needed). From then on any of its units can raid.
- **Arrival:** each type announces itself with its own atmospheric arrival cue and sound when it reaches the farm, plus a subtle warning from the drone.

## Grudge

- No meter (user, 2026-11-29). An enemy type other than goblins is either **angry** (it can raid) or **calm** (it can't).
- A type turns angry when the player fights it (see Registering above).
- Killing its region boss calms it; fighting it again makes it angry again.
- Grudge decides only who can come; the Threat level decides how hard. It never changes how often raids happen: the schedule in CORE decides raid nights.
- A meter per type (gain from kills, cool-down, more of the angriest type) can come back later if raids feel samey.

## Who comes on a raid night

- Goblins always come.
- Each angry type has the same chance to join (one value to tune). Calm types don't come (see [Region bosses](#region-bosses)).
- **Ordinary raids:** at most 1 extra type early in the game and 2 later, so too many kinds never raid at once.
- **Blood Moons:** the limit is lifted and every registered type comes. Difficulty rises gradually from one Blood Moon to the next, never all at once.
- **Weaker bosses:** once a region boss has been killed, a weaker version of it appears on Blood Moons and eclipse days, never on ordinary nights.

## At the farm

- Every raid, Blood Moon and eclipse happens at the farm, wherever the player is.
- **Directional waves:** early raids approach from 1 telegraphed flank (horn, distant torches/eyes, Loki growling toward that side), scaling to multiple flanks on high Threat or Blood Moons.
- **Diegetic night readability:** without a minimap, night defense stays readable through glowing raider eyes, loud 3D audio cues (splintering fences, panicked animals), Bolt flashing a spotlight toward breaches, Loki barking and intercepting thieves, craftable fence-post lanterns, and a **separate inner paddock** behind the outer yard fence.
- **Raiders target the farm, not the player:** animals, produce, crops, fences and defenses. Deposited items and Tokens stay safe.
- **Noticing the player:** an enemy turns on the player only within its spotting range, which differs per unit.
  - A hit always makes an enemy notice the player, and a spotted enemy alerts the ones near it.
  - A clear cue, sound and visual, shows when an enemy turns on the player.
  - Enemies go back to the farm when the player gets away.
  - Each unit reacts its own way: thieves flee with their loot, breakers keep breaking, fighters turn on the player.
- **Away or late:** the longer the farm is unguarded, the more the raiders sabotage and sack it. A player who gets home late can still fight the rest of the raid.
- **Alerts:** while the player is away, the drone reports the raid as it goes ("Raid started", "Fence down", "They're in the paddock"), so racing home is a choice, not a surprise in the morning.
- **Out at night:** the regions are more dangerous after dark, which also pushes the player home before a raid. At night, outer-zone enemies use the elite markers (see [Enemy toughness](#enemy-toughness)); dedicated night enemies and predators come later.

## How hard: wave power and Threat

- Every raid gets a **wave power** budget, filled with enemies. Each unit has a power cost; elites and weaker bosses cost more.
- The budget comes from the **Threat level**.
- **Threat** rises after each won raid and falls after a lost one; how far one result moves it is capped. A skilled player reaches high Threat around day 30, a struggling one around day 60–80.
  - **Floor:** rises slowly with the days, so a struggling player still moves forward.
  - **Ceiling:** set by the region bosses beaten, so a skilled player can't outrun the content.
  - Never scaled by the player's gear, so upgrades always feel like upgrades.
  - **Won or lost:** a raid is won when the player is home and still standing at its end, and lost when they're knocked out or not home. Only a knock-out lowers Threat; being away doesn't, so staying out can't be used to lower difficulty.
  - **Running away doesn't work:** leaving or staying away leaves the farm unguarded for maximum fence/structure damage, stolen animals and produce, and a **ransacked next-morning Daily Box** ([Losing a raid](#losing-a-raid)), so staying away never costs less than fighting. Chasing a thief across the river is fine as long as the player is home when the raid ends.
- Threat is shown cleanly in the interface without heavy corporate jokes, matching the grounded tone. Higher Threat gives better loot and a better daily box.
- **Rhythm:** a sawtooth on top of Threat. Raids build up through each 10-day block, peak at the Blood Moon, then drop; the next block starts a little higher than the last.
- Nights follow the **3-period Forecast Board** (`Evening 20:00–22:00`, `Midnight 22:00–00:00`, `Late night 00:00–02:00`, each `none / small / medium / boss`; all three empty = quiet night). Waves inside a scheduled period are fought until cleared (no midnight retreat), and empty periods allow naps; Blood Moons and eclipses run 4–5 waves through the full event.

### Enemy toughness

- **HP is fixed per unit** and never grows with time, so "every bullet counts" stays readable and gun tiers feel like real upgrades.
- Raids get harder through more enemies, harder mixes and **elite variants**: visibly marked (aura, armor or color), with more HP and damage and a higher power cost. Higher Threat and Blood Moons make elites more common.
- **Special occasions** use the same visible markers, e.g. enraged enemies on Blood Moons or armored units on eclipses.
- **Bosses are the exception:** repeat summons scale their HP.

## Losing a raid

- **Lost when** the player is knocked out, or not home when the raid ends.
- **Deposited Tokens & items remain 100% safe:** there is no vault Token tax.
- **Physical farm losses:** raiders smash fences and structures, steal animals (including penned ones if the inner paddock is breached) and uncollected produce/crops, and **ransack the next morning's Daily Box** (no free morning box tomorrow) ([CORE.md](CORE.md#resources--failure)). A knocked-out player also drops part of carried items/Tokens.
- **Knocked out:** also lowers Threat. Being away doesn't.

## Region bosses

- Each region has a boss, and each boss belongs to one enemy type (e.g. a zombie boss, a robot mech). The player summons the boss to fight it.
- **First kill:** a **Boss Ring** (1 active at a time swapped at home, granting a rule-bending power and counting as a key toward the final zone), plus Tokens and materials.
- **Later kills:** Tokens and materials only; the boss gets harder each time.
- **Every kill calms its type:** it stops joining ordinary raids until the player fights it again. The type of the next region's boss takes notice and is registered, so ordinary raids follow the player's progress; Blood Moons still bring every registered type. Like Valheim, where each boss's own raid ends when the boss dies.
- After the first kill, its weaker version raids on Blood Moons and eclipse days (see above).

## Anti-grinding

- Progress only comes from exploring and bosses. Kills and raids pay ammunition, scrap and Tokens; next-tier materials, rescued robots, trophies and keys don't drop from raids.
- Cleared camps stay cleared for some days, and wandering enemies per area are capped, so grinding one spot runs dry.
- Grinding stays allowed as the safe, slow choice; exploring is the risky, fast one.

## Balancing and monitoring

- A dev overlay and one log line per raid: budget, points spent, enemy types and units, waves, damage taken, animals lost, ammunition used, result.
- A sheet of the budget curve (Threat floor and ceiling, sawtooth) for days 1–60, to check a whole run before playtests.

## Proposals — not confirmed

- The raid is rolled at dawn and the morning forecast names the enemy types coming; a type's first raid shows as a "?" silhouette.
- At most one type's first raid per night; a type that came last raid rolls at half chance.
- The types coming share one budget, so a second type adds variety rather than doubling the raid.
- Each type has its own raid job, so the forecast changes preparation: goblins steal; zombies come in numbers and break fences; robots are few, armored and ranged, with the longest spotting range.
- A starting difficulty choice (Relaxed / Normal / Hard) that sets how fast Threat climbs.

## Open

| Area | Needed decision |
| --- | --- |
| Balance | Target win rates for ordinary raids and Blood Moons; each unit's power cost; Threat steps; the chance an angry type joins; a shots-to-kill table (each unit and elite × each gun tier) |
| Enemy types | Which types beyond goblins (zombies and robots wanted), their units, and which regions each turns up in |
| Blood Moon miniboss | Who leads Blood Moons before any region boss is beaten; decided later |
| Eclipse | Which enemy types and how much power, alongside its giant boss |
| Bosses | Each boss's identity and enemy type, Boss Ring powers, summoning, rewards and difficulty steps |
| Final zone | Its one boss is the ultimate AI boss, fought as an Unleashed Loadout gauntlet ([CORE.md](CORE.md#day-dusk-and-exploration)) in post-EA-launch updates. What the zone looks like and overcharge drops: revisit after the rest |

## References

| Game | Reference purpose |
| --- | --- |
| Valheim | Raid types unlocked by progression, each boss kill ending its own raid; raids announced by a line; running away doesn't end a raid; boss trophies as keys; visible star levels for tougher creatures |
| The Forest / Sons of the Forest | Enemies the player fights bringing raids to the base |
| Risk of Rain 2 | A director that spends a growing budget on monsters |
| Left 4 Dead | Tension that builds, peaks and relaxes |
| Resident Evil 4 | Difficulty that follows player performance |
| Dome Keeper | Digging a little deeper or getting back before the attack on the base |
