# Player-side status effects in a first-person shooter: fairness, fun, readability

Scope: debuffs and loss-of-control (LoC) effects that creatures apply to the player in a single-player-first PC FPS (stylized, creature enemies, solo must work). Researched 2026-12-07. Quotes are kept short. Where only community or wiki sources exist, that is said.

## 1. What developers say about stuns, grabs and crowd control applied to players (PvE shooters)

### Takeaway
The clearest developer statements come from patch-note fixes, not GDC talks: Arrowhead (Helldivers 2) called excessive ragdolling a source of "helplessness and frustration" and shortened recovery and knockback sources. Techland (Dying Light: The Beast) answered grab complaints with a longer escape window, earlier telegraphs and fewer grabs, keeping the enemies aggressive. Design writing agrees that the *feeling* of lost control does more harm than the numbers suggest, and that partial limits (slows) hurt less than full removal (stuns).

### Cited Findings
**Helldivers 2 (Arrowhead), ragdoll / knockdown**
- Update 1.001.202's known-issues list marked excessive ragdolling as top priority: "Excessive ragdolling can cause a feeling of helplessness and frustration"; Arrowhead said it was "moving forward cautiously" because changes could strongly affect the experience — [VideoGamer, 1.001.202 notes](https://www.videogamer.com/news/helldivers-2-update-1-001-202-patch-notes)
- An Arrowhead community poll (Oct 2024, ~69,000 responses) found over 70% describing the ragdoll physics negatively; some players only minded it against certain enemies — [GamesRadar](https://gamesradar.com/games/third-person-shooter/helldivers-2-poll-sees-over-70-of-69000-players-complain-about-the-games-not-great-and-sometimes-even-awful-ragdoll-physics)
- Player complaint pattern: constant explosions knock players around and ragdolling stops them using a stim or running away. A Steam suggestion: "Replace the Ragdoll effect with short stagger" on direct hits, keep ragdoll for big player stratagems — [Steam discussion](https://steamcommunity.com/app/553850/discussions/0/4336483797754507978) (community, not developer)
- Fixes were incremental and source-based, not a global removal: 01.001.004 (20 Aug 2024) cut the explosion radius of Impaler tentacle stabs and light rockets "to alleviate the excessive ragdolling"; 01.001.201 fixed ragdolling from diving/crawling on uneven terrain; 01.003.200 (15 Jul 2025) cut time to regain control after ragdoll from 0.8 s to 0.5 s and the Firebomb Hellpod's stagger strength from 80 to 15 — [u.gg 01.001.004 notes](https://u.gg/hd2/news/helldivers-2-01-001-004-patch-notes); [DBLTap 01.003.200 notes](https://www.dbltap.com/news/helldivers-2-update-01-003-200-patch-notes)
- Community manager Twin Beard said Arrowhead wanted to nerf ragdolling so players are incapacitated and vulnerable less often — [VideoGamer](https://www.videogamer.com/news/helldivers-2-community-manager-says-ragdolling-is-going-to-be-nerfed-in-future-update)
- Related: patch 6.2.2 (28 Apr 2026) made a gas effect slow confused enemies by 25%, and "the slow of course also affects you" — an example of a self-applied player slow — [u.gg 6.2.2](https://u.gg/hd2/news/patch-6-2-2-hd2). I found no patch note that changes a Bile Spewer slow on the player (Spewer changes found were damage and enemy movespeed) — [SI 01.000.200](https://videogames.si.com/news/helldivers-2-update-01-000-200-patch-notes); [SI 01.000.300](https://videogames.si.com/news/helldivers-2-update-1-000-300-patch-notes)

**Dying Light: The Beast (Techland), grabs / QTE**
- Complaint (summarised by the outlet): biters grab "regardless of your movement speed, progression level, or the difficulty of the area." Game director Nathan Lemaire: "we want to make sure that we maintain their aggressiveness" but "ensure fairness in that mechanic." Planned hotfix (paraphrased by the outlet): more time to break free before taking damage, adjusted lunge startup animations to telegraph the grab earlier, and alerted biters less likely to grab — [Notebookcheck, 28 Sep 2025](https://www.notebookcheck.net/Techland-promises-hotfix-after-Dying-Light-The-Beast-s-racks-up-player-complaints-over-forced-QTEs.1126318.0.html)
- A mod exists because "the frequency in which a zombie grabs you is way, way too high" — [Yahoo / PC Gamer](https://tech.yahoo.com/gaming/articles/dying-light-beast-mod-nerfs-195723138.html)
- In the original Dying Light the Escape skill speeds up breaking free from a Biter grab, and an upgrade replaces mashing with an instant escape — [Dying Light wiki](https://dyinglight.wiki.gg/wiki/Escape) (fan wiki)

**Deep Rock Galactic (Ghost Ship), Cave Leech / Mactera Grabber**
- Cave Leech: grabs on touch and lifts the dwarf to the ceiling; while held the player "cannot move or use tools and weapons"; damage ticks every 1 s; release only when the Leech dies or the player is downed; the grab can be stalled by attacking the claw or base; it "emits a distinct hissing sound" that can be inaudible under high ceilings; shouting at it commands Bosco (solo drone) to attack it — [DRG wiki, Cave Leech](https://deeprockgalactic.wiki.gg/wiki/Cave_Leech)
- Solo complaint: getting grabbed by the leech "is often a free down (especially if Bosco is preoccupied)"; it is silent, sits on the ceiling and blends into dark caves, unlike the Mactera Grabber, which makes a distinctive noise before flying at the player. A reply says the hiss exists but was bugged — [Steam discussion](https://steamcommunity.com/app/548430/discussions/1/3819656548993390689) (community)
- Ghost Ship's answer is a perk: Heightened Senses gives "an early warning when a creature is about to grab you" (a coloured gradient overlay at the top of the screen plus a sound) and "1 / 2 / 2 times per mission, you can escape after being grabbed, killing your captor"; tier cooldowns ∞ / 90 s / 5 s; covers Cave Leech, Mactera Grabber, Nemesis, Nayaka Trawler, Ossiran Pit Jaw — [DRG wiki, Heightened Senses](https://deeprockgalactic.wiki.gg/wiki/Heightened_Senses) (wiki notes it may be outdated)
- Update 33: the Mactera Grabber "only [has] three seconds to grab stuff and after that, they will go into chase mode" — a time cap on the grab attempt — [Player.One](https://www.player.one/deep-rock-galactic-update-33-bug-fixes-grabber-changes-and-more-139097). A Update 23 hotfix made the Nayaka Trawler no longer "infinity grab" the player — [SteamDB patch notes search result](https://steamdb.info/patchnotes/3677091) (not opened in full; treat as unverified wording)

**Left 4 Dead (Valve), special infected pins**
- Hunter pins a survivor; teammates must shoot or shove it off; shooting a pinned survivor does no damage to them — [Giant Bomb](https://giantbomb.com/wiki/Games/Left_4_Dead)
- Smoker: free a teammate by meleeing or shooting the tongue or killing the Smoker; meleeing the tongue is fastest, killing the Smoker costs the victim more damage; a survivor held too long can no longer free themselves — [Prima Games eGuide](https://primagames.com/eguides/left-4-dead-eguide/essentials/the-infected/the-smoker); [StrategyWiki](https://strategywiki.org/wiki/Left_4_Dead/Infected)
- Critics describe the pinners as built "to split the party" and to make players fear separation — [PC Gamer](https://www.pcgamer.com/great-moments-in-pc-gaming-dont-startle-the-witch); [Dread Central](https://www.dreadcentral.com/editorials/484927/left-4-dead-made-vital-teamwork-for-the-living-and-undead/). I found no direct Valve quote saying this; the GDC 2009 deck (Booth) frames the game around four cooperating survivors — [Valve GDC 2009 PDF](https://cdn.fastly.steamstatic.com/apps/valve/2009/GDC2009_ReplayableCooperativeGameDesign_Left4Dead.pdf) (not read in full)

**Destiny 2 (Bungie), blind / disorient**
- Arc 3.0 Blind in PvP "will white out the enemy player's screen, removing their HUD temporarily" with a flashbang-like ringing — [GamingBolt](https://gamingbolt.com/?p=527611). In PvE, blinded enemies are disoriented and cannot fire — [Twinfinite](https://twinfinite.net/?p=821424)
- Bungie later moved several effects onto one shared "disorient" setup for consistency, with one ability kept as "its own bespoke debuff with a unique screen effect" (search-result excerpt of the Renegades dev insight; page did not load for verification) — [Bungie.net dev insight](https://www.bungie.net/7/en/News/Article/dev_insight_renegades_weapons)

**Design writing on why CC feels bad**
- Ben Lewis-Evans (Game Developer blog, 21 Dec 2010): hard CC can "remove a player completely from the game for a period of time"; "taking away our control is one of the best ways to induce frustration, anger and depression"; soft control (slows, dazes, snares) "may lessen the blow as they only partially limit another player"; players judge balance by how a mechanic feels. On Halo Reach's Armor Lock: "The game for them feels like it has stopped." Suggested fixes: counters (like WoW PvP trinkets), soft control only, "thorns" style answers — [Game Developer](https://www.gamedeveloper.com/design/an-issue-of-feelings-and-not-mechanical-balance-fears-stuns-and-armor-lock)
- Doom Eternal: Hugo Martin frames the player as a pinball the game bounces back toward the "fun zone", and says frustration is acceptable "so long as I know what I did wrong and don't feel like the game is screwing me" — [Game Developer Q&A](https://www.gamedeveloper.com/design/q-a-evolving-the-combat-design-of-id-software-s-i-doom-eternal-i-); mobility made the player "never really under any kind of duress" (search-result excerpt) — same source

### Inferences
- The recurring fix is not "remove the effect" but: fewer sources, smaller areas, shorter recovery, earlier telegraph, and a longer escape window before damage starts (Helldivers 2, Dying Light: The Beast, DRG Grabber time cap).
- Complaints cluster where LoC (1) comes from unseen or silent sources (Cave Leech, off-screen rockets), (2) chains (ragdoll into ragdoll), or (3) blocks the player's own answer (can't stim, can't run).
- Slows and partial limits are the "safe" end; full LoC (pin, ragdoll, blind with HUD removal) needs a reason, a telegraph and an exit.

### Gaps
- No GDC talk found that is specifically about player-side CC in PvE shooters. Valve's L4D commentary and the full GDC 2009 deck were not read in full.
- Borderlands and Halo PvE: no sourced statements found on player-side status effects (only Halo Infinite accessibility sliders and Reach's Armor Lock, below/above).
- Doom Eternal's "no debuffs on the player" claim: not confirmed by a developer quote; only Martin's general "fun zone" and frustration statements were found.
- Destiny 2 PvE enemy blind/suppression changes to players: no patch note found.

## 2. Rules of thumb: duration caps, guaranteed escape, diminishing returns, no stacking

### Takeaway
No industry-wide numeric cap is documented for FPS. The concrete reference points are: Helldivers 2's 0.5 s control recovery after ragdoll, DRG's 3 s grab-attempt window, WoW's diminishing returns (full → half → quarter → immune within ~18 s), and accessibility guidance that every mash/QTE escape needs a hold/simplify/skip option. Guaranteed-escape design shows up as perks (DRG Heightened Senses), skill upgrades (Dying Light instant escape) and consumable counters (RE2 knife).

### Cited Findings
- WoW diminishing returns: first application full duration, second halved, third "reduced even further or completely ineffective"; DR lasts 18–20 s; similar effects share a category — [Warcraft Wiki, Diminishing returns](https://warcraft.wiki.gg/wiki/Diminishing_returns). Knockbacks are a special case with immunity after first use, resetting after 10 s — [Maxroll](https://maxroll.gg/wow/resources/crowd-control-diminishing-returns). Many CC types also diminish versus NPCs, usually stuns — [Warcraft Wiki, Crowd control](https://warcraft.wiki.gg/wiki/Crowd_control)
- Helldivers 2: recovery after ragdoll reduced from 0.8 s to 0.5 s (01.003.200) — [DBLTap](https://www.dbltap.com/news/helldivers-2-update-01-003-200-patch-notes)
- DRG: Mactera Grabber gets 3 s to grab, then switches to chase — [Player.One](https://www.player.one/deep-rock-galactic-update-33-bug-fixes-grabber-changes-and-more-139097)
- Dying Light: The Beast: fix adds extra time to break free *before* damage starts — [Notebookcheck](https://www.notebookcheck.net/Techland-promises-hotfix-after-Dying-Light-The-Beast-s-racks-up-player-complaints-over-forced-QTEs.1126318.0.html)
- Guaranteed or semi-guaranteed escapes:
  - DRG Heightened Senses: limited per-mission escapes that kill the grabber (1–2 uses, cooldown 90 s or 5 s by tier) — [DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Heightened_Senses)
  - Resident Evil 2 (2019): a knife (and other defensive items) counters a grab, freeing the player and damaging the enemy; the knife has durability and can be lost — [GameWith](https://gamewith.net/residentevil2/article/show/3516); [Super Jump / Medium](https://medium.com/super-jump/surviving-resident-evil-2-309263f85c8b)
  - Dying Light: Escape upgrade grants an instant escape — [Dying Light wiki](https://dyinglight.wiki.gg/wiki/Escape)
- Counters as a general CC answer (trinkets) — [Lewis-Evans, Game Developer](https://www.gamedeveloper.com/design/an-issue-of-feelings-and-not-mechanical-balance-fears-stuns-and-armor-lock)
- Mash / QTE escapes and accessibility: "If you can't avoid QTEs or button mashing actions, include a setting to simplify or skip/disable them" (Game Accessibility Guidelines, Intermediate, Motor); a quoted player asks for "an option to hold a button down instead"; examples: Castlevania LoS2 QTE toggle, The Witcher 2 QTE difficulty, Uncharted 4 — [GAG](https://gameaccessibilityguidelines.com/avoid-repeated-inputs-button-mashing-quick-time-events/). Xbox XAG 107: where demanding inputs are unavoidable, provide a less demanding alternative or allow skipping — [XAG 107](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/107). God of War Ragnarök and The Last of Us Part I offer "Repeated Button Presses > Hold" (consumer guide, unverified menu names) — [positioniseverything.net](https://www.positioniseverything.net/stop-gyro-aiming-and-button-mashing-qtes-a-game-by-game-accessibility-guide/)
- Stacking: a Guild Wars player proposal argues overlapping effects should stay readable with the stronger one taking precedence — [Guild Wars wiki feedback page](https://wiki-en.guildwars.com/wiki/Feedback:User/Leonim/Effect_feedback_and_character_readability) (player proposal, not developer policy)

### Inferences
- Practical caps derived from the above (not sourced as industry rules): keep hard LoC short (sub-second recovery for knockdowns, a few seconds for grabs before damage), cap grab *attempts* by time, and give the player a post-LoC immunity window (WoW's knockback immunity is the cleanest model to borrow).
- "Never stack two control effects" is not stated as a rule in any source found; it follows from the Helldivers chain-ragdoll complaints and WoW's shared DR categories. Treat it as an inference.
- For solo play every grab needs at least one self-exit that does not rely on a teammate (see Q4), and that exit's input must have a hold alternative.

### Gaps
- No sourced industry-wide maximum LoC duration for PvE FPS.
- No developer source found stating an explicit "never stack CC" rule for player-side effects in shooters.

## 3. How to show effects in first person; motion sickness and accessibility

### Takeaway
Use a distinct, severity-scaled signal per effect (vignette or tint plus HUD icon plus a sound), keep the HUD readable under it, and put every camera-moving or flashing effect behind an intensity slider. Xbox XAG 117 explicitly asks to avoid or allow disabling camera shake, head bob, motion blur and secondary camera motion; GAG and XAG 118 cover flashing (no more than 3 flashes per second, care with red).

### Cited Findings
**Motion sickness / camera**
- XAG 117: "Avoid the use of camera shake, camera bobbing effects, motion blur, mouse blur, and more or provide an option to turn off these behaviors." Also avoid repetitive side-to-side or up-and-down movement (weapon sway, bobbing) except what is core to gameplay; provide adjustable FOV, look sensitivity and a way to disable automatic camera movement. Rationale: visual movement that conflicts with the seated body's vestibular sense "contributes to feelings of motion sickness" — [XAG 117](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/117)
- Examples in XAG 117: Halo Infinite lets players set radial blur, screen shake, full-screen effects and speed lines individually from 0 to 100%; Cyberpunk 2077 scales "additive camera motions"; Elder Scrolls Online scales first-person head bob; Sea of Thieves toggles auto-centre camera — [XAG 117](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/117)
- GAG also has "Avoid (or provide option to disable) any difference between controller movement and camera movement" (weapon/walk bobbing, mouse smoothing) — linked from [XAG 117 resources](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/117)
- Implication for forced camera movement (e.g., a grab yanking the view, input inversion): not addressed by name in the sources; it falls under "automatic changes in camera angle" in XAG 117.

**Flashing / photosensitivity**
- GAG "Avoid flickering images and repetitive patterns" (Basic): avoid "More than three flashes in a single second, covering 25%+ of the screen", flashing sequences over 5 s, sudden high brightness/contrast changes and changes "to/from the colour red"; examples: Even The Ocean options, Towerfall epilepsy toggle — [GAG](https://gameaccessibilityguidelines.com/avoid-flickering-images-and-repetitive-patterns/)
- XAG 118: all games should be tested for photosensitive seizure triggers whether or not they intend to flash — [XAG 118](https://learn.microsoft.com/en-ie/gaming/accessibility/xbox-accessibility-guidelines/118)
- Destiny 2's PvP Blind whites out the screen and removes the HUD — an example of a flash-type effect that hides information entirely — [GamingBolt](https://gamingbolt.com/?p=527611)

**Readability of screen effects**
- Common FPS conventions: red glow on damage, wavy green when poisoned — [WhatCulture](https://whatculture.com/gaming/10-things-you-didn-t-know-about-video-game-ui?page=3) (low-authority listicle)
- Overwatch uses a unique vignette for almost every status effect plus a text pop-up — [Medium UX analysis](https://medium.com/@jasper.stephenson/a-ux-analysis-of-first-person-shooter-damage-indicators-59ac9d41caf8) (search-result excerpt; independent analyst)
- Battlefield-style damage shifts toward grayscale with a growing vignette (severity-scaled); the same analysis warns screen-distorting effects "induce a sense of disorientation" and that heavy vignettes can make the HUD hard to see — [Medium UX analysis](https://medium.com/@jasper.stephenson/a-ux-analysis-of-first-person-shooter-damage-indicators-59ac9d41caf8)
- Player complaints: Space Marine 2 players asked to disable a vignette that toggles on sprint/aim; "often distracting and can cause headaches" — [Focus community ideas board](https://community.focus-entmt.com/focus-entertainment/space-marine-2/ideas/8114-can-we-get-an-option-to-remove-the-vignette)
- DRG warns of an imminent grab with a coloured gradient at the top of the screen plus a sound (Heightened Senses) — a directional pre-warning rather than a post-hit effect — [DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Heightened_Senses)
- Audio telegraph failures: Cave Leech hiss inaudible under high ceilings; Mactera Grabber's screech bug fixed when its target was near spawn — [DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Cave_Leech); [SteamDB patch notes](https://steamdb.info/patchnotes/4249270) (search-result excerpt)
- Telegraph via animation: Techland's fix adjusts biter lunge startup animations so grabs are signalled earlier — [Notebookcheck](https://www.notebookcheck.net/Techland-promises-hotfix-after-Dying-Light-The-Beast-s-racks-up-player-complaints-over-forced-QTEs.1126318.0.html)

### Inferences
- A good first-person debuff signal has three layers: a pre-warning (sound + animation, ideally directional), an active state (per-effect colour/vignette edge, HUD icon with a timer), and an end cue. The vignette should stay at the screen edges so the HUD and crosshair remain readable.
- Blind should dim or tint, not white out the full screen with flashing; keep the HUD.
- Effects that move the camera (stagger shake, grab yank, drunk sway, input inversion) should each have an intensity slider or fall under a global "camera motion" slider, as Halo Infinite does per category.

### Gaps
- No source found on viewmodel (hands/arms) reacting to debuffs as a readability tool; no source found on input inversion specifically (beyond general camera-motion guidance).
- No sourced study comparing vignette vs HUD icon effectiveness.

## 4. Grabs and pins in solo play (no teammate)

### Takeaway
Games built around teammate rescue (L4D Hunter/Smoker, DRG Cave Leech) become "free downs" solo unless they add a self-exit. The patterns found: shoot or damage the grabber (Leech, Smoker tongue), a timed or mashed escape that skills/upgrades shorten (Dying Light), a consumable counter (RE2 knife), a limited perk escape (DRG Heightened Senses), and a companion that attacks the grabber (DRG Bosco).

### Cited Findings
- DRG Cave Leech: no self-escape; release only on the Leech's death or the player being downed; solo players depend on Bosco, who can be commanded to attack it — [DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Cave_Leech); solo players call it "often a free down (especially if Bosco is preoccupied)" — [Steam discussion](https://steamcommunity.com/app/548430/discussions/1/3819656548993390689)
- Player workarounds: look up on entering caves, scan the ceiling, turn music off to hear the hiss, read Bosco's sudden aggression as a warning — [re-actor.net guide](https://re-actor.net/deep-rock-galactic-how-to-avoid-getting-eaten-by-cave-leeches/); [DRG wiki tips](https://deeprockgalactic.wiki.gg/wiki/Tips,_tricks_and_strategies)
- DRG Heightened Senses: "Press [USE] while captive to break free" with limited uses per mission — [DRG wiki](https://deeprockgalactic.wiki.gg/wiki/Heightened_Senses)
- L4D: meleeing the tongue is the fastest Smoker release, but fatigue in L4D2 makes solo melee-spam useless as the survivor gets swarmed; a survivor held too long cannot free themselves — [StrategyWiki](https://strategywiki.org/wiki/Left_4_Dead/Infected); [Prima Games](https://primagames.com/eguides/left-4-dead-eguide/essentials/the-infected/the-smoker)
- Resident Evil 2 (2019): defensive knife/grenade counters a grab, at a resource cost (durability, possible loss) — [GameWith](https://gamewith.net/residentevil2/article/show/3516); [Super Jump](https://medium.com/super-jump/surviving-resident-evil-2-309263f85c8b)
- Dying Light: mashed escape from a Biter grab, shortened by the Escape skill, upgradable to instant escape — [Dying Light wiki](https://dyinglight.wiki.gg/wiki/Escape)
- Dying Light: The Beast: longer escape window before damage begins (planned hotfix) — [Notebookcheck](https://www.notebookcheck.net/Techland-promises-hotfix-after-Dying-Light-The-Beast-s-racks-up-player-complaints-over-forced-QTEs.1126318.0.html)
- Mash prompts are common (e.g., Stray's mash to shake off a Zurk) — [TV Tropes, Smashing Survival](https://Tvtropes.org/pmwiki/pmwiki.php/Main/SmashingSurvival) (catalogue)

### Inferences
- For a solo-first game, every grab should end on its own (a timer or a damage threshold) and have at least one skill-based self-exit available from the first encounter (shoot the grabber's weak point, a melee/shove input, or a hold-to-break), with optional upgrades or consumables that shorten it.
- Damage should start after a grace window, not on contact, so the escape is a real counterplay window (Techland's fix).
- A companion (the dog in this project) can be a second rescuer, but DRG shows it cannot be the *only* answer: a busy companion turns the grab into a free down.
- Grabbers need a loud, readable telegraph in the player's view; ceiling or behind-the-player ambushes are the most-complained-about.

### Gaps
- No developer-authored source on L4D bot rescue behaviour or on how L4D single-player balances pins.
- No numeric data on escape-window lengths in shipped games (Techland gave none).

## 5. Readable damage-over-time (projected total, cure prompts)

### Takeaway
Little design writing exists specifically on DoT readability in shooters. The documented patterns are: a "preview" or pending segment on the health bar showing projected loss, a distinct colour for recoverable or pending damage (Monster Hunter's red recoverable segment), trailing "catch-up" bars, and buildup meters that warn before a status procs (Souls-likes).

### Cited Findings
- Health-bar preview layer: "visualize a 'projected' change in values before it becomes permanent ... commonly used to show incoming damage (flashing red segment)" — [healthbar tool docs](https://chat-cripant.github.io/docs/healthbar/preview) (tool documentation)
- Monster Hunter: a red segment shows health you will regain if you stop taking damage — [Mobalytics, MH Wilds health bar](https://mobalytics.gg/mhw/guides/health-bar)
- WoW addon overlays DoT, HoT and absorb values on health bars, showing players want projected totals — [CurseForge, Enhanced Bars](https://www.curseforge.com/wow/addons/enhanced-bars)
- Elden Ring: statuses build up with repeated application and trigger when the meter fills; Scarlet Rot is a stronger, harder-to-apply poison (cited as 15 HP per tick over 90 s); frostbite on proc deals damage, lowers mitigation and slows stamina recovery — [Elden Ring wiki, Status Effects](https://eldenring.wiki.gg/wiki/Status_Effects); [Fextralife](https://eldenring.wiki.fextralife.com/Status+Effect). A guide claims the buildup drains if you stop taking it (single blog source, unverified) — [progameguides](https://progameguides.com/elden-ring/all-status-effects-in-elden-ring/)
- Poison is conventionally shown with a green/wavy screen effect in FPS games — [WhatCulture](https://whatculture.com/gaming/10-things-you-didn-t-know-about-video-game-ui?page=3) (low-authority)

### Inferences
- For this game: show active DoT as a pending segment on the health bar equal to the remaining total, so the player sees whether it is lethal; pair with an icon + timer and, when the player carries a cure, a cure prompt. A buildup meter (fills before the effect procs) gives a counterplay window: back off and it drains.
- Colour alone should not carry the effect type (colour-blind players); use icon shape too. (General accessibility practice; not sourced specifically here.)

### Gaps
- No developer source found on showing projected DoT totals or cure prompts in shooters.
- Official Elden Ring HUD placement of buildup meters not confirmed (only wiki/mod sources).
