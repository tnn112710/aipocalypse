---
name: aipocalypse-characters
description: Characters from any vendor in aipocalypse — model vs entity prefab, animator parameter contract, CharacterKit, EnemyAnimator, prefab variants, verifying looks and animation. Use for adding, swapping or animating an enemy, NPC, companion, animal or boss model.
---

# Characters in aipocalypse

A character is two things kept apart:
- a **model prefab**, which is the vendor's look, rebuilt or swapped at will;
- an **entity prefab**, which holds our components, nests the model, and is what scenes and spawners use.

Vendor skills make models: **tools-unity-synty-characters** for Synty. This skill turns any model into a working character and keeps the vendors interchangeable. Behaviour (trees, navigation, spawning) is **aipocalypse-enemy-ai**.

Worked example, built with this skill: the three Kobolds, **`Content/Enemies/KoboldKnight/`, `KoboldWarrior/`, `KoboldThief/`** (NHance Kobold Pack, Humanoid rigs, each kind on its own FBX clips; user, 2026-12-09, after the old enemies were deleted). Each is an entity prefab nesting `Model/<Name>_Model.prefab`, built by `AgentScripts/Characters/Kobolds/BuildKobolds.cs` (`BuildKobolds.All`) after CharacterKit builds each `<Name>.animspec.txt` there. Stats live in the kind's ScriptableObjects (`<Name>.asset`, `<Name>_Melee.asset`, `<Name>_Sounds.asset`): the builder only seeds them when it creates them (`--args '[true]'` writes its table over them again) and owns only prefab-level values (FollowerEntity turn speeds, colliders, eyes). None is placed in a scene: the Creature Lab and `enemy.spawn koboldknight` spawn them through `SpawnService`. A second example, scaled at the root: the three Mushrooms (NHance Nature Bundle, `AgentScripts/Characters/Mushrooms/BuildMushrooms.cs`; minions 0.756 × a per-life `EnemyDefinition.SizeRange` roll, the Guardian 0.94), whose animspec bands are in the unscaled model's m/s (`EnemyGaitTests` divides by the body scale across the size roll).

## 1. What exists

