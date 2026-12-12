# Enemy stats

Every enemy's main stats in one place (user, 2026-12-12), and which ones go into the game. Enemies are built and tuned in the
Creature Lab first; the campaign picks from them later.

- **In game:** the user's column. Write `yes` for a kind or type picked for the campaign; everything starts at `no`.
- **Built kinds** come from the assets: refresh them after tuning with
  `unity command script run --file AgentScripts/Enemies/EnemyStatsTable.cs --entry EnemyStatsTable.Write`. It rewrites only
  the table between the markers and keeps each kind's In game mark.
- **Proposed** rows are the roster proposal of 2026-12-10 ([docs/research/bestiary/nhance-roster-2026-12-10.html](../research/bestiary/nhance-roster-2026-12-10.html)):
  planned role, size, group and kill time, not built yet. "My pick" is the proposal's recommendation (keep, change, cut).

## Ranks

Ranked kinds come in ranks I, II and III (user, 2026-12-12). Each rank is bigger, tougher and adds a move, and wears its own
colour: green I, blue II, red III, so red is always the top rank. Health bars show the rank as I–III pips in the same
colours. Bosses have no ranks. The numbers live in `Data/Enemies/EnemyRanks.asset` (most kinds), `EnemyRanks_Heavy.asset`
(big kinds that are already tough) and `EnemyRanks_Ranged.asset` (shooters that keep away and dodge); code:
`EnemyRankSettings`, `RankLook`, `EnemyAttack.Ranks`. A kind can also cap one melee blow (`MaxBlowDamage`: the Guardian 60).

| | Rank I | Rank II | Rank III |
| --- | --- | --- | --- |
| Chance (weight) | 70 | 25 | 5 |
| Size | ×1 | ×1.12 | ×1.25 |
| Health (standard / heavy / ranged) | ×1 / ×1 / ×1 | ×1.6 / ×1.3 / ×1.4 | ×2.5 / ×1.7 / ×1.9 |
| Damage (standard and ranged / heavy) | ×1 / ×1 | ×1.2 / ×1.15 | ×1.4 / ×1.3 |
| Walk and run speed | ×1 | ×1.05 (keeps the stride) | ×1.1 |
| Stagger taken | ×1 | ×0.77 | ×0.5 (shrugs off light rifle hits) |
| Extra loot rolls | 0 | +1 | +2 |
| Eyes | own | own | violet glow |

## Built kinds

