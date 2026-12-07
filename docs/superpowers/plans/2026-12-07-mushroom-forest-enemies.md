# Mushroom Forest Enemies Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the eight Mushroom Forest creatures one at a time, each tested on its own, starting with a separate test and showcase scene (`Proto_Enemies`) where the user can pick up guns and armour and fight any creature.

**Architecture:** This file has two parts. Part 1 is the roadmap: twelve phases in build order, each with the user's sign-off it waits for. Each phase gets its own detailed plan when it starts, so feedback from the test scene can change it. Part 2 is the detailed plan for Phase 1, the `Proto_Enemies` scene and its "Creature Lab" tools, which waits on nothing but the armour rule (Task 6). Everything stays on today's stack: Behavior Designer Pro trees ticked by `EnemyManager`, A* `FollowerEntity` through `EnemyMover`, `SpawnService`, VContainer installers, no ECS in first-party code.

**Tech Stack:** Unity 6000.6, URP 17.6, VContainer, Behavior Designer Pro 3.3, A* Pathfinding Project 5.4, Unity Test Framework, Unity CLI (`unity command`).

**Spec:** the user's requests of 2026-12-06/07 in this session, recorded in `docs/gdd/IDEAS.md` → "Creatures: second brief" → "Mushroom Forest roster (user, 2026-12-07)", "Elites (user, 2026-12-07)", "Build order (user, 2026-12-07)". Behaviour proposals per creature: `docs/research/enemy-ecosystem/mushroom-forest-movesets.html` (source `docs/research/enemy-ecosystem/movesets/data.py`). Research: `docs/research/enemy-ecosystem/reports/Enemy status effects on player.md` and `docs/research/enemy-ecosystem/research_notes/Enemy stats and boss armour/`.

## Global Constraints

- AGENTS.md rules apply: the prompt is the spec. Any behaviour or number from IDEAS.md or the movesets page is built only after the user confirms it, so each creature phase starts with the user's OK on its sheet.
- Code style: `docs/technicals/CODE_STYLE.md` (`[SerializeField] T _field;`, `_camelCase`, sealed leaf classes, no `[field: SerializeField]`, no Odin serialization, weights not percentages).
- Enemy rules: the `aipocalypse-enemy-ai` skill (Manual trees ticked only by `EnemyManager`, movement only through `EnemyMover`, no `Update` on enemies, spawn only through `SpawnService`). Model rules: the `aipocalypse-characters` skill (model prefab vs entity prefab, the parameter contract, `CharacterKit`).
- Editor work goes through the Unity CLI (`unity command --project-path "$P" …`), never hand-edited scene or prefab YAML. Never `AssetDatabase.SaveAssets()`: save only your own assets (`SaveAssetIfDirty`). Revert stray vendor files in `git status` (loading Blink dragon prefabs dirties 59 materials).
- Player-facing text lives in the localization CSVs (`Data/Localization/Csv`, English only, `vi` / `fr` empty). Dev-only labels (pedestal signs, the debug overlay) may show asset names, as `GunReadout` does.
- Console commands: one `<System>Commands : ConsoleCommands` class per system with `[CommandGroup]` and `[Command]`, registered only `if (Cheats.Enabled)`.
- Difficulty (user, 2026-12-07): Normal is the default; the game should feel a bit hard; every difficulty number lives in the `EnemyDifficulty` presets (Phase 2), never in a creature's own data or code, so it can be changed later in one place.
- Commit only when the user asks. The "Checkpoint" steps below are where a commit would go.
- Before finishing any task: `script recompile` → `script recompile_status` clean, `console status` with no new errors, `test run --mode editor` passing, changed scene content checked with `capture scene_view`.

## Review Focus

- **Spawning in the lab with no walkable ground under the gate:** `SpawnService` cancels the request; the lab must say so on screen (`CommandResult.Fail`), not stay silent. Task 3 tests it.
- **The navigation grid not covering the arena:** the Navigation prefab's default grid is small; enemies spawned outside it fail or stand still. Task 1 sizes the grid to the arena and checks a path from the gate to the armoury.
- **Pressing E at a pedestal again and again:** spawns must respect a cap on enemies alive in the lab (default 20), or the scene stalls. Task 3 tests the cap.
- **Freezing enemies mid-swing:** a frozen enemy must not land a blow when unfrozen late (the `Interruptions` rule). Task 2 tests that freeze counts as an interruption.
- **Armour stacking past the cap:** a vest plus a helmet plus a future third piece must never drop damage taken below the floor (×0.4). Task 6 tests it.