| Piece | Where | Role |
| --- | --- | --- |
| `EnemyAnimator` | `_Core/EnemySystem/` | On the enemy root: `_animator` (the Model's Animator), `_fidgets` (fidget states in the controller). Writes the contract parameters. No `Update`. |
| `LocomotionAnimation` | `_Core/EnemySystem/` | Plain C# rules: where to look, lean, when to fidget, from speed and turn rate. EditMode-tested. |
| `EnemyAnimationManager` | `_Core/EnemySystem/` | `ITickable` registered by `EnemyInstaller`: advances every registered enemy's `EnemyAnimator` each frame on scaled time (pause freezes it). Profiler marker `Aipocalypse.EnemyAnimationManager.Animate`. |
| `EnemyAnimationSettings` | SO, `Data/Enemies/EnemyAnimationSettings.asset` | Glance interval / range, look and lean into turns, the walk while turning on the spot (`TurnStepSpeed`, `MaxTurnStepSpeed`), fidget delay / chance, damping. Linked from `EnemyDefinition.Animation`. |
| `EnemyMover.OwnSpeed`, `EnemyBrain.Animation` | `_Core/EnemySystem/` | The animator reads movement through the mover (`OwnSpeed`: its own walking, not knockback); the brain finds the optional `EnemyAnimator` on `Start` and initializes it on activation. |
| `EnemyBody`, `EnemyStats` | `_Core/EnemySystem/` | Health from the `MaxHealth` stat, knockback, and calls `EnemyAnimator.Hit` / `Die`; the visual it sinks after death is the `Model`. Rules in aipocalypse-enemy-ai §1–2. |
| `CharacterKit.cs` | `scripts/` here | `Describe`, `Snapshot`, `ClipInfo`, `BuildLocomotionController`: run with `unity command script run`. |
| `EnemyAnimationTests` | `Tests/EditMode/` | Rules, plus `AnimatedEnemyPrefabs_AreWiredToTheParameterContract` over every enemy prefab with an `EnemyAnimator`. |

**Farm animals** (cow, sheep, chicken, pig) are built outside this contract: a Generic rig with a four-parameter controller (`Speed`, `Eat`, `Sleep`, `Idle` int for spare idles; Stand / Locomotion / Eat / spare idles / Sleep, optional lie-down and wake-up clips) driven by `Animal`, walk and run clips retimed from strides measured by `AgentScripts/Animals/AnimalStrideProbe.cs`, and built by `AgentScripts/Animals/AnimalSetup.cs` ([ANIMALS.md](../../../docs/technicals/ANIMALS.md)).

**Companions** are also outside the contract, each with its own bridge, controller and central tick: the dog Loki (`Dog`, `DogManager`, Malbers Border Collie clips, [DOGS.md](../../../docs/technicals/DOGS.md)) and the service robots (`Robot`, `RobotManager`, [ROBOTS.md](../../../docs/technicals/ROBOTS.md)). Built for enemies: attacks (`Attack` parameter, §3) and pooling (`SpawnService` → `PrefabPool`, SPAWNING.md).

**Not built** (don't assume): animated NPCs, wild animals or bosses; animation LOD (fewer layers or a lower rate far away); ragdolls (tried on the Kobolds 2026-12-09, removed at the user's request); a crowd IK component. Propose the design before building any of these; a new unique character follows the dog's and robots' pattern or reuses `LocomotionAnimation` and the parameter contract, ticked by its own system.
- Animal models: **farm animals** from the SICS Toon Farm Pack (Maybe, approved for them) on its own toon material, **wild animals** from the Malbers Forest Pack (Should); polyperfect Low Poly Animated Animals is Avoid (ASSETS.md). Take only their models and clips into our own prefab and controller: polyperfect's `Common_WanderScript` and Malbers' Animal Controller (heavy, per instance, its own NavMeshAgent AI) never go on our prefabs; the Animal Controller is allowed only for a few unique animals, never crowds, and asks first.

## 2. Pipeline

1. **Source.** Read ASSETS.md → Characters & animation (plus Env packs with characters: PolyartStudio Farmlands animals and Gobold, SICS Toon Farm people and animals).
   - Undecided or Avoid → ask first.
   - Prefer a Humanoid rig with clips that fit it.
   - For Synty, follow tools-unity-synty-characters.
   - For other vendors, `CharacterKit.Describe` their prefab, check the rig type (Generic animals can't use humanoid clips or the humanoid look layers) and confirm the materials are URP.
   - Vendor prefabs often carry vendor AI / controller scripts and NavMeshAgents (PolyartStudio `NPCStateMachine`, SICS `CharacterEdit`, Malbers AC). Those never go on our prefabs.
   - **Humanoid clips** for any humanoid model come first from the Kevin Iglesias library (ASSETS.md: Human packs Should; Spellcasting, Zombie and Giant Could), which covers locomotion, idles, hits, deaths, melee, guns, throws, work and emotes on one rig. Find a clip by the pack PDF in `Human Animations/`, then under `Animations/Male/<Combat|Idles|Misc|Movement|Social|Work>/`. Use the in-place clip, never its `[RM]` copy (in `RootMotion/` subfolders), but read the authored speed from the `[RM]` copy (why: tools-unity-synty-characters §4, root speed). Measured on HumanM: walk and crouch walk ~1.9 m/s, run ~3.8, sprint ~5.7; Zombie walk ~0.9. For what Kevin Iglesias lacks, the Synty action packs are Could: Bow Combat (archers), Sword Combat (combos with wind-up / hit sub-clips, parries), Idles, Emotes and Taunts. They have Sidekick-format clips that fit Sidekick models best (tools-unity-synty-characters §4).
2. **Model prefab** in `Content/<Kind>/<Name>/Model/` (one per look). Contract:
   - The root holds the Animator, with an avatar built from **this** hierarchy (humanoid if the clips are humanoid).
   - No controller (the entity assigns it). `applyRootMotion` off. Culling `CullCompletely`: safe because the mover moves the body, and off-screen enemies then skip their animation.
   - Mesh LODs where the model has none, kept to levels that don't tear (Sidekick: up to LOD2, selection bias 0, §5).
   - SkinnedMeshRenderer `updateWhenOffscreen` off; mesh not readable unless something reads it.
   - No vendor MonoBehaviours. One exception, on unique characters only: the Kevin Iglesias IK Helper Tool (PLUGINS.md), which must sit next to the Animator.
   - Synty Sidekick: `SidekickKit.Build`. Other vendors: a first-party prefab nesting or unpacking the vendor model, never an edited vendor prefab.
3. **Controller.** Write `AgentScripts/Characters/<Family>/<Name>.animspec.txt` (format in the header of `scripts/CharacterKit.cs`; `Kobolds/KoboldKnight.animspec.txt` is the example), then:
   ```bash
   unity command script run --file .agents/skills/aipocalypse-characters/scripts/CharacterKit.cs \
     --entry CharacterKit.BuildLocomotionController --args '["AgentScripts/Characters/Kobolds/KoboldKnight.animspec.txt"]'
   ```
   This writes `Content/<Kind>/<Name>/<Name>.controller` (rebuilt in place, GUID kept) and `Animations/<Name>_AdditiveNeutral.anim`.
   - Move thresholds are the clips' **real ground speeds**: measure humanoid clips with `AgentScripts/Characters/ClipStride.cs` (`ClipStride.Measure(prefab, fbx, clipsCsv)`: speed and the clip's own foot slide, from the feet with root motion applied), not `ClipInfo` (traps).
   - **Gait bands** keep the feet planted at every speed: list the walk and the run clip at several speeds with a matching rate (`move = clip @ speed x rate`, rate = speed ÷ the measured speed), so the stride follows the ground across a band (Kobold Knight: walk 0.6–0.95, run 2.8–4.3 m/s). Every wander, approach and chase speed (± `SpeedVariance`; elites × `SpeedMultiplier` ÷ `Scale`) must sit inside a band; `EnemyGaitTests` checks it, so retune the stat assets or the bands together.
   - Hits and deaths: `hit.*` / `heavy.*` lines (front, back, left, right) and `death` lines. Hits go in an upper-body override layer so the legs keep walking. Humanoid clips from any vendor retarget; the Kobolds use their own (one hit clip on all four sides), the deleted goblins used Malbers Common (ASSETS.md). Kevin Iglesias has more: `Combat/HumanM@Damage01–05`, `Death01–05`, `CombatDamage01–02`, `CombatDeath01–06`, `Knockdown01`. Check them on the model with `Snapshot` first: `H_Death2.anim` threw the body off its origin.
   - Attacks and held weapons: `attack` lines (full-body base-layer states, tagged `Attack`), `combatIdle` (a second locomotion tree with this idle, used while fighting and after each swing) and `grip` + `grip.mask` (a held hand pose in an override layer masked to one hand, so the hand stays closed while walking), plus optionally `ready` + `ready.mask` (the arms' combat stance kept while the legs move, raised by `EnemyAnimator` while `Combat` is on; the grip lets go then, and both let go for `_gripFreeAttacks`: the Mushroom Archer's bow). Check a held weapon in every clip, calm and in combat, from the side it's held on (a bow's string faces the body). The Kobolds use their pack's own sets (Knight "Defend", Warrior "2HL", Thief "1H"); for a model without its own, take Kevin Iglesias Human Melee (ASSETS.md): pick clips by its PDF's naming (`1H` one-handed, `_R` right hand, `HumanM` masculine rig), and prefer the ones its own demo controllers use. Guns, grenades and throws come from its Soldier and Throwing packs the same way.
   - **Stagger:** `stagger = <clip>` builds a full-body base-layer `Stagger` state (§3); the Kobolds reuse their stance's hit clip (`Combat_Defend_Hit`, `Combat_2HL_Hit`, `Combat_1H_Hit`).
   - **Two-handed holds** (rifle, bazooka, greatsword, spear) can leave the off hand beside the weapon on a model whose arms differ from the vendor rig. Check it with `Snapshot`; fixes (IK Helper Tool on unique characters, a crowd `OnAnimatorIK` component, baking on Generic rigs) are in tools-unity-animation-rigging §1.