Heights are as built, without random size per spawn; the kill column is steady body hits from the reference rifle with
perfect aim and no armour (EnemyToughnessTests checks each rank's band). Rank (weight) is the chance a spawn is that rank.

<!-- built:start -->
| Kind | Height (m) | Rank | HP | Damage / hit | Run (m/s) | AK47 body kill (s) | Loot rolls | Moves | In game |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| KoboldKnight | 1.84 | — (elite 10 %: HP ×2, dmg ×1.5) | 400 | 22 | 4 | 1.9 | 3 | jab, stepping slash, shield bash, overhead smash | no |
| KoboldThief | 1.9 | — (elite 10 %: HP ×2, dmg ×1.5) | 150 | 10 | 5 | 0.7 | 1 | slash, twin slash, leaping strike, dagger throw | no |
| KoboldWarrior | 1.78 | — (elite 10 %: HP ×2, dmg ×1.5) | 300 | 20 | 4.5 | 1.4 | 2 | thrust, sweep, lunge | no |
| MushroomGuardianFighter | 1.71 | I (70) | 900 | 35 | 3.1 | 4.4 | 4 | hook, backhand, uppercut, double smash, ground pound, lunging uppercut | no |
|  | 1.91 | II (25) | 1170 | 40 | 3.3 | 5.8 | 5 | hook, backhand, uppercut, double smash, spore pound, lunging uppercut |  |
|  | 2.13 | III (5) | 1530 | 46 | 3.4 | 7.6 | 6 | hook, backhand, uppercut, double smash, spore pound → second pound, lunging uppercut |  |
| MushroomMinionArcher | 1.58–1.71 | I (70) | 160 | 14 | 4.2 | 0.7 | 1 | arrow | no |
|  | 1.77–1.91 | II (25) | 224 | 17 | 4.4 | 1.1 | 2 | aimed arrow |  |
|  | 1.97–2.14 | III (5) | 304 | 20 | 4.6 | 1.5 | 3 | aimed arrow, volley |  |
| MushroomMinionFighter | 1.2–1.3 | I (70) | 260 | 12 | 4.2 | 1.2 | 1 | hook → (50 %) combo cross, cross, lunging punch | no |
|  | 1.34–1.45 | II (25) | 416 | 14 | 4.4 | 2.0 | 2 | hook → combo cross → (85 %) combo finisher, cross, lunging punch |  |
|  | 1.5–1.62 | III (5) | 650 | 17 | 4.6 | 3.2 | 3 | hook → combo cross → combo finisher, cross, lunging punch, charging tackle |  |
| Placeholder_Ambusher | 1.0 | — | 140 | 16 | 9 | 0.6 | 1 | pounce, bite | no |
| Placeholder_Bat | 0.45 | — | 30 | 6 | 8.8 | 0.1 | 1 | swoop bite | no |
| Placeholder_Charger | 1.41 | — | 260 | 18 | 10.5 | 1.2 | 1 | charge, gore | no |
| Placeholder_Drake | 1.44 | — | 450 | 20 | 8 | 2.2 | 1 | bite, tail swipe, spit, spit volley, swoop claw, dive slam | no |
| Placeholder_Packling | 1.16 | I (70) | 60 | 8 | 8.5 | 0.2 | 1 | swipe, lunge | no |
|  | 1.29 | II (25) | 96 | 10 | 8.9 | 0.4 | 2 | swipe, lunge |  |
|  | 1.44 | III (5) | 150 | 11 | 9.4 | 0.7 | 3 | swipe, lunge |  |
| Placeholder_Spitter | 1.2 | — | 90 | 12 | 6.5 | 0.4 | 1 | spit | no |
| Placeholder_Summoner | 1.92 | — | 180 | 14 | 7 | 0.8 | 1 | summon, war cry, bolt | no |
| WanderCapsule | 2.0 | — | 100 | 0 | 2 | 0.4 | 1 | — | no |
| KoboldWarchief | 2.49 | — | 1500 | 30 | 4.6 | 7.4 | 5 | jab, stepping slash, shield bash, overhead smash | no |
| Placeholder_Giant | 6.02 | — | 3000 | 30 | 5 | 14.9 | 5 | slam, overhead smash, sweep, stomp | no |
<!-- built:end -->

## Measured

Real fights in the Creature Lab, rewritten by `AgentScripts/Enemies/LabAutoplay.cs` → `LabAutoplay.Sweep` (Play in
Prototype_Functionalities first). Its bot aims like a person (`+human`: reaction delay, a hand that trails moving targets, bursts),
so these are closer to play than the AK47 kill times above, which assume every round lands.

<!-- measured:start -->
Measured 2026-12-12 by `LabAutoplay.Sweep` (stand+ads+human, one enemy starting 18 m away and already hunting, the player kept at full health so the fight runs to the end). Kill time is from the first shot; their damage per second is what they dealt over the whole fight (100 HP lasts 100 / that). Hits / shots counts each shotgun pellet that hit.

| Kind | Rank | Gun | Kill time | Hits / shots | Hits taken | Damage taken | Their damage/s |
|---|---|---|---|---|---|---|---|
| MushroomMinionFighter | I | AK47 | 3.6 s | 14 / 27 | 0 | 0 | 0.0 |
| MushroomMinionFighter | I | PumpShotgun | 6.4 s | 27 / 10 | 0 | 0 | 0.0 |
| MushroomMinionFighter | II | AK47 | 5.5 s | 21 / 25 | 0 | 0 | 0.0 |
| MushroomMinionFighter | II | PumpShotgun | 5.7 s | 42 / 8 | 0 | 0 | 0.0 |
| MushroomMinionFighter | III | AK47 | 11.1 s | 31 / 45 | 2 | 25 | 2.2 |
| MushroomMinionFighter | III | PumpShotgun | 9.3 s | 67 / 13 | 1 | 21 | 2.3 |
| MushroomMinionArcher | I | AK47 | 1.3 s | 8 / 11 | 0 | 0 | 0.0 |
| MushroomMinionArcher | I | PumpShotgun | 6.8 s | 14 / 10 | 2 | 20 | 2.9 |
| MushroomMinionArcher | II | AK47 | 4.7 s | 12 / 20 | 0 | 0 | 0.0 |
| MushroomMinionArcher | II | PumpShotgun | 14.7 s | 22 / 20 | 2 | 24 | 1.6 |
| MushroomMinionArcher | III | AK47 | 3.3 s | 16 / 22 | 1 | 14 | 4.2 |
| MushroomMinionArcher | III | PumpShotgun | 7.9 s | 31 / 11 | 0 | 0 | 0.0 |
| MushroomGuardianFighter | I | AK47 | 9.0 s | 44 / 49 | 0 | 0 | 0.0 |
| MushroomGuardianFighter | I | PumpShotgun | 10.3 s | 86 / 14 | 0 | 0 | 0.0 |
| MushroomGuardianFighter | II | AK47 | 11.3 s | 49 / 51 | 0 | 0 | 0.0 |
| MushroomGuardianFighter | II | PumpShotgun | 10.9 s | 99 / 15 | 0 | 0 | 0.0 |
| MushroomGuardianFighter | III | AK47 | 12.2 s | 52 / 61 | 1 | 32 | 2.6 |
| MushroomGuardianFighter | III | PumpShotgun | 11.4 s | 121 / 16 | 9 | 62 | 5.4 |
<!-- measured:end -->

## Proposed (roster 2026-12-10)

| Type | Family | Role | Size | Group | Tier | Target kill (AK body) | Model (pick) | My pick | Built | In game |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Kobold Knight | Kobold warband | Tank | M (1–2.2 m) | Squad lead | Line | 1.5–3 s | Kobold_Knight | keep | yes | no |
| Kobold Warrior | Kobold warband | Melee | M (1–2.2 m) | Pair / squad | Line | 1–2 s | Kobold_Warrior | keep | yes | no |
| Kobold Thief | Kobold warband | Hybrid | M (1–2.2 m) | Pair | Line | 0.5–1 s | Kobold_Thief | keep | yes | no |
| Kobold Firecaller | Kobold warband | Magic | M (1–2.2 m) | 1 per squad | Line | 0.8–1.5 s | Kobold_Thief | keep | no | no |
| Mushroom Minion Fighter (roster: Cap Fighter) | Mushroom ring | Melee | M (1.2–1.6 m by rank) | Pair / 2–4 | Line | 0.8–1.5 s (rank I) | MushroomMinion | change | yes | no |
| Mushroom Minion Archer (roster: Spore Archer) | Mushroom ring | Ranged | M (1.2–1.6 m by rank) | Pair behind fighters | Line | 0.5–1 s | MushroomMinion | keep | yes | no |
| Spore Caster (later: user, 2026-12-11) | Mushroom ring | Support | M (1.4 m) | 1 per ring | Line | 0.8–1.2 s | MushroomMinion | keep | no | no |
| Mushroom Ghoul | Mushroom ring | Ambusher | M (1.7 m) | 3 sleeping | Line | 0.8–1.5 s | MushroomGhoul | keep | no | no |
| Mushroom Guardian Fighter (roster: Mushroom Guardian) | Mushroom ring | Heavy melee | M (1.7–2.1 m by rank) | Solo, leads the ring | Elite | 3.5–6 s (rank I) | MushroomGuardian | keep | yes | no |
| Swamp Imp | Swamp brood | Magic | M (1.9 m) | 2–3 | Line | 0.8–1.5 s | SwampImp | keep | no | no |
| Bog Walker | Swamp brood | Summoner | M (2.0 m) | Solo + others | Line | 1–2 s | BogWalker | keep | no | no |
| Acid Slug | Swamp brood | Tank | L (2.4 m) | Solo | Elite | 4–6 s | Slug | keep | no | no |
| Mire Serpent | Swamp brood | Ambusher | L (3 m) | 1–2 in water | Line | 1.5–3 s | SwampSerpent | change | no | no |
| Wing Viper | Swamp brood | Flyer | M (2.5 m span) | Pair | Line | 0.8–1.5 s | SwampViper | change | no | no |
| Swamp Giant | Swamp brood | Hybrid | L (3.5 m) | Solo | Mini-boss | 8–12 s | SwampGiant | keep | no | no |
| Woodling | Forest wardens | Melee | M (1.6 m) | Swarm 5–10 | Fodder | 0.3–0.6 s | WoodMinion | cut | no | no |
| Snapjaw | Forest wardens | Ambusher | M (2 m) | 2–4 in bushes | Line | 1–2 s | PlantMonster | keep | no | no |
| Mandragora | Forest wardens | Stationary | M (2.3 m) | Solo, among others | Line | 0.5–1 s | Mandragora | keep | no | no |
| Root Mage | Forest wardens | Support | M (1.9 m) | 1 per group | Line | 1–2 s | RootMage | keep | no | no |
| Forest Spirit | Forest wardens | Magic | M (1.4 m) | Pair | Line | 0.8–1.5 s | ForestSpirit | change | no | no |
| Bloom Horror | Forest wardens | Hybrid | L (2.5 m) | Solo | Elite | 4–6 s | BloomMonster | keep | no | no |
| Forest Golem | Forest wardens | Tank | L (3 m) | Solo | Elite | 5–8 s (core: 2–3 s) | ForestGolem | keep | no | no |
| Wolf Pack | Beasts | Melee | M (1–2.2 m) | Pack 3–5 + Alpha | Line | 0.6–1 s | Wolf | keep | no | no |
| Grizzly | Beasts | Charger | L (2.6 m) | Solo | Elite | 4–6 s | Bear | keep | no | no |
| Tusk Boar | Beasts | Charger | M (1–2.2 m) | 2–3 | Line | 0.8–1.2 s | Boar | change | no | no |
| Shadow Cat | Beasts | Ambusher | L (2.5 m long) | Solo, night | Elite | 3–5 s | Tiger | keep | no | no |
| Spiderlings | Beasts | Swarm | S (0.8 m) | Swarm 6–12 | Fodder | 0.2–0.4 s | Spider | change | no | no |
| Wasp Swarm | Beasts | Flyer | S (0.6 m) | Swarm 4–8 + hive | Fodder | 0.2–0.4 s | Wasp | cut | no | no |
| Shell Crab | Beasts | Tank | L (2.2 m) | Solo / pair | Elite | 5–7 s (back: 2 s) | CrabHermit | keep | no | no |
| Razorwing | Beasts | Flyer | M (2.4 m span) | Pair | Line | 0.6–1 s | Eagle | change | no | no |
| Bear-folk Javelineer | Beasts | Ranged | M (2 m) | Pair + spearmen | Line | 1–1.5 s | BearMinion | keep | no | no |
| Thornback | Beasts | Charger | L–H (4.5 m) | Solo | Mini-boss | 10–15 s | NatureMonster | keep | no | no |
| Goblin Grunt | Goblinoids, giants, constructs | Melee | M (1.5 m) | Pack 3–6 | Fodder | 0.4–0.8 s | GoblinMale | cut | no | no |
| Hive Warrior | Goblinoids, giants, constructs | Tank | M (1.9 m) | Squad 3 + caster | Line | 1.5–2.5 s | InsectMonster | keep | no | no |
| Hive Caster | Goblinoids, giants, constructs | Magic | M (1.9 m) | 1 per squad | Line | 1–1.5 s | InsectMonster | keep | no | no |
| Lizardfolk | Goblinoids, giants, constructs | Melee | M (2 m) | Pair | Line | 1–1.5 s | Lizard | change | no | no |
| Fire Imp | Goblinoids, giants, constructs | Magic | M (2 m) | 1–2 | Line | 1–1.5 s | ForestImp | keep | no | no |
| Werewolf | Goblinoids, giants, constructs | Melee | L (2.4 m) | Solo, night | Elite | 4–6 s | Werewolf | keep | no | no |
| Cyclops | Goblinoids, giants, constructs | Melee | L (3.2 m) | Solo | Elite | 5–8 s (eye: 2 s) | Cyclops | keep | no | no |
| Iron Golem | Goblinoids, giants, constructs | Tank | L (3 m) | Solo | Elite | 6–9 s (vents: 3 s) | MechaGolem | keep | no | no |
| Crystal Elemental | Goblinoids, giants, constructs | Magic | L (2.4 m) | Solo | Elite | 4–6 s | CrystalElemental | change | no | no |
| Satyr Reaver / Shaman | Goblinoids, giants, constructs | Hybrid | M (2.2 m) | Pair: one of each | Line | 1–2 s | Satyr | keep | no | no |
| Sand Burrower | Goblinoids, giants, constructs | Ambusher | L (3 m) | Solo | Elite | 3–5 s | DesertSerpent | change | no | no |
| Whelp Swarm | Dragon kin | Flyer | S (1.2 m) | Swarm 3–6 | Fodder | 0.4–0.8 s | DragonWhelp | cut | no | no |
| Drake | Dragon kin | Flyer | L (4 m) | Solo | Mini-boss | 10–15 s | Drake | keep | no | no |

### Bosses (proposed)

| Boss | Size | Model | Arena | Phases | My pick | Built | In game |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Elder Dragon | E (20 m+ span) | ElderDragon | An open ruin or a cliff top, with pillars to hide behind. | 3 | keep | no | no |
| Dragon | H (12 m span) | Dragon | A valley with rocks for cover. | 3 | cut | no | no |
| Heartwood Colossus | H (8 m) | ForestGolem | A ring of old trees. | 3 | keep | no | no |
| Bog King | H (6 m) | SwampGiant | A flooded clearing, the water rising. | 3 | keep | no | no |
| Brood Mother | H (6 m) | Spider | A cave with egg sacs on the walls. | 3 | keep | no | no |
| Shellback | H (5 m) | CrabHermit | A beach or a riverbed. | 3 | change | no | no |
| One-Eye | H (5 m) | Cyclops | A quarry with boulders. | 3 | keep | no | no |
| The Worm | E (15 m) | DesertSerpent | Open dunes or a dry riverbed. | 3 | change | no | no |
| Satyr Warlord | L (3.5 m) | Satyr | A camp with a war drum. | 3 | keep | no | no |
| Kobold Warchief | L (2.6 m) | Kobold_Knight | The Creature Lab (built as a test boss). | 3 | change | no | no |