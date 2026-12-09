# Gunplay feel: what makes shooting monsters "juicy" (audio, recoil, hit confirmation, enemy impact)

Research notes, 2026-12-09. Many fetches failed (PC Gamer, A Sound Effect, Steam, Fextralife, diva-portal and the KF wiki were blocked or truncated), so several findings come from search-result summaries of a page rather than the full page. Those are marked "(search summary)". Patch-dependent STALKER 2 facts carry their patch number and date.

## 1. Weapon audio: layering, tails, distance, impact and confirm sounds

### Takeaway
The studios that get praised for gun audio treat the player's gun as the top of the mix. DOOM never ducks weapons, not even for dialogue, and Battlefield ties its loudness window to the weapon. They build each shot from separate layers: a sharp transient, the body, mechanical detail and shell casings, then a tail that is swapped or generated to fit the space. They exaggerate beyond realism ("larger than life"). Of all the layers, sound is the one most often named as the fastest win.

### Cited Findings
**DOOM (2016), id Software sound team (Chad Mossholder, Ben Carney, audio director Chris Hite)**
- Audio director Chris Hite decided early that the weapons were "the main character". Mossholder: "Weapon sounds never get ducked by anything, not even VO." Music, monsters, gore, pickups and VO were all built around the weapons. — [ADSR Q&A](https://www.adsrsounds.com/news/the-sound-design-of-doom-exclusive-qa/)
- Transient trick on the Gauss rifle: "have an initial impulse that quickly chops off to silence, followed by the bigger actual impulse of the weapon fire". The aim was a shot that seems to pull the air out of the room. The Gauss started from .50 cal sniper rifle recordings, with energy and mechanical layers added. — [ADSR Q&A](https://www.adsrsounds.com/news/the-sound-design-of-doom-exclusive-qa/)
- Space-specific reverbs were baked into the weapon fire layers according to the space the player is in. Elsewhere, Wwise reverb regions handled the space. — [ADSR Q&A](https://www.adsrsounds.com/news/the-sound-design-of-doom-exclusive-qa/)
- Gore was recorded from raw meat, vegetables and wet materials, for example raw chicken stuffed into a whirly tube and squeezed. Metal impacts came from junkyard smashing, and the armour pickup is distorted, layered large metal impacts ("It had to be chunky"). The Spider Mastermind's high end was boosted "to help her cut through the cacophony". Assets were authored at 96 kHz/24-bit and shipped at 48 kHz/16-bit. — [ADSR Q&A](https://www.adsrsounds.com/news/the-sound-design-of-doom-exclusive-qa/)
- Further talk: "The Philosophy of the DOOM Soundscape" (Siege 2016). — [YouTube](https://www.youtube.com/watch?v=4J4d-rjMtXw)

**Call of Duty: Modern Warfare (2019)**
- Audio director Stephen Miller: a weapon gives "a big, deep, booming echo" in large open spaces and becomes "slightly more muffled, far less reverberating" in confined spaces. The game "knows where the sound will interact with the environments and plays a specific sound at those locations." — [Activision blog](https://blog.activision.com/call-of-duty/2019-07/Modern-Warfare-Initial-Intel-Creating-an-Orchestra-of-Incredible-Audio-Effects-Weapon-Sounds-in-Call-of-Duty-Modern-Warfare)
- Two field recording trips captured only reflections, with recordist Watson Wu. The mechanism (gas piston, direct impingement, bolt action) gives each gun its own "voice". Shell ejection is audible with each shot, and each shell is a physics object that sounds as it travels and lands in 3D. — [Activision blog](https://blog.activision.com/call-of-duty/2019-07/Modern-Warfare-Initial-Intel-Creating-an-Orchestra-of-Incredible-Audio-Effects-Weapon-Sounds-in-Call-of-Duty-Modern-Warfare) (search summary); further interview: [A Sound Effect](https://www.asoundeffect.com/call-of-duty-modern-warfare-sound/) (blocked, not read)
- General practice: tail content is isolated from the rest of the weapon sound so that different tails can be swapped in for the player's environment. — [Splice blog](https://splice.com/blog/?p=16617) (search summary)

**Hunt: Showdown (Crytek)**
- Audio director Florian Füsslin names three pillars: feedback (a readable "audio language"), immersion and emotion. Sounds are "grounded in reality" but "larger than life", and guns sound beefier to convey power to the shooter and fear to the target. Every sound has a real in-world source and attenuates realistically over distance. A "high dynamic mix" lets loud events stand out, and quiet stretches build tension. — [PlayStation Blog](https://blog.playstation.com/?p=221483)
- Update 2.0 changed the mix to give guns "a bit more of a cinematic feel" at close range, while keeping the goal that players can judge the distance to an enemy. An "Echo System" arrived with the 1896 release. — [Hunt dev insight, Update 2.4](https://patchtracker.gg/hunt-showdown/dev-insight-audio-design-recap-what-s-new-in-update-2-4) (search summary)

**Battlefield / Frostbite (DICE)**
- HDR audio (GDC 2009, Anders Clerwall, "How High Dynamic Range Audio Makes Battlefield: Bad Company Go BOOM") measures loudness at the listener and moves a loudness window. Sounds below the window are culled, with loudness used as a proxy for importance. It works on logical loudness values, not on the waveform, and is framed against a ~130 dB real-world range. — [Slides](https://www.slideshare.net/slideshow/how-high-dynamic-range-audio-makes-battlefield-bad-company-go-boom-1292018/1292018); [EA Frostbite](https://ea.com/frostbite/news/how-hdr-audio-makes-battlefield-bad-company-go-boom) (search summary)
- Battlefield 4 zeroes the HDR effect when the player enters iron sights, giving a tighter mix with less dynamic range while aiming. — [MCV, Ben Minto](https://mcvuk.com/development-news/heard-about-battlefield-4/) (search summary)
- Battlefield 3 added vest foley when the player grabs a new magazine, so reloads feel physical. — [Wolfire summary of Ryan Duffin, GDC 2013](https://wolfire.com/blog/2013/04/gdc13-summary-animation-bootcamp-part-5-6)
- Battlefield 6 players complain that "third-person guns [are] too quiet, hitmarkers too loud". This is a forum thread title, not an official statement, but it shows a confirm sound can overpower the gun. — [EA forums](https://forums.ea.com/discussions/battlefield-6-technical-issues-en/bf6-audio-third-person-guns-too-quiet-hitmarkers-too-loud/13581338)

**Hit and confirm sounds (Call of Duty lineage; only community sources found)**
- Modders identify the Warzone / MW2019 "armor break" sound as the cue players associate with headshots or crits, and swap it into other games. Body hits use the Warzone hitmarker sound. — [Nexus mod (SWBF2)](https://www.nexusmods.com/starwarsbattlefront22017/mods/13852?tab=description); [Fallout NV hitmarker pack](https://www.nexusmods.com/newvegas/mods/77485) (search summary; the pack also normalises to ~0 dB and adds a 160 ms delay)
- One indie FPS developer builds a body hit from a short click plus a soft thwack, and a headshot from a crunchy snap plus a ringing metallic "ding". Both cues are delayed ~35 ms so the gunshot does not mask them, and the marker turns red and larger on headshots. This is one project's notes, not an AAA source. — [GitHub PR](https://github.com/DEX0H/agilos/pull/47) (search summary)
- Destiny beta critic impression: "each shot producing a satisfying aural jolt that combines beautifully with the controller vibrations". — [Gulf News via PressReader](https://www.pressreader.com/uae/gulf-news/20170729/282802126415242) (search summary)

**Far Cry**
- Far Cry 5 audio director Tony Gronick stressed Foley early, and the team moved to Wwise for more flexible mixing of guns, vehicles and ambience. Far Cry 6 (Eduardo Vaisman) recorded environments in Ambisonics and mixed for 7.1, 5.1 and stereo. No weapon-specific detail was found. — [A Sound Effect](https://www.asoundeffect.com/far-cry-5-sound); [Red Bull](https://www.redbull.com/au-en/far-cry-5-developer-interview-creating-cult-audio-for-the-masses); [Playfront](https://playfront.de/en/?p=1040270) (search summaries)

### Inferences
- A recipe that recurs across these sources: transient/crack, then body/low end, then mechanics (bolt, gas, shell casing, plus a separate shell-landing sound), then a tail chosen by the space (open, forest, interior, cave). Tails are kept as separate assets so they can be swapped. DOOM and MW both make the space part of the shot.
- "Never duck the player's weapon" (DOOM) and "zero the dynamics while aiming" (BF4) point the same way: while the player shoots, their gun owns the mix. Ambience, music and enemy barks give way, never the gun.
- For monster hits, DOOM's wet gore library suggests a flesh-impact layer separate from the gun (wet thwack plus crunch), with a distinct material per monster type (hide, chitin, stone for golems, wood for ents). The armour-break-style "ding" for crits or weak points is a convention players already recognise.
- Confirm sounds should sit slightly after the shot (~35 ms in one indie implementation) and below the gun in level. The Battlefield 6 complaint shows what happens when they don't.

### Gaps
- No primary source found for Destiny's or Call of Duty's official hitmarker or kill-confirm sound design (timings, layers). The A Sound Effect MW2019 interview was blocked.
- No Far Cry weapon-audio breakdown (layers, tails, distance) found. Vaisman's GDC talk was found only by title.
- No concrete numbers found for layer counts, distance-variant cut-offs (in metres), or voice limits in any AAA shooter. The PC Gamer article on PUBG gunshots (crack/thump by distance) could not be read.

## 2. Recoil and camera: visual kick vs aim punch vs pattern, recovery, shake, ADS, sway

### Takeaway
Shooters separate two things: camera or mechanical recoil, which moves the aim and is felt as control, and visual or weapon-model recoil, which moves the gun model and is felt as power. The visual layer can be large and reset between shots. The aim layer has to stay readable and controllable, especially on mouse. Bungie cut camera recoil on PC because the mouse "moving without you moving it" felt wrong. EA's first-person animators save big camera motion for moments when the player can't aim anyway.

### Cited Findings
- Ryan Duffin (EA Danger Close; first-person weapon animation on Battlefield 3, Killzone 2, MoH Warfighter), GDC 2013 Animation Bootcamp: animate the camera as punctuation, e.g. "shake and roll it around to simulate the massive recoil of a .50 cal rifle shot"; "jar the screen to the slide slightly as you ram a magazine home"; "Camera movement interferes with aiming, so it's best to save disruptive effects for when the player can't aim anyway" (reload, melee, sprint); be careful about motion sickness. Reload, ADS, weapon-switch timings and movement-speed multipliers are tuned per gun to convey weight, a worn gun can reload slower, and staging beats realism ("Nobody would really reload right in front of their face like that"). — [Wolfire GDC13 summary](https://wolfire.com/blog/2013/04/gdc13-summary-animation-bootcamp-part-5-6)
- A 2025 thesis that interviews professional developers ("Crafting Gun Feel") cites a Bungie talk on first-person animation. The talk separates mechanical recoil ("the typical upward rotation of the camera") from visual recoil, and notes that visual recoil is "allowed to reset between shots, camera recoil does not". It also cites a GDC 2024 talk by Mattson on third-person ranged combat. — [DiVA thesis PDF](https://www.diva-portal.org/smash/get/diva2:1971715/FULLTEXT01.pdf) (search summary; full text could not be downloaded)
- Destiny 2 PC (2017). Project lead Mark Noseworthy: "there's no recoil on guns on PC because recoil on the controller feels really good… With a mouse and keyboard, you don't want the mouse moving without you moving it." PC lead David Shaw: "On console we have just tonnes of recoil, it's part of what makes the guns feel so visceral and so real and solid", but on PC it "translated to your chasing around your gun with the mouse". He later clarified (June 22, 2017) that PC recoil was "modified heavily… But we still have recoil." — [PCGamesN](https://www.pcgamesn.com/destiny-2/destiny-2-no-recoil-pc)
- Destiny 2's Recoil Direction stat: values ending in 5 kick near-vertically, values ending in 0 pull to the side, and 100 is vertical. BounceIntensity = 100 − RecoilDirection. Community testers report bounce even at 100, so other factors are involved. — [Destiny 2 Wiki](https://d2.destinygamewiki.com/wiki/Recoil_Direction); [Mein-MMO](https://mein-mmo.de/en/problems-with-aiming-in-destiny-2-thats-why-stability-is-important,472904) (search summaries)
- Community view (anecdotal): Bungie's feel comes from subdued recoil that "snaps quickly back to the point in which you started firing". — [Marathon Steam discussion](https://steamcommunity.com/app/3065800/discussions/0/597398871354711210) (search summary)
- Escape from Tarkov has a camera-recoil stat separate from weapon recoil, and its size scales with the player's FOV setting. A 2023 patch reportedly cut camera recoil 20% for all weapons. "Convergence" is the speed at which the weapon returns to its rest point after each shot ("auto-compensation"). Reports of the April 2023 vertical-recoil cut conflict: 15% vs 50%. — [AltChar](https://www.altchar.com/game-news/escape-from-tarkov-did-you-know-field-of-view-affects-camera-recoil-aAMgO2C2Re39); [SPT recoil mod](https://forge.sp-tarkov.com/mod/718/fontaines-recoil-overhaul); [ConsolePCGaming (15%)](https://consolepcgaming.com/escape-from-tarkov-tunes-down-vertical-weapon-recoil-by-15) vs [Gamepressure](https://www.gamepressure.com/newsroom/escape-from-tarkov-with-fundamental-change/za5498) (search summaries)
- Halo CE weapon tags show how spread, as opposed to camera recoil, is parameterised: error angle min (first shot) to max (sustained fire), error acceleration and deceleration times, and minimum error. The shotgun fires 15 projectiles per shot. Camera shake comes from a "damage effect" applied to the wielder on firing. — [Reclaimers Library](https://c20.reclaimers.net/h1/tags/object/item/weapon/)
- STALKER 2 reviews on handling: "realistic, weighty, and impactful" ([TechRadar](https://www.techradar.com/gaming/stalker-2-heart-of-chornobyl-review)); weapons "clunky at times", with harsh recoil that fits the world ([Tech4Gamers](https://tech4gamers.com/stalker-2-review)); weapons feel "hefty" on either control method ([PCGamesN preview](https://www.pcgamesn.com/stalker-2/preview-hands-on)) (search summaries).
- Vlambeer: shake the screen slightly in the direction opposite the player's gunfire. — [Game Developer](https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games)

### Inferences
- For a PC mouse game, put most of the "kick" in the gun model and arms (pitch-up, push back, roll, slide or bolt travel, recovering every shot) and in short camera shake or FOV punch that returns to the exact aim point. Keep persistent camera climb (pattern recoil) modest and learnable. This follows Destiny 2 PC, Duffin and the Bungie split.
- The weight that STALKER 2 reviewers credit comes from handling (recoil, ADS and reload timing), not from hit feedback. Their complaints all concern the targets.
- No source gave degrees or ms for per-shot camera punch. Unsourced starting values to tune from (my suggestion, not from a game): visual kick reaching its peak in ~1–2 frames and recovering over ~80–150 ms; camera punch of fractions of a degree on rifles; larger, rarer punches on shotguns and the double barrel; FOV punch of a few degrees for heavy guns only.

### Gaps
- No primary numbers (degrees, ms) for per-shot camera kick, recovery or FOV punch in Far Cry, STALKER 2, CoD, Tarkov or Destiny.
- The Bungie first-person animation talk cited by the thesis was not identified by title or year.
- No source on sway or ADS-transition timings per game.

## 3. Hit confirmation: hitmarkers, damage numbers, crosshair reactions, hit stop, kill feedback

### Takeaway
Hit confirmation is cheap and decisive. Players single out its absence (Far Cry 5: "no hit markers or controller vibration"). Damage numbers and health bars, by contrast, are polarising in realistic shooters and became tied to "bullet sponge" complaints in Far Cry New Dawn and Far Cry 6. Shooters use hit stop sparingly. General game-feel guides put freezes at ~30–120 ms, and past ~120 ms they read as a dropped frame. No AAA shooter numbers were found.

### Cited Findings
- Far Cry 5 players: "none of the bullets feel like they have any impact whatsoever when you're shooting enemies"; enemies don't react to where they are hit; "a repetitive death animation plays where the enemy just slowly falls down". — [Steam FC5 discussion](https://steamcommunity.com/app/552520/discussions/0/3101264555054987354/) (search summary)
- FC5 "had no hit markers or controller vibration when shooting someone". The same thread cites a reviewer who felt New Dawn's weapons "had more punch" than FC5's. — [GameFAQs](https://gamefaqs.gamespot.com/boards/253541-far-cry-new-dawn/77483283) (search summary)
- Far Cry 6 kept New Dawn's enemy health bars. In a small GameSpot forum poll (28 votes), 39% were against health bars, 14% for and 46% indifferent. — [GameGrin FC6 review](https://cdn.gamegrin.com/reviews/far-cry-6-review); [GameSpot forum](https://www.gamespot.com/forums/system-wars-314159282/far-cry-6-enemy-health-bars-yay-or-nay-33569981/) (search summaries)
- Hit-stop sizing from general game-feel guides (not shooters): light 35 ms, heavy 70 ms, "perfect" 90 ms; past ~120 ms it "stops reading as impact and starts reading as a dropped frame". — [SwordArcade guide](https://swordarcade.xyz/guides/game-feel-hitstop-and-screen-shake/). A frame table at 60 fps: light 0.03 s (2 f), normal 0.06 s (4 f), heavy 0.10 s (6 f), critical 0.12 s (7 f). — [YuzuKikaku devlog](https://yuzukikaku.itch.io/yuzukikakulab-samples/devlog/1778417/make-hits-feel-strong-4-small-parts-hit-stop-screen-shake-white-flash-damage-numbers)
- Unity implementation trap: when hit stop sets timeScale to 0, flashes timed with scaled waits freeze too, and overlapping freezes can restore timeScale early and cut each other short. — [Uhiyama Lab Unity primer](https://uhiyama-lab.com/en/notes/unity/unity-game-feel-hit-feedback/) (search summary)
- ULTRAKILL: "Hitstops… cause time and music to stop briefly whenever a certain action is performed, usually to make it feel more impactful"; game-speed assists do not change their length. — [ULTRAKILL wiki mirror](https://breezewiki.discard.no/ultrakill/wiki/Hitstop) (search summary; the page itself was bot-blocked, so per-action durations were not read)
- Destiny 2's aim assistance has three parts: bullet magnetism (bullet path correction toward targets), reticle magnetism, and reticle friction (sensitivity slows over a target). The last two are controller-only. — [Destiny 2 Wiki](https://d2.destinygamewiki.com/wiki/Aim_Assistance) (search summary)
- Halo CE: an "autoaim angle" cone, which is the red-reticle cone where projectile paths bend toward the target's autoaim "pill", plus an autoaim range. A separate controller-only "magnetism angle/range" provides stickiness. Some weapons (the sniper) aim-assist only when zoomed. Magnetism is off by default on PC (H1PC). — [Reclaimers Library](https://c20.reclaimers.net/h1/tags/object/item/weapon/)
- Players describe Halo's bullet magnetism as effectively enlarging hitboxes within red-reticle range. — [Steam MCC discussion](https://steamcommunity.com/app/976730/discussions/0/1752394111373782112/) (search summary)

### Inferences
- Shooters avoid per-bullet hit stop because full-auto fire would stutter and freezing the camera interferes with aiming (compare Duffin's rule in §2). The safe uses are kills, headshot kills, point-blank shotgun blasts and big staggers, kept short (~30–60 ms, inside the guides' "light" band) or as a slow-down rather than a full stop. These values are unsourced and need playtesting.
- Hitmarker convention, consolidated from community sources: an X-shaped marker on hit, a distinct colour and size for crits or headshots and for kills, and a distinct crit sound. Exact AAA timings were not found. An unsourced starting point: show for ~100–200 ms, scale-pop on appear.
- Damage numbers risk turning a grounded gun game into a "number check". The Far Cry series' own critics tie visible numbers and health bars to sponge complaints. A better fit for realistic guns is hidden numbers with strong crit and kill confirms, and damage numbers at most as an option.
- PC-only and mouse-first, so bullet magnetism (a small hitbox enlargement on monsters) is the only aim-assist form that matters for mouse. It can make fast monsters feel fair without the player noticing.

### Gaps
- No primary source on Call of Duty or Destiny hitmarker shape, duration or colour rules.
- No developer-sourced hit-stop numbers for DOOM Eternal or ULTRAKILL. The ULTRAKILL wiki page was bot-blocked.
- No data on whether Far Cry 6 lets players turn off damage numbers or health bars; not verified.

## 4. Impact on the enemy: VFX, gore and wound systems, hit reactions, death, slow motion

### Takeaway
The most-cited reason monster shooting feels good is that damage shows on the body and changes it: limbs come off, armour peels, layers are revealed, and the creature flinches or staggers by hit zone. DOOM Eternal's director says this made DOOM 2016 feel "hard to play" by comparison. Dead Space's remake uses visible layers instead of a health bar. KF2 sells itself on 19 dismemberment points and per-zone reaction animations. Slow motion works best as a rare earned reward (Zed Time), not on every hit.

### Cited Findings
**Progressive and visible damage**
- DOOM Eternal's "destructible demons" show damage on the body: flesh degrades, limbs come off and armour peels away. Bigger demons have weak points that are tactical, not cosmetic: shooting the Mancubus's arm cannons off, and the Arachnotron's turret as its primary attack. Destroying demons also feeds the resource loop. Hugo Martin said the system "makes such an impact 2016's Doom is now 'hard to play'". — [PC Gamer](https://www.pcgamer.com/hugo-martin-doom-eternals-destructible-demon-system-makes-such-an-impact-2016s-doom-is-now-hard-to-play/); [Gamingbolt](https://gamingbolt.com/doom-eternal-vs-doom-2016-12-biggest-changes-you-need-to-know/10); [Game Informer preview](https://gameinformer.com/preview/2018/08/12/what-to-expect-from-doom-eternals-campaign-multiplayer-and-more) (search summaries; pre-release coverage, 2018–2020)
- Dead Space: "strategic dismemberment" was identified as core "very early on" (Ben Wanat), and each enemy was designed as a dismemberment puzzle, e.g. the Slasher's long arms as cutting opportunities. Some creatures went through 10–20 design takes. The 2023 remake added "peeling": flesh, muscle and bone layers revealed by damage, so players read health from the body "without an HP bar". — [GameRevolution](https://www.gamerevolution.com/originals/443251-dead-space-creative-director-necromorph-design); [EA Inside Dead Space #2](https://www.ea.com/seed/news/inside-dead-space-2-new-necromorph-nightmare); [GamesBeat](https://gamesbeat.com/?p=215148) (search summaries)
- Killing Floor 2 M.E.A.T. ("Massive Evisceration and Trauma"): 19 dismemberment points, 5 of them on the head ([PC Gamer](https://www.pcgamer.com/killing-floor-2-gore-system/), search summary); 90 hit-zone-based animations, randomised per zone ([GamersDecide](https://www.gamersdecide.com/pc-game-news/killing-floor-2-gameplay-5-things-die)).
- KF2 hit reactions: gun hits ("medium") and melee hits ("hard") pause the Zed's AI for a set time per hit type. They can interrupt special moves if the hit's power exceeds the Zed's resistance and the Zed is not on cooldown. — [KF2 wiki, Mechanics](https://wiki.killingfloor2.com/index.php?title=Mechanics_%28Killing_Floor_2%29) (search summary; page 403)
- Soldier of Fortune's GHOUL engine (Raven): 26 hit locations ("gore zones") per the GameSpot review, or 36 per TechRaptor; sources conflict. SoF II: 36 damage zones plus 16 dismemberment zones. — [Wikipedia](https://en.wikipedia.org/wiki/Soldier_of_Fortune_(video_game)); [TechRaptor](https://techraptor.net/gaming/features/soldier-of-fortune-ii-gore) (search summaries)

**Hit reactions and death presentation (technique)**
- Partial-ragdoll hit reactions: switch the struck branch to a physics "hit reaction" profile, apply the impulse to the hit bone after a short delay, and blend back to animation. Full ragdoll takes over at death. — [George Giokas prototype](https://george-giokas.itch.io/physics-driven-bullet-impact-procedual-animations-system); [Peyman Massoudi blog, 2015](http://peyman-mass.blogspot.com/2015/05/combining-physical-animation-with.html) (search summaries)
- A powered partial ragdoll that goes physical one branch at a time, driven toward the animated pose, cites F.E.A.R. and Trepang2 as references. — [GitHub PR](https://github.com/MatthewLacerda2/rusty/pull/1943) (search summary)
- Use upper-body additive reactions when the enemy should keep moving. For deaths, start with an animation and hand off to physics. — [Hit reaction guide](https://nikoff.cc/resources/hit-reaction-animation-guide) (search summary)
- Player view of good gunplay (NeoGAF): "a mix of hit reactions, dead animations, good ragdoll", with enemies reacting differently from each other. — [NeoGAF](https://www.neogaf.com/threads/the-gunplay-feels-great-wtf-is-this.1625637/page-2) (search summary)

**Slow motion: Zed Time**
- KF2 Zed Time triggers by chance. The chance rises with point-blank shotgun blasts, headshots and multi-kills, and grows the longer it has been since the last one. Developers say it "made it in at the last minute". — [PCGamesN](https://www.pcgamesn.com/killing-floor-2/killing-floor-2-zed-time-trigger) (search summary)
- Its duration depends on the group's perks. An outdated guide says Commando can extend it up to 6 times and other perks once. A patch made normal bullets 3× faster during Zed Time. — [GamersDecide](https://gamersdecide.com/pc-game-news/killing-floor-2-gameplay-5-things-die/page/0/4); [Steam guide](https://steamcommunity.com/app/232090/discussions/0/2592234299535211365) (search summaries)
- Killing Floor 3 (2025) turns Zed Time into a meter filled by kills and headshots. It slows everything except the players, who keep moving and shooting normally. — [PlayStation Blog](https://blog.playstation.com/2025/07/17/killing-floor-3-devs-talk-new-weapon-customization-zed-time-mechanic-and-more/) (search summary)
- Vlambeer's talk gives enemies a 33% chance to explode harmlessly on death. A slide outline of the talk lists lower enemy HP, bigger explosions, smoke "for permanence", and slow motion among the steps. — [Game Developer](https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games); [slide summary](https://pt.slideshare.net/martinpi/designing-game-feel) (search summary)

### Inferences
- For stylised fantasy monsters, which are not human gore, the transferable parts are: per-zone reactions (head snap, limb flinch, stumble on legs); armour or plate pieces that break off golems and ents; visible wound or "peel" layers or decals that accumulate; weak points that are tactical (the cyclops eye, a dragon's wing membrane); and a death that inherits the killing shot's impulse.
- Cheapest strong combo per hit: a material-specific impact VFX (blood, ichor, stone chips, wood splinters), a short emissive or white flash on the hit renderer, an additive upper-body flinch scaled by damage, and a flesh or material impact sound. Stagger and knockdown come from an accumulated "poise" threshold (KF2's power vs resistance model), not from every bullet.
- Zed-Time-style slow motion fits as a rare reward (headshot kill on a big monster, multi-kill) with a cooldown, never on every kill.

### Gaps
- Exact KF2 Zed Time length and speed factor were not found (wiki blocked, 402/403).
- No numbers found for flinch durations, stagger thresholds or ragdoll impulse magnitudes in any AAA shooter.
- Deep Rock Galactic weak-point feedback was not researched (out of call budget).

## 5. STALKER 2 and Far Cry specifically

### Takeaway
STALKER 2's guns were praised: "best-in-class" gunfights, weighty handling. The mutants were the problem: bullet sponges, big mutants lacking the stun and wound animations humans have, and invisible hit-and-run bloodsuckers. GSC's fixes cut mutant HP and protection (first post-launch patch, late 2024) and added death animations, damage-type death sounds and missing decals (1.4, May 2025; 1.7, Nov 2025). Far Cry is not praised by players for hit reactions either: FC5 was criticised for weak impact and no hitmarkers. Its punch comes from fast human time-to-kill and confident gun audio and animation, and it lost that when New Dawn and FC6 added tiers, health bars and ammo types, which created sponges.

### Cited Findings
**STALKER 2 reviews (Nov 2024)**
- GamesRadar: gunfights are "best-in-class", but fighting mutants is less fun. Windows Central: enemies "a little spongey", and several scripted mutant encounters "feel cheap". Stuff: bloodsuckers soak up bullets and turn invisible after each hit-and-run swipe. PC Gamer (83): "rickety". — [GamesRadar](https://gamesradar.com/games/fps/Stalker-2-Heart-of-Chornobyl-review); [Windows Central](https://www.windowscentral.com/gaming/stalker-2-review); [Stuff](https://stuff.tv/review/stalker-2-heart-of-chornobyl-review); [PC Gamer](https://pcgamer.com/games/fps/stalker-2-review) (search summaries)

**Players (Steam, late 2024; anecdotal)**
- Mutants such as Bloodsuckers and Fleshes absorb too many rounds and show little visible reaction to hits. Large mutants lack the stun and wound animations that humans have. Packs of fast mutants can stun-lock the player. Veteran difficulty reportedly reduces bullet damage by 25%. — [Steam: Mutants being bullet sponge](https://steamcommunity.com/app/1643320/discussions/0/4626980689722611985/); [Steam: About the bullet sponges debate](https://steamcommunity.com/app/1643320/discussions/0/4626981087516557966/) (search summaries)
- Popular mods respond by cutting creature HP and removing the hard-mode damage reduction ("Gameplay Hotfixes"), or by raising gun damage and lowering the tankiness of big mutants ("No More SpongeMobs"). — [Nexus: Gameplay Hotfixes](https://www.nexusmods.com/stalker2heartofchornobyl/mods/213); [Nexus: No More SpongeMobs](https://www.nexusmods.com/stalker2heartofchornobyl/mods/1937) (search summaries)

**Official patches (dated)**
- First post-launch update (late Nov to Dec 2024; sources label it differently): "Slightly rebalanced Bloodsucker's damage. Decreased Bloodsucker's strike protection rank (more damage from guns). Reduced Bloodsucker's HP regeneration outside the combat." "Moderately reduced HP of Controllers, Burers, Boars, and Flesh." Mutant damage was reduced on Rookie. — [Neowin](https://www.neowin.net/news/stalker-2s-first-update-lands-with-over-650-fixes-here-are-the-patch-notes/); [ComicBook](https://comicbook.com/gaming/news/stalker-2-first-update-patch-notes/) (search summaries)
- Patch 1.2 (early 2025) reduced Bloodsucker spawns before the "Behind Seven Seals" mission. — [Shacknews](https://www.shacknews.com/article/143108/stalker-2-update-1-2-patch-notes) (search summary)
- Patch 1.3 (March 2025) fixed Chimera and Bayun freezing after continuous damage during a side jump. — [UpdateCrazy](https://updatecrazy.com/stalker-2-update-1-3-patch-notes-over-1200-fixes-march-18-2025/) (search summary)
- Patch 1.4 (May 2025) added "new death animations and sound effects for electricity, acid, bullet, and rat bites' damage". It fixed mutant bodies jumping, shaking or stretching after shotgun or grenade kills, and fixed bullet hit decals not appearing on some mutant and NPC body parts. — [TrueAchievements](https://www.trueachievements.com/news/stalker-2-patch-1-4-patch-notes); [UpdateCrazy](https://updatecrazy.com/stalker-2-update-1-4-patch-notes-for-pc-and-xbox-may-15-2025/) (search summaries)
- Patch 1.5 (June 2025) added ballistic falloff at long range for NPCs. Patch 1.7 (November 2025) fixed a delayed reaction when mutants die, fixed mutant death animations, and "reworked Bloodsucker stats". A guide claims 1.7 raised Bloodsucker HP by 15%, which is unverified. — [GameRant 1.5](https://gamerant.com/stalker-2-june-2025-update-patch-notes/); [GameRant Nov 2025](https://gamerant.com/stalker-2-heart-of-chornobyl-update-november-2025-patch-notes/); [Playnews](https://www.playnews.gg/en/guides/s-t-a-l-k-e-r-2-the-complete-guide-to-the-zone-s-mutants-weaknesses-ammunition-and-psi-anomalies-post-1-7-before-cost-of-hope) (search summaries)

**Far Cry**
- New Dawn (2019) added enemy tiers because "well-armed players could too easily blast through baddies in Far Cry 5", so higher-tier enemies such as Enforcers absorb more damage. — [PC Gamer preview](https://www.pcgamer.com/far-cry-new-dawns-post-apocalypse-is-a-perfect-fit-for-a-chaotic-shooter) (search summary)
- GameSpot: rank 1–2 guns do "a minimal amount of damage" to rank 3 and elite enemies. Steam reviewers call the result arcadey health bars and bullet sponges that Far Cry 3 avoided. — [GameSpot review](https://www.gamespot.com/reviews/far-cry-new-dawn-review-reuse-and-recycle/1900-6417086/); [Steam discussion](https://steamcommunity.com/app/939960/discussions/0/3774483849432259065) (search summaries)
- Far Cry 6's ammo-type system made enemies "(even bigger) bullet sponges" (BGR). Push Square: without the right ammo "you've got a bullet sponge on your hands". — [BGR](https://bgr.com/reviews/far-cry-6-review/); [Push Square](https://pushsquare.com/reviews/ps5/far-cry-6) (search summaries)

### Inferences
- The lesson that fits this project, with real guns against fantasy monsters: the gun side (STALKER-style handling and Far Cry-style audio) is not enough. The target side decides whether shooting monsters feels juicy. Big monsters need staggers and wound states. HP should be tuned so small monsters die in a few rifle hits. When a monster must be tanky, its toughness should show (armour breaking off, weak points) rather than live in a hidden HP pool.
- Far Cry's "punchy" reputation likely comes from fast time-to-kill on human enemies plus loud, confident gun sound and first-person animation. The series' own critics say hit reactions and death animations were weak in FC5, and that punch dropped when tiers, health bars and ammo types inflated enemy HP. This is my synthesis; no Ubisoft developer source on Far Cry gun feel was found.

### Gaps
- No official GSC statement on mutant hit-reaction design and no datamined mutant HP or protection table found. Steam pages could not be fetched (DNS failure).
- No Ubisoft talk or interview on Far Cry gunplay feel or hit reactions found. Far Cry Primal (bows against animals) was not covered.
- Official STALKER 2 patch notes were read only through news summaries. The Fextralife patch-notes page could not be fetched.

## 6. Talks and writing worth reading

### Takeaway
The canonical juice talks (Vlambeer's "Art of Screenshake", "Juice it or lose it") are 2D and design-level, with few numbers. The useful FPS-specific primary material is Duffin's GDC 2013 first-person animation talk, DICE's HDR audio talks, the DOOM sound Q&A, MW2019's weapon-audio pieces, and a 2025 thesis of developer interviews on gun feel.

### Cited Findings
- Jan Willem Nijman (Vlambeer), "The Art of Screenshake": ~45 minutes, 30 small tweaks applied to a dull shooter. Examples: shake opposite to the gun's direction, a 33% chance enemies explode harmlessly on death. — [Game Developer](https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games). Partial outline: animation and sound, lower enemy HP, more enemies, bigger explosions, smoke for permanence, slow motion. — [slide summary](https://pt.slideshare.net/martinpi/designing-game-feel) (search summary). The full 30-item list was not verified.
- Martin Jonasson and Petri Purho, "Juice it or lose it" (2012; venue reported as Nordic Game Indie Night or GDC, sources conflict): a block-breaker gains tweening, shake, particles and sound. Summaries recommend starting with sound as "often the quickest improvement". — [gamejuice.pages.dev](https://gamejuice.pages.dev/articles/juice-it-or-lose-it-lessons); [eastondev](https://eastondev.com/blog/en/posts/dev/20260521-game-feedback-feel/) (search summaries)
- Ryan Duffin, GDC 2013 Animation Bootcamp (first-person weapon animation). — [Wolfire summary](https://wolfire.com/blog/2013/04/gdc13-summary-animation-bootcamp-part-5-6)
- Anders Clerwall, GDC 2009 "How High Dynamic Range Audio Makes Battlefield: Bad Company Go BOOM", and DICE's Develop '08 / "Audio for Multiplayer" decks. — [SlideShare](https://www.slideshare.net/slideshow/how-high-dynamic-range-audio-makes-battlefield-bad-company-go-boom-1292018/1292018); [Adaptive mixing in Frostbite](https://www.slideshare.net/slideshow/adaptive-mixing-in-frostbite/3128152)
- DOOM 2016 sound team Q&A ([ADSR](https://www.adsrsounds.com/news/the-sound-design-of-doom-exclusive-qa/)) and "The Philosophy of the DOOM Soundscape" ([YouTube](https://www.youtube.com/watch?v=4J4d-rjMtXw)).
- MW2019 weapon audio: [Activision blog](https://blog.activision.com/call-of-duty/2019-07/Modern-Warfare-Initial-Intel-Creating-an-Orchestra-of-Incredible-Audio-Effects-Weapon-Sounds-in-Call-of-Duty-Modern-Warfare); [A Sound Effect video with Marshall McGee](https://www.asoundeffect.com/modern-warfare-weapon-sounds/).
- "Crafting Gun Feel: Investigating How Professional Game [developers…]" (2025 thesis). It cites a Bungie first-person animation talk and Mattson's GDC 2024 talk on third-person ranged combat, and defines gun feel as "the visual, programmatic and auditory elements". — [DiVA](https://www.diva-portal.org/smash/get/diva2:1971715/FULLTEXT01.pdf) (search summary; download failed)
- Eduardo Vaisman (Far Cry 6) GDC talk on Yara's soundscapes, listed by Ubisoft Toronto. — [Ubisoft Toronto](https://toronto.ubisoft.com/?p=13062) (title only)

### Inferences
- The two most transferable sources for a solo 3D FPS are Duffin (where camera motion is allowed) and DOOM's audio rules (the gun is never ducked, transient-then-impulse, space-specific tails). The 2D juice talks give the order of work (sound, then hit flash and particles, then shake, then permanence, then lower HP) more than tuning values.

### Gaps
- Not found or read: a Bungie or Destiny gun-feel GDC talk (none confirmed to exist under that name); id's DOOM Eternal combat GDC talks; Insomniac and Arkane weapon-feel talks; Squirrel Eiserloh's GDC 2016 "Juicing Your Cameras With Math" (trauma-based shake), known by title only and not fetched; Halo aim-assist talks by Bungie (only tag documentation found).

## 7. Juice per hour of work for a solo indie

### Takeaway
On the evidence, the highest-yield layers are, in order: (1) gun and impact audio, with the player gun never ducked and separate flesh or material hit sounds; (2) instant hit confirmation, a hitmarker plus a distinct crit/kill cue and sound; (3) target reaction, material impact VFX, hit flash, additive flinch and per-zone stagger; (4) tuned monster HP. Over-tanky targets kill feel regardless of the other layers (STALKER 2 mutants, Far Cry New Dawn and 6). Expensive systems such as full dismemberment, peeling layers and Zed Time come last, as targeted features on a few monsters.

### Cited Findings
- Start with sound, often the quickest improvement. — [gamejuice.pages.dev summary of "Juice it or lose it"](https://gamejuice.pages.dev/articles/juice-it-or-lose-it-lessons) (search summary)
- DOOM made weapons the mix's "main character" and never ducked them. — [ADSR Q&A](https://www.adsrsounds.com/news/the-sound-design-of-doom-exclusive-qa/)
- Missing hitmarkers and rumble were a named complaint in FC5. — [GameFAQs](https://gamefaqs.gamespot.com/boards/253541-far-cry-new-dawn/77483283) (search summary)
- Lowering enemy HP is one of Vlambeer's tweaks. — [slide summary](https://pt.slideshare.net/martinpi/designing-game-feel) (search summary). STALKER 2's first fixes for mutant feel were HP and protection cuts, not new features. — [Neowin](https://www.neowin.net/news/stalker-2s-first-update-lands-with-over-650-fixes-here-are-the-patch-notes/) (search summary)
- Missing bullet decals on mutant body parts and jittery corpses after shotgun or grenade kills were bugs GSC judged worth fixing in 1.4. — [UpdateCrazy](https://updatecrazy.com/stalker-2-update-1-4-patch-notes-for-pc-and-xbox-may-15-2025/) (search summary)
- Dead Space's dismemberment demanded 10–20 design takes per creature and costly physics work. — [GameRevolution](https://www.gamerevolution.com/originals/443251-dead-space-creative-director-necromorph-design) (search summary)

### Inferences
- A suggested order of work for this project, my synthesis and not from a source:
  1. Audio pass. Layered shots with separate mechanical and shell layers; environment tails as separate assets swapped by space; a flesh or material impact sound per monster type; a crit/weak-point "ding" and a kill sound, slightly delayed (~35 ms) and mixed under the gun; the player gun exempt from ducking.
  2. Hit confirmation. An X hitmarker with crit and kill variants (colour or size), kept short; the crosshair reacting on kill. No default damage numbers in a realistic-gun game.
  3. Target reaction. Material impact VFX and decals on monsters; a short hit flash; an additive flinch scaled by damage; stagger or knockdown from accumulated poise; death that inherits the killing shot's impulse (ragdoll or death animation plus impulse); no "slow fall" generic deaths (FC5 complaint).
  4. HP pass. Few-hit kills on small monsters (kobolds, goblins). Big ones (golem, ent, dragon) get breakable armour or weak points so toughness is visible.
  5. Camera and recoil. Visual gun-model kick and recovery, small camera punch that returns to the aim point, heavier punch only on shotguns, double barrel and LMG. Big camera motion only for reloads and melee (Duffin).
  6. Later, on a few monsters only: dismemberment or peel layers, kill-cam slow motion or short hit stop on headshot kills.
- In this project the layers map onto tools already installed and declared: BroAudio for sounds, Feel for flash, shake and hit stop (via TimeService), Damage Numbers Pro if numbers are ever wanted, Animation Rigging or additive layers for flinches. Check PLUGINS.md tags before use.

### Gaps
- No source quantifies "juice per hour". The ranking is my inference from which layers the cited games emphasise and which ones players complain about missing.
- No measured studies (playtests or telemetry) comparing the impact of individual feedback layers on perceived gun feel in 3D shooters were found. The arXiv game-feel paper (2011.09201) surfaced in a search but was not read.