4. **Entity prefab.** For enemies, a builder in `AgentScripts/Characters/<Family>/Build<Family>.cs` (see `Kobolds/BuildKobolds.cs`, one table row per kind):
   - **Base prefab:** start from the WanderCapsule enemy contract (aipocalypse-enemy-ai §1), unpacked. Replace its `Capsule` child with the model as child **`Model`**, on the root's layer (`Enemy`). Assign the controller on the model's Animator. Add `EnemyAnimator` (`_animator`, `_fidgets`, `_deaths`, `_attacks`) and `EnemyBody` (`_visual` = the `Model`, which sinks after death), plus the hit colliders (aipocalypse-enemy-ai §1 → weak spots; the Kobolds: a root capsule that stops below a ×2 head `Hitbox` sphere on the `head` bone). Point `EnemyBrain._definition` at the kind's `EnemyDefinition`, whose base stats, `Reaction`, `Wander` and `Animation` are set. Set `FollowerEntity.maxOnSpotRotationSpeed` slow enough for the legs to step round a turn (Kobolds 150–270°/s; the walk plays meanwhile, §3 `Speed`).
   - **Extra looks:** a **prefab variant** of the base that deletes the base `Model` (Unity 6.6 records it as a removed-GameObject override), adds another `Model` and overrides `EnemyAnimator._animator` and `EnemyBody._visual` (the deleted goblins had five, `Goblin_02…06`; the Kobolds' colour variants aren't built yet). A builder must never rebuild a base prefab that has variants, or a model prefab the entity points into: the children would get new file IDs and break the overrides (the Kobolds' head hitbox sits in the model), so builders create those only when missing.
   - **Held weapon,** always without a collider (hits must reach the body). A pack with hand sockets (the Kobolds: `weapon_r_socket`, `weapon_l_socket`, `weapon_shield_socket`) takes the vendor weapon mesh there; empty every socket first (traps). Without sockets: a first-party prefab holding an unpacked copy of the vendor model, nested on the hand bone of each look's `Model` and placed from bone positions in the bind pose so it fits any skeleton (blade along little → index knuckles, edge along the fingers, grip a little into the palm). Check with `Snapshot` and in Play (Snapshot samples one clip, so a grip layer's closed fingers show only in Play).
   - **Night eyes:** add `EnemyEyes` with the kind's `EyeGlowStyle` and place them on the base and on every variant with its own Model (DAYNIGHT.md → Enemies at night; `BuildKobolds` sets each style's offset and spacing from the eyelid bones, then `EnemyEyes.Place()`). Check with `Snapshot` after setting the global `_EnemyEyeGlow` to 1 (it is 0 outside Play): the dots must sit on the eyes and not hide behind goggles, helmets or hair.
   - Re-running a builder updates in place. Upgrade existing prefabs with `PrefabUtility.LoadPrefabContents` → edit → `SaveAsPrefabAsset` (as `BuildKobolds` does), which keeps file IDs.
