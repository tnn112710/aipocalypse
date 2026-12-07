# Enemy status effects on the player: catalogue and mechanics in shipped games

Scope: effects that enemies or hazards apply to the player, not effects the player applies to enemies. Most numbers come from community wikis (wiki.gg is the most data-dense). Values change with patches; each finding says where it came from. Fandom, Fextralife and several other wikis refused automated fetches (HTTP 402/403 or socket errors), so some numbers come from search-result summaries of those pages and are marked that way.

## Key question 1: Which games use each effect type, and exactly how (with numbers)?

### Takeaway
Every effect type in the brief has at least one well-documented example in a shipped game. The best-documented, most number-rich sets are Deep Rock Galactic, Grounded, Helldivers 2, Valheim and Hunt: Showdown (wiki.gg pages and patch notes), plus Elden Ring and Monster Hunter. The same pattern repeats across games: a damage-over-time (DoT) effect with a clear removal action (poison, burn, bleed), a movement debuff tied to a visible goo or web (slow, web, tar), and a hard control effect (freeze, grab, pin, paralysis) that only another action or a teammate can break.

### Cited Findings

**Slow (goo, tar, slime, acid)**
- Deep Rock Galactic (DRG), Sticky Goo: 70% slowdown (x0.3 move speed). Sources are Mactera Goo Bomber spray, which fades over time, and Fungus Bog natural goo, which persists. The Dash perk ignores the slow and adds a speed boost; the Unstoppable perk reduces slowdown by up to 50%. — [DRG wiki.gg Status Effects](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- Valheim: Slimed (the Queen's spit) gives -50% move speed and makes the player very weak (2.0x) to Fire. Tarred (tar pits, hits from a Growth) gives -50% move speed and 2.0x Fire weakness. — [Valheim Wiki, Status effects](https://valheim.weirdgloop.org/w/Status_effects)
- Helldivers 2, Acid Splash (Terminid Caustic Spitters, Hunters, Bile Titans and others): 4 s, 3 Acid damage (0 vs Durable), -30% move speed. The player can still sprint. — [Helldivers wiki.gg Status Effects](https://helldivers.wiki.gg/wiki/Status_Effects)
- Helldivers 2, Gas Confusion: -25% speed and disrupted vision, 5 s (Mk1) or 9 s (Mk2). The page lists only Helldiver equipment as sources, so this is friendly-fire or self-inflicted. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
- Grounded: dust clouds from Termite Soldiers, Moths and Dust Mites cause a slow and an attack-speed reduction. The page gives no numbers. Dust Guard (Termite Armor, Empanadust, a BURG.L charm, Toxicology Badge) gives immunity. — [Grounded wiki.gg Status Effects](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))

**Web and root (binding in place)**
- DRG, Webbed: 50% slowdown (x0.5) plus a web overlay that obscures vision. It lasts 4 s from Glyphid Web Spitter shots and 8 s from Sticky Webs. Remove it by destroying the surface the web is attached to or by burning it; the drone Bosco can also clear webs. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects). The Fandom wiki says the effect cannot be removed early. — [DRG Fandom, Glyphid Web Spitter](https://deeprockgalactic.fandom.com/wiki/Glyphid_Web_Spitter) (search summary; it conflicts with wiki.gg on early removal)
- Monster Hunter Wilds, Webbed and Frostbound: the hunter is bound in place. Escape by mashing movement, or cure it with a Cleanser. — [Arkveld MH guide](https://arkveld.vercel.app/guides/blights-ailments)
- Valheim, Immobilized: no movement for 10 s, but attacks that can be done standing still still work. Sources are traps and Jade weapons. The wiki describes it as affecting a "targeted creature", so whether it applies to players in every case is unclear. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)
- Valheim, Harpooned: pulls the character toward the harpooner. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)

**Poison and toxin (damage over time)**
- Grounded uses per-source tables:
  - Poison: Black Widow 10 damage every 3 s for 15 s. Wolf Spider and Infected Wolf Spider 15 every 3 s for 15 s. Wasp Queen sting 15 every 5 s for 10 s, Stinger Shot 20 every 5 s for 10 s, Charged Sting 25 every 5 s for 10 s.
  - Venom (bypasses poison immunity): Black Widowling 5 every 5 s for 30 s; Black Widow 10 every 5 s for 30 s; Black Widow and Wolf Spider charged bites 15 every 5 s for 60 s.
  - Cure and resistance: Poison Cure (Waspidote) removes all Poison. Poison Resist is +25% from consumables and +25/50/75% from the Mithridatism mutation.
  - — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))
