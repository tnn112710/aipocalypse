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

`Assets/_Game/Scenes/Prototypes/Proto_Enemies.unity`, built by `AgentScripts/Enemies/ProtoEnemiesSetup.cs` (re-runnable): a 160 × 120 m grid floor, WeaponsTest's armoury (moved over from `WeaponsTest.unity`), a row of ten showcase pedestals, and an arena (walls, pillars, a low wall, a ledge with a ramp, three rock blocks) with the arena gate at its back. Its scope has the Navigation (grid sized to the floor), Enemy, Spawn and CreatureLab installers (`_Core/_Debug/CreatureLab/`).

- **Pedestals** (`CreatureShowcase`) play every clip of their model in turn, with its name on the sign, and turn slowly; each is as wide as its creature at fighting size. Every pedestal has a spawn card: the two goblins and the eight Mushroom Forest creatures (Boar, Deer stand-in, Toadstool, Mushroom, Cordyceps Ant, Spider minion, Giant Mushroom, Brood Mother).
- **Fights:** look at a pedestal and press E (or `lab.fight <name>`): the arena is cleared, the player is healed (revived if down) and put on the fight spot 17 m from the gate, facing it, and `lab.count` of the creature come from the gate, already hunting, plain unless `lab.variant` says elite. When the creatures are down or the player is, the screen log says how it went (time, health left); `lab.again` replays the last fight. `lab.spawn` adds more without clearing. The creatures fight with the goblins' Melee subtree for now (chase, swing with their own clips); their own moves come with their roadmap phase (docs/superpowers/plans/2026-12-07-mushroom-forest-enemies.md).
- **Commands:** `lab.*` and `enemy.freeze` (CONSOLE.md); `cheat.god`, `time.scale` and the rest still work. A help line shows on screen at start.
- **Kit:** `lab.kit` gives a backpack (first, so the rest fits), an AK47, pump shotgun, pistol, fire axe, ammo, three first aid kits and the three armour pieces (EQUIPMENT.md → Armour; the first vest and the helmet go straight into their gear slots).
- **Lab spawns keep hunting:** they arrive alerted (`SpawnOrders.Alerted`) and the lab reminds them every second, so they come for the player from anywhere on the floor. At most 20 at once, counting spawns still on their way. `lab.reset` also unfreezes. Unfreezing (`enemy.freeze false`) lets enemies think again one after another over 0.6 s, so they don't all swing on one frame.
- **Creatures:** built by `AgentScripts/Characters/Creatures/BuildCreatures.cs` (clips, then CharacterKit per `<Name>.animspec.txt`, then prefabs: order in its header); vendor models on Built-in shaders (the Lil Pupinduy Enemy Creature pack) get first-party URP copies in the creature's `Materials/`, the vendor files are untouched. `CreatureStride.cs` measures a clip's ground speed from its planted feet (the controllers' thresholds). Play probes: `AgentScripts/Enemies/ProbeLab.cs` (`Fight`, `Sample`, `Kill`, `Elites`, `Messages`).
- **Rebuilding the scene** (`ProtoEnemiesSetup.Build`) works with Proto_Enemies open if it's saved: it opens the main menu meanwhile and Proto_Enemies again after.
- Tests: `CreatureLabTests` (EditMode), `ProtoEnemiesSmokeTests` (PlayMode).

## Debug hotkeys

The `Debug` input map (editor and dev builds): **N** next hour, **M** next phase (`WorldClockCheats`), **K** kill the player, **L** revive (`PlayerCheats`). They're off while the console has text input. The console has the same actions and more (`clock.nexthour`, `cheat.kill`…).