5. **Spawning, not placing.** Enemies aren't placed in scenes; they spawn ([SPAWNING.md](../../../docs/technicals/SPAWNING.md) → Make a kind spawnable):
   - The root's `Spawnable` comes with `EnemyBrain` (`RequireComponent`), but only reaches disk when the prefab is saved (`AgentScripts/Spawning/SpawnSystemSetup.cs`).
   - An `EnemySpawnCard` next to the prefab (`Content/Enemies/<Name>/<Name>_Card.asset`: variants by weight, group size, placement, arrival cue), listed in `Data/Spawning/SpawnSystemSettings.asset` → `Cards` and `EnemySystemSettings.Cards` (`SpawnCardTests`, `EnemySpawningTests`).
   - Then the Creature Lab (a pedestal, `lab.spawn`), raids (RAIDS.md), a `SpawnArea` or `enemy.spawn <name> [n]` bring it in. Ask before changing a scene's structure (a new `SpawnArea`) beyond the task.
   - A dirty open scene (vendor demo scenes get dirtied by the Sidekick window) blocks scene switches and `test run`: ask before discarding.
6. **Verify** (§4). 7. **Docs:** CODE_STRUCTURE.md (`Content/` rows; any new script), ASSETS.md (the pack's row now says what uses it), ARCHITECTURE.md → AI when the runtime changes.

## 3. Parameter contract

Every locomotion controller has these parameters, so `EnemyAnimator` drives any vendor's clips:

| Parameter | Type | Meaning |
| --- | --- | --- |
| `Speed` | float | Ground speed ÷ the body's scale (damped): m/s of the unscaled model, so a scaled body (elites ×1.15) plays its clips slower and doesn't slide. Turning on the spot feeds a walk (`TurnStepSpeed` per °/s, at most `MaxTurnStepSpeed`). Base layer: 1D blend tree, idle at 0, then each move clip at its measured speed (gait bands, §2 step 3). |
| `MoveX`, `MoveZ` | float | Only with `back` / `left` / `right` moves in the spec: the direction of travel in the model's own frame, a unit vector (`EnemyAnimator`, turned at 720°/s so it never passes through the centre). Both locomotion trees are then 2D Simple Directional on them with four 1D `Speed` gait trees under it (forward, back, left, right, each from the idle at 0), so a model kept facing the target (`EnemyMover.KeepFacing` turns the `Model` child, not the agent) backpedals and strafes. Don't go back to one 2D freeform tree over every speed: at a full run it blended walk and run half and half (knee curves, 2026-12-10). The Kobolds have them; `EnemyGaitTests` reads the forward tree. |
| `LookX`, `LookY` | float −1..1 | Head (and half-weight body) look: additive 2D trees, a zero-delta neutral at the centre. Standing: random glances. Walking: into the turn. |
| `Lean` | float −1..1 | Additive lean into turns while walking. |
| `Fidget` | trigger | With `FidgetIndex` (int, 0..n−1): plays fidget state n from Locomotion when Speed < 0.2. It ends at 90% or as soon as Speed > 0.3. |
| `Hit` | trigger | With `HitIndex` (int): where the hit came from, 0 front, 1 back, 2 left, 3 right, +4 when heavy (push speed ≥ `EnemyReactionSettings.HeavyHitSpeed`). Plays `Hit_<index>` in the Hit layer from any state; a new hit restarts it. |
| `Dead` | bool | With `DeathIndex` (int): `Death_<side>_<n>` (spec `death.front|back|left|right`, index 10 × (side + 1) + n, `_sideDeaths` counts) falls away from the killing hit; otherwise random 0..`_deaths`−1 → `Death_<index>`. In the base layer from any state. `EnemyAnimator.Die` also zeroes the upper layers' weights and switches culling to AlwaysAnimate until revived. |
| `Combat` | bool | Fighting stance: Locomotion ↔ `Combat` (the same moves with the spec's `combatIdle`, no fidgets). Set by `EnemyBrain.Target` (engaged or not) through `EnemyAnimator.SetCombat`; swings return to `Combat` while it's on. |
| `Appear` | trigger | `Appear` in the base layer from Locomotion (the spec's `appear` clip; none = the trigger does nothing), back to Locomotion at 90% or once Speed > 0.3. Set by `EnemyAnimator.Appear` when the spawner brings an enemy in (`EnemyBrain.Appear`); reset when the appear time ends, so a culled model doesn't play it late. `AppearRate` (float, default 1) is the Appear state's speed: `EnemyAnimator.Appear(fit)` sets it once the state starts so the clip ends with a short beat (the spotted roar, at most 2.5×). |
| `Celebrate` | bool | With `CelebrateIndex` (int, random 0..`_celebrations`−1): `Celebrate_<index>` (the spec's `celebrate` clips) from Locomotion while Speed < 0.2, repeated until the bool goes off or Speed > 0.3. Set by `EnemyAnimator.Celebrate` (the Melee subtree's `Celebrate` task, after the target died). |
| `Attack` | trigger | With `AttackIndex` (int, random 0..`_attacks`−1): `Attack_<index>` (tag `Attack`) in the base layer from any state, back to Combat (or Locomotion when not fighting) at 90%. Set by `EnemyAnimator.Attack` (melee tasks); the enemy stands while it plays. |
| `AttackRate` | float (default 1) | Speed parameter of every `Attack_n` state: `MeleeAttack` sets `WindUpClip` / `WindUp` during the warning (a slowed draw-back), then 1 for the swing. |
| `Stagger` | trigger | The spec's `stagger` clip as a full-body `Stagger` state in the base layer from any state but dead; exits near its end to Combat / Locomotion, or as soon as Speed > 0.3. Set by `EnemyAnimator.Stagger()` from `EnemyBrain.Stagger`; when the controller has it (`HasStagger`), `EnemyBody` skips the upper-body hit for that hit. No `stagger` line = no state. |
| `Airborne` | bool | Dropping off a ledge (`EnemyMover.Airborne`, set by `EnemyAnimator`): the spec's `fall` clip in the base layer from any state (not while dead), back to Locomotion when it goes off. No `fall` line = no state, it keeps its run. |

Layers: Base (Locomotion, Combat, fidget, death, attack and stagger states), HeadLook (additive, 1), BodyLook (additive, `bodyLook.weight`), Lean (additive, 1), Hit (override, 1, upper-body mask sub-asset `UpperBody`), Ready (override, 0, under Hit; only with a `ready` line), Grip (override, 1, the spec's hand mask; only with a `grip` line).
- A clip set without look or lean clips just leaves those layers out.
- A Generic rig gets its own controller from the same spec format (no look or lean clips; hit clips on the whole body take `hit.mask = full`, and the builder then sets `EnemyAnimator._hitHold`: a hit stands it still for its clip, at most 0.5 s).
- Adding a parameter means updating `EnemyAnimator`, the builder and the contract test together.

## 4. Verify (don't assume)

- **Model:** `CharacterKit.Describe(prefab)` (bones vs unique bones, blendshapes, readable, culling, avatar). `CharacterKit.Snapshot(prefab, png, clip, time, yaw, size, meshLod)` renders offscreen (no scene touched) posed by a clip, optionally at a forced Mesh LOD; open the PNG.
  - Use a scratchpad path for `png`, never `Assets/`.
  - Yaw ~25 shows the front three-quarters.
- **Controller and prefabs:** `test run --mode editor`. `AnimatedEnemyPrefabs_AreWiredToTheParameterContract` catches a missing Animator, avatar, controller or parameter, root motion turned on, a fidget or death count too high, or missing settings. `EnemyCombatTests` checks every enemy prefab has an `EnemyBody` with its visual and a collider, and every definition has every stat.
- **Play mode** (play mode, focus and capture traps: [EDITOR_GOTCHAS.md](../../../docs/technicals/EDITOR_GOTCHAS.md)):
  - Enter Play in `Prototype_Functionalities` (the Creature Lab) and spawn a few with `AgentScripts/Enemies/ProbeLab.cs`: `Start` gives the kit and spawns three Kobold Knights, `Spawn koboldthief [n]` any card; `Enemies` lists them (alerted, distance, state).
  - The fight: `ProbeLab.Stand(x, z)` puts the player in the area, `Sample(seconds, every)` reports each enemy's distance, speed, base clip, health and state; `Kill()`, `Freeze(on)`, `PutOnLedge(index)` (a drop), `Elites()`.
  - Smoothness: `AgentScripts/Characters/Kobolds/ProbeKoboldMotion.cs` (any kind, despite the name). `Sample(seconds)`: how fast the planted toe slides while walking or running, the Animator's `Speed` against the real ground speed, turn rates, the states it went through. `Run(speed, distance, seconds)`: trees frozen, a steady straight run at `speed` (then `ProbeLab.Freeze false`). The Kobolds measured a walk slide of ~0.13 m/s (median), a run ~0.45–0.5 (the vendor run clip's own floor: `ClipStride` reports a clip's own slide, so check it before blaming the bands).
  - Look with `ProbeLab.Face(index, distance)` (freezes them and stands the player facing one) + `capture game_view --output-path <scratchpad>/enemy.png` (never under `Assets/`), then open the PNG.
  - Expect `Speed` ≈ ground speed ÷ scale while walking, the walk while turning on the spot, fidget clips during stops, glances changing while standing, a chase at the melee asset's chase speed, a stop at the attack range, swings with a cooldown.
  - Combat: `AgentScripts/Characters/Kobolds/ProbeKoboldCombat.cs`: `Swing(seconds)` (per frame the base clip, `AttackRate`, eye material, player HP), `Stagger(index)`, `Kill(index, force)`, `Bodies()` (limp, kinematic, where the hips and the loot search lie), `Search(seconds, every)`.
  - Off-screen enemies don't animate (`CullCompletely`), so face them before judging a hit reaction. (The goblins' `ProbeGoblins` / `ProbeCombat`, with `Strike` sampling HP and the Hit layer in one call, are in git history.)
  - Then stop Play and check `console get --level error` for new entries.

## 5. Performance (crowds)

Per-character cost drivers, how to measure (`PerfSuite.Crowd`), the measured per-goblin timings, why the Mesh LOD bias went back to 0, what was tried without gain, and the next levers, cheapest first: [references/performance.md](references/performance.md). Read it before changing enemy counts, LODs, shadows or Animator layers.

## 6. Traps

Unpacking, posing, root speed, holding a last frame, waiting triggers, root-motion and oversized vendor clip copies, IDs: [references/traps.md](references/traps.md). Read it before building a model, controller or clip copies.
