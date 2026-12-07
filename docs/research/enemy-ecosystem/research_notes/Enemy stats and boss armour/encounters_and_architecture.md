# Encounter size and enemy architecture: notes (2026-12-07)

## How many enemies at once (sources)

- Doom 2016 attack tokens: an enemy "had to acquire a token from that pool before it could attack, and returned that token to the pool when it was finished"; every attack type has a limited number of tokens; higher difficulty = larger pools (Doomworld post, unofficial). https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-
- Doom Eternal composition: fodder "will always be in arenas" to be killed for supplies; grunts "distract you from the real threat—the heavy demons" (Game Developer analysis). Hugo Martin: "you have to have fodder in with the Marauders, so the player has a way to replenish ammo" (PC Gamer). https://www.gamedeveloper.com/design/the-dark-souls-design-of-doom-eternal
- Halo, "30 seconds of fun": an encounter = enter a space, plan an approach, execute it (Damian Isla, Bungie, via Gamasutra 2008); Griesemer: the core moment replayed "in different environments, with different weapons, vehicles, and enemies" (Engadget 2011). https://gamedeveloper.com/game-platforms/in-depth-bungie-on-eight-years-of-i-halo-i-ai
- Already in the skill references: Rogers' "fake scale" ("You're always threatened, but rarely seriously so"); Left 4 Dead layers (wanderers, mobs of 20-30, specials, bosses); Stout's Swarmer / Near / Far / Heavy mix; Amalur engagement slots; DRG trickle every 10-15 s between swarms; "fodder is dangerous through a verb, not health".
- Project decisions: raid cap at most 50 raiders alive, usually 20-30 (user, 2026-11-09); attack slots per player 3 today (`EnemySystemSettings.AttackersPerTarget`).

## Enemy architecture today (from ARCHITECTURE.md, SPAWNING.md, the enemy-ai skill)

- Behavior Designer Pro 3.3 trees in Manual mode, ticked round-robin by `EnemyManager` at 15 Hz, at most 200 visits a frame, far enemies (60 m+) at 4 Hz. BD Pro's own runtime runs on Unity Entities (its `BehaviorTreeSystemGroup`), and A* `FollowerEntity` moves agents through ECS too; our code stays MonoBehaviour / plain C# with VContainer.
- Measured (editor): 300 wandering goblins, PlayerLoop median 13.7 ms with trees at 0.18 ms; 80 goblins on screen ~2.3 ms main thread + ~1.6 ms GPU (animation and rendering); a bullet hit <= 0.7 ms; pooled wake ~1.1 ms, spawn budget 2 ms a frame. Not yet measured in a build (ROADMAP gate).
- Modular parts in place: `EnemyDefinition` (data per kind), shared subtrees from text specs (TreeKit: Wander, Melee, Ranged), `EnemyMover`, `EnemyStats` modifiers by source, `StaggerProfile`, `Hitbox`, `EliteSettings`, `SpawnService` / `PrefabPool` / spawn cards with weighted variants, `ProjectileSystem`, central sound and animation ticks, Awareness (sight, hit, shout).
- Not built: hearing, status effects, armour, move sets beyond one melee / one ranged attack, bosses, flying, burrowing, engagement tokens beyond the 3 melee slots.
- Stacking today: `EnemyStats` multiplies every modifier together ((base + adds) × every multiply): an elite ×2, an event ×1.5 and an aura ×1.3 compound to ×3.9.