- DRG, Poison (elemental): Acid Spitter spit 2.5 damage per 0.5–1.0 s for 2 s. Praetorian spray 5 per 0.5–1.0 s. Praetorian death cloud 3 per 1.0–1.5 s, 5 m radius, 10 s field. Toxic Maggot cloud 2–3 per 0.5–0.8 s, 2 m radius, 4 s. Poison Spore fungus 3 per 1.0–1.5 s, 0.4 m radius. Reduced by Elemental Insulation. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- Helldivers 2, Poison (Noxious Strain Terminids): 6 s, 2/s (5/s vs Durable).
  - Each application adds a Poison Vulnerability stack that multiplies the damage: x1.4 at 1 stack, x1.8 at 2, x2.8 at 3, x4.2 at 4 (cap). At 4 stacks that works out to 8.4/s.
  - At 3 or more stacks the player can't sprint while poisoned.
  - A stim removes 2 vulnerability stacks but does not end active poison.
  - Heavy Poison does the same damage and also blurs the screen.
  - — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
- Hunt: Showdown, Poison (update 1.4):
  - No fixed duration: 0–20 s, depending on how long the hunter stood in the cloud and how intense the poison was. Intensity drops over time without new poison damage.
  - Vision and hearing get worse by tier of remaining duration: Light 0–5 s, Medium 5–15 s, Intense 15–20 s.
  - The Mithridatist trait "drastically reduces the time needed to recover from poisoning". The Weak Antidote Shot buff lasts 1800 s (raised from 360 s).
  - — [Hunt 1.4 patch notes via devtrackers](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
- Valheim, Poison: damage over time. Poison resistance halves both the damage and the duration. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects). A search-result summary also says duration is 5 s per point of poison on a player (1 s on creatures), ticking every 1 s. — [Valheim status effects (search summary)](https://valheim.fandom.com/wiki/Status_effects) (unverified)
- Elden Ring, Poison: "lowers HP in steady increments for a period", resisted by the Immunity stat, cured by Neutralizing Boluses or the Cure Poison spell. — [Elden Ring wiki.gg](https://eldenring.wiki.gg/wiki/Status_Effects). A commonly cited formula is (0.07% max HP + 7)/s for 90 s, but it appears only in fan guides. — fan guide in search results ([Elden Ring damage calculator guide](https://eldenringdamagecalculator.pages.dev/status-effects-guide)); unverified
- Monster Hunter Wilds, Poison: health drains over time. Cure with Antidote, Herbal Medicine or Herbal Powder (area of effect), or wait it out. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments); [Icy Veins](https://www.icy-veins.com/monster-hunter-wilds/poison)
- Valheim, Feeling sick (Bukeberries, rotten meat): for 15 s, no health or stamina regen, -50% move speed, 1 damage every 2 s, and each tick removes one active food. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)

**Gas and suffocation (area denial)**
- Grounded, Gas Hazard: re-applies while you stand in it. Stinkbug and Haze 10/s for 2 s; Meaty Gnat and rotten food 15/s; Green Shield Bug 25/s. Gas Guard (Gas Mask armor, Gastro Goo) gives full immunity; Gas Resist cuts damage by 25–90%. — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))
- Valheim, Smoked: 2 damage/s while in a smoke cloud, with no sound cue. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)
- DRG, Suffocation (Low Oxygen mutator): -10 HP/s once the oxygen meter is empty. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- Metro Exodus, gas mask filters: sources conflict on the time per filter. Wikipedia says 1 minute each ([Wikipedia](https://en.wikipedia.org/wiki/Metro_Exodus)). A YouTube guide says the Extended filter upgrade raises capacity from 3 to 5 minutes. A Steam user says 4–5 minutes depending on difficulty. — [Steam discussion](https://steamcommunity.com/app/412020/discussions/0/2789318172112469442/) (conflicting, unverified)

**Burn and fire**
- Hunt: Showdown, Burning (1.4):
  - Light: scorches health chunks. It does not ignite by itself, but repeated light hits can start or raise burning.
  - Medium: damage over time, takes 4 s to stop, and escalates to Intense if not stopped in time.
  - Intense: 50% stronger than Medium, takes 6 s to stop, and can instantly destroy a small health chunk.
  - Scorched health chunks regenerate twice as fast as before. The Salveskin trait reduces fire damage and burn speed by 25%.
  - — [Hunt 1.4 notes](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
- Valheim, Burning: 5 s, ticking once per second. New fire damage adds to the remaining burn, and the tick is recalculated as total damage / duration (pure damage). — [Valheim Wiki, Burning](https://valheim.weirdgloop.org/w/Burning) (search summary); duration confirmed in [Status effects](https://valheim.weirdgloop.org/w/Status_effects)
- Helldivers 2, Fire (Hulk Scorchers, Pyro Troopers, Incendiary and Conflagration Devastators, lava and other hazards): 3 s, 100 Fire damage, penetrates Heavy armor. Napalm "Burning Heavy" deals 200 in 1 s. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
- DRG, On Fire: 2.5 Fire damage per 0.3–0.5 s; the duration depends on temperature. Nearby burning creatures add 5 Heat/s within 1.5–2.5 m. Sources include Praetorian and Oppressor death clouds, Lacerator flame breath, Detonator death, Hot Rocks and lava geysers. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- Monster Hunter World, Fireblight: about 70 damage over 30 s. It eats recoverable (red) health first and stops all natural recovery. Cure: roll 3 times, roll into water, or eat a Nulberry. — [MHW Fextralife, Fireblight](https://monsterhunterworld.wiki.fextralife.com/Fireblight) (search summary)
- Remnant 2, Burning: about 10 s, stacks up to 3, cured by rolling repeatedly or with a Mud Rub. — [TheGamer](https://www.thegamer.com/remnant-2-status-effects-and-cures-explained-guide/) (search summary)

**Bleed**
- Hunt: Showdown (1.4): three tiers. Light is 50% weaker than Medium and takes 2 s to bandage. Medium takes 4 s. Intense is 50% stronger than Medium and takes 6 s. Consecutive rending hits escalate the tier; it never escalates on its own. Bleeding "will last until stopped by the player". The Bloodless trait stops escalation past Light. — [Hunt 1.4 notes](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
- Escape from Tarkov:
  - Heavy bleed: 1.53 HP lost in every non-destroyed body part every 4 s (≈0.38 HP/s per part), plus 6 energy/min.
  - Light bleed: slow drain, number not found.
  - Treatments: bandages for light bleeds; Esmarch, CAT or CALOK-B tourniquets for heavy bleeds; Salewa, IFAK, AFAK and Grizzly kits cure both.
  - — [Steam guide, Tarkov health system](https://steamcommunity.com/sharedfiles/filedetails/?id=3607661547) (community guide); [Shacknews healing](https://www.shacknews.com/article/141231/tarkov-healing)
- Helldivers 2, Bleed (chest injuries, barbed wire): 9999 s duration, so it lasts until removed; 10 Bleed damage. Each source is a separate effect. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
- Elden Ring, Blood Loss / Hemorrhage:
  - On proc: a flat amount ("usually 100", 200 for some upgraded weapons) plus 15% of HP for Tarnished and normal enemies (10.5% for bosses).
  - It staggers the Tarnished.
  - If it procs during roll invincibility frames, the stagger still happens but the damage does not.
  - Resisted by Robustness; cured or mitigated by Stanching Boluses.
  - — [Elden Ring wiki.gg, Hemorrhage](https://eldenring.wiki.gg/wiki/Hemorrhage); [Status Effects](https://eldenring.wiki.gg/wiki/Status_Effects)
- Monster Hunter Wilds, Bleeding: continuous health loss. Cure by crouching with the weapon sheathed, or with Wild Jerky. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
- Remnant 2, Bleeding: about 20 s, halves healing, stacks up to 3, cured by Bandages. — [TheGamer](https://www.thegamer.com/remnant-2-status-effects-and-cures-explained-guide/) (search summary)

**Freeze, chill and cold**
- DRG, Frozen (Glacial Praetorians and Goo Bombers, blizzards, cold vents): the dwarf can't move or attack and takes normal (x1) damage. Freezing in mid-air or on a zipline drops the dwarf without fall damage. Heat reverses it; a pickaxe hit from a teammate or rapidly pressing left and right also breaks it. After thawing there are 2 s of Cold immunity. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- Valheim:
  - Cold (outside at night): -50% health regen, -25% stamina and Eitr regen.
  - Freezing (Mountain biome, fighting Moder, Drake event): -100% health regen, -60% stamina and Eitr regen, 1 damage/s. It is not applied with Frost resistance, under shelter, or near fire; shelter downgrades Freezing to Cold.
  - Frost (frost damage): up to -100% move speed, decaying exponentially over the duration.
  - — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)
- Elden Ring, Frostbite: on proc, damage (reported as 30 + 10% max HP), then a 30 s debuff with +20% damage taken, lower absorption and slower stamina recovery. Fire damage ends it early. Build-up is locked out while the debuff is active. Resisted by Robustness; cured by Thawfrost Boluses. — [Elden Ring wiki.gg](https://eldenring.wiki.gg/wiki/Status_Effects); [Fextralife Frostbite](https://eldenring.wiki.fextralife.com/Frostbite) (search summary); [Gamertag Mythras guide](https://gamertagmythras.com/blog/elden-ring/elden-ring-status-effects-guide) (lockout)
- Monster Hunter Wilds, Iceblight: dodging, dashing and attacking cost more stamina. Cure with a Nulberry. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)

**Stun, stagger and knockdown**
- Helldivers 2:
  - Any hit makes the player flinch, which throws off aim.
  - A stagger value of 10 or more interrupts animations such as using a stim. A value of 25 or more ragdolls the player, removing control.
  - While ragdolled the player takes 90% less explosion damage.
  - Stagger does not build up over multiple attacks.
  - The Rock Solid armor passive cuts incoming stagger by 30%, but attacks of 36+ still ragdoll.
  - — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
- DRG, Stun (Glyphid Grunt Slasher melee): the dwarf can still act, but much more slowly. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- Monster Hunter World:
  - Stun: hidden build-up from repeated hits; prevented by the Stun Resistance skill.
  - Paralysis: lasts longer than stun and breaks when the hunter is knocked airborne.
  - Forum posts say none of stun, paralysis or sleep can be cured with items.
  - — [MHW Fextralife Status Effects](https://monsterhunterworld.wiki.fextralife.com/Status_Effects) (search summary). Wilds adds that Thunderblight makes stun much easier to trigger. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
- Elden Ring, Sleep: the player is stunned and loses FP; resisted by Focus. Madness: the player loses FP and takes health damage; resisted by Focus. — [Elden Ring wiki.gg](https://eldenring.wiki.gg/wiki/Status_Effects)
- Left 4 Dead 2, Boomer: its death explosion makes survivors stumble for 3 s (1 s in L4D1). — [Left 4 Dead Wiki, The Boomer](https://left4deadwiki.com/wiki/The_Boomer) (search summary)

**Grab and pin (needs a teammate to break)**
- Left 4 Dead 2: Smoker constriction deals "5 to 30 damage per second or two depending on difficulty", and the rate rises the longer it lasts. The source seems to describe the Smoker but doesn't name it outright. The Jockey's pin "does very little damage over time", relying instead on dragging the survivor into hazards. — [StrategyWiki L4D2 Infected](https://strategywiki.org/wiki/Left_4_Dead_2/Infected) (search summary)
- DRG, Rockpox full infection: the dwarf is immobilized and takes 10 damage every 0.5–2 s until it breaks free, then gets 3 s of immunity. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- DRG, Mactera Grabber: it carries a dwarf off. Teammates or a Sentry Gun shooting the Grabber frees the captive. — [DRG wiki.gg Tips](https://deeprockgalactic.wiki.gg/wiki/Tips,_tricks_and_strategies) (search summary)

**Blind, flash and vision**
- Left 4 Dead 2, Boomer bile: blinds the survivor and draws the horde for about 15 s. A thrown bile jar lasts about 20 s (on infected). The Boomer's vomit cooldown is about 30 s in L4D1. — [Left 4 Dead Wiki, The Boomer](https://left4deadwiki.com/wiki/The_Boomer); [Ready Games Survive](https://readygamesurvive.com/guides/boomers-left-4-dead-guide/) (search summaries)
- Vision-blurring overlays are used as status signals in several games:
  - DRG Webbed obscures vision. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
  - Helldivers 2 Heavy Poison blurs the screen. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
  - Hunt: Showdown poison degrades vision and hearing by tier. — [Hunt 1.4](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
  - Tarkov pain blurs the screen, and tremor shakes the hands. — [Shacknews](https://www.shacknews.com/article/141231/tarkov-healing); [Dot Esports, tremor](https://dotesports.com/general/news/escape-from-tarkov-how-to-get-the-tremor-effect)

**Disease, infection and corruption (meter to a big payoff)**
- DRG, Rockpox: a build-up meter to 100 (details in Key question 2). Full infection immobilizes. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- Monster Hunter Wilds, Frenzy virus: fills a purple gauge. Attacking aggressively cures it before full infection, and the cure grants +15% affinity for 60 s. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
- Elden Ring:
  - Scarlet Rot: "greatly lowers HP in steady increments", resisted by Immunity, cured by Preserving Boluses. — [Elden Ring wiki.gg](https://eldenring.wiki.gg/wiki/Status_Effects). Game8 gives about 15 HP per tick over 90 s. — [Game8](https://game8.co/games/Elden-Ring/archives/351969) (search summary; per-source values vary)
  - Death Blight: instant death, resisted by Vitality, cured by Rejuvenating Boluses. — [Elden Ring wiki.gg](https://eldenring.wiki.gg/wiki/Status_Effects)
- Remnant 2, Root Rot: reduces max stamina (reported as 1/3, or by 30%) and forces random coughing. Cured by Oilskin Balm; some sources name another item. — [TheGamer](https://www.thegamer.com/remnant-2-status-effects-and-cures-explained-guide/) (search summary, conflicting)
- Fallout 4, Radiation: lowers max HP instead of dealing damage, at about 10 rads per 1% of max HP; 1000 rads is fatal. Rad-X gives +100 rad resistance for about 3 min and stacks. RadAway removes 300 rads (more with the Medic perk). — [Carl's Fallout 4 Guide](https://www.carls-fallout-4-guide.com/radiation.php); [Game8](https://game8.co/games/Fallout-4/archives/454795)
- DRG, Radiation: 6 damage per 0.5–1.0 s inside a field. Radiator Praetorian field is 4 m for 7 s; death clouds 2.75 m for 7 s. Uranium is endless. No cure but leaving the area. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- Grounded, Infection (Infected Water): -100% damage resistance (double damage taken) and -25% block gauge. — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))

**Armor or shield break, defense down, corrosion**
- Grounded, damage-resistance loss:
  - Fire and Termite Worker acid: -20% for 5 s, refreshed while you stand in the splash.
  - Wasp Queen Stinger Shot: -20% for 10 s. Poison Barrage: -15% for 60 s.
  - Infected Broodmother spores: -5% per stack, no stack cap, lasts the whole fight.
  - Mantis 3-combo slam: perfect-block window -150 ms for 30 s. Wasp Queen Poison Barrage: -200 ms for 60 s.
  - — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))
- Remnant 2, Corroded: cured by Antidote, which also gives +15 Acid resistance for 10 min. Sources disagree on the effect: +10% damage taken from all sources, or reduced armor. — [Remnant 2 wiki.gg Template:Corroded](https://remnant2.wiki.gg/wiki/Template:Corroded); [TheGamer](https://www.thegamer.com/remnant-2-status-effects-and-cures-explained-guide/) (conflicting)
- Elden Ring, Frostbite: +20% damage taken for 30 s, so it works as a defense-down too. — [Fextralife Frostbite](https://eldenring.wiki.fextralife.com/Frostbite) (search summary)
- DRG, Corrosion: does not affect dwarves. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)

**Exhaustion and stamina drain**
- Monster Hunter Wilds: Waterblight greatly slows stamina recovery; Iceblight raises stamina costs. Both are cured by a Nulberry. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
- Grounded, Microstamina: -20% stamina regen for 10 s (ARC.R shock), or -50% for 20 s (Hedge Broodmother leap). — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))
- Valheim: Wet gives -15% stamina regen, Cold -25%, Freezing -60%. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)
- Helldivers 2: no sprint at 3+ poison stacks (see Poison). EMS static clouds drain stamina, but their sources are player equipment. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)

**Wet and electric**
- Valheim, Wet (rain or water): -25% health regen, -15% stamina and Eitr regen. Fire damage x0.5; Frost and Lightning damage x1.5. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)
- DRG, Electrocution (Electrocrystal hazards): 4 damage per 0.2 s for 3 s with a 70% slow. It does not stack but can be refreshed. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- Remnant 2, Overloaded: shock area damage every 5 s for the duration; a well-timed roll avoids each pulse. Cured by Ethereal Orb. — [TheGamer](https://www.thegamer.com/remnant-2-status-effects-and-cures-explained-guide/) (search summary)

**Fractures, crippling and pain (body-part damage)**
- Escape from Tarkov: a leg fracture slows movement (reported 45% per fracture) and lowers jump height. A splint, or a Grizzly kit spending 50 HP of its pool, fixes it. Painkillers mask the pain, allowing sprinting on a broken leg, but don't fix the bone. Tremor (shaking hands, blur) comes from untreated pain, a fracture or a destroyed limb; one guide says after about 45 s. — [Tarkov community guides (search summary)](https://tarkovforge.com/meds); [Dot Esports](https://dotesports.com/general/news/escape-from-tarkov-how-to-get-the-tremor-effect) (numbers vary by patch; unverified)

**Toxic area and puddles**
- Dying Light 2, Spitter puddle: the toxic effect lasts as long as the player stands in it. A 2024 patch readjusted the spitter's poison stack damage. — [Dying Light Fandom, Spitter](https://dyinglight.fandom.com/wiki/Spitter) (search summary)

### Inferences
- Every well-loved implementation pairs each effect with a readable counter-action: roll for fire in MH and Remnant, bandage time in Hunt, a pickaxe hit for frozen in DRG, mashing for webbed in MH, a teammate shove or shot for pins in L4D and DRG. An effect with no counter becomes plain damage.
- The slows used for movement denial cluster at 25–30% (soft), 50% (web, tar, slime) and 70% (goo, electrocution). Full immobilization is always short or breakable.
- Several games use the debuff to set up another damage type rather than for its own damage: Valheim Wet makes Lightning and Frost hit harder, Tarred and Slimed make Fire hit 2x, Elden Ring Frostbite adds 20% damage taken.

### Gaps
- Half-Life 2 poison headcrab (drops HP to 1, then regenerates) and Poison Zombie: the Combine OverWiki fetch failed. The commonly known behaviour (it cannot kill directly, and lost HP regenerates afterwards) is unverified here.
- DRG Cave Leech and Mactera Grabber numbers: no damage per second or hold duration was found.
- L4D Hunter and Charger pin damage per second: not found. The wiki fetches returned HTTP 403.
- Destiny 2: no source was found for enemy-applied suppression or blind on Guardians. Results only covered Void suppression applied by players (6 s per TheGamer).
- Weapon jam or disarm applied by enemies: no shipped example with documented numbers was found in this pass. Tarkov malfunctions are weapon-condition based, not enemy-inflicted. Treat this as an open area.
- Fear, as a player status from enemies: DRG Fear affects enemies only. No first-person example with numbers was found.
- Sons of the Forest / The Forest, Metro (beyond filters) and Dying Light 1 Volatile toxin: no numeric data was found.

## Key question 2: Which games use a build-up meter versus instant application, and how do thresholds rise after each proc?

### Takeaway
Build-up meters are the norm for heavy effects (Elden Ring, Monster Hunter stun and paralysis, DRG Rockpox, MH Wilds Frenzy). Instant application is the norm for light DoTs and slows (Grounded, Helldivers 2, DRG web and goo, Valheim). On the player, games mostly use lockouts and immunity windows after a proc rather than rising thresholds. Rising thresholds after each proc are documented for enemies (Elden Ring, MH), not for players.

### Cited Findings
- **Elden Ring.** Status effects build up through repeated application and trigger when the meter fills. Attacks from stealth add 20% more build-up. — [Elden Ring wiki.gg](https://eldenring.wiki.gg/wiki/Status_Effects)
  - Build-up decays toward zero once no more is applied. Sources describe this qualitatively; no decay rate was found. — [Gamertag Mythras](https://gamertagmythras.com/blog/elden-ring/elden-ring-status-effects-guide) (search summary)
  - Frostbite cannot build again while its 30 s debuff is active. — [Gamertag Mythras](https://gamertagmythras.com/blog/elden-ring/elden-ring-status-effects-guide)
  - Enemies have tiered thresholds that grow per proc. Malenia's Hemorrhage is listed as 421 / 519 / 809 / 1266 and Scarlet Rot as 1481 / 1938. — [Fextralife Malenia](https://eldenring.wiki.fextralife.com/Malenia_Blade_of_Miquella) (search summary; the page doesn't define the tiers)
  - Player-side resistance is a flat stat: Immunity (poison, rot), Robustness (bleed, frost), Focus (sleep, madness), Vitality (death blight). It is raised by gear and consumables, e.g. Stalwart Horn Charm +90 Robustness, Invigorating Cured Meat +100 for 60 s. — [Elden Ring wiki.gg Hemorrhage](https://eldenring.wiki.gg/wiki/Hemorrhage)
- **DRG Rockpox,** the best-documented player-side meter. Build-up goes to 100 and decays at 7/s after 1.25 s without exposure.
  - Sources apply different amounts: larvae attack 7 per 0.25 s for 2 s; grunt or Praetorian bite 5; stepping on Rockpox terrain 1/s; mining it 15 per piece; within 8.5 m of a Contagion Spike 2/s; a popping blister 5 per 0.1 s, stacking up to 5x.
  - Full infection immobilizes the dwarf with periodic damage until it breaks free, followed by **3 s of immunity**.
  - Some sources are mutually exclusive and block each other until the first wears off.
  - — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- **DRG temperature.** Burning and freezing are driven by a temperature value with per-creature thresholds; the page gives no player threshold numbers. After thawing, **2 s Cold immunity**. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- **Monster Hunter.** Stun on the hunter is a hidden build-up from repeated hits, and Thunderblight makes it easier to trigger. — [MHW Fextralife](https://monsterhunterworld.wiki.fextralife.com/Status_Effects) (search summary); [Arkveld](https://arkveld.vercel.app/guides/blights-ailments). Frenzy is a visible gauge the player can "cure" by attacking. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
- **Hunt: Showdown escalation.** Instead of a meter, bleed and burn have tiers that escalate on repeated hits (Light, Medium, Intense) or on a timer (Medium burn becomes Intense if not stopped in 4 s). Poison intensity is set by exposure time and decays without new damage. — [Hunt 1.4](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
- **Helldivers 2 stagger:** a per-hit threshold (10 interrupts, 25 ragdolls) that explicitly does not build up across attacks. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
- **Instant application examples:**
  - Grounded poison and venom start on hit with fixed tick and duration per attack. — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))
  - DRG Webbed is 4 s on hit. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
  - Valheim Burning is 5 s on hit. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)
  - Helldivers 2 fire is 3 s and acid 4 s. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)

### Inferences
- For a player-facing design: build-up meters suit high-impact procs (freeze, immobilize, infection, sleep) because they give warning and a chance to retreat. Instant short effects suit chip DoTs and slows. A short immunity window after a hard-control proc (2–3 s in DRG) is the common anti-chain-lock tool on the player side. Rising thresholds are an enemy-side tool for stopping players from chain-proccing bosses.
- A meter that decays after a short grace period (Rockpox: 7/s after 1.25 s) rewards leaving the source, which fits area hazards and spore fields.

### Gaps
- Exact Elden Ring build-up decay rates and the player-side proc thresholds (resistance to meter size) were not found.
- Monster Hunter's hidden hunter stun threshold values were not found.
- Whether Monster Hunter monster thresholds rise per proc on the hunter side (they do for monsters) was not verified in this pass.

## Key question 3: How are effects cured or countered?

### Takeaway
Cures fall into five families: (1) a specific consumable per effect, (2) an action such as rolling, crouching, mashing or bandaging time, (3) the environment (water, fire or heat, shelter, leaving the area), (4) gear, traits or skills that reduce or block the effect, and (5) a teammate. Good designs give one effect two or more cure routes, so a player without the item still has an answer.

### Cited Findings
- **Item per effect (Elden Ring):** Neutralizing Boluses for poison, Preserving for rot, Stanching for blood loss, Thawfrost for frostbite, Clarifying for madness, Stimulating for sleep, Rejuvenating for death blight. Cured Meats raise the matching resistance in advance. — [Elden Ring wiki.gg](https://eldenring.wiki.gg/wiki/Status_Effects)
- **Item per effect (Monster Hunter Wilds):** Antidote or Herbal Medicine for poison, Nulberry for any elemental blight, Energy Drink before sleep fully sets in, Deodorant for blast and stench, Wild Jerky for bleeding, Cleanser for webbed and frostbound. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
- **Actions:**
  - Monster Hunter: roll 3 times or roll into water for fireblight; roll 3 times for blastblight (about 20 s fuse); crouch while sheathed for bleed; mash to break a web. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments); [Prima Games](https://primagames.com/tips/how-to-cure-burning-in-monster-hunter-wilds)
  - Remnant 2: roll repeatedly to put out fire, and time a roll to avoid each Overloaded pulse. — [TheGamer](https://www.thegamer.com/remnant-2-status-effects-and-cures-explained-guide/)
  - DRG: rapidly press left and right to break free of frozen. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
  - Hunt: Showdown: bandaging time scales with the tier (2/4/6 s for bleed, 4/6 s for burn). — [Hunt 1.4](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
- **Environment:**
  - Valheim: Fire makes Wet expire 10x faster and removes Cold; shelter turns Freezing into Cold; wet players take half fire damage. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)
  - Elden Ring: fire damage ends Frostbite early. — [Fextralife Frostbite](https://eldenring.wiki.fextralife.com/Frostbite) (search summary)
  - DRG: heat thaws frozen, cold douses fire, and leaving the radius ends radiation and gas. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
  - Hunt: Showdown: Choke Bombs remove poison clouds. — [Hunt 1.4](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
- **Teammates:**
  - DRG: a teammate's pickaxe hit unfreezes without damage, and Bosco can clear webs. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
  - MH Wilds: the Palico or teammates free a paralyzed hunter. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
  - L4D: pins (Hunter, Smoker, Charger, Jockey) are designed so a teammate must free you. — [StrategyWiki](https://strategywiki.org/wiki/Left_4_Dead_2/Infected) (search summary)
- **Gear, traits and skills:**
  - Hunt: Showdown: Salveskin (-25% fire damage and burn speed), Bloodless (bleed doesn't escalate), Mithridatist (faster poison recovery). — [Hunt 1.4](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
  - Grounded: Gas Mask gives full gas immunity; Mithridatism is 25/50/75% poison resist. — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))
  - DRG: Dash ignores goo; Unstoppable halves slows; Temperature Insulation -50% fire. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
  - Helldivers 2: Rock Solid -30% stagger. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
  - MH Wilds: element resist 20 or ailment resist skill level 3 prevents the effect. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
- **Partial cures:** a Helldivers 2 stim removes 2 poison-vulnerability stacks but doesn't end the active poison. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects). Tarkov painkillers mask pain without fixing the fracture. — [Tarkov meds chart](https://tarkovforge.com/meds) (search summary)
- **Rewards for curing:**
  - MH Wilds Frenzy: curing it gives +15% affinity for 60 s. The Coalescence skill raises attack after recovering from a blight. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
  - Remnant 2 Antidote: +15 acid resistance for 10 min. — [TheGamer](https://www.thegamer.com/remnant-2-status-effects-and-cures-explained-guide/)

### Inferences
- An action cure (roll, crouch, mash, step into water) costs time and position instead of inventory, so it stays fair when the player is out of items. Item cures add a prep and loot layer.
- Environmental cures (water for fire, fire for wet and cold) tie status effects to the map and are cheap to read.

### Gaps
- Helldivers 2 stim-cures-bleed and dive-extinguishes-fire are commonly stated but not confirmed on the wiki page fetched.
- Tarkov per-item cure costs (bandage uses, kit HP per bleed) were not verified on a primary wiki.

## Key question 4: How do effects stack, and how long do they last?

### Takeaway
Three stacking models are used: refresh (duration resets, no intensity gain), stack intensity with a cap (Helldivers poison vulnerability, Remnant bleed and burn x3, Hunt tiers), and pool and recalculate (Valheim burning adds damage and re-spreads it). Per-source separation (Helldivers bleed) and mutual exclusion (DRG Rockpox sources) are also used. Typical durations: 2–6 s for slows, webs and hazard ticks; 10–20 s for DoTs; 30–90 s for big debuffs; "until cured" for bleeds in survival-sim games.

### Cited Findings
- **Refresh, no stack:** DRG Electrocution "not stackable; can be refreshed". — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects). Grounded acid -20% resistance refreshes while in the splash; gas re-applies while in the cloud (2–3 s). — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))
- **Capped intensity stacks:**
  - Helldivers 2 Poison Vulnerability: x1.4, x1.8, x2.8, x4.2, capped at 4 stacks. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
  - Remnant 2 Bleeding and Burning each stack to 3. — [TheGamer](https://www.thegamer.com/remnant-2-status-effects-and-cures-explained-guide/)
  - Hunt: Showdown escalation, Light to Medium to Intense, each tier 50% stronger. — [Hunt 1.4](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
  - DRG Rockpox blister contributions stack to 5x. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
- **Uncapped stacks (boss-fight attrition):** Grounded Infected Broodmother spores give -5% resistance per stack with no limit, for the whole fight. — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))
- **Pooled damage:** Valheim Burning. New fire damage adds to the remaining burn, and the tick is recalculated as total / 5 s. — [Valheim Wiki Burning](https://valheim.weirdgloop.org/w/Burning) (search summary)
- **Separate instances per source:** Helldivers 2 bleed; "each source is a separate effect". — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
- **Lockout while active:** Elden Ring Frostbite cannot re-build during its 30 s debuff. — [Gamertag Mythras](https://gamertagmythras.com/blog/elden-ring/elden-ring-status-effects-guide)
- **Duration samples:**
  - DRG: Web Spitter 4 s, Sticky Web 8 s, Acid Spitter 2 s, Electrocrystal 3 s. — [DRG wiki.gg](https://deeprockgalactic.wiki.gg/wiki/Status_Effects)
  - Helldivers 2: fire 3 s, acid 4 s, poison 6 s, bleed 9999 s. — [Helldivers wiki.gg](https://helldivers.wiki.gg/wiki/Status_Effects)
  - Valheim: burning 5 s, sick 15 s, immobilized 10 s. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects)
  - Grounded: poison 10–15 s, venom 10–60 s. — [Grounded wiki.gg](https://grounded.wiki.gg/wiki/Status_Effects_(Grounded))
  - Hunt: Showdown: poison 0–20 s; bleed until stopped. — [Hunt 1.4](https://devtrackers.gg/hunt-showdown/p/3bdf52cc-update-1-4-console)
  - Monster Hunter World: fireblight about 30 s. — [MHW Fextralife](https://monsterhunterworld.wiki.fextralife.com/Fireblight). MH Wilds: blast fuse about 20 s. — [Arkveld](https://arkveld.vercel.app/guides/blights-ailments)
  - Elden Ring: frostbite 30 s. — [Fextralife Frostbite](https://eldenring.wiki.fextralife.com/Frostbite)
  - L4D: bile about 15 s. — [Left 4 Dead Wiki](https://left4deadwiki.com/wiki/The_Boomer)
  - Remnant 2: bleed about 20 s, burn about 10 s. — [TheGamer](https://www.thegamer.com/remnant-2-status-effects-and-cures-explained-guide/)

### Inferences
- A small project can cover nearly every case with two flags per effect: a stacking mode (refresh / capped stacks / pool) and an optional post-proc immunity time. Separate instances per source add complexity and are rarely needed.
- "Until cured" durations (Hunt bleed, Helldivers bleed, Tarkov bleeds) only work when a cure is always reachable (bandaging with no item in Hunt, stims in Helldivers). Otherwise they become death sentences.

### Gaps
- Stacking rules for Grounded poison and venom, Valheim poison and frost, and MH ailments were not documented on the pages read.
- Valheim's Wet and Burning interaction is unclear: the wiki says "Burning makes Wet expire 51x faster" (possibly a typo), while another search summary says burning expires 6x faster when wet. — [Valheim Wiki](https://valheim.weirdgloop.org/w/Status_effects) (conflicting)
