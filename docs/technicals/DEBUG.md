# Debug tools

Tools for testing in the editor and development builds. Release builds register none of them, except a `ScreenLog` that does nothing. Script map: [CODE_STRUCTURE.md](CODE_STRUCTURE.md); code in `_Core/_Debug/`.

| Tool | What |
| --- | --- |
| Dev console | `` ` `` opens it: commands, cheats, and the Unity logs on request (`log.screen.*`). Usage, the command list and how to add one: [CONSOLE.md](CONSOLE.md) |
| Screen log | Messages on screen, Unreal style (below) |
| Debug hotkeys | N / M / K / L (below) |
| Movement readout | `player.speed true`: the player's speed and every multiplier on it, two screen-log lines a frame (`MovementReadout`) |
| `TargetDummy` | Shooting-range target: logs each hit, heals back when emptied, tips over from knockback ([WEAPONS.md](WEAPONS.md)) |
| Odin buttons | On views and components, e.g. `Player.Revive`, a gun's **Jam gun (test)** |

## Screen log

Unreal-style messages on screen, top-left, newest on top, also while the console is closed (hidden while it's open: they're in the scrollback too). Inject `ScreenLog` (root scope, always registered):

| Call | Shows |
| --- | --- |
| `Print(text, seconds = 3)`, `Print(text, color, seconds)` | A new line for that long |
| `Show(key, text, seconds = 0)`, `Show(key, text, color, seconds)` | A line that replaces the previous one with the same key; `0` = this frame only, so a value shown every frame stays one line |
| `Remove(key)`, `Clear()` | |

Unity logs show there too (and in the console's scrollback) only once you pick a level in the console: `log.screen.error` (errors), `log.screen.info` (`Debug.Log` only), `log.screen.all` (everything), `log.screen.clear` (off again, the default; also clears the screen). Each stays `ConsoleSettings.ScreenLogSeconds`; an error logged every frame stays one line. It runs on real time, so a pause doesn't freeze it. At most 24 lines. The console's overlay draws it ([CONSOLE.md → How it's built](CONSOLE.md#how-its-built)).

In builds without cheats `ScreenLog` does nothing and nothing draws it, but the string you build for it is still built: wrap per-frame `Show` calls in `if (Cheats.Enabled)`.

## Creature Lab

`Assets/_Game/Scenes/Prototypes/Proto_Enemies.unity`, built by `AgentScripts/Enemies/ProtoEnemiesSetup.cs` (re-runnable): a 100 × 120 m grid floor; WeaponsTest's armoury (moved over from `WeaponsTest.unity`) where the player starts; the showcase pedestals grouped by region on blue floor plates (Raiders: the goblins; Mushroom Forest: six creatures in front, the two bosses behind); 2 m behind them the 40 × 40 m fight area: walls on three sides, its open side towards the pedestals marked by a red line on the floor, cover inside (pillars, a divider, a low wall, rocks, a 3 m ledge with a ramp and one-way drop links off its other three sides, so enemies on it hop down to chase). Its scope has the Navigation (grid sized to the floor), Enemy, Spawn and CreatureLab installers (`_Core/_Debug/CreatureLab/`).

- **Pedestals** (`CreatureShowcase`) play every clip of their model in turn and turn slowly, each as wide as its creature at fighting size; a small nameplate in front shows its name, health, damage per hit and chase speed, and the clip playing. E works from any side (a trigger round pedestal and creature) and from twice the normal reach (`IFarInteractable`, about 5 m).
- **Spawning:** look at a pedestal and press E (again for more; `lab.count` at a time, plain unless `lab.variant` says elite): it appears at a random spot in the far half of the fight area, at least 15 m from the player, who stays put, never on a rock or pillar top (the spot must connect to the area's floor). `lab.spawn <card>` does the same from the console. At most 20 at once, counting spawns still on their way.
- **The area is their territory** (`SpawnOrders.Territory`): they wander inside it and notice the player with their normal senses (sight range, line of sight, alarming neighbours) only while the player is inside; once the player steps out they drop the hunt at once and never chase out. The creatures fight with the goblins' Melee subtree for now (chase, swing with their own clips); their own moves come with their roadmap phase (docs/superpowers/plans/2026-12-07-mushroom-forest-enemies.md).
- **Keys (this scene only):** **K** clears every lab spawn from the area (`lab.clear`), **L** takes the player back to the start to pick other creatures or weapons (`lab.home`). They're the Debug map's kill / revive keys: `LabHotkeys` takes them over from `PlayerCheats` while the lab is in the scene.
- **Commands:** `lab.*` and `enemy.freeze` (CONSOLE.md); `cheat.god`, `time.scale` and the rest still work. A help line shows on screen at start.
- **Kit:** `lab.kit` gives a backpack (first, so the rest fits), an AK47, pump shotgun, pistol, fire axe, ammo, three first aid kits and the three armour pieces (EQUIPMENT.md → Armour; the first vest and the helmet go straight into their gear slots).
- **Health bars** over every enemy come from the HUD (UI.md → Enemy health bars), in every scene with enemies.
- **Creatures:** built by `AgentScripts/Characters/Creatures/BuildCreatures.cs` (clips, then CharacterKit per `<Name>.animspec.txt`, then prefabs: order in its header; health is the sheets' × 5, `HealthScale`); vendor models on Built-in shaders (the Lil Pupinduy Enemy Creature pack) get first-party URP copies in the creature's `Materials/`, the vendor files are untouched. `CreatureStride.cs` measures a clip's ground speed from its planted feet (the controllers' thresholds). Play probes: `AgentScripts/Enemies/ProbeLab.cs` (`Spawn`, `Stand`, `Sample`, `Face`, `Aim`, `PutOnLedge`, `Press`, `Kill`, `Elites`, `Messages`).
- **Rebuilding the scene** (`ProtoEnemiesSetup.Build`) works with Proto_Enemies open if it's saved: it opens the main menu meanwhile and Proto_Enemies again after.
- Tests: `CreatureLabTests` (EditMode), `ProtoEnemiesSmokeTests` (PlayMode: spawns stay calm outside, notice the player inside, give up outside again).

## Debug hotkeys

The `Debug` input map (editor and dev builds): **N** next hour, **M** next phase (`WorldClockCheats`), **K** kill the player, **L** revive (`PlayerCheats`; in Proto_Enemies the Creature Lab takes K and L: clear the fight area, back to the start). They're off while the console has text input. The console has the same actions and more (`clock.nexthour`, `cheat.kill`…).
