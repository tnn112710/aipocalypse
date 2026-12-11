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

- **Scope, economy and failure decisions moved to CORE / FARM_AND_ECONOMY (2026-11-29):** deposited Tokens and items are 100% safe; outer-zone death uses the full hardcore Duckov one-grave rule (100% of carried items including equipped guns and Tokens drop, latest grave only, no timer, drowned graves wash ashore; equipped melee and Loki's pack stay safe); animal produce roles (milk = Thirst/Hunger, eggs = Hunger, wool = meds/warm bedding, roaming-only pig truffles = high Tokens/gourmet).
- **First Early Access version** [TBD]: which regions, bosses and ending ship first. Earlier suggestion: Pine Forest + Swamps (goblins + 2 other enemy types, 2 region bosses); Highlands and the final zone in updates; elites as tint / scale variants
  - Ref: Valheim — Early Access from February 2021; Mistlands added a biome and its boss in December 2022
  - Ref: Enshrouded — Melodies of the Mire (June 2024) added the Blackmire area during Early Access
- **Keep each layer simple.** Ref: Outpost: Infinity Siege — FPS + tower defense + base building + extraction; OpenCritic 58, critics said the extraction and rogue-like parts diluted it. Borrow Valheim's and Enshrouded's structure, not their size
- **Ammunition:** gunpowder as the scarce crafting input, so crafted ammo doesn't erode "every bullet counts"; crafted ammo cheaper but jams more; a low-ammo safety net (the less ammo you carry, the more ammo / gunpowder drops); melee kills drop extra scrap or ammo
  - Ref: Resident Evil 4 — drops check your inventory, which prevents death spirals unseen
  - Ref: Doom Eternal — chainsaw kills drop ammo, pulling the player into fights
- **Economy balance notes (open):** keep raw sales worthwhile, stable base prices and optional orders before any fluctuating market, ingredients and sale goods easy to tell apart, and a recovery path after a bad night. The first bridge repair is affordable with what the meadow gives
- **Purchase delivery:** instant for consumables (ammunition, food, healing), so today's sales can fund tonight; larger items (animals, structures) arrive the next morning
- **Daily box extras:** a 4th box, or peeking inside one box, as upgrades
- **Comfort near the bed** raises the sanity restored per hour of sleep. Ref: Valheim — comfort sets how long the Rested buff lasts
- **Fast-travel portal:** one-way out to discovered spots, then walk home with the loot, so bringing loot back stays the risky part
  - Ref: Valheim — portals can't carry metal, so hauling stays a trip by ship or cart

### Upgrade tree (user, 2026-11-29)

- Decided (user): the skill tree and upgrades are one upgrade tree, bought with Tokens (assumed, to confirm); HUD elements are nodes in it ([HUD earned back](#hud-taken-by-the-ai-lord-earned-back-user-2026-11-09)). To design before building ([ROADMAP.md](../ROADMAP.md))
- Node ideas from the earlier XP skills: Fitness (HP, stamina, carry; lowers the stamina cost of fighting), Gunsmanship (recoil, jams, reload; eases the low-stamina recoil penalty), Homestead (farm, fish, chop and repair speed). Pillar 5: nodes as learned techniques that remove novice penalties, never locking the core verbs
  - Ref: Kingdom Come: Deliverance — levelling the bow skill cuts both sway and the stamina spent per shot

### Combat revamp direction (user, 2026-12-09)

- **Decided (user):** N-Hance becomes the main source of enemy models. Focus moves to combat: many enemy and boss behaviours, built in the lab first; which ones go into the campaign is decided later. Biomes and regions are ignored for now. Shooting and enemies must feel as juicy as Far Cry or STALKER 2, and a revamp or rewrite of the enemy system is allowed.
- **Proposal awaiting picks:** two parallel sessions answered the same request on 2026-12-09; answer either page.
  - [concepts/combat-revamp.html](../concepts/combat-revamp.html) (published: <https://claude.ai/artifact/DmBW2rcTYTxb23tQhsBAHi>): a bot playtest with measured numbers, 12 research rules, starting numbers by tier, 8 decisions, 15 juice and 11 system picks, 21 enemy types and 11 bosses on the owned N-Hance models, build order P0 to P7.
  - <https://claude.ai/artifact/GfJ8dSUhoJVEsBDCbyi7bb>: 4 directions, 12 system choices, 20 enemy types, 11 bosses, a buy shortlist. It was saved to the same file path, then overwritten by the page above, so it exists only as that artifact.
  - Research behind them: [FPS monster shooter combat feel](../research/reports/FPS%20monster%20shooter%20combat%20feel.md). It supersedes the Kobold-only proposal ([concepts/kobold-behaviours.html](../concepts/kobold-behaviours.html)).
- **The user's picks (2026-12-09, from page B):**
  - Identity: **survival hunt**. Few enemies, each deadly; slow, tense and sound-driven.
  - Revamp the combat layer: keep the brain, mover, trees, spawning and senses.
  - Gun handling: **keep it realistic**. The hip spread stays.
  - Backing-away fixes:
    - K1: close in steps.
    - K2: attack tokens.
    - K3: hits stop them.
    - K4: shove.
    - K5: faster backpedal.
    - K6: no stamina per shot.
    - K7: pinners in the mix.
  - Damage: hit zones, plates, weak spots and parts now. Elements and status effects after the slice, with ammo types (heavy, piercing, poison, fire and more).
  - Extraction: none. Long, loud fights draw more creatures through hearing.
  - Juice:
    - J1: a reaction on every hit.
    - J2: guns that can stagger.
    - J3: four hit sounds.
    - J4: per-enemy hit stop.
    - J5: kill pop.
    - J6: readable stagger and finisher.
    - J7: kills pay out by method.
    - J8: headshot marker.
    - J9: forgiving bullets.
    - J10: trauma camera shake.
    - J11: wound decals.
    - J12: pain barks.
    - J15: damage numbers off by default, kept as a setting.
    - Not picked: J13 gun sound tails, J14 parts fly off.
  - Systems: all of F1 to F11. F1 attacks as data, F2 telegraph kit, F3 attack director, F4 movement set, F5 hit zones, F6 poise rework, F7 enemy projectiles, F8 encounter recipes, F9 morale, F10 boss kit, F11 lab autoplay and telemetry.
  - Order: build the revamp first, on the Kobolds. The enemy and boss roster proposal comes after, using the newly bought packs.
  - Enemy feel (user, 2026-12-09):
    - Enemies take a while to kill: not trivial zombies.
    - They can be deadly, like S.T.A.L.K.E.R.
    - Prefer large enemies and elites, and huge to enormous bosses.
    - A fantasy world you're immersed in, with no easy kills.
  - Movement (user, 2026-12-09): enemies aware of obstacles and terrain. No clipping or overlapping while attacking, smarter movement and pathfinding.
  - Tails (user, 2026-12-09): a dead Kobold Warrior's stiff tail pointed at the sky. Fixed with a procedural tail spring (TailSpring).
  - Built 2026-12-10 on the Kobolds: ARCHITECTURE.md → AI, "Combat layer". Not built:
    - J3's weak-spot sound (no kind has weak spots yet).
    - The gun-butt animation for the shove.
    - A settings menu for the damage-number and shake toggles: they're asset fields for now.
    - Aim-history hit forgiveness (only thick bullets).
- **Follow-up (user, 2026-12-10): "do 3, 4, 5"** from my suggestions: big-enemy foundations, toughness through armour and weak spots, STALKER-like senses and tactics; plus "enemies should look for the player even when hit or shot near, with a surprised beat when they spot them". Built the same night (ARCHITECTURE.md → AI: Awareness, Hearing, Search, Big bodies, Combat layer → Facing, Flanking, Toughness). Not built:
    - Root motion and foot IK for big walkers; a boss arena component (only the `Leashed` spawn order); a real big creature (comes with the roster proposal; the Warchief carries the trial: Large, slow turns, step shake, a breakable sword arm).
    - Big-body graphs on WorldMap (its recast bake must add them).
    - A "suspicious" voice line when an enemy starts searching (needs a new SoundID; it searches silently for now).
    - Light and darkness in spotting (the meter ignores night and the player's light).
- **Packs (user, 2026-12-09):** bought and imported Stylized Fantasy Creatures Bundle #1 and the Stylized Fantasy Nature Bundle (`Characters/NHance`). This replaces the 2026-12-07 rule below that N-hance store packs were too expensive.

### Enemies are androids in disguise (user, 2026-11-24)

- Decided (user), now in [STORY.md](STORY.md#agreed-premise), [RAIDS.md](RAIDS.md#enemy-types) and [CORE.md](CORE.md#player-combat--progression)
- Still suggested:
  - Hints that grow over the run: early, a few sparks on death and a metallic ping on headshots; later, bodies glitch away at dawn; on Blood Moons, skins flicker and damaged enemies show metal under the skin; the first region boss's skin peels off mid-fight to confirm it
  - Robot enemies are androids that didn't bother with a disguise
  - It explains the strange enemy mix and gives kills a reason to drop scrap and circuit parts for crafting
  - Oil and sparks instead of blood
  - Later hooks, each to confirm: water or rain short-circuits them; an EMP weapon; rescued service robots are discarded enemy builds
  - Keep the farm animals and Loki real, so the "Home, by choice" ending's "I built this" keeps its weight (???)

### Robots, zombies and the patrols (user, 2026-12-01)

- **Where they live (user):** zombies and terminator-like robots belong to the AI Lord's regions only; the common biomes have neither as residents. This puts back the rule of 2026-11-29 (zombies are humans the AI controls); the "no zombies" of the 2026-12-01 enemy brief was about the biomes
- **The patrol (user):** as a hint that the world is made by robots, a terminator patrol sometimes walks a biome to check on the creatures, which are robots in disguise, and to investigate the corpses of the ones the player killed
  - A deadly hunter: it attacks when it spots the player and kills a starter player quickly. It is more dangerous than the fantasy creatures because it uses modern or sci-fi guns, like a shooter
  - Its fire stays readable: a red aiming laser and a beep for under a second, then a fast burst; breaking line of sight breaks the lock; it walks, never runs, and reloads
  - The player gets away by running out of its sight, or fights it once strong enough
  - From the Deep Forest on, never in the Mushroom Forest; rare, not every day
  - A small chance, raised by the creatures the player killed in the region, but not right away: the player leaves the scene, and on coming back there is a chance to meet one at the corpses
  - Later: a spider droid and other robot types patrol too
- **The biomes' own creatures (user):** they never use guns, but some of them shoot projectiles, from the ground and from the air ([Regions and exploration](#regions-and-exploration-user-2026-11-30-question-round-2026-12-01) → Creatures)
- Suggested, not decided:
  - **What it does at a corpse:** it kneels, sweeps a scan light over the body, and the body is gone when it walks on. This is the visible reason killed creatures are back at dawn, and it joins the earlier hint that bodies glitch away
  - **The creatures know it:** nothing attacks it and it attacks nothing but the player. Goblins stop and stand still while it walks through their camp. No text is needed
  - **Hear it first:** even, heavy footsteps and a low hum, a red light sweeping between the trees, and the creature sounds around it fall silent
  - **The first one is staged:** the first patrol the player ever sees is far off and walking away, once, before any chance meeting
  - **How it fights:** an armoured body that shrugs off body shots, one weak point (the eye, or a power cell on its back), about two bursts to kill a starter player, a reload after every few bursts as the opening. Out of sight it searches the last place it saw the player for a few seconds, then returns to its route
  - **Destroying one:** a machine part for the gun bench that drops nowhere else. Maybe: some days later a tougher one comes to look at the wreck (???)
  - **Growing by region:** one rifle patrol in the Deep Forest; pairs and the spider droid in later regions; in the AI Lord's regions they are the residents, with the zombies
  - **Models:** Synty Sidekick Sci-Fi Robots with the Kevin Iglesias rifle clips, both owned; the goblin archers' ranged code already fires straight shots
  - **Tone:** this is the first unhidden machine in the wild, and [GDD.md](GDD.md) keeps the open reveal for the late game. Rare, silent and never explained, it stays a mystery
  - Added 2026-12-05, suggested:
    - **The grave:** a kill by a patrol leaves the grave where the patrol walks. It moves on after a kill and never guards or scans a grave
    - **Name and look:** "terminator" stays a working word. With the title and the siren opening, a chrome skeleton with red eyes would lean on the film a third time: a plain in-game name and its own look
    - **Look by region:** an old, mossy machine like the ruins in the Dark Forest, cleaner and more modern in later regions, so the reveal still grows
    - **Its gaze is visible:** the red laser sweeps where it looks while it searches, so the player reads it without a HUD; in the misty Highlands only the laser shows through the fog
    - **First sight:** a broken, overgrown one in the Mushroom Forest's ruins, before any live one
    - **A reason to fight it:** destroyed before it scans, the creatures it came for stay away longer than one dawn
    - **Small rules:** its rifle is built into the arm, so nobody expects to pick it up; Loki whines and stays back instead of attacking
    - Answer suggested for the open question below: day and night
  - Added 2026-12-06, suggested (the user asked what I think of mixing fantasy creatures with terminator robots):
    - **Two families, two answers:** creatures are fought in the open (aim, kite, melee); machines are fought from cover (break the lock, hit the weak point). Machines stay shooters and armoured bodies and never copy a creature's job
    - **The share grows with the map:** on layout 1R, only a wreck in the Mushroom Forest, one rare patrol in the other lowlands, pairs and the spider droid on the middle step, a standing post in the high north, machines only on the tower island
    - **Bridge creatures:** in the high regions some creatures are plainly part machine (the owned N-hance MechaGolem is one), so the two families read as one world
    - **Mixed fights come late:** a machine that repairs or drives the creatures round it, so the player has to choose a target. Early on a patrol never joins a creature fight
    - **At most three machine types before the island** (rifle walker, spider droid, one more), so each region's creature budget holds
    - Open (???): are machines residents anywhere but the island, now that the tower stands there?
  - Added 2026-12-06, suggested: more ways for machines to appear (the user asked; the corpse patrol above stays the core):
    - **Wrecks:** dead machines as scenery in every region (a hand out of the swamp, a mech half buried in a dune). Some hold a machine part. Late regions only: one that wakes when looted
    - **They arrive by portal:** a patrol steps out of a red column of light, seen from far away, so the player knows one has come and where. The portals are theirs
    - **One heat number per region:** creatures killed raise it. It sets the chance of a corpse patrol, and above a line a machine joins the last seconds of the exit portal fight
    - **Night roads:** after dusk machines walk the footpaths with a red light, so the safe road of the day is the place to leave at night. This keeps the 2026-11-29 night rule beside the rare day patrol
    - **Guard posts:** a machine stands over something worth having (a caged service robot, a cache, the cave door). It does not chase past a short leash: sneak, lure it away, or fight
    - **Carrier:** a slow, big mech hauls crates along a road between two portals, with escorts in later regions. The fight is the player's choice; it pays ammunition and machine parts
    - **Bosses:** a creature boss whose skin breaks to the machine under it, and one open mech boss in the high north
    - **After a boss dies:** machines come for the body, and the region is watched for a few days
    - **Never at home:** no machine crosses the river until the story says so, so the meadow stays cozy
  - Added 2026-12-06, suggested: making machines feel natural in the regions (the user asked for the best options). The player should be able to tell, without text, why it looks like it belongs, where it came from and what it is doing
    - **Look, old constructs:** in the low regions machines look like a fantasy world's constructs (stone and bronze, moss, one glowing eye), cleaner on the middle step, plain steel in the high north and on the island. The laser, beep and burst stay; early on the shot comes from the eye or arm instead of a rifle
    - **Origin, sleeping statues:** old figures stand at ruins, forks and exit sites in every region. Most are dead husks, a few wake, walk their round and go back to their plinth. I rank this above the red portal arrival, which stays for reinforcements at exits
    - **Job, keepers:** every sighting shows work the player can read: taking bodies away, putting a wrecked goblin camp back at dawn. They come because the player changed something, and the player is in their way, not their target
    - **Place:** roads, portals and ruins are theirs; the wild between belongs to the creatures
    - **Order of meeting:** traces first (an empty plinth, heavy prints on the road, a scan mark where a body lay), then one seen far off, then a meeting
    - Not suggested: machines sent to hunt the player. It explains them at once, but it spends the reveal and makes home feel unsafe
    - Open (???): the user's patrol is "terminator" with modern guns. Is an old-construct look right for the first ones, with the terminator look kept for the high north and the island?
    - Ref: Zelda: Breath of the Wild — Decayed Guardians lie in the ground looking dead, and some light up and aim when Link comes near; most are husks to search. Borrow the doubt about every husk
    - Ref: Horizon Zero Dawn — Scrappers are drawn to wrecked machines to salvage them, and the wreck is gone if they get there first. Borrow machines that have a job the player can watch
  - Open: on 2026-11-29 robots patrolled the regions at night only. Does that still hold, or do the rare corpse patrols replace it? (???)
- **Night is the machines' time (user, 2026-12-06):** robots, spider drones and mechs patrol the regions at night; some creatures are still about at night. By day robots are seen only on the boss island or in special regions. Decided (user, 2026-12-06): robots appear at night and are deadly, now in [CORE.md](CORE.md#night--special-events). This answers the open line above for the night
  - **By day (user, 2026-12-06, open):** the user asks on what occasions the player meets robots by day, and thinks of killing too many creatures, maybe with a bar meter. Options suggested, not decided:
    - **Kill meter per region (the user's idea), in three steps:** noticed (the statues' eyes light, the wild goes quiet), sent (one robot walks to the last bodies: the corpse patrol of 2026-12-01), hunted (it follows the player until they leave the region or destroy it, and a robot joins the exit fight). Kills fill it by creature size, shots do not. The night shift takes the bodies, so it is empty again at dawn
    - **Tuning aim:** an ordinary outing ends at the first step; only a farming run reaches the second. Otherwise the meter punishes shooting, which is the star of the game
    - **How it is shown:** in the world first (statue eyes, the wild's sounds); the bar on the HUD is an upgrade (pillar 5, HUD earned back)
    - **Touching their things:** looting a husk, opening a robot cache or breaking a pylon wakes the nearest statue, day or night. The player chooses it and knows where it will come from
    - **Eclipse:** the day goes dark, so the robots walk by day. One rule covers it: they walk when it is dark
    - **A boss dies:** robots come for the body by day, and the region is watched until the next dawn
    - **Dark places:** the cave, the castle and the inside of ruins, at any hour
    - Not suggested: random day patrols with no cause; they break the day and night rule
  - **The check team (user, 2026-12-06):** like Naughtiness in Don't Starve: when the player kills creatures too fast, a group of robots may appear to check. If the player kills the whole group, next time the AI Lord may send a bigger group. Now in [CORE.md](CORE.md#player-combat--progression) (user, 2026-12-06)
    - Suggested, not decided:
      - **Fast, not many:** the meter fills with kills and drains with time, so a steady outing never fills it and a killing spree does
      - **Forced fights do not count:** kills in the exit portal defence and in a boss fight add nothing; swarm creatures add little
      - **They come to check, not to hunt:** they walk to the bodies, scan and leave. A player who hides or leaves is not chased; a player they see is attacked
      - **A ladder with a top:** one robot, then a pair, then three with a spider drone, then a mech with escorts; no bigger than that
      - **A way down:** when a team finishes its check and goes home, the next one is a step smaller. Killing them all raises it, letting them work lowers it
      - **Two numbers:** the kill meter is per region and short; the team size is the AI Lord's memory, one for the whole world
      - **Loot grows slower than danger:** a team costs more ammunition than it gives, and pays in robot parts found nowhere else, so it is worth a few fights and not a farm
      - **Seen coming:** the warning step first (statue eyes, the wild goes quiet), then the team steps out of a red column of light
      - Open (???): is the team size the same number as the raids' Threat level ([RAIDS.md](RAIDS.md))?
  - **Robot loot (user, 2026-12-06):** killing robots gives a chance of better loot and of weapons and equipment. So the check team is also a prize, not only a punishment. Now in [CORE.md](CORE.md#player-combat--progression)
    - Suggested, not decided:
      - **Better by one step:** a robot can drop gear one tier above the region it is met in, not the best in the game, so the regions' order still matters
      - **Mostly parts, rarely a whole gun:** gun parts and attachments often, a whole gun or a piece of equipment rarely. This drops the earlier suggestion that the rifle is built into the arm
      - **Bigger team, better chance:** each step of the ladder raises the chance; the mech at the top always drops one good item
      - **Against farming:** one check team per region per day, and robots stay costly in ammunition
      - **The same table at night:** the night robots drop from it too, which is the reason to stay out after dark
  - Added 2026-12-06, suggested: improvements to the robot rules (the user asked):
    - **Jobs, not numbers:** each step of the ladder adds a job. The rifle robot pins the player from range, the spider drone runs round cover and flushes the player out, the mech breaks cover. A bigger team is then a different fight, not a longer one
    - **The player picks the ground:** a team always walks to the last bodies, so where the player kills decides where the fight is (a hilltop, a gully). Keep this predictable
    - **Light at night:** robots see light and hear shots. Darkness already drains sanity, so the lantern is a real choice: lit and seen, or dark and losing sanity
    - **Exits at night:** exit portals stay open, but after dusk the one-minute defence brings robots instead of creatures. Dusk is then a soft deadline, not a wall
    - **The first one teaches:** the first time the meter fills in a save, one robot comes, scans and leaves unless shot at
    - **Creatures stay out of it:** they stand still while a team is near, so a robot fight is only robots. Loki growls before the warning step
    - **Smallest test first:** one rifle robot at night in the Dark Forest and a check team of one. Watch whether players read the laser, and whether the meter changes how they shoot. The ladder waits for that
    - Settled (user, 2026-12-06): robots are seen from the Dark Forest on and never explained; what is saved for late is who sends them. Now in [GDD.md](GDD.md), CORE.md and STORY.md
    - **Three sentences (second round, the user asked again):** the player should be able to say the whole system as "Robots walk at night. Kill too fast and they come to check. Kill them all and more come, with better loot." A rule that needs a fourth sentence waits
    - **Suggested to park, of my own suggestions above:** the carrier, the guard posts, the crew that comes for a boss's body, the husk that wakes when looted, the robot in the exit fight by day. Keep: sleeping statues, the night patrol, the check team, the loot, the weak point
    - **Road or wild at night:** robots keep to the roads (seen from far, shot from range), night creatures keep to the wild (close, from ambush). The player chooses the danger
    - **Quiet kills count less:** a gun kill fills the meter fully, a melee or trap kill half. The player gets a way to manage the meter, and melee gets a use beyond the fallback
    - **Hits that read:** armour gives a ping and sparks and takes no damage; the weak point gives a different sound and a flash; plates fall off as it weakens. With scarce ammunition the player must know at once whether a bullet counted
    - **Their guns sound different from the player's,** so in the dark the player knows who is shooting
    - Open (???): where do the zombies go now? On 2026-12-01 they lived in the AI Lord's regions with the robots. Only the island, or the night too?
    - To settle (???): [RAIDS.md](RAIDS.md) lets an enemy type raid the home once the player has fought it. Do killed robots bring robot raids too? Suggested: no, at least until raids return
    - Ref: Don't Starve — killing harmless creatures adds hidden "naughtiness", and past a random threshold (31–50) Krampus arrives. Borrow kills weighted by creature and a threshold that is not exactly known; avoid a fully hidden counter, which players only learn from a wiki
  - Suggested, not decided:
    - **The corpse patrol moves to the night shift:** bodies are taken at night and gone by dawn, so there is one rule: day is creatures, night is machines
    - **Statues by day:** the sleeping statues above are what the player sees by day. At night the plinth is empty; at dawn the machine walks back. The player can scout the night's routes by day, and "last until dawn" is a clear goal when caught out
    - **Dusk and dawn overlap:** the first ones wake at dusk, so a player leaving late sees one far off without being hunted yet
    - **A reason to stay out:** something only the night gives (the carrier, a night-only resource), or most players never meet them
    - **Special regions by day:** the places where it is always dark: the cave, the castle, the inside of ruins; and the island
    - **With night creatures:** the wild goes quiet when a machine is near; a machine and a night pack are not put in one fight in the low regions
    - **Look:** at night the outline and the red light carry it, so the terminator look clashes less than by day and the old-construct look matters less
  - Ref: Zelda: Breath of the Wild — Guardian Stalkers chase a target until they lose track of it, with a beeping laser lock before every shot; a new player mostly goes around them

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

- Core rules moved to [CORE.md](CORE.md) and [RAIDS.md](RAIDS.md) (2026-11-29): the 3-period Forecast Board is canonical (no midnight retreat; all three empty = quiet night; waves inside a scheduled period fight until cleared; empty periods allow naps). Built display: [FORECAST.md](../technicals/FORECAST.md).
- Still suggested (not confirmed):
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
- Open (???): can a raid night skip Evening? Which units belong to each period? Does a non-boss big night still exist? Can the evening's result change the later odds?

### Survival stats: Hunger, Thirst, Sanity, weight (user, 2026-11-28)

- Thirst and Carried Weight are now core survival meters in [CORE.md](CORE.md) (2026-11-29); built in [NEEDS.md](../technicals/NEEDS.md) (write-up: [2026-11-28-survival-stats-design.md](../superpowers/specs/2026-11-28-survival-stats-design.md)). Lack-of-sleep Sanity cliff shifts to 04:00–06:00.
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

- Core rules moved to [CORE.md](CORE.md) and [RAIDS.md](RAIDS.md) (2026-11-29): a region boss's first kill gives a **Boss Ring** (1 active at a time swapped at home, granting a rule-bending power and counting as the key toward the final zone); plain ring names for now. Moved to post-slice Early Access ([ROADMAP.md](../ROADMAP.md)).
- Suggested, not confirmed: passive or automatic powers so they need no new key (get back up once a day when knocked out; see enemies through walls for a few seconds; a short dash or float for cliffs; EMP stun on reload); keep rings apart from learned techniques (recoil, reload) so pillar 5 stays about learning
- Decided (user, 2026-12-11): no dash in the base kit (strafe, sprint, jump and crouch stay the dodges, enemy wind-ups are tuned for them); the short dash is a Boss Ring power for later. Open (???): which region's ring, stamina cost, i-frames or not, whether it works while aiming
- Open (???): the powers per region; whether the final zone needs every ring or N, with extra rings weakening the final boss (Zelda: Breath of the Wild — each freed Divine Beast weakens Ganon); whether a rematch upgrades a ring; the two endings as destroying vs keeping the final boss's master ring; keep the LOTR nod a parody (no Tolkien names, script or "One Ring" wording)

### HUD taken by the AI Lord, earned back (user, 2026-11-09)

- The tracks per HUD element live in [CORE.md](CORE.md#hud-earned-back); Day 1 is strictly stripped (no crosshair, ammo counter, clock or damage numbers; ADS, diegetic cues and an optional accessibility toggle), and each element is a node in the upgrade tree (user, 2026-11-29)
- Suggested (not agreed yet):
  - Each tier adds information, not just looks: spread reticle = when a shot lands; minimap tiers = discovered areas + your arrow → markers (home, animals, places of interest) → threats
  - Before an upgrade, rough cues so it's tension, not guesswork: a check-mag animation and last-rounds sound (ammo), sun and sounds (time), a readable health signal from day one
  - Always on, never taken: interaction prompts, hit markers, damage direction
  - 2–3 HUD unlocks in the first session (~2 h, the Steam refund window), e.g. dot, clock, first minimap
  - Minimap late: it is the costliest item (top-down render, markers) and landmarks carry navigation until then
  - Ref: DLC Quest — basic features bought back works as parody; keep it plain and restrained rather than heavy paywall jokes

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

- Core opt-in/telegraphed rules moved to [FARM_AND_ECONOMY.md](FARM_AND_ECONOMY.md) (2026-11-29): home pond stays safe by day on normal bait (monsters in night/outer waters or via special bait, with a sparking-bobber tell to cut the line); Cursed Boxes visibly rattle/smoke; Robot Bets (Bolt & Pip) are voluntary morning dares.
- Rule suggested: randomness the player sees before deciding (forecasts, box categories) makes plans and stories; randomness after committing (missed shots, random damage) feels unfair. Keep shooting predictable (jams are the deliberate exception), give every random system bad-luck protection like the daily box, no real money
- **Monster on the hook** — details still open: bosses only with a rare bait, so the player chooses when; reuses enemy prefabs (a zombie in a snorkel, a shark with legs)
  - Ref: Terraria — during a Blood Moon, fishing can hook enemies; Duke Fishron is summoned by fishing with a Truffle Worm
- **Bad box or jackpot (user):** a jackpot is a tiny chance in any box, with an oversized reveal; bad results in a Cursed Box are mild and funny (a rubber chicken, a goblin popping out), never a big loss
  - Ref: Call of Duty Zombies — the Mystery Box teddy bear; Hades — Chaos gates give a curse first, then a strong boon
- **Betting with the robots (user liked):** raid bets on the player's success (no fence breaks, no animal stolen, under N shots fired, N headshots); day dares (catch 3 fish before noon, shoot the can off my head); a robot race round the yard. Bolt a smug gambler with long odds, Pip a cautious one; odds sometimes wildly wrong, which a skilled player can exploit; a tally board; one bet per robot per day, a stake cap, never the best Token source
  - Ref: Cult of the Lamb — Knucklebones against NPCs with personalities; Hitman — challenges as self-imposed goals
  - Open (???): raid bets only or dares and races too; Tokens or robot perks as payouts; one bookie or each robot its own
- Other places suggested, not confirmed: raid modifiers rolled for the night (balloons on goblins, low gravity, big heads), bad ones paying more (Ref: Deep Rock Galactic — mutators); a rare treasure goblin sprinting off with a loot bag (Ref: Diablo 3); mimic crates (Ref: Enter the Gungeon); a broken gacha vending robot in the world (Ref: Risk of Rain 2 — Shrine of Chance); rare golden produce and fish worth 10× (Ref: DREDGE — aberrant fish); a wandering merchant on random days (Ref: Terraria — Traveling Merchant)

### Grill-session synergy proposals (2026-11-29)

- **Backup guns as corpse-run insurance:** with full hardcore Duckov graves (equipped guns drop), banking a spare shotgun or pistol with Bolt turns the 11-gun roster into real corpse-run planning.
- **Hold `R` mag-check + dusk audio landmarks:** to support the strict Day-1 zero-HUD start, holding reload checks approximate magazine fill (*"Full / About half / Almost empty"*), paired with unmistakable clock audio landmarks (rooster dawn, cicadas midday, owls and wind at dusk).
  - Ref: Escape from Tarkov — Alt+T magazine check gives approximate ammo state without a digital counter
- **Campfire dusk meal/drink buff:** warm meals or drinks cooked over the yard campfire grant a short *"Warmed / Steady"* buff that slows Hunger, Thirst and Sanity drain during the Evening/Midnight wave.
  - Ref: Valheim — Rested / Comfort rewards brief home preparation before combat
- **Herd recall speed & Loki auto-sweep:** bump recalled animals to trot speed when the bell rings (currently chickens walk at 0.35 m/s) and let Loki automatically sweep stragglers when left at home, so bringing 14 animals into the paddock fits cleanly inside Dusk.

### Regions and exploration (user, 2026-11-30; question round 2026-12-01)

- **Direction (user):** exploring the regions comes first, like Escape from Duckov and Valheim; the nightly raids and the forecast board are switched off for now ([ROADMAP.md](../ROADMAP.md) → Decided). Many regions (Mushroom Forest, Deep Forest, swamp, highlands, volcano mountains, desert…), each with its own enemies, growing harder and more curious
- **Every region has (user):** things to collect, eat and loot, materials; day enemies and night enemies; surprises; easter eggs and secrets; elites, a miniboss and a region boss. Some enemies cross regions (goblins, predators), some belong to one region, some come both day and night
- Everything below is the user's answers from the question round (2026-12-01) unless marked as a suggestion. It differs from [CORE.md](CORE.md) in places (a region without a boss, guarded and hazard gates instead of all regions open, pursuit to the farm); CORE has only the region names so far (2026-12-05)

#### Order and layout

- The Mushroom Forest is finished as one complete trip before the Deep Forest starts. Build order: mushrooms and eating, then the grave (until it exists the death roll costs almost nothing), then creatures
- Today's forest across the river splits at the stream: the near half is the Mushroom Forest, the far half the Deep Forest. The near half is dressed as a mushroom forest on the existing terrain (no rebuild)
- A normal Mushroom Forest trip takes 5–6 real minutes (half the daylight), with 5–6 places of interest
- Deeper is richer and riskier: near the bridge brown mushrooms, berries and weak creatures; toward the stream the rare kinds, better chests and tougher creatures
- Home shows the way back: smoke from the yard fire by day and a lit lantern on the house at dusk, both visible from the forest

#### Mushrooms: a gacha (high risk, high reward)

- Every kind has its own fixed odds. The common brown one is nearly safe: raw 2% death, 5% poison, 5% buff, otherwise only Hunger (about 20, so 5 feed a day); cooked, it cannot kill. Riskier kinds go up to about 10% death and 20% poison, with better buffs
- Cooking halves the death and poison chances; an upgrade-tree skill lowers them further. Never two mushroom deaths in a row; the first few bites of a new game can poison but not kill. A mushroom death follows the normal grave rule; at home it costs a day instead (the player wakes the next morning with low Hunger and Thirst)
- 5–6 kinds at first. One is the night kind: it sprouts from dusk, when few creatures are out yet, with richer patches deeper in. Picked spots regrow the next morning at random spots. A mushroom can be taken or eaten on the spot; food never spoils; mushrooms sell for Tokens by rarity
  - Ref: Don't Starve — each mushroom kind can only be picked at one time of day
- Each kind has its own single buff, lasting about one game hour (60 s): body (speed, stamina, jump, healing), combat (damage, steadier aim, reload) or senses (night sight, glowing enemies or loot). Different buffs stack, the same one refreshes
- Practice makes a kind safer: eaten enough times, its death and poison chances drop for good. A death always fills in the field guide
- The scenery caps and ordinary mushrooms glow a soft warm colour from late afternoon, brighter as night nears: the forest's own clock. Only the night kind glows a cold colour
- Poison drains health and stops at 1 HP; a craftable antidote ends it
- The field guide records the outcomes seen so far per kind, with a risk word instead of numbers
- Every bite gets a short reveal (a chew, a pause, a sound and screen tint per outcome). An active buff or poison shows as a screen-edge tint; an icon with a timer comes with the stats HUD upgrade
- **Monster mushrooms:** a chance on each pick, higher for rarer kinds, with a late warning (the mushroom shakes as the player reaches for it); one small mushroom creature comes out. Only rare, visibly rattling chests can hold a monster. Both are a gamble, not a punishment: run or fight, and killing it may drop a chest with a good reward. Loki growls at them later, as a skill unlock
  - Ref: Pokémon Black / White — Foongus poses as an item ball and attacks when picked up

#### Other food, drink and healing

- Berries and fruit (safe). Meat and hide from hunting two prey animals (one small, one big); raw meat is risky, cooked meat is the best plain meal
- Thirst on a trip: a bottle filled at home and at streams; berries add a little
- Healing: cooked meals and one healing mushroom kind, which heals on every bite in place of a buff roll (its poison and death chances still apply); no medkit at first
- Cooking: at home and at fixed fire pits in the regions; roasting one thing at a time, no recipes yet. A fire pit needs wood and burns down

#### Mushroom Forest creatures and loot

- 5 hostile types at first: 3 by day (two defensive, one aggressive), 2 by night (all aggressive). At night most day creatures hide and some stay. Killed creatures return every dawn. Elites are rare by day, common at night. Weak creatures behave the same all game. Creatures drop their own parts and a few Tokens
- No region boss. One miniboss guards the crossing to the Deep Forest: it can be outrun, and a new player can beat it around day 3–5. The first kill gives a gun or gun part and opens a side crossing for good; it returns some days later at its own spot with a weaker reward, as an optional repeat fight
- Gunshots draw nearby creatures and scare prey off
- Hear it before you see it: every creature type has its own sound that carries through the trees
- Loot containers return daily at new random spots; rarer ones take longer (a small chance the next day). Basics with a tiny jackpot. One or two chests need a key or tool from a later region
- Two region materials: one gathered by day, one dropped only by night creatures
- The robot found in the meadow runs the first workbench (antidote, lantern, gun parts, hide)
- The trading robot buys a set amount per kind of goods each day, so the forest is not an endless Token farm
- With no gun left, the player has the melee weapon, and a robot lends a worn pistol with a few rounds, once a day

#### Night

- Creatures arrive slowly through the whole night; deadly with starter gear, beatable later. Nothing out there is safe: a fire pit gives only a Sanity boost (and cooking)
- Rewards for staying out: the night-only mushroom, better drops from night creatures, night-only loot spots, and later a night-only miniboss
  - Ref: Escape from Duckov — night brings far more lethal enemies and exclusive loot
- Pursuit: a creature gives up after a distance once it loses track of the player, but follows all the way home while it can track them. At the farm it goes only for the player
  - Whether it can cross the river away from the bridge depends on its type (small ones need the bridge; spiders and large ones cross anywhere)
  - A player killed by a creature from the regions drops a grave wherever they fall, the yard included
  - No sleeping while hunted: out of its sight for a while (indoors counts) it loses track and walks back, otherwise it stays until dawn
- At home, while raids are off: sleep, or quiet jobs (cooking, crafting, the stash, night fishing)

#### Deep Forest

- Goblin territory: camps, patrols, lookouts, traps. Goblins and a few lone giant trolls by day (two or three roam the whole region), no beasts. At night bigger spiders, while the goblins stay in their lit camps
- A camp's lookout runs for a horn that wakes the camp; a cleared camp gives a camp chest
- Dim even by day, draining Sanity: a lantern made from the night-only glowing mushroom is the answer
- Mushrooms grow here and in other regions too, fewer of them, as the main food; later regions add their own kinds and pickables
- It has the game's first region boss

#### All regions

- One main rule each; the next region's hazard needs an answer made from the previous region; difficulty is fixed per region; a region boss is summoned with offerings at an altar
- Suggested, not decided: enemy slots per region — 1–2 prey, 2–3 day enemies, 1 surprise creature, 1–2 night enemies, 1–2 visitors from other regions, 1 miniboss, 1 boss; elites as modifiers, not new models. About 8–10 types, 4–6 of them new models
  - Ref: Valheim — the Meadows has three weak creatures (Neck, Boar, Greyling); a starred creature is the same model with 2× or 3× health
- Added 2026-12-06, suggested (the user asked how many enemy types per region, with some crossing regions). The line above was written for a few regions; with ten it means 80–100 types, so it changes:
  - **Two numbers per region:** the player meets 7–9 types, of which 3–4 are new (2–3 signature creatures and the boss). The two forests keep their bigger rosters as the foundation
  - **Where the rest come from:** the night robots (three types, world-wide from the Dark Forest on, so a region needs one night creature of its own, not two); one or two families with a home region (goblins, spiders, a predator) that show up elsewhere in small numbers; one visitor from the neighbouring region near the border; prey on shared models; the miniboss as a giant or elite of a regular creature
  - **A variant must change the answer:** a regional variant gets one new behaviour or weakness. A variant that is only tougher counts as an elite, not as a type
  - **Signatures carry the region's main rule** (a swimmer in the Swamp, a burrower in the Desert); these are never shared
  - **Share inside a band:** lowlands, middle step and high north each get their own families, so the north does not reuse the forest's creatures
  - **Whole game:** about 50 types (everything own: about 85; two new per region: about 40). By the plan's own figure of 10–15 h a creature, a later region costs 30–60 h of creatures in place of 80–150 h, bosses not counted
  - Ref: Valheim — a biome has about four or five notable creatures of its own, and a few (Skeleton, Draugr) spawn in several biomes
  - Ref: Zelda: Breath of the Wild — the colour tiers of Bokoblins and Moblins (more health and damage only) are a common complaint; the fire, ice and electric Lizalfos differ in behaviour and weakness, the better model for a regional variant
  - Open (???): which families cross regions, and how far
- Added 2026-12-06 (user): 4–6 creature types per region, counting prey, night and cross-region ones. Suggested reading, not decided:
  - **Same budget as the line above, counted differently:** 4–6 is the roaming creatures; the miniboss (a giant or elite of one of them), the boss and the night robots sit on top, so the player still meets 7–9 things and 3–4 are new models
  - **Aim for 5–6:** 1 prey (shared model inside a band), 2–3 day creatures of the region's own, 1 night creature (own, or the night form of a day one), 1 visitor. The own day creatures cover the ground shooter, the air shooter and the region's main rule
  - **Four is too few:** after prey, a night creature and a visitor, one day creature is left, and day fights repeat
  - The two forests keep their bigger rosters
  - Open (???): whether the miniboss and boss count inside the 4–6

#### Quests

- The guide drone gives the main quests, only the big goals; in the Mushroom Forest that is one: beat the miniboss
- The home robots give sub quests (collect X, defeat X, kill N of Y): one-time requests that unlock services or recipes, plus one small daily job. A robot's first request teaches the food loop: bring three brown mushrooms and roast one
- Active at once: the main quest and 3 sub quests

#### Creatures: answers on the roster proposal (user, 2026-12-01)

- The proposal is the Forest Bestiary page ([docs/research/enemy-ecosystem/](../research/enemy-ecosystem/README.md)): 22 creature sheets for the two forests with model picks. The roster itself is not agreed yet; only the answers below are
- The Mushroom Forest keeps all ten proposed creatures; the creature step of the plan gets a new estimate instead of a smaller roster
- Swimming creatures start in the Swamp and burrowing creatures in the Desert; the two forests have neither
- No elements for the player in the two forests (no fire tool yet); they start in the Swamp. Enemies there use spore poison, web and hex
- All seven Lil_Pupinduy packs for the two forests get bought ($60.50) so they can be tested in the forest
- Every biome's own creatures include some that shoot projectiles, from the ground and from the air (the robots' guns are a separate thing). In the two forests the ground shooters are the Spitbloom, the web-spitting elite spider, the goblin spearmen and archers, the Shaman and the Troll; for the air, the elite Bloodfly hovers and spits a slow glob, and the Deep Forest gets a glowing Lanternfly that shoots from range (the Bloodfly's body and code)

#### Creatures: second brief (user, 2026-12-06)

- The creature roster is designed again from zero for all ten regions, the two forests deepest. The Forest Bestiary rosters above are replaced; that page stays as a record
- Per region: 4–6 roaming creature types, counting prey, night and cross-region ones. The miniboss and the region boss come on top
- The two forests get fewer, stronger types with deeper behaviour (several attacks and patterns each), and more beasts and monsters. This replaces "keeps all ten" above
- Still fixed: mushroom creatures in the Mushroom Forest (the monster mushroom, the rattling mimic chest); goblin camps, a horn lookout, lone trolls and night spiders in the Dark Forest; swimmers from the Swamp on and burrowers from the Desert on; no elements for the player in the two forests
- The Mushroom Forest has a region boss at its altar and no miniboss at the crossing; the crossing is open. This replaces "No region boss. One miniboss guards the crossing" above
- Robots, terminators and mechs are designed later
- How harmful creatures are matters: at the beginning they are less aggressive, more like prey (a boar), and attack only when provoked
- Models (user, 2026-12-06): Malbers Poly Art animals are out for wild creatures, replaced by Blink's stylized animals (deer, stag); Feyloom and Downrain DC are skipped (Feyloom was a candidate for a few hours, then dropped the same day)
- Suggested, not decided: the World Bestiary page ([docs/research/enemy-ecosystem/](../research/enemy-ecosystem/README.md), `world-bestiary.html`): 80 rows for the ten regions, each a creature type first and a model second, with nine questions. The picks come back as text from its "Copy my picks" button. Its main lines:
  - **Five tempers:** Shy, Calm, Territorial, Hunter, Relentless. Each tier moves one step up, night one more. In the Mushroom Forest nothing attacks first by day
  - **Mushroom Forest:** deer and rabbits, Tusker (boar), Shroomling, Spitbloom (a rooted spitter that hears), Dusk Bats (asleep until a shot), Grey Wolves at night, the Rattlebox chest; boss Old Cap, called with a drop from each creature
  - **Dark Forest:** deer, the goblin warband with camps and a horn, a Goblin Shaman, lone Trolls, Web Stalkers at night, bats as visitors; miniboss the Goblin Warchief; boss The Howler (a werewolf with a wolf pack, fought round six fire bowls)
  - **Later bosses:** Hydra (Swamp, where fire starts), Mistwing the griffin (Highlands), the Old Oak (Green Hills), the Mountain's Heart (Rocky Hills), the Rootmother (Jungle), the Frost Drake (Frozen Peaks), the Great Worm (Desert), the Dragon (Lava Mountains)
  - **Families that cross regions:** goblins, wolves, werewolves, bats, boars, bears, spiders, plants, golems, whelps, kobolds, deer; a visiting variant changes what the player does about it
  - **18 shared AI pieces** (temper, hearing, move sets, charge and leap, ambush, hazard zones, hit zones and breakable parts, flying, packs and herds, caster kit, camps, food chain, boss kit, later swimming and burrowing)
  - Ref: Halo: Combat Evolved (2002 playtests) — fewer than a third of new players linked the Grunts' panic to the Elite's death until every Grunt ran and shouted; "if it isn't totally obvious, it's too subtle"
  - Ref: Doom Eternal — weak points that remove an attack were praised; the Marauder, with one allowed answer, was the most criticised enemy
  - More references, checked: `docs/research/enemy-ecosystem/world/references.md`
- **Mushroom Forest roster (user, 2026-12-07)**, replacing the page's Mushroom Forest line above:
  - No flying enemies in the region. Out: the Spitbloom, the Dusk Bats and the Rattlebox. The Rattlebox (mimic chest) is never used, which drops the mimic from "still fixed" above
  - Prey: deer (Blink Stylized Deer; the installed Malbers deer stands in until it is bought) and the boar (Lil_Pupinduy Wild Boar)
  - Day: the Mushroom and the Toadstool (Lil_Pupinduy), and the Cordyceps Ants (Lil_Pupinduy)
  - Day boss: the Giant Mushroom (Lil_Pupinduy)
  - Night: the spider minions (Lil_Pupinduy). Night boss: a big Desk Dragons spider, not the Lil_Pupinduy Spider Queen, whose woman's upper body breaks "no humans"
  - The Dark Forest keeps its night spiders: the Desk Dragons Web Stalkers, bigger and faster hunters, as the grown-up form of the Mushroom Forest's minions
  - Suggested, not decided: the Mushroom and the Toadstool get different jobs (the Mushroom pops out of the ground and has a spore attack; the Toadstool is the slow melee one); the ants stay calm until a nest is disturbed, in groups of 4–6; the wolves move to the Dark Forest as The Howler's pack
- **N-hance (user, 2026-12-07):** its store packs are out (too expensive): the Hydra, crab, ram, monkey, yeti, scorpion, arctic animals, molten golem and rabbit. The N-hance models already installed (dragons, whelps, Crystal Elemental, Desert Serpent) stay usable. None of the three main publishers sells a crab, scorpion, hydra or yeti, so those slots are open again
- Suggested, not decided: **colour and size variants** (the user asked for ideas, 2026-12-07). Colour changes what the player does, size changes how much effort it takes:
  - One colour language for every family, three meanings at most, each with a second cue (sound, glow, size) for colour-blind players: the base colour is normal; dark is the night form, one temper step angrier; pale or white is rare (about 1 in 30), shy, flees and drops something better; glowing parts mark an elite with one extra attack, and the glow is its weak point
  - A size ladder: young (0.5×, fast, one hit, flees and calls the adults), adult, big (1.3–1.5×, slow, not staggered by the pistol, one extra move), giant (miniboss or boss); plus ±6% random size within a kind
  - Per creature: boar piglets whose squeal makes the boar charge; a rare white stag; Mushroom skins split its clips (spore thrower, ambusher from the ground, the rare one does both); Toadstool cap colour tells how hard the cap is (hard caps: hit legs or back); a Cordyceps carrier that turns nearby plain ants while it lives; spider minion colour tells how it dies (explodes, web that slows, hatchlings); one Giant Mushroom skin per boss phase; the Desk Dragons spider's three colours as leaper, web-shooter and egg guard
  - To check first: anything at 1.5× or larger needs a second navigation graph or a closed arena (the graph is baked for 0.5 m × 2 m); whether the Lil_Pupinduy shaders allow a colour shift, else only the shipped skins
- **Elites (user, 2026-12-07):** two elite versions of each creature type, about 1.5× and 2× larger, each in a different colour
  - Suggested, not decided: call them Elite (1.5×) and Champion (2×). Each level adds behaviour, not only health: the Elite +1 move, the Champion +1 more and a weak point that breaks. First numbers: health ×2.5 / ×5, damage ×1.3 / ×1.6, speed ×0.9 / ×0.8, tells ×1.2 / ×1.4. The Elite in about 1 in 6 groups; the Champion rare, alone, one per area, with a second cue besides colour (deeper sound, glow)
  - Suggested, not decided, per type: boar (Elite charges three times, never flees; Champion ground stomp and breaks saplings); Toadstool (Elite three blows and a stunning hop; Champion fully armoured cap, shoot the legs to topple it via its Fall clip); Mushroom (Elite fans three spore bombs; Champion leaves a lasting spore patch and sheds small Mushrooms); ants (Elite Soldier; Champion the carrier with guards); spider minion (Elite leaps, bigger burst; Champion lays eggs). Prey elites are trophies: Great Stag fights when cornered, the rare Elder Stag never attacks. Bosses get no elites (phases instead)
  - Suggested, not decided: the three shipped skins become normal / Elite / Champion, replacing the earlier idea of skins as roles; the boar (2 skins) and deer need a tint, if the shaders allow one. Champions and bosses share one extra navigation graph for large bodies
- **Difficulty (user, 2026-12-07):** normal for now, but the user wants the game to feel a bit hard; difficulty must be easy to adjust later
  - Suggested, not decided: difficulty comes from groups, night and ammo pressure, not tight timing (not soulslike); knobs in one settings asset: tell length (×1.2 easy, ×0.8 hard), attackers at once, damage, enemy health, status build-up, elite chance; presets Easy / Normal / Hard, with Normal tuned toward the hard side once playtests allow
- **Build order (user, 2026-12-07):** build and test the creatures on their own first (their behaviour, without links to the environment), then arrange them into regions later
- Suggested, not decided: a behaviour, moveset and attack pattern for each of the eight Mushroom Forest creatures, with a build order (boar, deer, Toadstool, Mushroom, ants, spider minion, Giant Mushroom, Brood Mother) in a test scene `Proto_Enemies`: `docs/research/enemy-ecosystem/mushroom-forest-movesets.html`. The night boss there is the big Desk Dragons spider, called the Brood Mother
  - Open (???): two installed boss models are human-shaped (Vampire Boss, Spider Queen; the Spider Queen is answered below); the goblin look (Sidekick as built, or Lil_Pupinduy's Goblin Warrior and King); whether a bat's screech and archers on platforms cover "fire from the air" in the forests; frogs, goats, birds and bees have no source yet

#### Forests, ruins, a cave, the island and the misty plateau (user, 2026-12-05)

- **Three forests (user):** the open forest (the Mushroom Forest), behind it one dark forest, and a third fantasy forest: a glowing jungle built from BK's Pure Nature 2: Fantasy Jungle (bought and imported 2026-12-05). A separate dense forest was considered the same day and dropped: it is merged into the dark forest
- **Ruins and a cave come first (user);** the abandoned, creepy castle is left for later
- **An island in the middle of the Great Lake (user):** hard to reach in the early and mid game
- **The Highlands are a misty plateau (user):** the plateau and the fog are one region, the Highlands, not a new one
- Suggested, not decided:
  - The dark forest is the Deep Forest above under a new name, with light as its one rule: the player's lantern against the dark, and the goblins' lit camps as the bright places in it
  - Ruins and the cave are places inside regions, not regions: ruins as places of interest in both forests; one small cave near the crossing, where the Night Stalkers go at dawn, so carrying a light is learned in a small space first
  - The island: a landmark seen from the lakeside viewpoint; reached with the swim upgrade already planned for the river, with lake creatures as the danger on the way; ruins on it at first, and the spot kept for the castle
  - How the Highlands' mist plays: fog rolls in and out, so sight switches between far and a few metres; creatures are heard before they are seen; enemy sight shrinks in the fog as the player's does
    - Ref: Grounded — the Haze is a fog-filled corner of the yard
  - The third forest: far from home, where "stranger the further you go" fits; its glow must not undo the dark forest's rule or copy the Mushroom Forest's dusk clock, so it needs a main rule of its own; the pack's fungi, mycelium and roots also suit the cave. I had advised the lake island or a swap for an existing region instead of a ninth region; the user chose the region
  - A tenth region, if one is wanted (user's question, 2026-12-05). Suggested first: the Haunted Lands, a graveyard moor around the abandoned castle, so the castle left for later gets a home (skeletons, a Lich boss; the bestiary's dungeon outline and the owned castle and dungeon kits). Others: the Great Lake's shore and islands as a water region (built; BK Islands is owned), or a machine wasteland as the last region before the final zone, where the zombies and robots live (the reveal: the user's call)
    - From BK's catalogue (checked 2026-12-05, prices of that day): a Savanna ($50, not owned) as the tenth: open plains with the long sight lines the misty Highlands gave up, built like any other terrain region, and a bridge between the jungle and the Desert. Also from BK: Redwood (owned, not imported) for the dark forest's giant trunks, Islands (owned, not imported) for the lake island and its underwater plants, Crystal Caverns ($50) as the cave's kit, Pure Village ($40 on sale) for an abandoned village, Asian Valley (installed) as a free bamboo valley, and the free Pure Volumetric Fog to test for the Highlands (a plugin with an AI-made shader notice; COZY owns fog today)
  - Ref: 7 Days to Die 2.0 — each biome after the first has one hazard (smoke, heat, cold, radiation), its own gear against it and a consumable that buys time; the same shape as "one main rule each"
- Open (???): the third forest's name, place on the map and in the order, main rule, creatures (no jungle roster exists) and boss; are ruins and the cave places inside regions (assumed in [CORE.md](CORE.md#day-dusk-and-exploration)) and where do they sit; the forests' final names; how the island is reached and what is on it; whether the cave holds night caps by day; the asset picks (ruins are in the installed TriForge forest pack; the owned cave pack is from 2019 and not imported)

#### Postponed

- [TBD]: extra surprises (puffballs, bounce caps, fairy rings, spore days); secrets and easter eggs; the forest skills in the upgrade tree; the Deep Forest boss; when and how raids return; how edible creature drops and hunting fit the disguised-machine story (built as plain survival content until then)

### Map ideas for the map redesign (Phase 1, postponed)

- **Map size (user, 2026-12-05; set to 2 × 3 km on 2026-12-06):** first about 1.5 × 2.5 km, a rectangle longer north to south, home in the south, so the map can grow north later (in [CORE.md](CORE.md#world--companions)). I had estimated 1.5 × 1.5 km playable as enough for nine or ten regions (about 2.0–2.25 km²; nothing measured in a blockout)
  - Suggested, not decided:
    - 1.5 × 2.5 km playable inside a 2 × 3 km terrain of six 1 km tiles, with boundary mountains in the 250 m band around it; today's 1 km terrain stays as the south-west tile and new tiles come one Early Access update at a time
    - Two lanes north instead of one corridor, so a trip does not always cross the same first regions: a cold lane climbing in the west (Dark Forest, misty Highlands, Frozen Peaks, Glacier Zone) and a warm lowland lane in the east (Great Lake, Swamp, the third forest, a Savanna, Desert), with the Lava Mountains at the far north
    - The north edge is a pass that can open later, not a solid range
    - A day trip on foot reaches about 800 m of path from home (walk 3 m/s, sprint 6 m/s, about 9 minutes of daylight) and the north end is about 2.3 km away, so the far regions need the home portal
  - **Sizes (user, 2026-12-05, on the first positions proposal):** forests are 500 × 500 to 750 × 750 m; the Mushroom Forest and the Dark Forest about twice the size first drawn; the third forest a little smaller; the Great Lake about 400 × 1,000 m; regions close to the same size from south to north; no slot kept for a tenth region; impassable cliffs and mountains all round, as today; the map may grow to 3 km or more north to south and to 2 km wide
  - **Decided on the second proposal (user, 2026-12-06):** the map is 2 × 3 km, with a slightly smaller playable area inside the border cliffs; the Frozen Peaks and the Glacier Zone are one region; rocky zones replace the foothills; boss altars are shown on the map; ice next to fire reads as wrong; neighbours and the order of regions must make sense as nature and as progression
  - Four layouts (A–D) were proposed earlier on 2026-12-06; the user asked for a rework, below
  - **Third round (user, 2026-12-06), on the four layouts:**
    - The Great Lake wider and bigger, cutting the home meadow off from the regions on the east side
    - From home, the only way on is the Mushroom Forest
    - The Highlands and the Frozen Peaks keep their places (west and north-west)
    - The Lava Mountains in the north-east corner, separated from the Frozen Peaks by rocky mountains
    - No rocky canyons: a region of hills, stones and rocky paths instead (working name Rocky Hills)
    - Maybe another region of hills, meadows and grass fields, next to the Swamp and the Fantasy Jungle (working name Green Hills); with the Rocky Hills that makes ten regions
    - More rivers, streams, small lakes and ponds; maybe a second, medium lake
    - Clear borders and entrances for each region: rivers or streams, footpaths, or similar
    - A boss altar in the Mushroom Forest too
    - Small neutral areas, pretty like the home meadow, where the roads fork to neighbouring regions; the portals go there, 3–4 in all, not one per region
  - **Six layouts, proposed 2026-12-06 (the user picks; none decided):** [world-map-regions-proposal.html](../concepts/world-map-regions-proposal.html), built by `docs/concepts/source/world_map_options.py` from `world_map_layouts.py`. All have ten regions, home in the south-west closed in by the lake and the mountains, a stream or cliff line on every border with a bridge, gate or pass where the footpath crosses, 3–4 crossroads glades with a portal, and ponds in most regions
    - **1, The Horseshoe:** one road round the lake; the Jungle across the water from home is reached last on the east shore
    - **2, Twin Lakes:** Mirror Lake and the Green Hills in the middle; the Swamp is the far shore
    - **3, The Hidden Valley:** a lake arm runs east; the Jungle fills a closed valley with one land entrance, the Narrows
    - **4, The Great River:** a river from the glacier to the lake splits west from east, crossed on bridges
    - **5, The Crossroads:** one large central meadow where four regions meet; two ways out of the Mushroom Forest
    - **6, Jungle under the Volcano (my pick):** the Desert across the lake from home, the Jungle on the volcano's warm slopes, Lotus Lake where Swamp, Green Hills and Jungle meet
    - Suggested, not decided: the Green Hills and Rocky Hills bosses, like the Mushroom Forest's and the Jungle's, are open
  - **Fourth round (user, 2026-12-06): layout 1, The Horseshoe, with changes painted on it.** The redrawn map is in the same page, next to the sketch (kept in `docs/concepts/source/sketch_2026-12-06/`, with the layers cut from it)
    - Portal zones much smaller, at six marked forks; they need not be neutral areas, they blend into the regions as a fork to several regions
    - More streams, rivers, ponds and lakes, in the shape and size painted
    - A mountain range covering the Fantasy Jungle on the lake side
    - Uneven border mountains, not a perfect rectangle
    - Oases in the Desert
    - A bigger Great Lake with a big island, where the castle or tower of the final boss should stand (like Sauron's tower)
    - **Added (user, 2026-12-06):** a seventh portal on the final boss island; the dock at home and the boat to the Green Hills are removed, so the island is reached by its portal only
    - Suggested, not decided: portal 1 sits on the Dark Forest side of the stream, so the miniboss still guards the only way out of the Mushroom Forest; the Jungle keeps its bridge from the Green Hills as a second entrance; the island portal stands at the south end, a walk of about 330 m from the tower, and opens when every region boss is beaten
    - **Decided (user, 2026-12-06; in CORE.md and the roadmap):** the redrawn map, 1R, is the layout the new map is built from; it is saved in [world-map-layout-1R.md](../concepts/world-map-layout-1R.md) and today's map does not change yet
    - Open (???): the final boss tower on the island against the off-map final zone in CORE.md; seven portals against the 3–4 of the third round; the Jungle is now about 470 m wide, under the 500 m asked for forests
  - Open (???): which layout; the tile size; the length of the day
- **Layout 1R review (suggested 2026-12-06, the user asked how to make it more fun; none decided).** Numbers are the pins on [world-map-layout-1R-suggestions.jpg](../concepts/world-map-layout-1R-suggestions.jpg)
  - **1. The tower shows progress:** each region boss beaten lights one fire on the tower, seen from home and from every shore, so the world shows how far the player is with no HUD. The tower can hold the teleport to the off-map final zone, which keeps CORE's final zone and the user's tower. Ref: Subnautica — no map; the wrecked Aurora, seen from almost anywhere on the surface, is the landmark players steer by
  - **2. (Set aside: the user removed the boat on 2026-12-06.) The lake is played in three steps:** something in the deep water stops swimming across; a raft that keeps to the west shore (home to the Lake Corner), then a boat (the Jungle Gate), and the tower only with every Boss Ring
  - **3. (Set aside with 2: it needs a boat.) A water cave through the Jungle ridge:** a boat-only back door into the Jungle, which makes the ridge a place and gives the cave a spot. The Jungle's glow shows over the ridge at night from home
  - **4. Out by portal, home by water:** portals take the player out but not the haul back; every painted river runs to the Great Lake, so a raft ride down a river is the fast, one-way trip home with loot. Six portals then do not remove the journey. Ref: Valheim — ore and metal bars cannot pass portals, so boats and carts stay in use; some players call it padding, so keep the ride short and eventful
  - **5. Broken bridges:** each stream border has its one marked entrance and one broken bridge, repaired with that region's materials, as a permanent shortcut. First one: Mushroom Forest to the Lake Corner, repairable once the miniboss is beaten, which answers the open point on portal 1 and shortens the first walk of every trip
  - **6. Lookouts:** one high point per region; climbing it draws that region on a paper map (fits the HUD earned back). The Highlands' south edge, above the Dark Forest and the lake, is the big one
  - **7. The oases are the Desert's route:** the Desert's rule is thirst, and the player crosses from oasis to oasis; one is dry, one is guarded, one hides something
  - **8. Camps at the forks:** a campfire lit at a portal fork lets the player sleep out, with worse rest than at home, so the far regions are a two-day trip and not a race against dusk
  - Concern: portals 1 and 4 both join the Dark Forest and the Swamp, 500 m apart; the broken bridge in 5 gives portal 1 its own job
- **Rivers and streams on layout 1R (user, 2026-12-06).** The user painted the network: rivers on seven region borders, streams inside the regions, twelve ponds under waterfalls. User's numbers: streams 5–10 m wide and 1–2 m deep, shallow enough to cross; rivers 15–30 m wide, deeper, almost impossible to cross; open to better numbers. Suggested, not decided: streams 4–8 m and 0.3–0.8 m deep, rivers 16–24 m and 2.5–4 m deep with a current, because the player wades only to 1.3 m today. Table in [world-map-layout-1R.md](../concepts/world-map-layout-1R.md) → "Rivers and streams".
- **Heights, water depth and waterfalls on layout 1R (user asked 2026-12-06; draft, none decided).** Pictures, tables and the access check: [world-map-layout-1R-heights.md](../concepts/world-map-layout-1R-heights.md)
  - User: the map must not be flat (hills, small mounts, rolling hills, low points, ridges); every region must stay reachable; water depths (Great Lake 15–20 m, ponds 7–12 m, rivers 4–8 m, streams 1–2 m and passable); waterfalls from the border or high mountains into ponds
  - Drafted: three height bands (lowlands under 60 m, Rocky Hills and Desert in the middle, Highlands, Lava Mountains and Frozen Peaks up to 254 m), roads as graded ramps, ten waterfalls
  - Suggested, not decided: streams up to 1.2 m and not 2 m (the player's head would be under); river depth follows river width (3–5 m for the painted widths); no underwater bed steeper than 30°; keep five or six waterfalls; snow starts at one height (about 130 m) so the Frozen Peaks read from far away; put the cave behind a waterfall; pick exit portal sites by height (one on a hilltop, one in a hollow) so the one-minute defence plays differently
  - Open (user): the player walks on the bed in deep water, so the tower island can be reached under the lake; deep water needs a rule
- **Portal rules (user, 2026-12-06): one-way or two-way?** The user's concern: with two-way portals the player can leave any danger at once, ferry loot home and skip the dusk, and the extraction feeling is lost.
  - **Decided (user, 2026-12-06): entrance portals and exit portals.** Moved to [CORE.md](CORE.md#day-dusk-and-exploration) → Portals and to the roadmap on 2026-12-06: this is what gets built
    - Entrance portals stand at the zone forks, as on layout 1R; there is no going back through them
    - Each zone has 5–6 fixed exit sites; 2–3 of them are picked as that zone's exits, and an open exit shows a column of light
    - An exit is never next to a fork
    - Leaving is a fight: the player triggers the exit portal, then defends against the enemies that come for 1 minute while it activates. An upgrade can shorten the time later. The aim is an extraction that is never easy
    - Beating the region boss opens an exit at the altar
    - Suggested, not decided: re-roll the 2–3 open exits at dawn; one of them always deep in the zone; an exit is spent for the day once used, which caps ferrying; the defence reuses the wave spawning built for the night raids, with the zone's own creatures; an interrupted activation (the player leaves the site or goes down) starts again
    - Ref: Escape from Tarkov — each map has many fixed extraction points and a raid gives the player a few of them, changing from raid to raid
    - Ref: Helldivers 2 — calling the shuttle starts a defence of about two minutes at the landing zone; the wait is the climax of a mission
    - Open (???): do exits close at dusk or stay open at night; when the open exits are re-picked; does the Mushroom Forest, which has no fork portal, get exits; what the island portal does
  - **Earlier suggestion, replaced by the decision above:** two-way portals with a wake of 30–45 s, closing at dusk, one trip home a day, calmer after the region boss
  - **Other ways considered, not taken:**
    - One-way out, walk home: the purest, but the Jungle is 3.5 km of path, about 19 minutes at a walk against about 10 minutes of daylight; it needs camps or shortcuts, and suits the near regions only
    - A weight limit on the way home (Ref: Valheim, already under Fast-travel portal): simple, but reads as padding when the walk has nothing in it
    - A paid return (a charge crafted from region materials): a tax more than a decision; usable as an extra on top of the recommended rules
- **Region variation (user, 2026-12-05):** highlands, mountains and rocky valleys from the BK packs, to vary the regions
  - Suggested, not decided:
    - They are landforms, not regions: no creatures, boss or main rule of their own. Use them as variants inside a region and as the land between regions, which the bigger map has room for (about 2 km² of regions on 3.75 km²)
    - Three levels: a region (rule, creatures, boss), an area variant inside it (its own landform and look, one or two places of interest, the region's creatures), a place (the cave, ruins)
    - Each landform changes a fight: a ridge gives high ground and long shots, a rocky valley is a corridor with cover and ambushes, a plateau is reached by a climb or a pass
    - BK packs: Mountains (installed) for ridges and passes between the lanes, in place of invisible walls; Asian Mountains (installed, unused) for a valley of rock pillars; Mesa Desert (owned) for canyons; Highlands ($50) for curved plateaus; the first Pure Nature (owned, not imported) has ruins and modular rocks
  - Open (???): variants inside regions, or regions of their own
- **World review (suggested 2026-12-05, the user asked for concerns with workload set aside; none decided):**
  - **Home needs a job while raids are off:** every region sends something visible home (an animal or crop, a station, a trophy), so the farm grows with the map and is not only a shop between trips
  - **Finding the way with no minimap:** one tall landmark per region seen from far, the Lava Mountains' glow at the far north as the compass, and water that leads home (rivers run south to the Great Lake). Today's outlet river runs north, so this is a layout choice
  - **Loops, not one long corridor:** each region's miniboss or boss opens a way back for good (as the Mushroom Forest's side crossing does): a raft down the river, a zipline, a cave under a ridge. Portal pads are found on foot in each region before they work, so the first walk is kept
  - **A region's rule changes the gunfight, not only a meter:** fog makes fights by ear, the dark makes light a choice. Frozen Peaks: steep ground, wind, and gunshots that bring snow down. Glacier Zone: flat ice, cracks, whiteout, things under the ice
  - **The world remembers:** each region has a state before and after its boss (calmer, a shortcut, a new thing to find), and each region shows one thing the player cannot reach yet, so early regions are worth coming back to
  - **Forest order:** the third forest sits later in the warm lane, so the first three regions are not three forests in a row
  - **Play one trip before drawing nine regions:** region sizes, the 5–6 minute trip and the 800 m day reach are untested numbers. A grey walk of the whole 1.5 × 2.5 km at real speeds comes before any art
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
- For the regions (user, 2026-12-01): weak creatures turning timid once the player is strong, mushrooms as bait or thrown poison, silly mushroom effects (a tiny or giant player, phantoms), fire pits as safe spots at night, a miniboss tuned so only a speed mushroom outruns it, a smaller trial build before the Mushroom Forest's first version
- A setting for players who fear spiders (swapped spider models) — not wanted (user, 2026-12-01)
- Spending raw resources with no recipes — crafting has a workbench with tiers
- Tired (fight-streak penalty) — ammo cost already limits fighting every night
- Field campfire when caught outside at dusk — not wanted
- "Days without incident" streak sign with a growing bonus — not wanted
- Run-ending death — death costs loot, never the run, like Escape from Duckov
- A barricade at the bridge as the night's front line — goblins cross the river anyway (user, 2026-10-31)
- A daytime leash at the bridge — an enemy chasing the player can follow across (user, 2026-10-31)
- Food buffs replacing the Hunger meter — Hunger stays (user, 2026-11-07)
