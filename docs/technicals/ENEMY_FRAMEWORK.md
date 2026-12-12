# Enemy framework

How enemy behaviour is put together since the framework pass (user, 2026-12-12: items 115–158). Read this before adding an
enemy kind or a behaviour; the enemy AI skill (`.agents/skills/aipocalypse-enemy-ai`) has the contracts tasks rely on, and
ARCHITECTURE.md → AI the history of each rule.

## The idea

A kind is **data on shared parts**, not code. Tasks never know which kind they run: they read the kind's settings assets
and the brain's state. New moves are attack data and effects, new ways to move are legs, new reactions are rules. Every part
is optional per kind (an empty field = off) and switchable for all in `EnemySystemSettings`.

## Parts

| Part | Where | What it does | Per kind | Off for all |
|---|---|---|---|---|
| Brain | `EnemyBrain` | life, think gate, target, reactions; holds the three parts below | `EnemyDefinition` | — |
| Senses | `EnemyBrain.Senses` (`EnemySenses`) | spot meter, search, bodies, hearing, provoke, spotted beat | definition's sense fields | — |
| Combat | `EnemyBrain.Combat` (`EnemyCombat`) | pending attack, cooldowns, tokens, slots, blows, throws, effects | `MeleeSettings` | — |
| Mods | `EnemyBrain.Mods` (`EnemyModifiers`) | rank / elite, boss phases, broken parts, tags, timed buffs, rage | `Ranks`, `Boss`, `Rage` | — |
| Legs | `EnemyBrain.Legs` (`IEnemyLegs`) | moving: `EnemyMover` (A*) on the ground, `AirLegs` in the air | `Flight` + `AirLegs` on the prefab | — |
| Tags | `CreatureTag` (`_Common/Combat`) | 32 flags: live state, rage, broken parts, status; attacks `Requires` / `BlockedBy` / `Grants`, `Hitbox.OpenWhile` | data | — |
| Attack scoring | `AttackScore` / `AttackContext` | curves on distance, angle, health, allies, height, time since last multiply an attack's weight | `EnemyAttack.Score` | (empty curves = none) |
| Attack effects | `AttackEffects.cs` | summon, buff, heal, tag when a blow lands; `AttackKind.Cast` = effects only | `EnemyAttack.Effects` | — |
| Reactions | `EnemyReactions` | trigger → response rules (search, call, alarm, flee, roar, tag, notice) | `Reactions` | `DefaultReactions` (empty = built-in) |
| Packs | `EnemyPacks` | a group spawned together: leader, roles, shared spot, rout on the leader's death | card `GroupSize` | `Packs` |
| Spots | `SpotQuery`, `EnemySpot` | scored spots round a target (shoot, flank, hide, hold); marked level spots | `Spots` | `DefaultSpots` (empty = none) |
| Ecology | `EnemyEcology` | faction fights, leash (calm, heal, go home), sleep hours | `Ecology` | `Ecology` |
| Flight | `EnemyFlight`, `AirLegs`, `FlightSystem` | take-off / landing rules, swoops, dives, crash, falling bodies | `Flight` | — |
| Canopy | `CanopyMap`, `TreeCrown` | tree crowns hide the player from eyes above; flyers keep above them | — | `Canopy` |
| Ground markers | `EnemyCombat.MarkGround` | where a big blow lands shows during its warning | `EnemyAttack.MarksGround` | `GroundMarkers`, `MarkGroundFromScale` |
| Detail levels | `EnemyManager` → `EnemyBrain.Detail` | far enemies look less often, skip model turning (plus far thinking) | — | `DetailLevels` |
| Debug overlay | `EnemyDebugOverlay` (`lab.debug`) | label per enemy (rank, tags, role, detail, flight, rage, attack) + lines to leader and last known spot | — | — |

## Adding a kind

1. **Try it as a placeholder first**: add an `EnemyRecipe` to `AgentScripts/Enemies/Placeholders.cs` (body shape, stats, tree,
   attacks, parts, a hook per settings asset) and run `Placeholders.All`. `EnemyKit.Placeholder` builds
   `Content/Enemies/_Placeholders/<Name>/` with its definition, settings, prefab (primitives, hit parts, eyes, legs) and card.
2. Tune it in its assets in the Creature Lab (`lab.spawn <name>`, `lab.debug`, `AgentScripts/Enemies/ProbeFramework.cs`).
3. **The model**: a builder like `BuildMushrooms` uses the shared `EnemyKit` steps (entity, wiring, loot body, card) and adds
   only what is about the model (clips, grips, hit zones on bones, eyes); the recipe's assets carry over.

Prefer data over a tree, a tree over a task (the enemy AI skill §3). Trees: `Melee` (most kinds, also flyers and casters),
`Ambush`, `Ranged` (unused by today's kinds), `Wander`.

## Placeholders (2026-12-12)

| Kind | Shows | Notes |
|---|---|---|
| Packling | packs (3–5, ranked), rout on the leader's death | Beasts faction |
| Charger | committed charge, ground marker, miss stumble, distance score | Beasts |
| Ambusher | the Ambush tree: buried at home, pounces | short SpotRange |
| Spitter | throws, shooting spots, perches (height weight) | |
| Summoner | `Cast` attacks: summon Packlings, war cry buff, bolts; keeps away | Beasts |
| Bat | pure flyer flock, swoops, wing break crash | |
| Drake | hybrid: ground bite / tail swipe (angle score), take-off when hurt or out of reach, air spit and swoops, rage dive that lands, crash | Dragons faction (hostile to Beasts) |
| Giant | 6 m boss: rage loop, chest weak spot open while Exposed (its slam) or Tired, breakable arm (ArmBroken blocks the overhead), boss phases with adds, leash | Huge navmesh |

## Performance

- No new per-enemy `Update`: flyers are ticked by `FlightSystem` (only those up or falling), ecology and senses run inside
  the brain's think, spot queries have a per-frame budget (`SpotQuery`, 6 a frame) and are cached by the tasks (3 s).
- Tag checks are one AND; timed tags and buffs are fixed arrays; reaction rules are cached per trigger; packs are pooled.
- `AirHeightMap` and `CanopyMap` are built lazily and cached (one sphere cast per 4 m cell; terrain trees read once).
- Detail levels: mid (`MidDetailDistance` 30 m) looks 1.5× less often, far (60 m) 3× and skips model turning.

## Traps

- **A MonoBehaviour or ScriptableObject class must live in a file of its own name** (Unity maps scripts by file). A component
  declared in another file saved as a missing script, corrupted the play-mode scene backup and crashed the editor
  (2026-12-12); assets of such a class lose their `m_Script`.
- **Unity can't serialize 64-bit enums**: `CreatureTag` is a `uint` with 32 flags. Append or reuse a free `Custom` flag;
  never renumber (assets store the bits).
- `script run` compiles one file: shared builder code lives in the editor assembly (`Assets/_Game/_Editor/Enemies`).
