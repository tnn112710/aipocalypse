# Technical docs

One doc per system; read the one you touch. Update `CODE_STRUCTURE` whenever you add, move or remove a script.

- `ARCHITECTURE` (layout, data flow)
- `CODE_STRUCTURE` (script map — update whenever you add, move or remove a script)
- `CODE_STYLE` (C# conventions: naming, serialized fields, comments, weights, dictionaries)
- `PLUGINS`, `ASSETS`
- `SYNTY_CATALOG` (Synty packs not yet imported)
- `ASSET_STORE_OWNED` (Asset Store packs the account owns, by category)
- `UI` (HUD)
- `EQUIPMENT` (items, hotbar), `WEAPONS`
- `HANDS` (first-person grips, poses, clips)
- `CASTLE_BRAVO_GUNS` (every gun in the gun pack rated by how hard its reload is to animate; check before adding a gun)
- `ENVIRONMENT` (world map), `DAYNIGHT`
- `WEATHER` (sky weathers, wind levels, rain / wind / thunder sound)
- `DEFENSE` (fences, gates, breaking in, repair)
- `RAIDS` (raids, spawning schedule, death costs time)
- `FORECAST` (the night forecast and its board in the yard)
- `SPAWNING` (spawning and pooling anything, formations, air and water placement, open-world population, ambient flocks)
- `CONSOLE` (dev console, cheats)
- `DEBUG` (other debug tools)
- `BUILD` (player builds: build configs, Autobuild window, `ENABLE_CHEAT`)
- `SAVE` (save slots, autosave, pause and main menus, adding a system to the save)
- `CAMPFIRE` (the yard campfire: wood, fuel hours, lighting and putting out, the pile, the fuel bar)
- `SLEEP` (beds, the wake-up clock, the raid limit, the lie-down sequences)
- `NEEDS` (hunger, thirst, sanity, carried weight; every player stat as an upgradeable `StatId`)
- `ROBOTS` (the home robots: spots, greeting, the whistle, reactions, raids, the robots-only door, adding menu, working or flying robots)
- `ANIMALS` (farm animals: the pen, gate and bell, the pasture, Tokens they earn and hand over)
- `ENEMY_FRAMEWORK` (how enemy behaviour is built from shared parts: brain parts, legs, tags, scoring, effects, reactions, packs, spots, ecology, flight, detail levels; adding a kind with EnemyKit and placeholders)
- `ENEMY_STATS` (every enemy's main stats, per rank, built and proposed, with the "In game" column for picking the campaign's enemies)
- `DOGS` (the companion dog Loki: following, the command wheel, stay, its home spot, the whistle, jumping the fence)
- `LOCALIZATION` (string tables edited as CSVs, languages, `Loc` / `Text()`, fonts per language)
- `TESTING` (test layers, starting tests from scenario states instead of a fresh save, save fixtures, soak bot; mostly planned)
- `EDITOR_GOTCHAS` (traps when driving the Unity editor from an agent; shell differences)
