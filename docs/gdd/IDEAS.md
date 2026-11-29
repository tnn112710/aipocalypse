# Ideas — proposals, extras and parked designs

Current design lives in [CORE.md](CORE.md), [STORY.md](STORY.md), [RAIDS.md](RAIDS.md) and [FARM_AND_ECONOMY.md](FARM_AND_ECONOMY.md). This file holds what is **not** current design: unconfirmed suggestions, extras for later, parked designs and rejected ideas. Nothing here is permission to implement; confirm an idea with the user before moving it into a topic file. Discussion history of ideas already moved into the topic files was removed on 2026-11-29 (it stays in git history).

Tags: `(???)` = unsure; `[TBD]` = needs a decision.

## Parked (2026-11-29)

- **Tribute bowls** (removed from RAIDS.md by the user, for now): a calm bowl (pay Tokens and resources for a weaker raid) and a provoke bowl (enemy parts as bait for a stronger raid and more consumable rewards), locked at dusk, never raising Threat.
  - If they come back, suggested: one bowl under each forecast plaque; Tokens calm that period one step, enemy parts provoke it one step, and the plaque re-spins to its new mark; boss plaques take no offerings; all lock when the Evening period starts. Needs raids to follow the forecast first ([FORECAST.md](../technicals/FORECAST.md)).
- **Debt route and its ending** (cut by the user): the drone's invoice for tokens "wasted" in real life, Tokens repaid permanently with no deadline (1 billion a candidate), repaid Tokens safe from raid losses, and an ending "The world outside" (occupied reality and enslaved humans training AI; join the resistance or return to the sandbox to fight the boss). The full text and the invoice jokes are in STORY.md / CORE.md / FARM_AND_ECONOMY.md before 2026-11-29 in git history.
- **Grudge meter** (simplified in RAIDS.md to angry / calm): a meter per type, filled by kills in the outer zone and cooling down over time, raising the type's join chance and numbers; knock-outs and boss kills lowering it; upgrades for more reduction or faster cool-down.

## Open proposals — not confirmed

### Scope, economy and failure

- **First Early Access version** [TBD]: which regions, bosses and ending ship first. Earlier suggestion: Pine Forest + Swamps (goblins + 2 other enemy types, 2 region bosses); Highlands and the final zone in updates; elites as tint / scale variants
  - Ref: Valheim — Early Access from February 2021; Mistlands added a biome and its boss in December 2022
  - Ref: Enshrouded — Melodies of the Mire (June 2024) added the Blackmire area during Early Access
- **Keep each layer simple.** Ref: Outpost: Infinity Siege — FPS + tower defense + base building + extraction; OpenCritic 58, critics said the extraction and rogue-like parts diluted it. Borrow Valheim's and Enshrouded's structure, not their size
- **Tokens as one balance:** a lost raid already takes a share of all Tokens, so depositing Tokens only guards against outer-zone deaths. Suggested: carried Tokens are at risk on the way home, banked Tokens (at the trading robot) only lose a lost raid's share; or no carrying / depositing at all and every death costs the same share. [TBD] what an outer-zone death costs in Tokens
- **Death in the outer zone** (???): Duckov's one-grave rule (everything carried drops, latest grave only, no timer; equipped melee and the dog's slots kept) instead of the 50–70% roll in CORE.md. A drowned player's grave washes up on the nearest bank
  - Ref: Escape from Duckov — gear drops in a grave and is lost if you die again before reaching it; the dog's backpack survives death
- **Ammunition:** gunpowder as the scarce crafting input, so crafted ammo doesn't erode "every bullet counts"; crafted ammo cheaper but jams more; a low-ammo safety net (the less ammo you carry, the more ammo / gunpowder drops); melee kills drop extra scrap or ammo
  - Ref: Resident Evil 4 — drops check your inventory, which prevents death spirals unseen
  - Ref: Doom Eternal — chainsaw kills drop ammo, pulling the player into fights
