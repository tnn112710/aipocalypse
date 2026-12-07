# Enemy stat sheets, buffs and difficulty scaling: notes (2026-12-07)

Several wikis blocked fetches (doomwiki, fandom, poewiki, gameslantern); "via search" = search excerpt only.

## Stat sheets in shipped games

- **Deep Rock Galactic, Praetorian** (https://deeprockgalactic.wiki.gg/wiki/Glyphid_Praetorian, Season 02 data): health 750 (scales with hazard and players); back weak point ×1; front and leg armour 100 armour HP at ×0 damage; piercing resistance 30%; fire / freeze / electrocution immunity flags; stun duration ×0.8, 2 s stun immunity; courage 0.5; fear speed ×1.5; speed 2 m/s. Temperature: burn at 100°, freeze at -150°, 10°/s change, cold slows up to 15%. Elite variant: 500 armour, freeze-immune, stun ×0.16, courage 0.9, speed 3.
- **Helldivers 2, Charger** (https://helldivers.wiki.gg/Charger): main health 2,400; per part health / armour / durable % / fatal flag (head 1,200 heavy 75% fatal; torso armour 800 not fatal, shot off it bleeds; butt 950 unarmoured, bleeds out; claws 500). "Each highlighted part with a count has its own health." Armour 0-10 vs penetration: higher = 100%, "equal ... deals 65% damage", lower = none (https://helldivers.wiki.gg/wiki/Durable).
- **Monster Hunter Wilds, Chatacabra** (https://mhwilds.kiranico.com/data/monsters/chatacabra): HP 4,000; part HP (head 280, foreleg 750 breakable); hitzones per damage type; status build-up "Poison | 100 (+90) → 370 | 250 | -5/10sec" (threshold, rise per proc, cap, damage, decay); paralysis 130 (+75) → 580; stun 100 (+75) → 550.
- **Elden Ring:** poise "ranges from 15 to 65 for normal enemies and 80 to 120 for bosses", regenerates 13/s after poise ÷ 13 s (https://eldenring.wiki.gg/wiki/Stance); per-type negation and status resistances (Margit: HP 4,174, poison / rot / bleed / frost 316, sleep and madness immune); resistance rises after each proc (100 → 128 → 170 → 268 → 558 → 1015), resets at rest (https://eldenring.wiki.gg/wiki/Resistance_Correction).
- **Destiny 2:** ranks minor / major / elite / miniboss / boss shown by health-bar colour and position; weapon damage scales per rank; elemental shields broken by the matching element (maxroll, destinypedia).
- **Risk of Rain 2 elites:** tier 1 "4 times the health and 2 times the damage" (Mending 3×, Gilded 5× / 2.5×); tier 2 18× / 6× after stage 5 (https://riskofrain2.wiki.gg/wiki/Elites).
- **Valheim stars:** "+50% damage per level, +100% health per level, 2× drops per level"; bosses 0% star chance; +30% health and +4% damage per extra player (secondary source).
- **Design sources:** Garret Bright's attribute list (movement, quality: shield / invulnerable / regenerating, abilities, triggers, variables); Bart Vossen per attack: "damage dealt; duration of the anticipation, hit frames, and cooldown"; Doom 2016 tokens instead of aggro numbers.
- **Doom 1993 source** (id-Software/DOOM info.c): spawnhealth, reactiontime, painchance (of 256), speed, radius, mass. Zombieman 20 HP / 200; Imp 60 / 200; Baron 1000 / 50; Cyberdemon 4000 / 20.
- **Common pattern:** main health scaled by tier / difficulty; per-part multipliers and sometimes part health with a fatal flag; armour or resistance per damage type; a stagger meter (poise, pain chance) that regenerates; status build-up thresholds that rise per proc and cap; speed and courage. Elites mostly ×2-18 health, ×1.5-6 damage, plus immunities and better drops; bosses excluded from stars.

## Buffs and stacking

- **Path of Exile:** "increased" adds into one sum, "more" multiplies (poewiki via search).
- **Darktide Rampaging Enemies:** "Bolstered" stacks, up to 5; damage reduction 10% a stack for normal (max 50%), 5% elites (max 25%), 2% captains (max 10%); each stack ~2% bigger (fan site).
- **Risk of Rain 2 Mending:** heals "the nearest damaged ally within 30m", one at a time; Mending elites "cannot heal each other"; leaves a destructible healing core on death. Every elite shows "a different color, a head adornment, and a symbol on their health bar".
- **Deep Rock Galactic Warden:** "restores 3.5 health every 1.5 seconds and ×0.5 damage taken, lasting 2 seconds", limited allies, not itself, lingers a few seconds after death; shown by "a blue shield icon next to the Glyphid's name, and a large pink spore trail connecting the Warden to the Glyphid" (https://deeprockgalactic.wiki.gg/wiki/Glyphid_Warden).
- **Darktide Encroaching Garden:** marked enemies bless enemies within 5 m for 2 s, refreshed in range (via search).
- **Diablo 3 Shielding / Diablo 4 Suppressor:** periodic bubble; a purple dome removed by killing the elite.

## Events and difficulty over time

- **Terraria Blood Moon:** more surface spawns, zombies open doors, special enemies; 1/9 a night after 120 max health.
- **7 Days to Die:** gamestage = (player level + days alive, capped at level) × 1.2; deaths subtract days; gamestage picks horde size and composition; alive at once capped (default 8 per player) and refilled.
- **Valheim world modifiers:** Very Hard enemy damage 200%, speed and size 120%, star rate 140% (via search).
- **Destiny 2:** Champions (only the matching counter stuns them, red tendrils); Match Game removed as "the most hated modifier", replaced by a flat 50% resistance (PC Gamer).
- **Halo 3 skulls:** Mythic more health and shields; Thunderstorm promotes ranks instead of stats; skulls multiply score.
- **Deep Rock Galactic warnings:** elites only under Elite Threat; harder warnings pay a hazard bonus.
- **Remnant 2 boss modifiers:** random (Regenerator, Enchanter), shown as symbols on the health bar.
- **Risk of Rain 2:** `coeff = (1 + 0.3(players−1) + minutes × 0.0506 × diff × players^0.2) × 1.15^stages`; each level "30% health and 20% damage"; spawn credits grow with the coefficient; elites cost 6× credits.
- **Minecraft regional difficulty:** time in the chunk (capped at 50 h), days (from day 3 to 63) and moon; a clamped 0-1 value drives chances (armour, enchantments, door breaking), not stats.
- **Monster Hunter Tempered / Arch-Tempered:** more health and damage, and Arch-Tempered "usually one or more different attacks", an orange aura.
- **Bullet sponges:** critpoints "It's a weird matter of pacing to have an enemy you just keep hitting that won't die"; Den of Geek: "way too many games depend on that trope".
- **Common pattern:** one capped difficulty number feeding count, mix, ranks and elite chance before health; elites as packaged modifiers with a spawn cost; enemy-to-enemy buffs local, short, refreshed in range, capped, never buffer-on-buffer; every buff visible (icon, tether, colour, marked source); events announced and often rewarded.