---

# Part 1: Roadmap (build order)

Each phase ends with the creature fightable in `Proto_Enemies` (pedestal → spawn → fight) and its EditMode tests passing. Elite (1.5×) and Champion (2×) versions come at the end of each creature's phase once its base form is approved in play.

| # | Phase | Builds | Waits for |
|---|---|---|---|
| 1 | **Proto_Enemies scene + Creature Lab** (Part 2) | Scene, armoury, arena, showcase pedestals, lab commands, enemy freeze, debug overlay, smoke test; player armour | The armour rule (Task 6 only) |
| 1b | **Basic melee creatures** (done 2026-12-07, user: "pick one enemy to let it chase, attack and fight me") | Every creature fightable with the goblins' `Melee` subtree and its own clips: the Generic-rig controllers (CharacterKit, `move ... x rate`), prefabs, stats from the sheets' first guesses, cards; then (same day) the lab reworked: E spawns in a 50 x 50 m fight area behind region-grouped pedestals, the area as the spawns' territory (`SpawnOrders.Territory`), K clears, L goes back to the start, enemy health bars on the HUD, creature health x5. Built by `AgentScripts/Characters/Creatures/BuildCreatures.cs`, so Phase 2's Generic contract and each creature phase start from these prefabs | - |
| 2 | **Creature foundations** | A creature animation contract for Generic rigs (locomotion, `Attack_<i>`, hits, deaths, no humanoid look layers) through `CharacterKit`; **move sets as data** (`AttackMove` asset: clip, tell, hit time, shape arc / line / ring, reach, damage, status, cooldown, weight, range band, phase mask) with one generic `UseMove` task and a weighted `ChooseMove` (`WeightedPicker`); **temper** (plain C# moods: calm, warn, fight, flee, give up, with a leash home); **hearing** (one `ShotFired` subscriber routes loudness to nearby brains); **modifier categories and caps** in `EnemyStats` (tier, region, event, aura, status, difficulty: add within a category, multiply across, cap per stat); **difficulty knobs**: an `EnemyDifficulty` settings asset (`Data/Enemies/Difficulty/`) with presets Easy / Normal / Hard, each holding tell scale, attackers per target, damage scale, health scale, status build-up scale and elite chance scale, applied through the difficulty modifier category and read by `UseMove` for tell times; the active preset is one field on `EnemySystemSettings`, switchable live with `difficulty.set <preset>` and `difficulty.knob <name> <value>` for testing in the lab | Your OK on the move-set data shape and the five tempers |
| 3 | **Boar** (+ piglet, Elite, Champion) | Charge with overshoot and a winded window, slow turning, warning stamp, flee below a third, squeal call; Lil_Pupinduy Wild Boar model | Boar sheet OK |
| 4 | **Deer** | Shy herd, sentinel, freeze-then-bolt, stag horn thrust when cornered; Malbers deer stand-in (Blink later) | Deer sheet OK |
| 5 | **Player status effects** | One `PlayerStatus` system for slow, poison, web (later burn, bleed, chill): build-up or instant, duration, capped stacking, immunity after hard control, two cures each, HUD icon + edge tint + pending damage on the health bar, settings sliders for screen effects (research report) | Your OK on the first three effects and their numbers |
| 6 | **Toadstool** | Two-blow combo, hop slam, front-armoured cap (hit zones with an armour level, the gun spec's 0–6 rule), recovery window | Toadstool sheet OK; armour-vs-penetration rule from the gun spec confirmed |
| 7 | **Mushroom** | Buried ambush (dormant state, `Enter` clips), leash home and dig-in, spore cloud hazard zones (poison from Phase 5), thrown spore bomb (`ProjectileSystem` lob) | Mushroom sheet OK |
| 8 | **Cordyceps Ants** | Dormant group with a wake ripple, engagement tokens by cost (extends `AttackSlots`), carrier that converts plain ants, death puff | Ants sheet OK |
| 9 | **Spider minion + eggs** | Perch points and drop from above, bite and back off, death effects by skin, egg sacs that hatch | Minion sheet OK |
| 10 | **Boss kit + Giant Mushroom** | Phases with skin swaps, boss health bar, summons through `SpawnService`, breakable parts, ground wave, a second navigation graph for big bodies | Giant Mushroom sheet OK |
| 11 | **Brood Mother** | Leap, circling and dodge, web pull (status), eggs; reuses the boss kit | Brood Mother sheet OK (DeskDragons is Could, user 2026-12-07) |
| 12 | **Elites, Champions and scaling pass** | Elite / Champion variants per creature on their spawn cards; event and difficulty modifiers through the Phase 2 categories | Elite numbers OK |

Pack decisions needed along the way: ASSETS.md's `Characters/Lil Pupinduy` row describes only the Enemy Goblin; Phase 1 updates it to list the creature packs the showcase uses. `Characters/DeskDragons` is Could (user, 2026-12-07): the showcase includes the spider.

---

# Part 2: Phase 1, `Proto_Enemies` and the Creature Lab

**What you get:** open `Assets/_Game/Scenes/Prototypes/Proto_Enemies.unity`, press Play. You stand in an armoury with gun tables, ammo crates and an armour stand. Across the floor is a row of pedestals, each showing one creature model cycling through its animations with the clip name on a sign. Look at a pedestal and press E: that creature spawns at the arena gate and comes for you (today: goblins; each later phase adds its creature). The console (backquote) has `lab.count`, `lab.variant`, `lab.kit`, `lab.reset`, `enemy.freeze` and `enemy.debug`, and a short help list shows on screen at start.

## File Structure

| File | Responsibility |
|---|---|
| Create `AgentScripts/Enemies/ProtoEnemiesSetup.cs` | Builds and saves the scene (re-runnable), like `WeaponsTestSetup.Build` |
| Create `AgentScripts/Weapons/ArmouryBuilder.cs` | Gun tables, parts tables and ammo, extracted from `WeaponsTestSetup` so both scenes share them |
| Modify `AgentScripts/Weapons/WeaponsTestSetup.cs` | Calls `ArmouryBuilder` instead of its own table code |
| Create `Assets/_Game/Scenes/Prototypes/Proto_Enemies.unity` (+ `Proto_Enemies/` scene-only materials) | The scene |
| Modify `Assets/_Game/_Core/EnemySystem/EnemyManager.cs` | `Frozen` flag: frozen enemies don't think |
| Modify `Assets/_Game/_Core/EnemySystem/EnemyCommands.cs` | `enemy.freeze`, `enemy.debug` |
| Create `Assets/_Game/_Core/_Debug/CreatureLab/LabState.cs` | Plain C#: spawn count, variant, alive cap |
| Create `Assets/_Game/_Core/_Debug/CreatureLab/CreatureLab.cs` | Scene service: spawns a card at the arena gate through `SpawnService`, applies `LabState` |
| Create `Assets/_Game/_Core/_Debug/CreatureLab/CreatureLabInstaller.cs` | `SceneInstaller`: registers `CreatureLab`, `LabState`, `LabCommands`, the overlay |
| Create `Assets/_Game/_Core/_Debug/CreatureLab/LabCommands.cs` | `lab.*` console group |
| Create `Assets/_Game/_Core/_Debug/CreatureLab/ClipCycle.cs` | Plain C#: which clip plays now, from time and lengths |
| Create `Assets/_Game/_Core/_Debug/CreatureLab/CreatureShowcase.cs` | Pedestal: plays its model's clips through a `PlayableGraph`, sign text, E spawns its card |
| Create `Assets/_Game/_Core/_Debug/CreatureLab/EnemyDebugOverlay.cs` | Screen-space uGUI labels over enemies (name, HP, alerted, engaged, staggered) |
| Create `Assets/_Game/_Core/PlayerSystem/PlayerArmour.cs` + `Content/Items/Armour/*` | Task 6 (gated): armour items and the damage-taken stat |
| Modify `Assets/_Game/_Core/_Common/Stats/IStatProvider.cs` | Task 6: `StatId.DamageTaken` appended |
| Modify `Assets/_Game/_Core/PlayerSystem/PlayerLife.cs` | Task 6: scales incoming damage by `DamageTaken` |
| Tests | `Tests/EditMode/CreatureLabTests.cs`, `EnemyFreezeTests.cs`, `PlayerArmourTests.cs`; `Tests/PlayMode/ProtoEnemiesSmokeTests.cs` |
| Docs | CODE_STRUCTURE.md, ARCHITECTURE.md → Prototypes, CONSOLE.md, DEBUG.md, ROADMAP.md (`Proto_Enemies`), ASSETS.md (Lil Pupinduy row) |

---

### Task 1: The scene and its builder

**Files:**
- Create: `AgentScripts/Weapons/ArmouryBuilder.cs`, `AgentScripts/Enemies/ProtoEnemiesSetup.cs`
- Modify: `AgentScripts/Weapons/WeaponsTestSetup.cs` (table, parts, ammo code → `ArmouryBuilder`)
- Create: `Assets/_Game/Scenes/Prototypes/Proto_Enemies.unity`

**Interfaces:**
- Produces: `ArmouryBuilder.Build(Transform parent, Vector3 origin) : void`; `ProtoEnemiesSetup.Build() : string` (a report line, like `WeaponsTestSetup.Build`); scene objects by name: `SceneScope`, `Navigation`, `Player`, `HUD`, `Armoury`, `Arena`, `ArenaGate` (a transform), `Showcase` (parent of the pedestals, 10 slots, 5 m apart).

- [ ] **Step 1: Extract the armoury.** Move `WeaponsTestSetup`'s gun tables, parts tables, ammo boxes, AmmoCrate and LootCrate into `ArmouryBuilder.Build`. Re-run `WeaponsTestSetup.Build` and diff the scene's object list (`unity command script eval` listing root children and counts) against before: same objects.
- [ ] **Step 2: Write `ProtoEnemiesSetup.Build`.** Layout, all on a flat ground 160 × 120 m with the WeaponsTest grid material:
  - `Armoury` at (0, 0, -40): `ArmouryBuilder.Build`, the Player at (0, 0.05, -45) facing +Z, an armour stand placeholder (filled in Task 6).
  - `Showcase` row at z = -25, x from -22.5 to 22.5.
  - `Arena`, centred at (0, 0, 20), 60 × 50 m: four 1 m-thick, 3 m-high wall segments with gaps; six 1.5 m pillars; a 1 m low wall; a 3 m ledge with a ramp; three 2 × 2 × 2 m "rock" blocks (the future charge-stun obstacles). Block material from WeaponsTest.
  - `ArenaGate` at (0, 0, 40), facing -Z.
  - `SceneScope`: a `GameLifetimeScope`, strict off, with `NavigationInstaller` (the Navigation instance's AstarPath), `EnemyInstaller` (`Data/Enemies/EnemySystemSettings.asset`), `SpawnInstaller` (`Data/Spawning/SpawnSystemSettings.asset`) and `CreatureLabInstaller` (Task 3).
  - `Navigation`: an instance of `_Core/EnemySystem/Prefabs/Navigation.prefab`, its grid graph resized to cover the whole ground (node size 0.5 m).
  - `HUD`: `_Core/UI/Prefabs/HUD.prefab`. Lighting as `WeaponsTestSetup.Lighting`.
  Re-running it rebuilds the scene in place.
- [ ] **Step 3: Build it.** `unity command script run --file AgentScripts/Enemies/ProtoEnemiesSetup.cs --entry ProtoEnemiesSetup.Build`. Expected: a report line naming the scene; `git status` shows only the new scene, its folder and the two scripts.
- [ ] **Step 4: Check it.** `capture scene_view` from above; then enter Play, check `AstarPath` has a path from `ArenaGate` to the Player (`PathUtilities.IsPathPossible` through `script eval`), and that `enemy.spawn goblin 3` brings three goblins that come for the player. Stop Play; `console get --level error` shows nothing new.
- [ ] **Step 5: Checkpoint.**

### Task 2: Freeze enemies

**Files:**
- Modify: `Assets/_Game/_Core/EnemySystem/EnemyManager.cs`, `Assets/_Game/_Core/EnemySystem/EnemyCommands.cs`
- Test: `Assets/_Game/Tests/EditMode/EnemyFreezeTests.cs`

**Interfaces:**
- Produces: `EnemyManager.Frozen { get; set; } : bool`. Setting it true halts every registered mover (`EnemyMover.Halt()`) and counts as an interruption for each brain (so `ChaseTarget` and `MeleeAttack` start over afterwards); while true, `EnemyManager` skips their thinks. Console: `enemy.freeze [on=true]`.

- [ ] **Step 1: Write the failing tests** (pattern of the existing enemy tests with `EnemyManager.Advance`):
  - `Frozen_SkipsThinking`: register an enemy, set `Frozen = true`, `Advance(1f)`: its tree ticked 0 times.
  - `Unfrozen_ThinksAgain`: then `Frozen = false`, `Advance(1f)`: ticked ≥ 1.
  - `Freezing_CountsAsAnInterruption`: `EnemyBrain.Interruptions` goes up by 1 on freeze.
- [ ] **Step 2:** Run `unity command test run --mode editor --filter EnemyFreezeTests`. Expected: FAIL (no `Frozen`).
- [ ] **Step 3:** Implement `Frozen` and `enemy.freeze`.
- [ ] **Step 4:** Run the tests. Expected: PASS.
- [ ] **Step 5: Checkpoint.**

### Task 3: Creature Lab service and `lab.*` commands

**Files:**
- Create: `Assets/_Game/_Core/_Debug/CreatureLab/LabState.cs`, `CreatureLab.cs`, `CreatureLabInstaller.cs`, `LabCommands.cs`
- Test: `Assets/_Game/Tests/EditMode/CreatureLabTests.cs`

**Interfaces:**
- Consumes: `SpawnService.Spawn(SpawnRequest)`, `SpawnRequest.At(card, point, count).Facing(dir).WithTag(SpawnOrders)` (as `EnemyCommands.Spawn` uses it), `EnemyRegistry.Count`, `PlayerRegistry.Current`, `ScreenLog`.
- Produces:
  - `enum LabVariant { Normal, Elite, Champion }` (Elite = today's `EliteSettings`; Champion is accepted but spawns as Elite until Phase 12, with a screen note).
  - `sealed class LabState { int Count (1–20, default 1); LabVariant Variant; int AliveCap = 20; int Allowed(int alive) }`: `Allowed` returns how many of `Count` fit under `AliveCap`.
  - `sealed class CreatureLab { CommandResult Spawn(EnemySpawnCard card) }`: spawns `LabState.Allowed(...)` members at `ArenaGate` facing the player, ordered to hunt the player at once (`SpawnOrders` with no farm objective; if `SpawnOrders` has no such option, mark them alerted on spawn through `EnemyBrain`'s notice path). Returns Fail with the reason when the cap is reached or the gate has no walkable ground.
  - `CreatureLabInstaller : SceneInstaller` with `[SerializeField] Transform _arenaGate;`. `Problem` is non-null when no `SpawnInstaller` / `EnemyInstaller` sits on the same scope.
  - Console group `lab`: `lab.count <n>`, `lab.variant <normal|elite|champion>`, `lab.spawn <card>` (same as a pedestal), `lab.kit` (gives AK47, PumpShotgun, Pistol, FireAxe, 300 of each carried calibre, 3 first aid kits, and the armour from Task 6 once it exists, through the inventory's `AddNew`), `lab.reset` (despawns every enemy, refills health and stamina, teleports the player to the armoury spawn).
  - On scene start, `ScreenLog` shows a keyed help line: "Creature Lab — E at a pedestal: fight it · ` console: lab.count, lab.variant, lab.kit, lab.reset, enemy.freeze, enemy.debug, cheat.god, time.scale".

- [ ] **Step 1: Write the failing tests:**
  - `LabState_Count_IsClampedTo1Through20`: set 0 → 1, set 50 → 20.
  - `LabState_Allowed_RespectsTheAliveCap`: Count 5, alive 18, cap 20 → 2; alive 20 → 0.
  - `CreatureLab_Spawn_FailsWithAReason_WhenTheCapIsReached` (alive = cap → `CommandResult` failed, message mentions the cap).
  - `CreatureLab_Spawn_FailsWithAReason_WhenTheGateHasNoGround` (a fake spawn service returning a cancelled handle → failed, message says no walkable ground).
- [ ] **Step 2:** Run `test run --mode editor --filter CreatureLabTests`. Expected: FAIL.
- [ ] **Step 3:** Implement the four files; add `CreatureLabInstaller` to the scene through `ProtoEnemiesSetup` (re-run Task 1's build) with `_arenaGate` = `ArenaGate`. Add the installer to `SceneDependencyTests` if it resolves another scene system directly.
- [ ] **Step 4:** Run the tests. Expected: PASS. In Play: `lab.kit`, `lab.count 3`, `lab.spawn goblin` → three goblins at the gate, hunting at once; `lab.reset` clears them.
- [ ] **Step 5: Checkpoint.**

### Task 4: Showcase pedestals

**Files:**
- Create: `Assets/_Game/_Core/_Debug/CreatureLab/ClipCycle.cs`, `CreatureShowcase.cs`
- Modify: `AgentScripts/Enemies/ProtoEnemiesSetup.cs` (fills the pedestals), localization CSV (interaction rows)
- Test: `Assets/_Game/Tests/EditMode/CreatureLabTests.cs` (ClipCycle cases)

**Interfaces:**
- Produces:
  - `sealed class ClipCycle { ClipCycle(float[] lengths, float pause); (int index, float time) At(float elapsed) }`: plays clips in order, each once (loops play twice), with `pause` seconds between, then wraps.
  - `sealed class CreatureShowcase : MonoBehaviour, IInteractable` with `[SerializeField] Animator _model; [SerializeField] AnimationClip[] _clips; [SerializeField] EnemySpawnCard _card; [SerializeField] TMP_Text _sign;`. Plays `_clips` on `_model` through one `PlayableGraph` (`AnimationClipPlayable`, the vendor controller is never used), writes "<model name> — <clip name>" on the sign, rotates the model slowly (6°/s). `TryGetPrompt` is true only when `_card` is set and the lab exists; `Interact` calls `CreatureLab.Spawn(_card)`. Prompt text `Loc.Interaction("verb.fight")` + the card's name.
  - One central tick advances all showcases (no `Update` per pedestal): `CreatureLabInstaller` registers an `ITickable` that holds them.
- [ ] **Step 1: Write the failing tests:** `ClipCycle_PlaysEachClipInOrder` (lengths 1, 2, pause 0.5: t = 0.2 → (0, 0.2); t = 1.7 → (1, 0.2)); `ClipCycle_WrapsAfterTheLast` (t = 4.2 → (0, 0.2)).
- [ ] **Step 2:** Run; expected FAIL.
- [ ] **Step 3:** Implement. Fill the pedestals in `ProtoEnemiesSetup`: Goblin, GoblinSpear, GoblinArcher (fightable: their cards), then the Mushroom Forest models, display-only until their phase gives them a card: Wild Boar (`Lil Pupinduy/…/Wild Boar 1.prefab`), Toadstool 1, Mushroom 1, Cordyceps Ant 1, Spider minion V1, Giant Mushroom 1, Malbers Deer (stand-in). Each pedestal takes the model prefab's own clips (from its `Animations` folder FBX sub-clips). Add the DeskDragons Spider 1 (Could, user 2026-12-07) as a display-only pedestal: the future Brood Mother, shown at 2.5×. Vendor prefabs are nested as instances under the pedestal, never edited; vendor MonoBehaviours on them, if any, are removed from the instance.
- [ ] **Step 4:** Run the tests (PASS). In Play: walk the row; every model animates and its sign changes clip; E on the Goblin pedestal spawns goblins at the gate; E on a display-only pedestal shows no prompt. `capture game_view` of the row.
- [ ] **Step 5:** Revert any vendor file `git status` shows as modified. Checkpoint.

### Task 5: Enemy debug overlay

**Files:**
- Create: `Assets/_Game/_Core/_Debug/CreatureLab/EnemyDebugOverlay.cs`
- Modify: `EnemyCommands.cs` (`enemy.debug [on=true]` toggles the overlay if one is registered)

**Interfaces:**
- Produces: `sealed class EnemyDebugOverlay : ITickable` with a screen-space uGUI canvas and a pool of 30 `TextMeshProUGUI` labels; each frame (when on) it places a label over every enemy within 40 m on screen: `<definition name>  HP 72/100  alerted · engaged · staggered` (flags only when true), and the elite mark. No allocations per frame (pooled labels, cached strings rebuilt only when a value changes). Off by default.
- [ ] **Step 1:** Implement (visual tool: no unit test). It reads `EnemyRegistry`, `EnemyBody.Health`, `EnemyBrain.Alerted / Engaged / Staggered`.
- [ ] **Step 2:** In Play: `enemy.debug`, `lab.spawn goblin`, shoot one: its HP drops in the label; `enemy.freeze` holds them. `capture game_view`. Profiler: `EnemyDebugOverlay` under 0.2 ms with 20 enemies.
- [ ] **Step 3: Checkpoint.**

### Task 6: Player armour (needs your OK on the rule first)

No player armour exists today: the Head and Body gear slots are empty and no stat reduces damage. Proposed rule, to confirm before this task starts: **each armour piece takes a share off every hit; pieces add up; damage taken never drops below ×0.4.** Starting pieces: Padded Vest (Body, −20%), Plate Vest (Body, −35%, heavier: 6 kg), Helmet (Head, −10%). No durability yet.

**Files:**
- Modify: `Assets/_Game/_Core/_Common/Stats/IStatProvider.cs` (append `StatId.DamageTaken`, base 1), `Assets/_Game/_Core/PlayerSystem/PlayerLife.cs`
- Create: `Assets/_Game/_Core/PlayerSystem/PlayerArmour.cs`, item assets in `Assets/_Game/Content/Items/Armour/` (Padded Vest, Plate Vest, Helmet: icons and world models from an installed pack picked in the task, asked if none fits)
- Test: `Assets/_Game/Tests/EditMode/PlayerArmourTests.cs`

**Interfaces:**
- Produces: `ArmourDefinition` (the item definition kind for Head / Body gear, `[SerializeField, Range(0f, 0.9f)] float _reduction;`); `PlayerArmour` (plain C#, owned by `Player`): on a gear change it calls `StatModifiers.Set(item, StatId.DamageTaken, add: -reduction)` and `Remove(item)` when taken off; `PlayerLife.TakeDamage` multiplies `info.Amount` by `max(0.4, Get(DamageTaken))` before health. Fall damage is not reduced (`DamageType.Fall`).
- [ ] **Step 1: Write the failing tests:** `Vest_TakesItsShareOffAHit` (100 → 80); `VestAndHelmet_AddUp` (Padded + Helmet: 100 → 70); `Armour_NeverGoesBelowTheFloor` (three pieces summing −0.9 → 100 → 40); `TakingArmourOff_RestoresFullDamage`; `FallDamage_IsNotReduced`.
- [ ] **Step 2:** Run; expected FAIL.
- [ ] **Step 3:** Implement; add the three items to `lab.kit` and an armour stand in the armoury (WorldItems on a rack).
- [ ] **Step 4:** Run the tests (PASS); in Play: wear the Plate Vest, let a goblin hit you: 15 → about 10.
- [ ] **Step 5:** Update EQUIPMENT.md (gear slots now have items) and the gear row in CODE_STRUCTURE.md. Checkpoint.

### Task 7: Smoke test and docs

**Files:**
- Create: `Assets/_Game/Tests/PlayMode/ProtoEnemiesSmokeTests.cs`
- Modify: `docs/technicals/CODE_STRUCTURE.md`, `ARCHITECTURE.md` (Prototypes list: `Proto_Enemies`), `CONSOLE.md` (`lab.*`, `enemy.freeze`, `enemy.debug`), `DEBUG.md` (the Creature Lab), `docs/ROADMAP.md` (`Proto_Enemies` created), `docs/technicals/ASSETS.md` (Lil Pupinduy row: the creature packs the showcase uses)

- [ ] **Step 1: Write the smoke test** `ProtoEnemiesScene_LoadsSpawnsAndFightsWithoutErrors`: load the scene, wait two frames, assert `EnemyInstaller`, `SpawnInstaller` and `CreatureLabInstaller` resolved, `CreatureLab.Spawn(goblin card)` succeeds, within 10 s the goblin is alerted, no error logged.
- [ ] **Step 2:** Run `test run --mode play --filter ProtoEnemiesSmokeTests`. If the CLI reports "0/0 passed" (known), verify the same steps with a play-mode probe through `script run` and say so in the report.
- [ ] **Step 3:** Update the docs listed above.
- [ ] **Step 4:** Full check: recompile clean, `test run --mode editor` passes, `git status` has no vendor files. Checkpoint.

---

## Self-review notes

- Every request in the brief maps to a task: separate scene (1), guns (1, 3 `lab.kit`), armour (6, gated), showcase (4), easy to test and fight (3 commands and pedestals, 2 freeze, 5 overlay, on-screen help).
- Phase 1 builds no creature behaviour: the Mushroom Forest models are display-only until their own phase, because their behaviour sheets are not approved yet.
- Open choice left to the implementer: the armour items' icons and models (Task 6 asks if no installed pack fits).
