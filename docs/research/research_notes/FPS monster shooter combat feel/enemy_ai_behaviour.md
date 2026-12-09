# Enemy AI behaviour that reads as smart, aggressive and fun (FPS, monster focus)

Scope: techniques from F.E.A.R., Halo, DOOM 2016/Eternal, Left 4 Dead, Darktide/Vermintide, melee action games, and creature AI (S.T.A.L.K.E.R., Far Cry, Hunt: Showdown, theHunter, Deep Rock Galactic), with numbers where sources give them. Source quality is marked: **[primary]** = developer paper/talk/blog or interview with the developer; **[secondary]** = journalist write-up of a dev talk; **[community]** = wiki, guide or forum (treat as approximate). "Cheap" flags are my judgement for a solo developer on Behavior Designer Pro + A*.

---

## 1. Landmark FPS AI systems: F.E.A.R., Halo 2/3, DOOM 2016/Eternal, Left 4 Dead

### Takeaway

The best-regarded FPS AIs are mostly simple individual behaviours plus three tricks: (1) a central budget that limits who attacks and when (DOOM tokens, Halo task caps, L4D Director), (2) loud communication of intent (F.E.A.R. squad dialogue, Halo's exaggerated grunt panic), and (3) situations that make simple behaviours look coordinated (F.E.A.R.'s "flanking" is a side effect of moving to cover). None of them relies on deep cognition; all of them invest in what the player can see and hear.

### Cited Findings

**F.E.A.R. (Jeff Orkin, GDC 2006, "Three States and a Plan") [primary]** — [Paper PDF](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)

- The character FSM has only three states: Goto, Animate and UseSmartObject (effectively two, since UseSmartObject is a data-driven Animate). All complexity lives in choosing which state and parameters to use. — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- Behaviour was built by layering small goals/actions on top of each other, with no hand-written transitions: KillEnemy (Attack) → **Dodge goal "when a gun is aimed at him"**, satisfied by DodgeShuffle or DodgeRoll → **AttackMelee "when the player gets close enough… instead of wasting bullets"** → Cover goal (GotoNode, AttackFromCover, DodgeCovered) → **BlindFireFromCover: "If the A.I. gets shot while in cover, he blind fires for a while to make himself harder to hit"** → Ambush goal: when cover is invalidated, hide at a designer-marked ambush node → dialogue on top. — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- Same goals, different action sets give different creatures: with an identical Patrol + KillEnemy goal set, the soldier fires weapons, the assassin uses "lunges and melee attacks", and the rat has no attack so it fails to plan KillEnemy and falls back to Patrol. — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- Actions have costs to bias choices (example: OrderPizza cost 2.0 vs BakePie 8.0); A* searches the cheapest action sequence. Procedural preconditions can veto an action (e.g. a run-away action only valid if a safe path exists). — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- Squads run "zero or one squad behaviors" at a time. Only four simple squad behaviours exist: **Get-to-Cover** (everyone not in valid cover moves while one lays suppression fire), **Advance-Cover** (move to cover closer to the threat while one suppresses), **Orderly-Advance** (single file, each covers the one ahead, last faces backwards), **Search** (split into pairs that cover each other). A squad behaviour fills "slots" with available AI, sends orders, and the AI weighs orders against their own goals ("fleeing from danger may trump following an order to advance"). — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- **"we actually did not have any complex squad behaviors at all in F.E.A.R."** Flanking and pincer attacks emerge when an AI's only valid cover is reached by a back route, or when nearer cover happens to lie on both sides of the player. "Retreats emerge in a similar manner." — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- Squad dialogue makes the coordination visible: "Having A.I. speak to each other allows us to cue the player in to the fact that the coordination is intentional." The last survivor of a squad says a variation of "I need reinforcements" with **no reinforcement mechanism behind it**; the player attributes the next enemies to that call. Dialogue is two-way where possible (an ally asks an injured AI his status instead of a pain cry; one AI asks another if he sees anything). Dialogue also explains inaction: an AI that can't find better cover says **"I've got nowhere to go!"** "All decisions about what to say are made after the fact, once the squad behavior has decided what the A.I. are going to do." — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)

