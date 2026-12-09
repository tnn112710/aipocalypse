# Enemy archetypes in monster and creature shooters

Scope: enemy roles in DOOM, Halo, S.T.A.L.K.E.R., Killing Floor 2, Left 4 Dead, Darktide, Deep Rock Galactic, Serious Sam (plus Diablo for elite affixes), turned into a catalogue for a solo-developed PC FPS: real firearms against stylized fantasy monsters, no humans.

Source quality: the best primary sources found were the Deep Rock Galactic wiki (game data: HP, weak spots, elite rules), Wikipedia's Left 4 Dead 2 article, the 2002 Bungie GDC AI talk, a Game Developer Q&A with Hugo Martin and the Game Developer "Trinity" setups article. Most per-enemy tactics for DOOM Eternal, KF2, STALKER 2 and Darktide come from community guides, and the search tool often didn't say which page each claim came from; those are flagged "attribution approximate". Fandom (L4D wiki), the KF2 wiki, the Epic Games Store DOOM article and the PC Gamer Marauder article body could not be fetched (402 / 403 / truncated).

## Frameworks designers use to classify enemy roles

### Takeaway
Shipped games classify enemies on two axes: **threat tier** (fodder / heavy / super-heavy in DOOM; common / special / boss in L4D; horde / specialist / elite in Darktide; trash / medium / large / elite in KF2) and **role**, meaning the problem the enemy poses to the player. The most useful designer framework found is "Trinity", which treats archetypes as the extremes of health × damage × range and asks each setup two questions: *who do you attack first, and with which weapon?*

