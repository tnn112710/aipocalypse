# Not built yet (don't assume these exist)

**Built agents besides enemies**, each following the main skill's tree and mover rules with its own bridge and central tick:
- Farm animals (cows, sheep, chickens, pigs): AnimalSystem, `Animal` + `AnimalManager`, spec `AgentScripts/Animals/Animal.tree.txt` ([ANIMALS.md](../../../../docs/technicals/ANIMALS.md)).
- The companion dog Loki: DogSystem, `Dog` + `DogManager`, spec `AgentScripts/Dogs/Dog.tree.txt` ([DOGS.md](../../../../docs/technicals/DOGS.md)).
- The service robots: RobotSystem, `Robot` + `RobotManager`, spec `AgentScripts/Robots/Robot.tree.txt` ([ROBOTS.md](../../../../docs/technicals/ROBOTS.md)).

**Not built:**
- Noise events besides gunshots: enemies hear only `ShotFired` (`EnemyHearing`, built 2026-12-09); footsteps, breaking and other noises aren't published. Sight is one ray per sense (`EnemySight`); the Senses Pack is installed but unused.
- Ragdolls on kinds other than the Kobolds (`EnemyRagdoll` is built for them, 2026-12-09); their cost at crowd scale is unmeasured.
- A visual alert cue (only the shout), enemy damage resistances, enemy events, distance LOD.
- The `EntityRegistry` spatial grid (ROADMAP → Foundation), the `INavigation` service, the Movement Pack adapter (`EnemyMoverPathfinder`).
- Target kinds other than the player, fences, the farm and the dog (crops, animals, drops, exits).
- Raid variety: quiet nights, the difficulty ladder, Blood Moon and eclipse raids (the weather has them; `IRaidSchedule` doesn't react yet), the midnight retreat.
- Flying movers, animal theft, other companions (drone, cat), bosses.

These exist only in the GDD ([behaviour-catalogue.md](behaviour-catalogue.md)): any behaviour taken from it is proposed and confirmed first, and the building blocks for them are in [building-blocks.md](building-blocks.md). When they land, unique agents follow unity-behavior-designer-pro §1 (own `EntityScope`, `EveryFrame` or Manual from their own system), and their notes belong in ARCHITECTURE.md → AI and the main skill.