**Halo 2 (Damián Isla, GDC 2005, "Handling Complexity in the Halo 2 AI") [primary]** — [Game Developer](https://www.gamedeveloper.com/programming/gdc-2005-proceeding-handling-complexity-in-the-i-halo-2-i-ai)

- A behaviour DAG of about 50 core behaviours, roughly 10–20 children per combat parent; relevancy is a binary test; most parents use a prioritized list. AI ran at "30Hz or more"; about 100 actors allocated; about 30 character types. — [Isla 2005](https://www.gamedeveloper.com/programming/gdc-2005-proceeding-handling-complexity-in-the-i-halo-2-i-ai)
- **Impulses**: a trigger placed at a chosen point in the priority list that runs a behaviour defined elsewhere (e.g. `player_in_vehicle_impulse` above `fight_behavior` so the AI enters a vehicle only when the player does). — [Isla 2005](https://www.gamedeveloper.com/programming/gdc-2005-proceeding-handling-complexity-in-the-i-halo-2-i-ai)
- **Stimulus behaviours**: an event handler inserts a behaviour into the tree temporarily. Example: on "actor died" where the dead actor was a leader, a `flee_because_leader_died` stimulus is added **for one to two seconds**. Grunts get many retreat impulses; Flood swarm characters use a fully custom tree. — [Isla 2005](https://www.gamedeveloper.com/programming/gdc-2005-proceeding-handling-complexity-in-the-i-halo-2-i-ai)
- Designers place **firing positions** (points chosen for line of sight and weapon range); an **order** references a group of firing positions ("areas") and can transition automatically on triggers such as squad losses or the squad seeing the player. **Styles** whitelist behaviours: defensive disallows charge and search, aggressive disallows self-preservation, noncombatant allows only idle and retreat. — [Isla 2005](https://www.gamedeveloper.com/programming/gdc-2005-proceeding-handling-complexity-in-the-i-halo-2-i-ai)
- Character parameters inherit from a parent; "each child defines only significant variations from its parent" (a white Elite differs from a red one only in fight and vitality parameters). — [Isla 2005](https://www.gamedeveloper.com/programming/gdc-2005-proceeding-handling-complexity-in-the-i-halo-2-i-ai)

**Halo 3 encounter design [secondary]** — [Game Developer](https://www.gamedeveloper.com/design/combat-evolved-the-encounter-design-of-halo-3)

- Declarative, prioritized task tree: squads claim the highest-priority open task; **each task defines "how many NPCs can be assigned to it"**; squads that don't "have to travel far" are preferred, which keeps fights near the player and looks coordinated. "Stimulus overrides" force reactions to events, including "nearby commanding officers being defeated by the player". Sets of tasks activate at different points of a battle so the final enemies make a last stand. — [Game Developer](https://www.gamedeveloper.com/design/combat-evolved-the-encounter-design-of-halo-3)

**Halo 1 (Bungie, GDC 2002, "The Illusion of Intelligence") [primary]** — [talk page 6](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6)

- Players assume AI has abilities "similar to his own"; "There are no AI with perfect aim." An AI may have a power the player lacks if "the limits of that ability can be easily predicted". It is "important to alert the Player that a decision was made", even when the reason can't be shown, via custom animations and dialogue. — [Bungie 2002](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6)
- Species are caricatures: grunts are cowards (hide when targeted, panic when an Elite is killed); Elites are aggressive (rarely hide unless the player does; **"Berserk charge on massive damage"**). "Easier to make a caricature than a complex portrait." First impressions are staged: the first Elite is a "terrifying bad ass", the first grunt is easy, the first Hunter gets foreboding music. Enemy roles signal stakes: grunts alone mean the Covenant is unprepared, Elites mean a real fight. Strategic goals were "mostly faked". — [Bungie 2002](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6)
- Isla on readability: "subtlety flies straight over the player's head… you really have to crank it to 11." The grunt flee animation is deliberately overdone and paired with loud squealing, which is why players noticed it; grunts also stand in front of Elites, reinforcing the hierarchy through positioning. — [Game Developer, 2017](https://gamedeveloper.com/programming/abandoning-subtlety-to-create-immersive-ai-encounters)
- "30 seconds of fun" is Jaime Griesemer's line (not Isla's): "In Halo 1, there was maybe 30 seconds of fun that happened over and over"; the cut half of the quote was about replaying that loop "in different environments, with different weapons, different vehicles, against different enemies". — [Engadget 2011](https://www.engadget.com/2011-07-14-half-minute-halo-an-interview-with-jaime-griesemer.html)

**DOOM 2016 [secondary, from the id GDC talk]** — [Game Developer, "Cyber Demons"](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-)

- **Attack tokens per attack type** (melee, ranged, charged…): "A demon needs to request a token to make their attack, then release the token back to the system after use." Token counts differ per difficulty (no numbers published). A demon in front of the player can take a token from another demon so front-line demons don't stand idle. — [Game Developer](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-); a developer write-up adds that the stolen-from enemy cancels its attack and that higher difficulties have larger pools — [itch.io devlog, secondary](https://serfofcinder.itch.io/archetype-portal-to-hell/devlog/738495/enemy-ai-tech-talk). The original talk is the GDC 2018 session by Kurt Loudy and Jake Campbell — [GDC](https://gdconf.com/news/speaker-qa-kurt-loudy-jake-campbell-break-combat-philosophy-doom)
- Inverted cover: demons seek "open positions near cover that provide maximum visibility to the player" and never hide. Ranged demons (imp, cacodemon, mancubus) hold distance; others stay positioned to rush; pinky charges, hell knight lunges (with environment checks so lunges don't clip). — [Game Developer](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-)
- Fair accuracy: a weighted shot distribution makes demons **miss more when the player moves faster**; higher difficulties compensate more. Demons won't shoot explosive barrels near the player. "Focus Tracking" turns head, chest and hips through IK so demons always face the player. — [Game Developer](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-)
- Pain ladder: mild twitch (slightly affects aim) → falter/pushback (interrupts behaviour) → stagger (glory-killable). Weapon-specific reactions act as weaknesses: imps stop moving when hit by the assault rifle; zombies stagger quickly from shotguns. 16 AI archetypes; rule-based infighting between factions. — [Game Developer](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-)

**DOOM Eternal (Hugo Martin) [primary interview]**

- Enemies ("chess pieces") were made "much more responsive at the expense of maybe even some visual flair"; wind-ups "needed to get about two times faster" but remain "still a strong tell, because we need that"; the Mancubus area blast "is almost instant". "It's important that things react when they should react, with the speed they need to react." — [Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-evolving-the-combat-design-of-id-software-s-i-doom-eternal-i-)
- Weak points / "destructible demons" justified as engagement ("fun zone"); weak points tied to specific weapons push weapon switching; the Marauder is meant to teach target prioritization. — [PC Gamer](https://www.pcgamer.com/hugo-martin-doom-eternals-destructible-demon-system-makes-such-an-impact-2016s-doom-is-now-hard-to-play/); [PC Gamer, Marauder](https://pcgamer.com/doom-eternals-director-says-the-marauder-is-good-actually); [Den of Geek](https://www.denofgeek.com/us/games/bethesda/285445/doom-eternal-gameplay-preview-impressions) (search-snippet level, not read in full)

**Left 4 Dead (Michael Booth, Valve, 2009) [primary]** — [slides PDF](https://cdn.cloudflare.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)

- Movement: "Following path directly looks robotic." All actors use **reactive path following**: steer toward a look-ahead point farther down the path plus local obstacle avoidance; repathing is cheap and it "superposes well with mob flocking". **"To ensure the Common Infected horde are always dangerous, they have the ability to rapidly climb"**: hull traces find the obstacle, ceiling, ledge height and forward edge, then the closest match from "dozens of motion captured climb animations of various height increments" plays. — [Booth 2009](https://cdn.cloudflare.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)
- Behaviour architecture: Locomotion / Body / Vision / Intention components; Actions with OnStart/Update/OnEnd/OnSuspend/OnResume and transitions ChangeTo / SuspendFor / Done, each with a "reason" string for debug; events such as OnInjured, OnOtherKilled, OnSight, OnLostSight, OnSound. — [Booth 2009](https://cdn.cloudflare.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)
- "Structured Unpredictability": wanderers (high frequency), **mobs of 20–30 at randomized 90–180 s intervals on Normal**, specials at individually randomized intervals in areas **not visible to the survivors**, chosen per class (**Boomers spawn ahead "since they are slow and can't chase well"; Smokers pick areas above the team**). **75% of mobs come from behind**, because wanderers and specials are usually met ahead. Mob size grows from a minimum right after a spawn to a maximum over time. Bosses are placed every N units along the escape route from a shuffled deck of Tank / Witch / Nothing, with no repeats. Static placement was rejected: "Players are good at memorizing all static locations." — [Booth 2009](https://cdn.cloudflare.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)
- **Adaptive pacing**: per-survivor intensity rises with damage taken (proportional), incapacitation, being pulled off a ledge, and **nearby infected dying (inversely proportional to distance)**; it decays toward zero but **not while infected are actively engaging**. States: Build Up (full threat until intensity peaks) → **Sustain Peak 3–5 s** → Peak Fade (minimal threats until intensity leaves the peak range at a natural break) → **Relax 30–45 s** (or until the team travels far enough) → Build Up. Bosses ignore the pacing. "Algorithm adjusts pacing, not difficulty"; "Survivor Intensity estimation is crude, yet the resulting pacing works." — [Booth 2009](https://cdn.cloudflare.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)
- Survivor bots are kept believable with "imperfect knowledge — simulated senses", "simulated aiming", "reaction times". — [Booth 2009](https://cdn.cloudflare.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)

### Inferences

- The common pattern is **simple per-agent behaviour + a central coordinator + loud signalling**. A solo dev gets most of the "smart" feel from the coordinator and the signalling, not from smarter individual trees.
- **Cheap**: attack tokens per attack type (a small plain C# service the trees query); Halo-style stimulus behaviours (an event pushes a 1–2 s override, e.g. "pack leader died → flee/scatter"); F.E.A.R.-style barks chosen after the decision (no new AI needed, only audio); DOOM's "miss more when the player moves fast" accuracy rule for ranged kinds; L4D's out-of-sight spawning and "behind the player" spawn bias; L4D's crude intensity meter with Relax 30–45 s / Sustain 3–5 s as starting values.
- **Medium**: Halo firing positions / F.E.A.R. cover nodes become, for monsters, "attack positions" (ledges to leap from, bushes to ambush from) placed by hand or found by queries; reactive path following is close to what A* FollowerEntity already does, but L4D-style climbing needs per-height animations.
- **Expensive / skip for now**: full GOAP planner (F.E.A.R.'s value came from layering small behaviours, which a BD tree with priorities also gives); procedural climbing of arbitrary geometry.
- F.E.A.R.'s key lesson for monsters: the dodge-when-aimed-at, melee-when-close and blind-fire-when-shot behaviours are each one small action; "smart" is the sum of many small, visible reactions.

### Gaps

- DOOM token counts per difficulty were not published in the sources found; the GDC 2018 talk itself was not accessible.
- No primary source found for Halo "firing positions" density or for limits on simultaneous attackers in Halo beyond per-task participant caps.
- Jeff Orkin's Game AI Pro chapter on F.E.A.R. combat dialogue was not read.

---

## 2. Monster and creature AI specifically (S.T.A.L.K.E.R., Far Cry, Hunt: Showdown, Metro, Deep Rock Galactic, Dying Light, Vermintide/Darktide)

### Takeaway

Creature AI that feels threatening is built on one or two signature tricks per species with a clear counter (invisibility with a shimmer and a post-lunge recovery window; phantom clones with one real body; leap-then-retreat; sound-driven senses), plus pack and director logic around them. Developer documentation for creature AI is thin outside Fatshark and Valve; most S.T.A.L.K.E.R., Far Cry and Hunt details come from wikis and guides.

### Cited Findings

**S.T.A.L.K.E.R. mutants [community; no developer source found]**

- Call of Pripyat mutant behaviours: boar charges and circles its target; flesh wanders in small packs; blind dogs attack fast in packs (climbing onto rocks gives a safe spot); **pseudodog spawns phantom dogs that do no damage, making the real one hard to spot**; snork crawls on all fours and leaps at the player; **bloodsucker is invisible and fast, sneaking up to claw or grab**; burer is telekinetic, throws objects and can block bullets; **poltergeist can't detect you while you stand still**; pseudogiant is slow and absorbs heavy damage; controller uses psychic attacks (avoid line of sight); **chimera leaps at you, then jumps away**. — [ludo.guide CoP mutants](https://www.ludo.guide/guide/stalker-call-of-prypiat-enhanced-edition/mutants)
- S.T.A.L.K.E.R. 2 bloodsucker: visible as a distortion in the air while cloaked; **after a lunge there is a brief window where it is visible and recovering**; it turns invisible again after attacking and roams to ambush. Growls and footsteps on grass give its position away. — [game8](https://game8.co/games/STALKER-2-Heart-of-Chornobyl/archives/487762); [VideoGamer](https://www.videogamer.com/?p=1121421); [game8 tips](https://game8.co/games/STALKER-2-Heart-of-Chornobyl/archives/486119). An unofficial lore page says it withdraws, re-cloaks and circles back to attack from another direction — [fables.gg, unofficial](https://fables.gg/worlds/stalker-zone-of-the-chernobyl-z5zxch9hz0ye/lore/bloodsucker)
- S.T.A.L.K.E.R. 2 guides: snork's threat is leap attacks in tight spaces (tunnels, labs, basements); a slug to the legs interrupts it. Burer uses a telekinetic shield. Controllers and burers "punish slow reactions, poor cover use, and panic healing." — search-level summaries of [Sportskeeda](https://www.sportskeeda.com/esports/all-mutants-stalker-2), [TechWiser](https://techwiser.com/all-stalker-2-mutants-best-strategies-to-kill-every-mutant/), [Acer blog](https://blog.acer.com/en/discussion/2307/toughest-enemies-in-s-t-a-l-k-e-r-2-and-how-to-kill-them) (not read in full)
- A-Life 2.0 in S.T.A.L.K.E.R. 2 manages NPC spawns and shipped with acknowledged problems (harsh spawns near the player) that GSC said it was fixing. — [PC Gamer](https://pcgamer.com/games/fps/stalker-2-devs-reassure-players-yes-a-life-2-0-is-in-the-game-no-its-not-working-right-and-yes-fixes-are-on-the-way); [GamesRadar](https://www.gamesradar.com/games/fps/stalker-2-sleuth-discovers-why-the-ai-feels-particularly-harsh-its-because-it-is-but-the-devs-say-theyre-already-working-to-fix-the-broken-monster-spawns)

**Far Cry wildlife [secondary/community]**

- Far Cry 2 developer: animals react to the player and AI "but act like animals", can be scared, and may run toward an enemy camp. — [GamesRadar FC2 dev interview](https://gamesradar.com/far-cry-2-exclusive-dev-team-interview/4)
- Far Cry 3/4: predators hunt other wildlife (a tiger that spots a deer goes in for the kill); Far Cry 4's creative director said predators hunt prey; Bengal tigers try to sneak up on the player; eagles swoop at the player's head. — [TechRadar FC4 animals](https://techradar.com/news/gaming/the-animals-of-far-cry-4-that-are-going-to-kill-you-and-the-ones-that-ll-save-your-life-1272241) (search-snippet level)
- Far Cry Primal companion animals run on behaviour trees authored in XML tools. — [DTF summary, secondary](https://dtf.ru/gamedev/26588)

**theHunter: Call of the Wild (Expansive Worlds) — simulated animal AI [primary]** — [Game Developer](https://www.gamedeveloper.com/design/thehunter-call-of-the-wild-designing-believable-simulated-animal-ai)

- Senses: sight (most deer only detect moving objects), smell (wind direction matters; a downwind animal can flee before the player knows it was there), hearing (more noise in dense vegetation). When alerted, the animal plays a **smell / look / hear animation matching the sense that triggered**, and makes a warning sound that alerts nearby animals. — [Game Developer](https://www.gamedeveloper.com/design/thehunter-call-of-the-wild-designing-believable-simulated-animal-ai)
- Herd leader decides when to move; other animals finish their current activity first, then follow, so "the herd never moves in perfect sync". Approach paths vary per species (roe deer approach in an S-shape, fallow deer in a zigzag). Flee distance varies by the body part hit. — [Game Developer](https://www.gamedeveloper.com/design/thehunter-call-of-the-wild-designing-believable-simulated-animal-ai)

**Hunt: Showdown monsters [community]**

- Hellhounds rely on hearing more than sight and slowly creep toward any sound, so packs seem to attack out of nowhere; helmeted hellhounds are immune to headshots, which a developer reply called intended. Armored orient mainly by sound. Meatheads are slow when idle but fast when charging, with a huge health pool. AI monsters have **distinct audio cues per AI state (passive, alert, fighting, dying)**, so players can read state by ear. — search-level summary of [guided.news](https://guided.news/en/gaming/hunt-showdown-all-monster-enemy-types/), [ludo.guide](https://www.ludo.guide/guide/hunt-showdown/phase-1-clue-gathering/dealing-with-ai-monsters), [Steam discussion](https://steamcommunity.com/app/594650/discussions/8/2247803885929636841) (which claim came from which page was not pinned down)
- Noise attracting both AI and other hunters is a core design pillar. — [PC Gamer](https://pcgamer.com/noise-might-be-your-greatest-foe-in-hunt-showdown) (title-level)

**Darktide / Vermintide (Fatshark) [primary]** — [Darktide 101 dev blog](https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452)

- Roles: **Horde** ("numerous, varied, and fun to kill in masses"); **Roamers** split into Melee/Fighters (rush, force a quick kill or melee), Close/Assaulters (**stay 8–12 m from players**), Far/Riflemen (cover, potshots); **Specialists** split into **Disablers** (Pox Hound, Trapper: target one player and force the others to respond) and **Scramblers** (bombers, flamers, snipers, mutants: create chaos or split the team). — [Fatshark](https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452)
- "It's crucial that specialist enemies have clear audio and visual cues." "Their behavior should be simple so they are easily understood in chaotic situations." — [Fatshark](https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452)
- Hordes should "feel like a wave rather than individual enemies"; navigation avoidance stops them sharing one path at long range; a **slot system** (from Vermintide) spaces them around players up close; they vault over cover. — [Fatshark](https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452)
- The Vermintide director was heavily influenced by L4D's AI Director; once a team shows it can handle a boss, the director mixes it into a horde next time. — search-level summary of [PCGamesN](https://www.pcgamesn.com/warhammer-vermintide-2/vermintide-2-enemy-guide) and [GamingBolt interview](https://gamingbolt.com/warhammer-vermintide-2-interview-rat-kings-crew)

**Deep Rock Galactic [community]**

- Swarm events briefly raise spawn rates sharply with enemies arriving in tighter groups; swarmers are small fast grunt variants. — [DRG wiki Swarm](https://deeprockgalactic.gamepedia.com/Swarm); [Glyphid Swarmer](https://deeprockgalactic.wiki.gg/wiki/Glyphid_Swarmer). How glyphid pathfinding works on destructible terrain is only community speculation (voxel A* or shared flow fields). — [r/howdidtheycodeit thread](https://redlib.hbubli.cc/r/howdidtheycodeit/comments/1e69166/how_did_they_code_the_pathfinding_implementation)

### Inferences

- Signature-trick monsters map directly onto the project's planned roster: **bloodsucker pattern** (cloak → approach → lunge → visible recovery window → retreat/re-cloak, come back from a new angle) suits a werewolf or ambush beast; **pseudodog pattern** (one real body + harmless phantoms) suits a later psy/fae creature; **chimera/snork pattern** (leap in, hit, leap away) is the cheapest way to stop a melee monster from "walking straight at you"; **Hunt pattern** (hearing-driven, per-state audio cues) suits blind or cave monsters.
- Each trick has a counter the player can learn (shimmer + footsteps, the post-lunge window, standing still vs the poltergeist, headshots blocked by a helmet). That counter is what makes the monster read as designed rather than cheap.
- **Cheap**: per-state audio loops (idle/alert/fight/dying); sense-specific alert animations (sniff / look / listen); leader-led group movement with randomized follow delay; leap-in/leap-out attack pair; one-real-plus-phantoms is cheap if phantoms share the model and have no hitbox damage.
- **Medium**: cloaking (shader work + audio + retreat logic); sound-propagation perception (A* path distance from sound source is a good cheap approximation).
- Darktide's role split (horde / fighters / assaulters at 8–12 m / disablers / scramblers) is a useful template for the kobold-goblin-werewolf-cyclops roster: give each kind one role rather than all being generic melee.

### Gaps

- No developer source found for S.T.A.L.K.E.R. mutant AI (the bloodsucker's actual retreat rules, cloak timings, pack sizes), Far Cry predator stalking/flee logic, Metro nosalis/watchmen packs, Dying Light infected/volatile behaviour, or Deep Rock Galactic glyphid AI. The S.T.A.L.K.E.R. wiki (Fandom) returned HTTP 402 and a S.T.A.L.K.E.R. 2 mutant guide returned 403.
- Metro and Dying Light were not researched for lack of budget; treat them as open.

---

## 3. Melee monsters vs a gun-wielding player: making them dangerous instead of "walks straight at you and dies"

### Takeaway

Melee enemies stay dangerous through (a) movement that denies easy aim (leaps, charges, climbing, circling, retreat-and-re-engage), (b) a near/far split where only a few engage while the rest reposition, (c) attack pacing rules (staggered attacks every 2–3 s, none from off-screen), and (d) clear wind-ups with punish windows. Melee action games publish more concrete rules than shooters do.

### Cited Findings

- Survey of melee action games (God of War, DmC, Ninja Gaiden 2, Batman, The Last of Us, Aztez, Dead Island 2) [secondary, quoting developers] — [Game Developer](https://www.gamedeveloper.com/design/enemy-design-and-enemy-ai-for-melee-combat-systems):
  - In most games studied **an enemy attacks about every 2–3 seconds on average**; "Enemies do not attack the player simultaneously or shortly after one another." Enemies usually **hold their attack while the player is still in the stagger animation from the previous hit**.
  - Most games use a slot system to decide who attacks. Aztez groups attacks by hit area: "multiple enemies will never use an attack from the same category at the same time."
  - **Near/far split**: only a few enemies form the near group, the only group that melees; the far group uses ranged attacks sparingly; enemies constantly swap groups. DmC: "There is an area around the player where we don't want the enemies to go at all."
  - **God of War: "enemies almost never attack you off screen."** Dead Island 2: hits from outside the player's field of view deal reduced damage.
  - The Last of Us: humans spread out tactically, infected move individually and can swarm; fights are designed around one-on-one or one-on-two, and more than two attackers is deliberately overwhelming.
  - Enemies circle, idle and taunt to look engaged, and reposition on-screen before attacking.
  - Chasing: in open worlds enemies follow within a set distance of their patrol area or until the player is far enough away.
- **Kung-Fu Circle** (Kingdoms of Amalur: Reckoning origin) [community/secondary]: enemies take slots on a ring around the player and attack only with permission, so the player always has time to react; a stage manager grants and releases attack and position slots. — [Packt Unity AI Cookbook recipe](https://packtpub.com/en-si/product/unity-2018-artificial-intelligence-cookbook-9781788626170/chapter/coordination-and-tactics-5/section/building-a-fighting-circle-ch05lvl1sec60); [Tuts+ Battle Circle](https://code.tutsplus.com/battle-circle-ai-let-your-player-feel-like-theyre-fighting-lots-of-enemies--gamedev-13535t). Forum practice: each enemy takes the nearest free position, reserves an attack slot when it decides to attack and releases it on death or knockback; slots should be spaced beyond attack reach so one enemy's swing doesn't hit its neighbour (e.g. > 3 m apart for a 3 m swipe); the ring grows when positions run out. — [UE forum, surround](https://forums.unrealengine.com/t/how-to-make-ai-surround-player-instead-of-in-a-line/345629); [UE forum, hitboxes](https://forums.unrealengine.com/t/how-to-make-enemies-avoid-other-enemies-attack-hitboxes/502398); [gamedev.net tactical circle](https://humor.gamedev.net/forums/topic/701048-tactical-circle-system)
- DOOM gap closers: pinky charges, hell knight lunges (with environment checks), imps jump using one runtime-adjusted jump animation; tokens let the demon in front of the player steal an attack slot. — [Game Developer](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-)
- L4D commons stay dangerous because they "rapidly climb" any obstacle, approach via reactive path following with flocking (not single file), and mobs come mostly from behind (75%). — [Booth 2009](https://cdn.cloudflare.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)
- Halo Elites "Berserk charge on massive damage"; F.E.A.R. assassins satisfy KillEnemy with lunges and melee. — [Bungie 2002](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6); [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- Creature gap closers in S.T.A.L.K.E.R.: chimera leaps in then jumps away; snork leaps; bloodsucker approaches invisible and lunges; boar charges and circles. — [ludo.guide](https://www.ludo.guide/guide/stalker-call-of-prypiat-enhanced-edition/mutants); [game8](https://game8.co/games/STALKER-2-Heart-of-Chornobyl/archives/487762)
- Darktide: melee "Fighters" rush and force a quick kill or a melee switch; ranged Marauders switch to melee when players get too close; **running staggers continue forward instead of stopping** (keeps fast enemies like the Pox Hound threatening); turning animations blend to simulate momentum. — [Fatshark](https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452)
- theHunter animals approach in S-shapes or zigzags depending on species. — [Game Developer](https://www.gamedeveloper.com/design/thehunter-call-of-the-wild-designing-believable-simulated-animal-ai)

### Inferences

- "Walks straight at you and dies" has four separate fixes; each melee kind should use at least two:
  1. **Approach that denies aim**: zigzag or S-curve lateral offsets while closing (cheap: offset the A* destination sideways on a timer), sprint bursts between cover, approach from the flank the player isn't facing.
  2. **Gap closer with a punish window**: leap/lunge/charge from 4–8 m (my estimate, not sourced) with a readable wind-up, then a recovery the player can punish (bloodsucker/chimera pattern).
  3. **Hit and leave**: after an attack, back off or circle out (chimera "leaps in then jumps away", bloodsucker retreat-and-return), so the player must track it again.
  4. **Group pressure without dogpiling**: 1–2 in the near group with attack tokens; the rest circle at a ring outside attack reach, feint, or flank; one may be sent behind but should not hit from off-screen without an audio tell (God of War rule).
- Running staggers that keep forward momentum (Darktide) keep charging monsters threatening after they're shot, avoiding the "shoot once, it freezes" feel.
- **Starter numbers to tune from (all from cited sources)**: attack every 2–3 s per engaged enemy; 1–2 simultaneous melee attackers (TLOU design; more is "overwhelming"); human-like reaction delay 0.2–0.4 s, randomized per agent (Rabin, below); stimulus overrides last 1–2 s (Halo); ranged harassers at 8–12 m (Darktide); slot ring spaced wider than the attack reach.
- **Cheap**: token service + near/far groups + ring slots; zigzag destinations; hold attacks while the player is staggered; no off-screen hits without an audio cue. **Medium**: leap/lunge with landing validation (A* graph raycasts + a landing check); retreat-and-re-engage state. **Expensive**: climbing arbitrary geometry (L4D used dozens of mocap clips).

### Gaps

- No published numbers found for leap/lunge trigger distances, circling radius, or retreat distances in any FPS; the 4–8 m leap range above is my estimate.
- No source found on dodging *player aim* for melee monsters specifically, beyond F.E.A.R.'s dodge-when-aimed-at for soldiers.

---

## 4. Readability: telegraphs, barks and vocal cues, reacting to being aimed at or shot near, fleeing and morale

### Takeaway

Readability beats cleverness: every decision should be announced by animation, sound or speech, exaggerated well past "realistic" ("crank it to 11"). Wind-ups can be fast (DOOM Eternal halved them) as long as the tell stays strong. Reactions to the player's aim and shots (dodge, blind fire, suppression, surprise) are cheap and add a lot of perceived intelligence.

### Cited Findings

- "It is important to alert the Player that a decision was made", via custom animations and dialogue. — [Bungie 2002](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6)
- Isla: "subtlety flies straight over the player's head"; the grunt flee is overdone and paired with squealing, which is why it read. — [Game Developer 2017](https://gamedeveloper.com/programming/abandoning-subtlety-to-create-immersive-ai-encounters)
- F.E.A.R.: dialogue announces squad intent, covers for missing features ("I need reinforcements"), explains inaction ("I've got nowhere to go!"), and is chosen after the behaviour decision. — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- Telegraph structure: tells at the start of the attack animation, often colour-coded, stronger attacks get clearer tells; DmC sequence = preparation pose → weapon glint + sound → short second preparation → swing; Batman: Arkham City flashes an icon above an enemy about to attack; Ninja Gaiden 2's only tell is the enemy moving toward the player. No durations published. — [Game Developer](https://www.gamedeveloper.com/design/enemy-design-and-enemy-ai-for-melee-combat-systems)
- DOOM Eternal: wind-ups "about two times faster" than DOOM 2016, but "still a strong tell". — [Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-evolving-the-combat-design-of-id-software-s-i-doom-eternal-i-)
- Darktide: specials need "clear audio and visual cues" and simple behaviour; the Poxburster shows a visible fuse before a window where a timed push or backward dodge avoids all damage. — [Fatshark](https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452)
- Hunt: Showdown monsters have distinct audio for passive, alert, fighting and dying states. — [guided.news, community](https://guided.news/en/gaming/hunt-showdown-all-monster-enemy-types/)
- theHunter: alerted animals play an animation matching the sense that triggered (smell / look / hear) plus a warning call. — [Game Developer](https://www.gamedeveloper.com/design/thehunter-call-of-the-wild-designing-believable-simulated-animal-ai)
- **Reacting to aim and near-misses**: F.E.A.R. AI dodge (shuffle or roll) "when a gun is aimed at him" and blind fire when shot in cover — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf); Halo grunts hide when targeted — [Bungie 2002](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6); Darktide **suppression**: shots landing near a target make it stop firing and take cover briefly even if they miss — [Fatshark](https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452).
- **Reaction timing and surprise** [secondary]: human reaction time is "generally between 0.2 and 0.4 seconds" (citing Steve Rabin's Game AI Pro chapter "Agent Reaction Time: How Fast Should an AI React?"); agents reacting on the same frame look robotic, so randomize reaction times, limit how many react at once, and mix reaction types. Close-range pop-ins need their own near-instant reaction; if the player reappears far from the AI's last-known position "the AI should acknowledge it has been outsmarted, by looking surprised"; snapping orientation without a reaction "looks very unnatural". Barks: specific callouts repeat and annoy, so use cooldowns and fall back to generic lines ("OVER THERE", "I SEE HIM"). — [Game Developer, "You had me at aaaahhh"](https://www.gamedeveloper.com/design/you-had-me-at-aaaahhh-on-the-importance-of-reactions-in-game-ai); chapter listing at [Game AI Pro](https://gameaipro.com/)
- **Fleeing / morale**: Halo grunts flee when an Elite/leader dies (stimulus lasting 1–2 s in Halo 2; exaggerated animation + squeal) — [Isla 2005](https://www.gamedeveloper.com/programming/gdc-2005-proceeding-handling-complexity-in-the-i-halo-2-i-ai), [Game Developer 2017](https://gamedeveloper.com/programming/abandoning-subtlety-to-create-immersive-ai-encounters); Halo Infinite kept grunts fleeing and begging when their commander falls, though the same article's headline says Infinite's grunts are "less cowardly", so the extent is unclear — [GamesRadar](https://www.gamesradar.com/au/halo-infinite-grunts-are-less-cowardly-according-to-the-lead-narrative-designer) (search-snippet level); F.E.A.R. AI weigh orders against fleeing from danger — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf).
- L4D survivor bots are made believable with simulated senses, simulated aim and reaction times. — [Booth 2009](https://cdn.cloudflare.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)

### Inferences

- For monsters, "barks" are vocal cues, not speech (the project's no-AI-flavour content rule and creature theme fit roars, yips, howls): a distinct sound per intent (spotted you / calling the pack / about to leap / retreating / leader down). Choose the cue after the decision, like F.E.A.R.
- **Cheap and high-value**: (1) a wind-up animation + sound + optional eye/weapon glow for every damaging attack; (2) a per-state audio loop (idle/alert/fight); (3) dodge-sidestep when the player's crosshair rests on a monster for ~0.3–0.5 s (my estimate) with a cooldown so it can't dodge everything; (4) near-miss flinch/duck for small kinds; (5) "surprised" reaction when the player reappears far from the last-known spot; (6) randomized 0.2–0.4 s reaction delay so a group doesn't react on one frame.
- Exaggerate: animation and sound for group events (leader dies → whole pack yelps and scatters) should be louder and longer than feels natural in isolation.

### Gaps

- No source gave telegraph durations in milliseconds for any FPS; only DOOM Eternal's relative "2x faster". Rabin's chapter values were only seen quoted second-hand (0.2–0.4 s).
- No published threshold for "aim dwell before dodge" in F.E.A.R. or elsewhere.

---

## 5. Group tactics: attack slots/tokens, surrounding, pincer, pack leaders, alarm spreading, cross-kind synergies

### Takeaway

Group intelligence is mostly a coordinator that hands out a few roles (attacker, suppressor/harasser, flanker) and spatial slots, plus emergent flanking from geometry. Pack leaders and morale give the player a high-value target; role mixes (fodder + disabler + scrambler, shield-front + ranged-back) create the "combat chess" puzzle.

### Cited Findings

- DOOM: shared attack tokens per attack type; stealing by the demon in front; pool size per difficulty. — [Game Developer](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-); [itch.io devlog](https://serfofcinder.itch.io/archetype-portal-to-hell/devlog/738495/enemy-ai-tech-talk)
- F.E.A.R.: squad behaviours fill role slots (one suppresses while others move; pairs search); flanking/pincer/retreat emerge from moving to nearer cover around obstacles; dialogue sells it. — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- Halo 3: tasks with participant caps, nearest-squad assignment, stimulus overrides on commanding officers dying; Brute Chieftains coordinate Covenant squads; squads share a knowledge base ("clump") to cut world queries. — [Game Developer](https://www.gamedeveloper.com/design/combat-evolved-the-encounter-design-of-halo-3)
- Halo hierarchy: grunts in front of Elites; leader death → flee; species roles signal the stakes. — [Game Developer 2017](https://gamedeveloper.com/programming/abandoning-subtlety-to-create-immersive-ai-encounters); [Bungie 2002](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6)
- Darktide: slot system spaces melee hordes around players; the "Combat Vector System" places enemies relative to players **so they don't fire from all angles**; ranged pick the closest unoccupied cover opposite the player; Disablers pin one player to force a team response. — [Fatshark](https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452)
- L4D specials are spawned by role (Boomers ahead, Smokers above) and the Director mixes threat types; boomer vomit forces a mob spawn on the victim. — [Booth 2009](https://cdn.cloudflare.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf)
- Melee games: near/far groups with constant swapping; Aztez never lets two enemies use the same attack category at once; enemies wait while the player is staggered. — [Game Developer](https://www.gamedeveloper.com/design/enemy-design-and-enemy-ai-for-melee-combat-systems)
- Enemy-role taxonomy (melee games): Emphasizers (encourage a mechanic), Enforcers (require a mechanic, e.g. DmC Frost Knights only hurt by angelic weapons), Smashers (easy and fun to beat), Challengers (skill tests); tiers fodder / middle / elite / boss with higher tiers in smaller numbers; God of War 3 skeleton variants regular / shielded / golden-armoured. — [Game Developer](https://www.gamedeveloper.com/design/enemy-design-and-enemy-ai-for-melee-combat-systems)
- **Alarm spreading**: theHunter animals make a warning sound that alerts nearby animals — [Game Developer](https://www.gamedeveloper.com/design/thehunter-call-of-the-wild-designing-believable-simulated-animal-ai); Hunt hellhound packs creep toward sounds, so one noise pulls a pack — [guided.news, community](https://guided.news/en/gaming/hunt-showdown-all-monster-enemy-types/).
- Pack leader movement: herd leader decides, followers finish their activity then follow with a delay. — [Game Developer](https://www.gamedeveloper.com/design/thehunter-call-of-the-wild-designing-believable-simulated-animal-ai)
- Faction infighting (DOOM) adds emergent cross-kind moments: damage between factions is tracked and triggers infighting. — [Game Developer](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-)

### Inferences

- A minimal **pack coordinator** per encounter (or per pack) covers most of this: hand out 1–2 melee tokens, 1 "flanker" role sent to the slot behind/beside the player's view (with an audio tell before it strikes), the rest circling at the ring or harassing. Re-evaluate on events (token freed, member died, leader died).
- **Leader + fodder** is the cheapest cross-kind synergy for the kobold → goblin roster: a chieftain/shaman whose death triggers a 1–2 s panic/scatter stimulus in the others (Halo pattern), with a loud, exaggerated reaction.
- Other cheap synergies from the sources: shield-front + ranged-back (God of War shielded variants + DOOM ranged holding distance); disabler + fodder (Darktide: a grab/pin attack that is only dangerous because fodder is around); a "summoner/caller" whose howl pulls nearby packs (theHunter warning call + Hunt hearing).
- Emergent flanking is free if attack slots/approach points are chosen around obstacles: approaching the nearest free slot on the far side of a rock *is* a flank, as in F.E.A.R. — announce it with a vocal cue.

### Gaps

- No source gives numeric token counts or slot counts for any shipped FPS; DOOM's per-difficulty counts are unpublished.
- No primary source found on pack tactics of Metro's nosalis/watchmen, Far Cry wolves/dholes, or S.T.A.L.K.E.R. dog packs (beyond "fast, in packs").

---

## 6. Reactions to damage: flinch, stagger, knockdown, limb loss, enraged states

### Takeaway

A graded pain ladder (twitch → falter → stagger → finisher window) with weapon-specific reactions is the standard; it makes guns feel strong and gives the player openings. Low-HP states usually push behaviour toward extremes (berserk charge for brave kinds, flee for cowardly ones), and weak points/destructible parts change what the player aims at.

### Cited Findings

- DOOM 2016 pain ladder: mild twitch slightly affects aim; falter and pushback interrupt behaviour; stagger makes the demon glory-killable; glory kills drop health (bigger demons drop more); weapon-specific reactions (imps stop moving when hit by the assault rifle; zombies stagger quickly from shotguns); a planned cacodemon falter loop with the minigun was cut. — [Game Developer](https://www.gamedeveloper.com/design/cyber-demons-the-ai-of-doom-2016-)
- DOOM Eternal destructible demons and weak points ("fun zone") give frequent feedback and push weapon switching. — [PC Gamer](https://www.pcgamer.com/hugo-martin-doom-eternals-destructible-demon-system-makes-such-an-impact-2016s-doom-is-now-hard-to-play/); [Game Developer, resource management](https://www.gamedeveloper.com/design/the-aggressive-resource-management-of-i-doom-eternal-i-) (search-snippet level)
- Halo Elites: "Berserk charge on massive damage". — [Bungie 2002](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6)
- F.E.A.R.: blind fire when shot in cover; ally asks the injured AI for status instead of a pain cry. — [Orkin 2006](https://www.gamedevs.org/uploads/three-states-plan-ai-of-fear.pdf)
- Darktide: running staggers continue forward; the Mutant pauses after throwing a player and gives an extra-long opening when the player dodges successfully; the Poxburster's stagger window follows its fuse. — [Fatshark](https://forums.fatsharkgames.com/t/darktide-101-enemy-design-and-prototyping-dev-blog/98452)
- Hit reactions scale with several factors; a strong reaction followed by an instant return to normal looks inconsistent, so keep a damage state as memory (e.g. limp, wounded posture). — [Game Developer, reactions](https://www.gamedeveloper.com/design/you-had-me-at-aaaahhh-on-the-importance-of-reactions-in-game-ai)
- theHunter: hurt behaviour uses organ-specific animations and flee distance changes with the body part hit. — [Game Developer](https://www.gamedeveloper.com/design/thehunter-call-of-the-wild-designing-believable-simulated-animal-ai)
- Melee games hold attacks while the player is staggered; counter-attacks by enemies are harsh so are rare and mostly on higher difficulties. — [Game Developer](https://www.gamedeveloper.com/design/enemy-design-and-enemy-ai-for-melee-combat-systems)
- Hunt: helmeted hellhounds ignore headshots (intended, per a developer reply) — an armour piece changing where the player must aim. — [Steam discussion, community](https://steamcommunity.com/app/594650/discussions/8/2247803885929636841)
- S.T.A.L.K.E.R.: a slug to a snork's legs interrupts its leap (guide). — [TechWiser, community](https://techwiser.com/all-stalker-2-mutants-best-strategies-to-kill-every-mutant/) (search-snippet level)

### Inferences

- **Cheap**: three-tier pain ladder keyed on damage per hit or accumulated damage in a short window (twitch = additive anim only; falter = 0.3–0.6 s interrupt of the current BD task; stagger = longer window, open to a finisher or heavy hit — durations are my estimates); weapon-tagged reactions (shotgun always falters small kinds; a heavy weapon knocks down); persistent wounded state (limp, slower) after a threshold; per-species low-HP rule (brave kinds berserk-charge, cowardly kinds flee to the pack or to cover, then return — matches Halo caricatures).
- **Medium**: breakable armour/weak points (cyclops eye, golem core, ent bark plates) that change behaviour when broken (e.g. blinded cyclops swings wildly; broken golem core makes it slower but enraged).
- **Expensive**: true limb loss with behaviour change (needs mesh splitting/dismemberment); defer to bosses or skip.
- Keep stagger respecting momentum for chargers (Darktide) so a shot charger stumbles forward instead of freezing.

### Gaps

- No source gave stagger/falter durations, damage thresholds for each tier, or poise numbers for any FPS.
- No developer source on limb-loss behaviour change in Dying Light or F.E.A.R. (both have dismemberment) was found.