### Cited Findings
- **DOOM Eternal tiers:** fodder demons die to one chainsaw charge, heavy demons need three, and super heavy demons (plus Lost Souls, Buff Totems and Cueballs) can't be chainsawed. The in-game Codex lists each demon's tier — [TrueAchievements](https://www.trueachievements.com/game/Doom-Eternal/walkthrough/2)
- DOOM Eternal examples: Gargoyles are fodder, Spectres and Whiplashes are heavy, the Doom Hunter is super heavy (Doom Wiki page may predate release) — [Doom Wiki](https://doomwiki.org/wiki/Doom_Eternal)
- "Chess pieces" framing: Hugo Martin says the team made "the chess pieces--the AI--much more responsive"; windups were shortened (the fireball windup about twice as fast) but kept "a strong tell, because we need that"; "It's important that things react when they should react, with the speed they need to react." — [Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-evolving-the-combat-design-of-id-software-s-i-doom-eternal-i-)
- Martin on arenas: "Too big, you actually feel slow. Too small, you're frustrated." On difficulty: "frustration is a part of mastery." Third act: "you will meet some other black belt-level AI." — [Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-evolving-the-combat-design-of-id-software-s-i-doom-eternal-i-)
- GameSpot calls the Doom Hunter fight an example of the "combat chess" id wanted: super heavies pressing the player while resources run low; Martin preferred the term "speed chess" — [GameSpot](https://www.gamespot.com/articles/doom-eternal-will-have-intense-boss-fights-heres-a/1100-6474375/)
- **Trinity archetypes** (each "a very typical example of one of the extreme boundaries of your game's design"): **Swarmer** (little health, weak attacks, close range), **Near** (lots of health, weak attacks, close), **Heavy** (lots of health, hard-hitting, long range), **Far** (little health, hard-hitting, long range). A setup is "a variously sized group of enemies of different Archetypes, placed on varied terrain"; every setup asks "Who do you want to attack first and what weapon will you use to do it?" — [Game Developer: Trinity Part 5](https://www.gamedeveloper.com/design/trinity-part-5-setups)
- **Halo, roles by range band:** Bungie's 2002 GDC AI talk (co-presented by Jaime Griesemer) built Grunt behaviour around cowardice and Elite behaviour around aggression — [halo.bungie.org GDC 2002](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6); Jackals carry shields — [The Illusion of Intelligence (PDF)](https://www.jmeiners.com/shamans/papers/ai/the_illusion_of_intelligence.pdf); Hunters were added to fill a gap as a heavy trooper, balancing the Elites' agility, the Jackals' mid-range threat and the Grunts' close-quarters threat — [Windows Central](https://www.windowscentral.com/former-halo-artist-details-design-history-hunters)
- **Left 4 Dead, common vs special:** "Special Infected aren't much stronger than Common Infected, but they have special abilities" (Gregory Weir, Gamasutra, via search summary) — [Game Developer: Interplay in Left 4 Dead](https://gamedeveloper.com/game-platforms/analysis-interplay-in-i-left-4-dead-i-)
- **Darktide:** community sources split enemies into specialists (sniper, pox burster, flamer, pox hound, trapper, mutant, bomber) and elites (maulers, gunners, shotgunners, Ogryns, berserkers; others add crushers, bulwarks, reapers). The lists disagree on gunners and shotgunners, and no official Fatshark list was found — [Steam thread](https://steamcommunity.com/app/1361210/discussions/0/3949155256707269103); [Prima Games](https://primagames.com/tips/what-are-elite-enemies-in-warhammer-40k-darktide-answered). Specials "disrupt a squad, e.g. by immobilizing a teammate"; one guide suggests at least one player builds around sniping them — [Gameslantern](https://gameslantern.com/article/darktide-enemies-list-guide)
- **Killing Floor 2:** one guide groups zeds as Medium (Bloat, Siren, Husk, E.D.A.R.), Large (Scrake, Fleshpound, Quarter Pound) and Elite (Rioter, Crawler, Gorefiend); other sources put Crawler and Stalker under lesser zeds — community guides (attribution approximate): [Bisect Hosting KF2 guide](https://www.bisecthosting.com/blog/killing-floor-2-beginners-guide-perks-zeds-maps-game-modes), [GamersDecide](https://gamersdecide.com/articles/killing-floor-2-enemies-killing-floor-2-bosses)
- **Deep Rock Galactic** tags some creatures "disruptive" (Stalker, Stingtail, Menace, Warden), separate from HP class — [DRG wiki: Enemies](https://deeprockgalactic.wiki.gg/wiki/Enemies)
- Generic role vocabulary from designers' posts: cannon fodder are "weak units that run in and distract you or prevent you from setting up, while other stronger enemies get into position"; a blocker "stands between you and any ranged enemies… highly defensive and may not have any offensive capabilities at all"; snipers engage at extreme range and the player must "match their range/accuracy, sneak, use mobility, reflect their attacks" — [r/gamedesign comment (Redlib mirror)](https://redlib.astrial.org/r/gamedesign/comments/1kuh2ve/learning_about_enemy_design/muelxhh/?context=3). Fodder: "low HP, attack in swarms and designed to overwhelm" — [2Worlds design doc](https://2worlds.gitbook.io/2worlds-documentation/enemies-and-dungeon-system/enemy-types/role-archetypes)
- The Division's enemy write-up lists snipers as long-range, accurate assault — [Game Developer: Enemy AI design in The Division](https://gamedeveloper.com/design/enemy-ai-design-in-tom-clancy-s-the-division)

### Inferences
- A workable two-axis model for this project: **tier** (fodder / heavy / super-heavy / boss) sets health, count and kill priority; **role** (the problem it poses) sets behaviour. The same role can exist at several tiers (a fodder flanker kobold, a heavy flanker werewolf).
- DOOM's chainsaw rule makes a tier *readable through a player tool*. An equivalent here (e.g. "melee executes fodder only", "a shotgun knockback staggers heavies but not super-heavies") keeps tiers legible without UI.
- Trinity's question pair ("who first, which weapon") is the test for whether a new archetype earns its place: if it doesn't change either answer, it's a reskin.
- Halo shows that a small roster (4 core types) covering close / mid / agile / heavy, with a personality per type (cowardly, aggressive), carries a whole campaign. That suits a solo scope.

### Gaps
- Primary DOOM Eternal sources (GDC talk, Codex text) were not retrieved; tiers are from a walkthrough site and the Doom Wiki.
- No official Darktide or KF2 classification was retrieved (the KF2 wiki returned 403).
- AI and Games and Game Maker's Toolkit videos on enemy design were not reviewed in this pass.

## What archetype sets do these games use?

### Takeaway
Every roster mixes many cheap fodder units, a few heavies with readable weak points, and a set of "specials" that each break one player habit (standing still, camping, splitting up, ignoring the sky). DRG and L4D are the clearest rosters; DOOM Eternal adds the destructible weak point as a per-enemy "answer"; STALKER adds the psychic and invisible mutants.

### Cited Findings
**DOOM Eternal** (weak-point details from community guides, attribution approximate: [Gamepressure bestiary](https://www.gamepressure.com/doom-eternal/bestiary/zdd16b), [Thumbsticks](https://www.thumbsticks.com/how-to-exploit-demon-weaknesses-doom-eternal/), [Gameranx](https://gameranx.com/features/id/194847/article/doom-eternal-the-best-way-to-beat-every-monster-bestiary-weaknesses-guide/))
- Cacodemon: the tutorial pushes the player to throw a grenade at it (into its mouth).
- Revenant: its two shoulder cannons are destructible weak points.
- Arachnotron: a large turret on its back (the guides didn't confirm it as the weak point).
- Mancubus: heavily armoured front, vulnerable back (tentative attribution). Its AoE blast is "almost instant" — [Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-evolving-the-combat-design-of-id-software-s-i-doom-eternal-i-)
- Carcass: projects an energy shield; the Plasma Rifle is the recommended answer. Shield soldiers: the Blood Punch shatters their shield instantly.
- Doom Hunter (super heavy, mobile, fires rockets): first weak spot is its underside — [GameSpot](https://www.gamespot.com/articles/doom-eternal-will-have-intense-boss-fights-heres-a/1100-6474375/) + guides.
- Weapon mods that answer weak points: the Heavy Cannon's Precision Bolt destroys weak points in one shot; the Combat Shotgun's sticky bomb blast can destroy them.
- Marauder: teaches weapon swapping; forces the player to switch from aggressive play on fodder to restrained, reactive play — [PC Gamer](https://www.pcgamer.com/doom-eternals-director-says-the-marauder-is-good-actually/) (via search summary; the article body couldn't be fetched)

**Halo**
- Grunts: cowardly, need headshots. Jackals: shields, beaten with grenades or melee after stripping the shield. Hunters "reward rhythm" — [Game Developer: Should Halo 4 get new enemies?](https://gamedeveloper.com/design/should-halo-4-get-new-enemies-). Elites aggressive — [GDC 2002](https://www.halo.bungie.org/misc/gdc.2002.haloai/talk.html?page=6)
- Halo 5 kept the Elite / Grunt / Jackal grouping, scaled up into more clusters — [Game Developer: Halo 5 campaign design](https://gamedeveloper.com/design/inside-the-campaign-design-of-i-halo-5-guardians-i-)
- Griesemer described the original encounter structure as a three-act design whose acts shouldn't be blended — [AOL](https://www.aol.com/articles/made-breaking-no-reason-one-093306053.html)

**Left 4 Dead 2 special infected** — [Wikipedia](https://en.wikipedia.org/wiki/Left_4_Dead_2)
- Boomer: vomits bile that blinds briefly and draws Common Infected onto the target; explodes on death and can bile nearby survivors.
- Hunter: pounces from great distance and keeps attacking the pinned survivor until a teammate shoves or kills it.
- Smoker: pulls a survivor from range with its tongue and chokes them; on death releases a smoke cloud that blocks vision.
- Charger: charges, grabs one survivor and carries them "away from the others", scattering and stunning those it hits, then pummels the captive until killed or stunned.
- Jockey: rides a survivor and steers them into other infected or hazards until shoved off.
- Spitter: acid that pools on the ground; the puddle hurts more the longer it lingers.
- Tank: punches survivors off their feet, throws cars and concrete slabs; "unless the Survivors work as a team" they are quickly downed.
- Witch: attacks whoever provokes her (damage, loud noise, light, proximity), can down or kill in one hit; a wandering variant exists.
- AI Director spawns enemies, health and defibrillators "based on players' performance"; in L4D2 it forces players "through difficult gauntlets to reach safety".
- A special called "the Leaker" was cut from L4D2 because it was predictable — [Kotaku](https://kotaku.com/why-valve-took-a-leak-er-out-of-left-4-dead-2-5447665)
- Specials are designed around co-op: once they're in action "you cannot take them alone" — [TechRaptor](https://techraptor.net/content/10-years-of-left-4-dead)

**Deep Rock Galactic** — [DRG wiki: Enemies](https://deeprockgalactic.wiki.gg/wiki/Enemies) unless noted
- Fodder ladder: Glyphid Spawn (5 HP), Swarmer (12), Grunt (90, head ×2, armoured body), Slasher (148), Guard (270, front legs take no damage).
- Exploder: 20 HP, takes extra melee damage. Bulk Detonator: 4000 HP, explosive-resistant, three 200 HP bulbs as weak points.
- Praetorian: 750 HP, front body and legs take no damage, weak spot on the back; the colony's tank, often backed by grunts — [Praetorian](https://deeprockgalactic.wiki.gg/wiki/Glyphid_Praetorian). Oppressor: 900 HP, unbreakable front armour, much smaller back weak point — [Oppressor](https://deeprockgalactic.wiki.gg/wiki/Glyphid_Oppressor)
- Acid Spitter (120 HP, ranged), Web Spitter (39.9 HP; the name suggests it slows).
- Menace: fires gooey projectiles from above, digs and reappears elsewhere to dodge return fire; side sacs are the weak point — [Menace](https://deeprockgalactic.wiki.gg/wiki/Menace)
- Warden: spore emitter buffs nearby Glyphids with substantial damage resistance, can't buff itself; weak point is the back sacs (rear bulb ×3) — [Warden](https://deeprockgalactic.wiki.gg/wiki/Glyphid_Warden)
- Stalker (360 HP, weak to melee) and Stingtail (400 HP): both tagged disruptive.
- Flyers: Mactera Spawn (abdomen ×3), Tri-Jaw, Grabber (500 HP, weak to melee), Brundle (armoured abdomen), Goo Bomber (sacs ×3). Naedocyte Shockers / Hatchlings (5 HP) flock to players and sting. Deeptora wasp swarms come from immobile nests that are weak to fire.
- Stationary hazards: Cave Leech (100 HP), Stabber Vine (claw takes no damage; base of claw ×3), Spitball Infector (stationary, weak to fire), Barrage Infector, Pit Jaw ("similar to a Cave Leech"), Brood Nexus (stationary, spawns Glyphid Spawn), Naedocyte Breeder (lays Roe that hatch into Hatchlings).
- Separators: the Nayaka Trawler "separates unaware dwarves from their team"; the passive Mobula Cave Angel can carry a dwarf through the air.
- Chargers: Q'ronar Youngling and Shellback roll into a ball and ram (same body at two sizes).
- Healer: Korlok Tyrant-Weed boss with Healing Pods that heal it.
- Machines: all Rival Tech dies instantly when fully set on fire; the Robotic Appendage's head is a *fake* weak spot (×1.5).
- Weak-spot rule: area, damage-over-time and spray damage mostly don't get the weak-spot bonus.

**Killing Floor 2** — community guides, attribution approximate: [Bisect Hosting](https://www.bisecthosting.com/blog/killing-floor-2-beginners-guide-perks-zeds-maps-game-modes), [dtgre monster guide](https://www.dtgre.com/2015/05/killing-floor-2-pc-monster-guide.html), [GamersDecide](https://gamersdecide.com/articles/killing-floor-2-enemies-killing-floor-2-bosses), [Steam thread](https://steamcommunity.com/app/232090/discussions/0/1694923613864424288)
- Stalker: invisible until it attacks in melee, and frail.
- Bloat: its acid spit is more dangerous than its cleaver.
- Siren: the screech is the threat; one big shotgun or nail-gun blast usually takes her head off.
- Husk: fires fireballs; weak point on its backpack. One forum user rates it the most dangerous zed.
- Scrake: 50% damage resistance to grenades.
- Fleshpound: "an extreme danger"; glowing chest plate is the weak point.
- Elite Crawler: has a last move on death.

**S.T.A.L.K.E.R. (mostly STALKER 2)** — guides, attribution approximate: [Gamepressure](https://www.gamepressure.com/stalker-2/mutants/zd116d1), [Sportskeeda](https://www.sportskeeda.com/esports/all-mutants-stalker-2), [EGW](https://egw.news/gaming/news/36934/all-mutants-in-stalker-2-full-list-weaknesses-and--ob5QtqtRx), [Respawn Media (RU)](https://respawn.media/gaming/nzvwg-vse-mutanty-v-stalker), [GamePro (DE)](https://www.gamepro.de/artikel/stalker-2-mutanten-guide,3423752.html)
- Bloodsucker: camouflages / turns invisible.
- Burer: drains stamina, knocks the weapon out of your hands in line of sight, flings objects and fires telekinetic blasts (a "Poltergeist + Controller blend").
- Controller: psi attacks that raise psi radiation and cause hallucinations.
- Poltergeist: throws objects; one source says it can summon allies.
- Pseudogiant: damage comes mainly from its ground shockwave; circle it in the open.
- Chimera: bear-like, about five times a Bloodsucker's health; the DLC Shadow Chimera adds illusions.

**Serious Sam**
- Beheaded Kamikaze: easy to kill but rushes in among other enemies, so kill it first, at range; its blast can kill through strong armour; two automatic-rifle bullets or one laser beam — [Serious Sam wiki](https://serioussam.fandom.com/wiki/Beheaded_Kamikaze)
- Kleer Skeleton: sometimes flanks when targeted; ranged ball-and-chain attack — [Serious Sam wiki](https://serioussam.fandom.com/wiki/Kleer_Skeleton)
- Sirian Werebull: fast charger that rams with its horns; dangerous in packs — [TrueAchievements SS4](https://www.trueachievements.com/game/Serious-Sam-4/walkthrough)

### Inferences
- DRG's roster is the closest model for a creature (non-human) shooter: one body plan (Glyphid) stretched across fodder, tank, spitter, buffer, exploder, flyer and burrower roles, each with a weak spot that rewards precision. That maps well to "real firearms vs monsters".
- L4D's specials are each one sentence long and each punish one behaviour. That's the right granularity for a solo developer.

### Gaps
- Not covered by any source retrieved: Halo Brutes and Flood (carrier / infection forms), DOOM Pinky, Prowler, Whiplash, Spirit and Arch-vile behaviour, Vermintide specials, Hunt: Showdown, Metro, Painkiller, Dusk, Ultrakill, Returnal and Far Cry predators. The report writer should treat those games as unsourced in these notes.
- KF2 Fleshpound/Scrake rage triggers and Siren screech effects (projectile destruction) weren't confirmed.
- STALKER guides mix STALKER 2 with the originals; mutant behaviour may differ per game.

## Archetype catalogue grouped by role

### Takeaway
About 20 distinct roles recur across these games. Each is defined less by its stats than by **the player habit it punishes** and **the answer it demands** (a weapon, a position, a target priority). The cheapest way to get many distinct behaviours from few models is role × tier × elite affix.

### Cited Findings
(Per-role evidence from the sources above; game examples only where a source confirmed them.)
- **Fodder / swarm:** low HP, swarms, distracts while stronger enemies get into position — [2Worlds](https://2worlds.gitbook.io/2worlds-documentation/enemies-and-dungeon-system/enemy-types/role-archetypes), [r/gamedesign](https://redlib.astrial.org/r/gamedesign/comments/1kuh2ve/learning_about_enemy_design/muelxhh/?context=3). Examples: DRG Spawn / Swarmer / Grunt ([DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Enemies)), DOOM fodder (one chainsaw charge, [TrueAchievements](https://www.trueachievements.com/game/Doom-Eternal/walkthrough/2)), Halo Grunts (cowardly, headshots).
- **Rusher / charger:** Serious Sam Werebull ([TA](https://www.trueachievements.com/game/Serious-Sam-4/walkthrough)), L4D Charger ([Wikipedia](https://en.wikipedia.org/wiki/Left_4_Dead_2)), DRG Q'ronar Shellback roll-ram ([DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Enemies)).
- **Flanker / ambusher:** Kleer flanks when targeted ([SS wiki](https://serioussam.fandom.com/wiki/Kleer_Skeleton)); L4D Hunter long-range pounce ([Wikipedia](https://en.wikipedia.org/wiki/Left_4_Dead_2)); DRG Nayaka Trawler separates unaware players ([DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Enemies)).
- **Tank / bruiser:** "tanks create space for other enemies to operate, not to single-handedly win the fight" (Game Developer–hosted design blog, exact page not confirmed); Halo Hunter heavy trooper ([Windows Central](https://www.windowscentral.com/former-halo-artist-details-design-history-hunters)); L4D Tank; KF2 Scrake / Fleshpound; STALKER Pseudogiant (shockwave), Chimera (5× HP).
- **Shielded / front-armoured:** Halo Jackal (grenade or melee after stripping) — [Game Developer](https://gamedeveloper.com/design/should-halo-4-get-new-enemies-); DRG Praetorian / Oppressor / Guard (front immune, back weak) — [DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Enemies); DOOM shield soldier (Blood Punch) and Carcass energy shield (Plasma Rifle) — [Gamepressure](https://www.gamepressure.com/doom-eternal/bestiary/zdd16b) (attribution approximate).
- **Weak-point heavy (destructible parts):** DOOM Revenant shoulder cannons, Cacodemon grenade-in-mouth; DRG Bulk Detonator bulbs (200 HP each), Menace side sacs, Warden rear bulb ×3; KF2 Husk backpack, Fleshpound chest plate.
- **Ranged / artillery (lobbed or slow projectiles):** DRG Acid Spitter, Menace (from above), Goo Bomber, Barrage Infector; KF2 Husk fireballs, Bloat acid; DOOM Imp fireball with "a strong tell" ([Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-evolving-the-combat-design-of-id-software-s-i-doom-eternal-i-)); Kleer ball-and-chain.
- **Sniper:** Darktide sniper specialist ([Steam](https://steamcommunity.com/app/1361210/discussions/0/3949155256707269103)); DRG Rival Sniper Turret ([DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Enemies)); answers: match range, sneak, use mobility, reflect ([r/gamedesign](https://redlib.astrial.org/r/gamedesign/comments/1kuh2ve/learning_about_enemy_design/muelxhh/?context=3)).
- **Support, buffer / shield-giver:** DRG Warden grants nearby Glyphids damage resistance, not itself ([Warden](https://deeprockgalactic.wiki.gg/wiki/Glyphid_Warden)); DOOM Buff Totem (listed as non-chainsawable, [TA](https://www.trueachievements.com/game/Doom-Eternal/walkthrough/2)); DOOM Carcass shield.
- **Support, healer:** DRG Korlok Healing Pods heal the Tyrant-Weed boss ([DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Enemies)); "Support heals the Tank" in the generic Tank + Damage + Support setup (design blog, attribution unconfirmed; candidate: [Wayline](https://www.wayline.io/blog/designing-engaging-enemy-archetypes)).
- **Summoner / spawner:** DRG Brood Nexus spawns Glyphid Spawn; Naedocyte Breeder lays Roe that hatch; Deeptora nests release swarms ([DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Enemies)); STALKER Poltergeist summons allies (one source, [Gamepressure](https://www.gamepressure.com/stalker-2/mutants/zd116d1)).
- **Disabler, grab / pin:** L4D Smoker (pull and choke), Hunter (pin), Charger (carry off), Jockey (steer into hazards) ([Wikipedia](https://en.wikipedia.org/wiki/Left_4_Dead_2)); Darktide trapper, pox hound, mutant ([Steam](https://steamcommunity.com/app/1361210/discussions/0/3949155256707269103)); DRG Mactera Grabber, Mobula Cave Angel (carries a player).
- **Disabler, blind / disarm / mind:** L4D Boomer bile (blinds + attracts horde), Smoker death cloud; STALKER Burer (disarm, stamina drain), Controller (psi, hallucinations).
- **Area denial:** L4D Spitter acid pool that grows more dangerous; Smoker cloud; DOOM Mancubus near-instant AoE; DRG Septic Spreader, Lithophage infected; Diablo Desecrator / Molten / Plagued / Arcane Enchanted rotating beam ([Maxroll D3](https://maxroll.gg/d3/resources/elite-affixes), [Diablo Wiki](https://diablowiki.net/Arcane_Enchanted)).
- **Flyer:** DRG Mactera family and Naedocyte stinger swarms; DOOM Cacodemon and Gargoyle.
- **Burrower:** DRG Menace digs and resurfaces elsewhere to dodge return fire ([Menace](https://deeprockgalactic.wiki.gg/wiki/Menace)).
- **Exploder / kamikaze:** Serious Sam Kamikaze (kill first, at range) ([SS wiki](https://serioussam.fandom.com/wiki/Beheaded_Kamikaze)); DRG Exploder (weak to melee) and Bulk Detonator; L4D Boomer death burst; Darktide pox burster; KF2 elite Crawler death move.
- **Hidden / stationary ambusher:** DRG Cave Leech, Stabber Vine, Pit Jaw, Spitball Infector (stationary, plant-like); L4D Witch (dormant until provoked by damage, noise, light or proximity).
- **Invisible:** KF2 Stalker (invisible until it attacks, but frail); STALKER Bloodsucker camouflage.
- **Enrager / berserk:** L4D Witch (provoked → one-hit lethal); KF2 Fleshpound rated "extreme danger" (rage trigger not confirmed in sources).
- **Duelist / skill check:** DOOM Marauder (weapon-swap lesson, reactive play) — [PC Gamer](https://www.pcgamer.com/doom-eternals-director-says-the-marauder-is-good-actually/).
- **Screamer / alarm:** KF2 Siren screech (kill-priority special).
- **Passive / loot:** DRG Loot Bug and Huuli Hoarder drop resources when hurt ([DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Enemies)).

### Inferences
The catalogue below synthesises the findings above. "Fits" suggests creatures from the project's list for each role; these are design suggestions, not sourced facts. Items marked † rely on general genre knowledge not verified in this pass.

| Role | Does | The answer (what beats it) | Pairs well with | Games | Fits |
| --- | --- | --- | --- | --- | --- |
| Fodder / swarm | Many low-HP melee units; screen and distract | Spray, AoE, melee; don't let it pin you while bigger threats line up | Any ranged or heavy unit (fodder buys them time) | DRG Grunt/Swarmer, DOOM fodder, Halo Grunt, L4D commons | Kobolds, goblins, saplings, small lizards |
| Rusher / charger | Telegraphed straight charge, heavy hit, stun or knockback | Sidestep the line, punish the recovery; shoot during the windup | Snipers / artillery (the dodge exposes you); narrow arenas | Serious Sam Werebull, L4D Charger, DRG Shellback | Werewolf, satyr ram, boar-like lizards, Q'ronar-style rolling golem |
| Flanker / ambusher | Circles, attacks from the side or behind, pounces from range | Back to a wall, sound awareness, turn and shotgun | A frontal tank or shield that holds your eyes forward | Kleer, L4D Hunter, DRG Nayaka | Werewolves, lizards (wall-climb †), goblin knife-runners |
| Tank / bruiser | High HP, slow, big hits; makes space for others | Kite, keep range, focus fire, use heavy weapons; kill its escorts first | Fodder escort, ranged backline, buffer | Halo Hunter, L4D Tank, KF2 Scrake, STALKER Pseudogiant | Giants, ents/treants, ogre-type cyclops |
| Front-shielded / armoured | Front immune; weak spot behind or exposed while attacking | Flank, explosives to strip, shoot exposed part during its attack | Ranged units (you can't flank under fire), chargers | Halo Jackal, DRG Praetorian/Oppressor, DOOM shield soldier | Golems (stone front, crystal core on back), shield-bearing kobolds, turtle-like lizards |
| Weak-point heavy | Destructible parts that disable attacks | Precision weapon on the part (rifle, marksman shot) | Swarm (pressure while aiming) | DOOM Revenant / Arachnotron, DRG Bulk Detonator, KF2 Fleshpound | Crystal elementals (shatter crystals), cyclops eye, dragon wing joints |
| Ranged / artillery | Lobbed or slow projectiles, often from cover or height | Close the gap, use cover, hitscan it from range | Fodder in front, tank as blocker | DRG Acid Spitter / Menace, KF2 Husk, DOOM Imp | Imps (fireballs), spitting plants, goblin slingers, drakes |
| Sniper | Long-range, high damage, telegraphed (laser / glint) | Break line of sight, counter-snipe, close in under cover | Rushers and swarms that make you leave cover | Darktide sniper, DRG Sniper Turret | Cyclops eye-beam, crystal emitters, lizard spine-shooters |
| Buffer / shield-giver | Grants armour, damage resistance or speed to allies; weak itself | Priority target; reach it through the pack | The group it buffs (tank + buffer is the classic) | DRG Warden, DOOM Buff Totem / Carcass | Satyr pipers (buff / enrage), crystal elementals shielding golems, shamans † |
| Healer | Heals allies or a boss; often fragile or stationary | Kill first, interrupt, explosives | Tanks, bosses | DRG Korlok Healing Pod | Fairies (healing), druid treants, mushroom pods |
| Summoner / spawner | Produces units until killed (nest, egg layer, caller) | Push to it, kill the source not the spawn; fire / explosives on nests | Defensive geometry, a tank guarding it | DRG Brood Nexus, Naedocyte Breeder, Deeptora nests | Ents (saplings), goblin war-horn, wasp / fairy nests, kobold egg clutches |
| Disabler: grab / pin | Grabs, pulls, carries or pins; you lose control until freed | Kill it during the grab or approach; self-escape (shove, mash) in solo | Fodder (they punish you while pinned), separation hazards | L4D Smoker / Hunter / Charger / Jockey, Darktide trapper / hound, DRG Grabber | Serpents (tongue / coil pull), vines and plants, werewolf pounce, harpy-like drakes |
| Disabler: blind / disarm / slow / mind | Bile blind, weapon knock-away, stamina drain, hallucination, webs | Kill on sight, keep distance, cleanse items | Swarm (blind + horde is L4D's Boomer combo) | L4D Boomer, STALKER Burer / Controller, DRG Web Spitter | Fairies (glamour, blind), imps (smoke), spore plants, spider-like lizards |
| Area denial | Pools, clouds, fire, lingering hazards that move you | Reposition; don't fight inside it | Chargers and pinners (move you into it) | L4D Spitter, Smoker cloud, DOOM Mancubus, Diablo Desecrator | Spore mushrooms, fire drakes, poison serpents, lava golems |
| Flyer | 3D threat, dives, harasses, ignores terrain | Hitscan / tracking weapons, look up, cover from above | Ground pressure that keeps your eyes level | DRG Mactera, DOOM Cacodemon / Gargoyle | Imps, fairies, drakes, bats †, wyverns |
| Burrower | Hides underground, resurfaces elsewhere, ambushes | Listen and watch for dirt tells; shoot on emergence | Ranged units: it closes gaps unseen | DRG Menace | Serpents, sand lizards, root-moving treants |
| Exploder / kamikaze | Runs in and detonates; dies easily | Kill at range, first; never let it reach the pack | Swarm (hidden in the crowd), tanks | Serious Sam Kamikaze, DRG Exploder / Bulk Detonator, L4D Boomer, Darktide pox burster | Goblin sappers, bomb-mushrooms, crystal shards that burst |
| Hidden / stationary ambusher | Dormant, looks like terrain or a prop until close | Recognition, testing fire, avoidance | Patrols that push you into it | L4D Witch, DRG Cave Leech / Stabber Vine / Spitball Infector | Plants (flytrap, vine), mimic chests †, rock golems that look like boulders |
| Invisible | Hidden until attacking; low HP to compensate | Audio / shimmer tell, hitscan reflex, AoE | Noise or chaos that hides its tell | KF2 Stalker, STALKER Bloodsucker | Fairies, chameleon lizards, shadow werewolf |
| Enrager / berserker | Gets faster and deadlier when hurt, provoked or below a threshold | Burst it down in one window, or don't touch it | Swarm (accidental splash triggers it) | L4D Witch, KF2 Fleshpound † | Werewolf (blood frenzy), giant, cyclops |
| Splitter † | Breaks into smaller units on death | AoE after the split, kill order | Swarm count control | Not sourced | Slimes, rock golems → stones, crystal elementals |
| Duelist / skill check | Shield blocks most attacks; vulnerable only in a window | Read the tell, swap to the right weapon at the right moment | Best alone or with fodder only | DOOM Marauder | Elite satyr / champion goblin, mini-boss werewolf |
| Screamer / alarm | Screams to stun, alert or call more enemies | Kill priority, headshot | Spawner waves | KF2 Siren | Satyr pipes, goblin horn-blower, banshee-like fairy |

Notes on the table:
- **Weak points are the bridge between real firearms and fantasy monsters:** DRG's rule that AoE, DoT and spray mostly don't get the weak-spot bonus keeps precision weapons valuable against tanks while shotguns and explosives own swarms. This maps cleanly onto a rifle / shotgun / launcher kit.
- **In a single-player game, grab / pin disablers need a self-escape.** L4D's disablers are built around teammates freeing you ("you cannot take them alone"); copied 1:1 into solo play, a pin is a death sentence. A shove or melee escape, a struggle meter, or the companion dog rescuing the player are the usual substitutes.
- **Body-plan reuse** (DRG Glyphids, Mactera, Q'ronar Youngling vs Shellback) is how a small team gets a broad roster. One kobold rig can cover fodder, sapper, slinger, shield-bearer and shaman.

### Gaps
- Splitter, mimic, enrager-on-damage and teleporting flanker (DOOM Prowler) were not confirmed by any source retrieved; they're marked † above.
- No source compared role frequencies across games (e.g. how many specials per wave).

## Which archetype combinations make great fights, and which frustrate players?

### Takeaway
Good fights pair a **front-line problem** (fodder, tank, charger, shield) with a **back-line problem** (ranged, sniper, buffer, summoner), so the player must choose a kill order and a weapon under pressure. Frustration comes from enemies that **remove control** or **prescribe one exact answer** (the DOOM Marauder is the standard case), and from threats without a readable tell.

### Cited Findings
- Trinity setups: two Nears on flat ground backed by two Fars on ledges, so "The player has to dodge high-damage shots from the Fars while fighting the Near enemies"; ledges make the Fars harder to reach, so the Nears become the logical first target. The most complex setup layers swarmers in front, two heavies across a gap, nears between them and fars on ledges, and each layer calls for a different weapon (flamethrower for swarmers, blaster for fars, bombs for heavies from a ledge) — [Game Developer: Trinity Part 5](https://www.gamedeveloper.com/design/trinity-part-5-setups)
- Generic combo: "a Tank draws the player's attention while a Damage Dealer snipes from a distance. The Support enemy then heals the Tank" (design blog via search summary; attribution unconfirmed, candidate [Wayline](https://www.wayline.io/blog/designing-engaging-enemy-archetypes)). A blocker "stands between you and any ranged enemies"; fodder distract "while other stronger enemies get into position" — [r/gamedesign](https://redlib.astrial.org/r/gamedesign/comments/1kuh2ve/learning_about_enemy_design/muelxhh/?context=3)
- DRG Praetorian (tank) is "often backed by grunts" — [DRG wiki: Praetorian](https://deeprockgalactic.wiki.gg/wiki/Glyphid_Praetorian); the Warden buffs nearby Glyphids but not itself — [Warden](https://deeprockgalactic.wiki.gg/wiki/Glyphid_Warden)
- L4D combos built into the specials themselves: Boomer bile draws the horde onto the target; Jockey steers a survivor "into other Infected or hazards"; Charger carries a survivor "away from the others" — [Wikipedia](https://en.wikipedia.org/wiki/Left_4_Dead_2). Valve's Mike Booth: the game is about your teammates, and "if you leave the group, you die" (search summary; original article not retrieved) — [Escapist](https://www.escapistmagazine.com/?p=51607)
- Serious Sam Kamikazes are dangerous because they rush in among other enemies, so they are killed first — [Serious Sam wiki](https://serioussam.fandom.com/wiki/Beheaded_Kamikaze)
- Halo's Hunter was designed to complete a range spread (Elite agility, Jackal mid-range, Grunt close quarters) — [Windows Central](https://www.windowscentral.com/former-halo-artist-details-design-history-hunters)
- DOOM: super heavies pressing the player while resources run low is the intended "combat chess" peak — [GameSpot](https://www.gamespot.com/articles/doom-eternal-will-have-intense-boss-fights-heres-a/1100-6474375/)
- Diablo III bans some affix pairs on one elite (e.g. Vortex never with Knockback); Vortex pulls can be blocked by hiding behind an obstruction such as a doorway or a Waller wall — [Maxroll D3](https://maxroll.gg/d3/resources/elite-affixes)
- **Marauder backlash:** Vice called it "Doom Eternal's biggest indulgence and greatest failing", SkillUp called it the franchise's only objectively terrible enemy, and critics said countering it during a stun window clashes with the game's aggressive style — [Vice](https://www.vice.com/en/article/why-the-doom-eternal-marauder-sucks-so-bad). Martin's defence: calling it overly prescriptive "is not accurate, because all of these things are skillshot opportunities", and the enemy is "crystallizing everything about the game" — [PC Gamer](https://www.pcgamer.com/doom-eternals-director-says-the-marauder-is-good-actually/) (via search summary). The Ancient Gods expansion added more Marauders — [PC Gamer](https://pcgamer.com/doom-eternals-ancient-gods-expansion-takes-a-firm-stance-marauders-are-good-have-some-more). TweakTown's fix was custom keybinds because "the weapon wheel is way too slow" — [TweakTown](https://www.tweaktown.com/news/71884/doom-eternals-marauder-doesnt-suck-you-do-heres-how-to-get-better/)
- L4D2 cut "the Leaker" because it was predictable — [Kotaku](https://kotaku.com/why-valve-took-a-leak-er-out-of-left-4-dead-2-5447665)
- KF2 players disagree on which zed is worst (Husk vs Scrake / Fleshpound), and opinions on Crawler and Stalker vary widely — [Steam thread](https://steamcommunity.com/app/232090/discussions/0/1694923613864424288)
- Martin kept "a strong tell" on fast attacks: speed is acceptable only with a readable windup — [Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-evolving-the-combat-design-of-id-software-s-i-doom-eternal-i-)

### Inferences
**Combinations that work** (each forces a kill-order decision):
- Shield / tank front + ranged back (Trinity "Combined", Halo Jackals + Grunts): kill the front or flank it while dodging the back. E.g. golem shield wall + imp fireballs.
- Summoner behind fodder: push through the spawn to the source. E.g. treant spawning saplings behind a root wall.
- Charger + sniper / artillery: dodging the charge breaks cover. E.g. werewolf pack + cyclops eye-beam on a ridge.
- Buffer + tank (DRG Warden + Praetorian): kill the buffer first even though the tank is the visible threat. E.g. satyr piper behind a giant.
- Exploder hidden in a swarm (Serious Sam): the fodder spray answer is also the exploder answer, at the right range. E.g. goblin sappers inside a kobold rush.
- Disabler + fodder (Boomer + horde): pressure while partly blinded or slowed. Keep it short in solo play.
- Flyer + ground pressure (DRG Mactera over Glyphids): splits attention between horizon and sky. E.g. drakes over a lizard pack.
- Burrower + ranged: the burrower forces movement into the ranged unit's sightlines.

**Combinations and designs that frustrate:**
- A duelist that demands an exact weapon sequence (Marauder), especially mixed into a crowd: it overrides the player's own plan. If one is used, give it a long readable tell, several valid answers and a lighter escort.
- Grab / pin disablers in solo play without a self-escape (inferred from L4D's co-op dependency).
- Invisible enemies with high HP or no tell: KF2 pairs invisibility with frailty, which is the safe pairing.
- Stacked control effects: Diablo's affix exclusions (Vortex not with Knockback) show designers ban combos that chain control.
- Predictable specials add nothing (the Leaker cut): each archetype must change the player's choice, not just the damage taken.
- Fast attacks without tells. DOOM kept tells even after speeding up windups.

### Gaps
- No developer source was found that lists *frustrating* combos systematically; the frustration list is assembled from the Marauder discourse, Diablo affix exclusions and inference.
- Original Marauder article text (Martin's direct quotes on arena placement) could not be retrieved.

## Elite and variant systems: affixes, modifiers, colour/size variants, model reuse

### Takeaway
Elites are usually **the same model, bigger or recoloured, with more resistance, speed and one changed behaviour** (DRG), or **a base monster plus 1–4 random affixes from a fixed list with banned pairs** (Diablo). Mission- or region-level modifiers (DRG warnings, Lithophage infection, regional variants) multiply a roster without new rigs.

### Cited Findings
- **DRG elites** appear only with the "Elite Threat" warning; they resist more damage, are less affected by status effects, move faster and behave differently; they're identified by larger size, a red vertical-line aura and an "Elite" title. Elite variants exist for Grunt Guard, Grunt Slasher, Praetorian, Acid Spitter, Menace, Mactera Spawn, Brundle, Tri-Jaw, Grabber and Bulk Detonator — [DRG wiki: Enemies](https://deeprockgalactic.wiki.gg/wiki/Enemies)
- DRG mission modifiers: Elite Threat, Lithophage Outbreak (Rockpox enemies near Contagion Spikes), Rival Presence (adds robots), Swarms (Mission Control warns of an incoming swarm in advance) — [DRG wiki: Enemies](https://deeprockgalactic.wiki.gg/wiki/Enemies)
- DRG infection variants reuse base bodies: Lithophage Grunt, Spitter, Praetorian, Exploder and Goo Bomber carry blisters that resist radial damage 90% and deal heavy damage when destroyed. A regional variant: Frost Praetorian (Glacial Strata only) — [DRG wiki: Enemies](https://deeprockgalactic.wiki.gg/wiki/Enemies); [search summary of DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Glyphid_Praetorian)
- DRG Dreadnought boss family on one body: Arbalest, Lacerator, Hiveguard (protrusions with own HP), Dreadnought (regenerating shell) — [DRG wiki: Enemies](https://deeprockgalactic.wiki.gg/wiki/Enemies). Q'ronar Youngling (100 HP, one biome) vs Shellback (450 HP, most biomes): size variant of one body.
- **Diablo III elite affixes** (base set): Desecrator, Electrified, Fire Chains, Frozen, Illusionist, Jailer, Knockback, Molten, Mortar, Nightmarish, Plagued, Reflects Damage, Shielding, Teleporter, Vortex, Waller; higher levels add Arcane Enchanted, Fast, Horde and others. Some pairs never roll together (Vortex + Knockback) — [Maxroll D3](https://maxroll.gg/d3/resources/elite-affixes). Arcane Enchanted is a rotating beam sweeping a full circle, called one of the most dangerous offensive affixes; sources disagree on its minimum level — [Diablo Wiki](https://diablowiki.net/Arcane_Enchanted)
- **Diablo IV** reuses some names with new effects (Waller creates walls that trap the player; also Cold Enchanted, Teleporter, Shadow Enchanted, Vampiric); minions spawned by elites only gain health and don't inherit affixes — [Maxroll D4](https://maxroll.gg/d4/resources/elites-affixes), [GINX](https://www.ginx.tv/en/elite-affix-types-effects)
- **KF2** lists elite zeds (Rioter, elite Crawler, Gorefiend) alongside base types; the elite Crawler gains a death move — community guides, attribution approximate ([Bisect Hosting](https://www.bisecthosting.com/blog/killing-floor-2-beginners-guide-perks-zeds-maps-game-modes), [dtgre](https://www.dtgre.com/2015/05/killing-floor-2-pc-monster-guide.html))
- **STALKER 2**: Shadow Chimera is a DLC variant of the Chimera that adds illusions — [Gamepressure](https://www.gamepressure.com/stalker-2/mutants/zd116d1) (attribution approximate)
- Halo 5 scaled the same Elite / Grunt / Jackal grouping into more clusters rather than adding many new types — [Game Developer](https://gamedeveloper.com/design/inside-the-campaign-design-of-i-halo-5-guardians-i-)

### Inferences
- A cheap elite recipe for this project: same prefab + scale 1.2–1.4 + tint or aura + resistance / speed multipliers + **one** behaviour change (DRG model). Hand-authored elites read better than random stacks for a shooter with few enemies on screen.
- Diablo-style random affixes suit a horde game with many elites. If used, keep a whitelist of shooter-relevant affixes and ban pairs that chain control (pull + knockback, freeze + slow), as Diablo III does. Shooter-friendly candidates: Shielding (needs a shield breaker), Teleporter (anti-snipe), Molten / Desecrator (area denial trail), Mortar (adds a ranged role to a melee body), Fast, Horde (extra escorts), Reflects Damage (punishes spray; use sparingly).
- Region or biome variants (Frost Praetorian, Lithophage-infected) fit the project's 10-region world: one kobold or lizard rig per biome with an elemental tint and one changed attack.
- Children of elites shouldn't inherit affixes (Diablo IV): it keeps summoner elites from multiplying the difficulty.

### Gaps
- Darktide's modifier systems (e.g. the "maniac" difficulty, Havoc mutators) were not retrieved; nothing here confirms how Darktide labels or applies them.
- DRG mutators named in the brief (Regenerative Bugs, Lethal Enemies, Swarmageddon, Haunted Cave, Parasites, Mactera Plague, Exploder Infestation) were not on the fetched page; their exact effects are unconfirmed.
- No source covered Returnal's or Ultrakill's enemy variant systems.