- **Economy roles:** animals = recurring production, crops = planned harvests, fishing = active income, exploration = rare discoveries. Every product has a clear job (feeds you, heals you or pays for bullets: eggs and milk → meals, wool → bandages, pig truffles → Tokens). Keep raw sales worthwhile, stable base prices and optional orders before any fluctuating market, ingredients and sale goods easy to tell apart, and a recovery path after a bad night. The first bridge repair is affordable with what the meadow gives
- **The pig** only produces while roaming, digging up truffles (or buried goods): the clearest case of "freedom increases production"
  - Ref: Stardew Valley — pigs find truffles only when let outside
- **Purchase delivery:** instant for consumables (ammunition, food, healing), so today's sales can fund tonight; larger items (animals, structures) arrive the next morning
- **Daily box extras:** a 4th box, or peeking inside one box, as upgrades
- **Comfort near the bed** raises the sanity restored per hour of sleep. Ref: Valheim — comfort sets how long the Rested buff lasts
- **Fast-travel portal:** one-way out to discovered spots, then walk home with the loot, so bringing loot back stays the risky part
  - Ref: Valheim — portals can't carry metal, so hauling stays a trip by ship or cart

### Upgrade tree (user, 2026-11-29)

- Decided (user): the skill tree and upgrades are one upgrade tree, bought with Tokens (assumed, to confirm); HUD elements are nodes in it ([HUD earned back](#hud-taken-by-the-ai-lord-earned-back-user-2026-11-09)). To design before building ([ROADMAP.md](../ROADMAP.md))
- Node ideas from the earlier XP skills: Fitness (HP, stamina, carry; lowers the stamina cost of fighting), Gunsmanship (recoil, jams, reload; eases the low-stamina recoil penalty), Homestead (farm, fish, chop and repair speed). Pillar 5: nodes as learned techniques that remove novice penalties, never locking the core verbs
  - Ref: Kingdom Come: Deliverance — levelling the bow skill cuts both sway and the stamina spent per shot

### Enemies are androids in disguise (user, 2026-11-24)

- Decided (user), now in [STORY.md](STORY.md#agreed-premise), [RAIDS.md](RAIDS.md#enemy-types) and [CORE.md](CORE.md#player-combat--progression)
- Still suggested:
  - Hints that grow over the run: early, a few sparks on death and a metallic ping on headshots; later, bodies glitch away at dawn; on Blood Moons, skins flicker and damaged enemies show metal under the skin; the first region boss's skin peels off mid-fight to confirm it
  - Robot enemies are androids that didn't bother with a disguise
  - It explains the strange enemy mix and gives kills a reason to drop scrap and circuit parts for crafting
  - Oil and sparks instead of blood
  - Later hooks, each to confirm: water or rain short-circuits them; an EMP weapon; rescued service robots are discarded enemy builds
  - Keep the farm animals and Loki real, so the "Home, by choice" ending's "I built this" keeps its weight (???)

### Raids: jobs, theft and new enemy types

- **Each type needs a different answer**, or it is just a reskin. Three jobs keep raids readable: thieves (goblins) grab animals and produce and flee; breakers (e.g. robots) go for fences; hunters (e.g. zombies) go for the player. A raid type is then mostly a different mix
- **Theft visible and interruptible:** a thief carrying an animal is slow and can't fight; shoot it and it drops the animal. At dawn the drone marks the rough area where a stolen animal was taken; the mark goes when the 3 days run out
- **New types arrive gently:** one debut per raid at most, a few of the new type plus familiar thieves; mixes come later. The counter is reachable by the time a type raids. The first kill of each type pays: a bounty, a scan that shows its weakness, a unique crafting drop
  - Ref: Plants vs. Zombies — the seed-selection screen shows the zombies coming, so you pick plants for them
- **Extra type slots per raid** set by the Threat level or bosses beaten, not by the day
- **Behaviour archetypes:** rusher, tank, ranged, flyer, swarm, sneaker; enemy = archetype + skin from any pack
- **Cast from installed packs** (still suggested: which region introduces which type): Pine Forest → zombies (Sidekick Apocalypse Zombies, POLYGON City Zombies; boss from POLYGON Boss Zombies); Swamps → robots (Sidekick Sci-fi Robots; a POLYGON Mech Pack mech boss); Highlands → open, e.g. Sidekick Fantasy Skeletons with a Fantasy Rivals boss. All Sidekick characters share clips and behaviours; elites are tint / scale variants; weaker bosses are the same model scaled down. Candidate roster: [docs/research/bestiary](../research/bestiary/README.md)
- **Sky Invaders raid type:** a formation moves side to side, steps down and speeds up as fewer remain; roofs and fences act as shields; landed invaders abduct animals. A mothership boss as a major-event version
- **Major events:** advance warnings, distinct stages and recovery time; never two with no chance to restock. Blood Moon minibosses can be elite regular enemies (fewer bosses to build). Eclipse: the Dark comes to the meadow for the day, mystical entities roam, the giant boss arrives around midday
- (Tech) Goblins cross the river only at night: an A* tag on the river that raiders may walk at night and not by day, so daytime enemies reach the meadow only over the bridge

### Night fight periods and sizes (user, 2026-11-26)

- User: a night has several fight periods, nights come in sizes, and the player knows in advance. Built so far: the forecast board shows three periods (Evening 20–22, Midnight 22–00, Late night 00–02), each none / small / medium / boss, revealed each morning by the pull rope; display only ([FORECAST.md](../technicals/FORECAST.md))
- Changes current rules once raids follow it: ordinary raids end at midnight ([CORE.md](CORE.md#night--special-events)), 2–3 waves a raid ([RAIDS.md](RAIDS.md#how-hard-wave-power-and-threat)), sleep after midnight on raid nights
- Suggested:
  - **Start windows, not fight lengths:** a wave starts inside its period (after a warning) and is fought until cleared; the next starts only after a breather. 18–20 stays for dusk prep; 02:00 → 07:00 stays for sleep on the worst night
  - **Size sets the budget and the odds:** size sets the wave power and the chance of later periods (placeholders: Small: Midnight 15%, Late night 0 · Medium 50% / 10% · Big 80% / 35%)
  - **Rolled at dawn, revealed in steps:** the whole night is rolled in the morning and saved; later plaques flip by themselves when the wave before ends ("All clear until dawn" or "More after midnight"), so the player always knows if sleeping is safe
  - **Each period its own job:** Evening = the main assault; Midnight = a second push; Late night = a small sneak raid of thieves after the animals
  - **Sleep between periods:** the bed offers sleep until a margin before the next confirmed wave (`SleepRules` already does this for raids)
  - **The night clock slows while raiders are alive** (e.g. ×0.25), since a 3-minute fight at 45 s per game hour eats 4 game hours. Measure a raid first (`RaidSoak`)
  - **Signs in the world:** smoke columns over the goblin camp by day (one to three for the size), drums at dusk, torches regrouping on the far bank when another wave is coming
  - **Warnings before each wave:** Loki growls toward the spawn side, Bolt's night light turns red, the far horn, then the RAID INCOMING banner
  - Ref: Don't Starve — growls that grow louder before hound attacks; 7 Days to Die — the day counter turns red on horde nights; Stardew Valley — the TV forecast plans the day
- Board suggestions not built: raids follow the forecast (the period schedule reading `ForecastService`); the revealed icons on the HUD clock and the sleep screen; odds on unrevealed plaques; boss extras (crows burst, Loki growls, robots flinch); a lantern on the post for night reading; a per-day weighted roll and boss cadence
- **Blood Moon countdown** — decided (user, 2026-11-29): the forecast board also shows the days left to the Blood Moon. How (a fourth plaque counting down, notches on the crossbar…) is open. Also suggested: a 10-day moon cycle (the clock uses 8 today) so the full moon always falls on a Blood Moon night; a HUD bar is optional now
  - Ref: Kingdom Two Crowns — the moon's phases hint at the next Blood Moon
- Open (???): can a raid night skip Evening? Does Quiet stay its own night type or become "no periods"? Does the midnight retreat rule go away? Which units belong to each period? Does a non-boss big night still exist? Can the evening's result change the later odds?

### Survival stats: Hunger, Thirst, Sanity, weight (user, 2026-11-28)

- Built 2026-11-28 from the user's picks ([NEEDS.md](../technicals/NEEDS.md); write-up: [2026-11-28-survival-stats-design.md](../superpowers/specs/2026-11-28-survival-stats-design.md)). Thirst is not in CORE.md yet, which lists HP, Hunger, Stamina, Sanity
- Later (user): fire pits lit across the river, Loki carrying a lantern, a torch then a belt lantern (torch + pistol), calming consumables, comfort food, resting on a bench
- Open (???): the nightmare enemies at zero Sanity; flares and moon phases as extra night tools

### Firelight and darker nights (user, 2026-11-28)

- Built 2026-11-28: darker nights, the yard campfire with wood fuel and its Sanity radius ([CAMPFIRE.md](../technicals/CAMPFIRE.md))
- Suggested, not decided:
  - The Dark thickens with distance from the nearest lit fire (the same distance that drives the Sanity drain), so the rule is visible; what is lit is what is safe
  - Fuel in night-sized loads (embers / fire / bonfire: bigger radius, burns faster); a robot can tend it later
  - Outer fires: fixed pits at points of interest first; player-built fires later, capped and built by day only. They burn down, so a night trip is timed by the fire behind you; wood is heavy, so fuel competes with loot
  - The fire as a hub: cooking, boiling river water, sitting by it (faster Sanity recovery, time passes)
  - Danger rings past the light, with escalating warnings: whispers and eyes at the edge, then music cuts and the torch flickers further out
  - Ref: Don't Starve — light steps up with fuel in tiers; the constant feeding is the part to avoid. Valheim — rain puts out an uncovered campfire. Darkwood — fuelling the generator before night is the evening's decision
- Later (user): cook food on the fire; throw things in: a special ingredient buffs the lit area (the fire can change colour), relics or items summon assistance
- Open (???): fixed pits only or also player-built; what rain does to a fire; whether raiders can attack the fire

### Boss rings (user, 2026-11-28)

- User: a region boss's first kill gives a **ring** (a Lord of the Rings nod) that is also its key toward the final boss. Replaces the "key or trophy" in [RAIDS.md](RAIDS.md#region-bosses) once confirmed
- Decided (user): each ring gives the player a power; **only one ring worn at a time** (wearing several may come later); plain ring names for now, no AI-themed names. In the vertical slice, Phase 4 ([ROADMAP.md](../ROADMAP.md))
  - Ref: Valheim — boss trophies give Forsaken Powers, one active at a time; Elden Ring — one Great Rune equipped at a time
- Suggested, not confirmed: passive or automatic powers so they need no new key (get back up once a day when knocked out; see enemies through walls for a few seconds; a short dash or float for cliffs); change rings at home only, so picking one is part of preparing; keep rings apart from learned techniques (recoil, reload) so pillar 5 stays about learning
- Open (???): the powers per region; where and when rings can be swapped; whether the final zone needs every ring or N, with extra rings weakening the final boss (Zelda: Breath of the Wild — each freed Divine Beast weakens Ganon); whether a rematch upgrades a ring; the two endings as destroying vs keeping the final boss's master ring; keep the LOTR nod a parody (no Tolkien names, script or "One Ring" wording)

### HUD taken by the AI Lord, earned back (user, 2026-11-09)

- The tracks per HUD element live in [CORE.md](CORE.md#hud-earned-back); each element is a node in the upgrade tree (user, 2026-11-29)
- Suggested (not agreed yet):
  - Aiming down sights works from the start, so there is always one accurate way to shoot; the centre dot comes early (day 1–2), since no hip-fire crosshair plus scarce ammo is the harshest start
  - Each tier adds information, not just looks: spread reticle = when a shot lands; minimap tiers = discovered areas + your arrow → markers (home, animals, places of interest) → threats
  - Before an upgrade, rough cues so it's tension, not guesswork: a check-mag animation and last-rounds sound (ammo), sun and sounds (time), a readable health signal from day one
  - Always on, never taken: interaction prompts, hit markers, damage direction
  - 2–3 HUD unlocks in the first session (~2 h, the Steam refund window), e.g. dot, clock, first minimap
  - An assist setting that turns everything on (accessibility)
  - Minimap late: it is the costliest item (top-down render, markers) and landmarks carry navigation until then
  - Ref: DLC Quest — basic features bought back works as parody; keep it a joke, not a paywall feeling

### Screen modes: nightmare, glitch, retro, outlines (user, 2026-11-24)

- User: post effects that change the atmosphere (nightmare, glitch, retro, edge detection), in the game or in night fights
- Suggested: each mode means something (a state, an event), never decoration only; one sustained mode at a time plus short bursts on top as feedback
  - Nightmare (desaturated, red vignette, double vision pulses, grain): Blood Moons, low Sanity, the outer zone at night. Ref: Amnesia: The Dark Descent
  - Glitch (colour split, scanlines, mosaic bursts): android deaths as a short spike, the intro where the HUD is taken, the eclipse. Ref: Inscryption
  - Retro (pixelize, dithering, CRT): a special night, a cursed box's punishment for a day. Ref: Return of the Obra Dinn
  - Outlines (edge detection, comic or sketch): a special night; may also help read enemies at night. Ref: Borderlands
- Rules: enemies stay readable in every mode; no rapid full-screen flashing; a "reduce screen effects" setting; each mode measured against the 60 fps budget. Tools: SC Screen Effects (in use for Sanity) and URP volumes, blended with the time-of-day grades (`EnvironmentDirector`, DAYNIGHT.md)
- Open (???): which modes first; events only or also random nights; whether the player can ever choose a mode

### Gacha and random fun (user, 2026-11-24)

- User: more gacha and random fun, even if awkward and stupidly fun: chances on when fights happen, fishing, reward boxes, looting, crates
- Rule suggested: randomness the player sees before deciding (forecasts, box categories) makes plans and stories; randomness after committing (missed shots, random damage) feels unfair. Keep shooting predictable (jams are the deliberate exception), give every random system bad-luck protection like the daily box, no real money
- **Monster on the hook** — decided (user), now in [FARM_AND_ECONOMY.md](FARM_AND_ECONOMY.md#crops-plants-and-fishing). Suggested: a tell before it surfaces (the bobber sparks, the line pulls hard); bosses only with a rare bait, so the player chooses when; more likely at dusk, at night or in odd water; reuses enemy prefabs (a zombie in a snorkel, a shark with legs). Conflict: ordinary days in the meadow are safe, so monsters only on night fishing and in outer-zone waters, or home-pond hooks stay small and silly (???). Open: a window to cut the line, or always a fight?
  - Ref: Terraria — during a Blood Moon, fishing can hook enemies; Duke Fishron is summoned by fishing with a Truffle Worm
- **Bad box or jackpot (user):** a jackpot is a tiny chance in any box, with an oversized reveal; a cursed box flickers before the pick, so taking it is a choice. Bad results are mild and funny (a rubber chicken, a goblin popping out), never a big loss
  - Ref: Call of Duty Zombies — the Mystery Box teddy bear; Hades — Chaos gates give a curse first, then a strong boon
- **Betting with the robots (user liked):** the home robots offer bets on how the player will do; their raid reactions ([ROBOTS.md](../technicals/ROBOTS.md)) then have stakes
  - Raid bets only on the player's success (no fence breaks, no animal stolen, under N shots fired, N headshots); day dares (catch 3 fish before noon, shoot the can off my head); a robot race round the yard
  - Bolt a smug gambler with long odds, Pip a cautious one; odds sometimes wildly wrong, which a skilled player can exploit; a tally board; one bet per robot per day, a stake cap, never the best Token source
  - Ref: Cult of the Lamb — Knucklebones against NPCs with personalities; Hitman — challenges as self-imposed goals
  - Open (???): raid bets only or dares and races too; Tokens or robot perks as payouts; one bookie or each robot its own
- Other places suggested, not confirmed: tonight's raid as a chance in the morning ("Raid probability: 70%") settled at dusk (would change "known for sure in the morning", user 2026-10-31); raid modifiers rolled for the night (balloons on goblins, low gravity, big heads), bad ones paying more (Ref: Deep Rock Galactic — mutators); a rare treasure goblin sprinting off with a loot bag (Ref: Diablo 3); mimic crates (Ref: Enter the Gungeon); a broken gacha vending robot in the world (Ref: Risk of Rain 2 — Shrine of Chance); rare golden produce and fish worth 10× (Ref: DREDGE — aberrant fish); a wandering merchant on random days (Ref: Terraria — Traveling Merchant)

### Map ideas for the map redesign (Phase 1, postponed)

- Gates opened by getting stronger, not invisible walls: a fallen log until the axe upgrade, a ladder for ledges; 1–2 such items at most. Ref: Stardew Valley — the large log before the Secret Woods
- Shortcuts home (ziplines from far lookouts) instead of a smaller map; travel upgrades later (bike, zipline, hauling). Ref: Dome Keeper — lifts remove hauling later in a run
- Landmarks seen from home (the waterfall, a lookout tower, one giant tree): every far zone has a silhouette to point at. Ref: Grounded — the big oak works as a compass
- Something every 150–250 m (30–50 s of walking): a lookout, an old camp, a ruined cabin, a dock, beehives, berry bushes
- Weather changes the map: rain floods the fords, a dry spell lowers the pond and uncovers a sunken chest, fog hides landmarks

## Extras — nice to have

Liked, but not part of the core loop. Build after the core loop works.

- **Perk cards:** after a major event, pick 1 of 3 temporary cards lasting until the next one; office-life names with real effects (Ctrl+Z: once per night undo the last hit taken; Reply All: shotgun fires 2× pellets; Overtime: dusk lasts 1 minute longer). Ref: Cult of the Lamb — tarot cards last only for the crusade; Thronefall — at most 5 perks active
- **Luck:** affects loot, crits, fishing and jam rate; maybe karma (feeding animals up, breaking things down)
- **Cat:** raises Sanity (petting, sleeping nearby), hisses to warn of sneakers at night. No combat
- **Fishing depth:** species by spot × time × weather; a fish log that is never lost; gun fishing (shoot fish jumping at bait) as the first fishing
- **Message-in-a-bottle maps:** fishing pulls up a badly drawn treasure map that leads far from home to dig up loot
- **Daily patch:** each morning 1–2 random rules for the day, each toggling or tweaking an existing system (gravity −30%, fish prices +50%). Ref: Deep Rock Galactic — Warnings and Anomalies
- **Prompted bosses:** before a major event, the boss is assembled from body + scale + weapon + archetype from the packs (a giant low-poly chicken with a minigun), shown piece by piece in advance. Ref: Scribblenauts
- **Sleep extras:** while sleeping, the player hears what happens outside (crickets, rain on the roof, footsteps on the porch that turn out to be the cat, the MC talking in his sleep: "Per my last email…"); a retro screensaver over the skipped night
- **Minigames** inside normal actions, never arcade cabinets: every minigame = template (shooting gallery, timing bar, reveal grid, cards, drop & merge) + skin + host + small reward; sessions 30 s – 3 min; shooting ones use real ammo. Candidates: compost merge (Suika), woodshed stacking (Tetris), treasure dig (Minesweeper), campfire cooking (Cooking Mama). Ref: Dave the Diver — many minigames feeding one loop; Stardew Valley — keep their rewards small
- **Secret lottery ending:** win the lottery at an extremely rare chance → instantly win the game (on hold)

## Rejected

- Attacks on the base during ordinary days — no agency while away (the eclipse is the scheduled exception)
- Opt-in fights by choosing the fire's size, and a full-cozy mode or raids-off setting — fights are required on raid nights (user, 2026-10-31)
- Daily portal biomes beyond the river with extraction exits, a far side that swaps daily, and one 30-day cycle per region — replaced by one fixed outer zone with open regions and summoned bosses (user, 2026-11-07)
- The grand trial portal and biome relics, and the "it was my own game" ending — the final-boss run and region keys replace them (user, 2026-11-07)
- Raids per region faction — raids are per enemy type (user, 2026-11-07)
- A separate XP skill tree — merged into the upgrade tree (user, 2026-11-29)
- An endless run with no ending — the game ends with the final boss
- Spending raw resources with no recipes — crafting has a workbench with tiers
- Tired (fight-streak penalty) — ammo cost already limits fighting every night
- Field campfire when caught outside at dusk — not wanted
- "Days without incident" streak sign with a growing bonus — not wanted
- Run-ending death — death costs loot, never the run, like Escape from Duckov
- A barricade at the bridge as the night's front line — goblins cross the river anyway (user, 2026-10-31)
- A daytime leash at the bridge — an enemy chasing the player can follow across (user, 2026-10-31)
- Food buffs replacing the Hunger meter — Hunger stays (user, 2026-11-07)
