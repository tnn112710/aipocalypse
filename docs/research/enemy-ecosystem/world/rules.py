# World Bestiary: the rules, regions, families, shared AI pieces, buy list and questions. Written 2026-12-06.
from rules_more import REFS, REFS_LEAD, PUBLISHERS, BUY_NOTE, RULED_OUT, LIGHT, LIGHT_LEAD, LIGHT_NOTES  # filled from the research runs

INTRO = ("Every creature, miniboss and boss for the ten regions of layout 1R, designed again from zero on your answers of 6 December: "
         "5 or 6 roaming creatures a region with bosses on top, fewer and stronger types with several moves each, more beasts, "
         "and a world that leaves you alone at first. Each row is a creature type first and a model second. My pick is first everywhere; "
         "change anything with the buttons and send it back with Copy my picks.")

# name, how it treats you, how you read it
TEMPERS = [
    ("Shy", "Runs from you. Never fights.", "Ears up, a freeze, then gone."),
    ("Calm", "Ignores you. Fights back only when hurt or cornered.", "Keeps eating as you pass. Looks up, goes back to it."),
    ("Territorial", "Warns you off its ground, attacks if you stay, gives up when you leave.", "Two or three seconds of warning you can see and hear: a snort, a rattle, a roar."),
    ("Hunter", "Attacks on sight. Gives up when it loses you.", "Stops, stares, calls the others."),
    ("Relentless", "Tracks you by sound and follows you home.", "Night packs and things a boss sends."),
]

REGIONS = [
    dict(id="mf", name="Mushroom Forest", abbr="MF", tier=1, size="570 × 500 m, 400 m from home",
         rule="Nothing attacks first.", short="By day every fight is one you started: by taking, shooting or staying too close.",
         lead="The first region is gentle on purpose. By day nothing here hunts you: the boar warns before it charges, the mushroom wakes only when picked, "
              "the plant spits only at what walks into its patch, and the bats sleep until a gun goes off. Night is when the forest hunts.",
         hazard="Spore poison", answer="Here: an antidote made from spore sacs",
         lessons=[("Small game: a first moving target", "Nothing shoots back. A shot scares every animal in earshot."),
                  ("Tusker: read the warning, step aside", "It tells you to leave before it charges. The charge is your first dodge."),
                  ("Shroomling: look before you reach", "The cap that shakes is the one that bites."),
                  ("Spitbloom: shoot when it opens", "Closed it shrugs bullets off. Open it takes double."),
                  ("Dusk Bats: noise has a price", "Every shot near a roost wakes it. The axe is quiet."),
                  ("Wolves: be home by dark", "And if you are not, put your back to a rock."),
                  ("Old Cap: all of it at once", "The altar boss uses every habit above.")],
         eco=[("Wolves hunt deer and boar.", "Deer that bolt for no reason are your warning. A pack on a kill is busy: go round it."),
              ("Boars dig up mushrooms.", "A Tusker rooting in a patch wakes the Shroomlings there. They fight; you pick up after."),
              ("Bats come to anything loud.", "A gunshot, a boar's squeal, later a goblin horn."),
              ("Spitblooms eat what walks into them.", "A fresh spore puddle by a patch means one is close.")],
         recipes=[("The greedy patch", "A rare patch with a Spitbloom over it and two Shroomlings in it. Crouch in and take one cap, or clear it and take them all."),
                  ("The wrong shot", "You fire at a boar under a roost tree. Now it is a boar and six bats."),
                  ("A kill at dusk", "Wolves on a deer between you and the bridge, with the light going. Wait, go round, or pay in rounds."),
                  ("Hurt and far from home", "Below half health a wolf scout starts to follow you by day. It does not attack; it waits for dark.")],
         bench=[]),
    dict(id="df", name="Dark Forest", abbr="DF", tier=2, size="610 × 520 m, 1,000 m from home",
         rule="Light.", short="Dim by day, black at night. Goblins keep fires; everything else keeps to the dark.",
         lead="The first region that fights as a group. Goblins hold lit camps and walk patrols between them, a few trolls go where they like, "
              "and when the light goes the goblins shut themselves in and the spiders come down from the trees.",
         hazard="Darkness that drains Sanity, web that slows, the shaman's hex", answer="The Mushroom Forest: a lantern made from the night-only glow cap",
         lessons=[("Goblin patrols: pick who dies first", "The archer hurts most, the biggest one holds them together."),
                  ("Camps: stop the horn", "A lookout runs for it. Drop him and the camp stays asleep."),
                  ("Shaman: break the chant", "Any hit while it chants cancels the spell."),
                  ("Troll: not every fight is yours", "It can be walked round, or walked into a goblin camp."),
                  ("Spiders: stay in the light", "They circle a fire and cross it only to leap."),
                  ("The Howler: carry your own light", "The boss fight is about keeping the fires lit.")],
         eco=[("Goblins hunt deer and boar.", "A hunting party carrying a kill is slow and looking the other way."),
              ("Trolls eat goblins.", "Goblins scatter from a troll and shoot it from range. Lead one into a camp and watch."),
              ("Spiders take what leaves the firelight.", "Cocoons near a camp hold what the goblin was carrying."),
              ("Bats wake to the horn as well as to guns.", "A camp that sounds its horn under a roost has a second problem.")],
         recipes=[("The patrol on the path", "Scout, two raiders, a spear thrower and an archer. Take the archer from cover or the raiders will be on you while she shoots."),
                  ("The quiet camp", "Drop the lookout with one shot, then take the camp chest with the axe while the rest sleep by the fire."),
                  ("Troll in the camp", "Wake a troll, run through a camp and hide. Whoever wins is half dead."),
                  ("The edge of the light", "Night, a goblin fire pit, and eight eyes that will not step into it. Your lantern oil is the timer.")],
         bench=[]),
    dict(id="sw", name="Swamp", abbr="SW", tier=3, size="590 × 480 m, 1,950 m from home",
         rule="Water hides things.", short="Wading is slow and anything can be under the surface. Swimmers start here, and so does fire.",
         lead="Slow ground, poisoned pools and the first creatures that swim. What you see on the banks is half of what is there.",
         hazard="Deep mud and water that slow you, poison pools, swimmers you cannot see", answer="The Dark Forest: waders cut from troll hide; the antidote from the first forest"),
    dict(id="hl", name="Highlands", abbr="HL", tier=3, size="580 × 610 m, 2,050 m from home",
         rule="Mist.", short="Fog rolls in and out. You hear a thing before you see it, and so does it.",
         lead="A misty plateau where sight switches between far and a few metres. Packs and things with wings own it, and the mist is fair: it blinds them as it blinds you.",
         hazard="Mist that cuts sight to a few metres, drops off the plateau edge", answer="The Dark Forest: an echo charm made from bat ears and spider silk that shows shapes in the mist for a moment"),
    dict(id="gh", name="Green Hills", abbr="GH", tier=4, size="480 × 610 m, 2,650 m from home",
         rule="Open ground.", short="Long sight lines and no cover. Herds run together, and what sees you can reach you.",
         lead="Meadows with nowhere to hide. Animals live in herds here: spook one and all of them move, and the things that hunt the herds notice you too.",
         hazard="No cover, stampedes, being seen from far", answer="The Highlands: a wolf-pelt cloak, so herds and hunters notice you later"),
    dict(id="rh", name="Rocky Hills", abbr="RH", tier=4, size="630 × 490 m, 2,050 m from home",
         rule="High ground.", short="Canyons and ledges. Whoever is higher wins, and loud shots bring rocks down.",
         lead="Narrow passes with things above you. The first region where where you stand matters as much as what you carry.",
         hazard="Rockfalls set off by noise, enemies on ledges, dead-end canyons", answer="The Highlands: rope and hooks to climb marked ledges"),
    dict(id="jg", name="Fantasy Jungle", abbr="JG", tier=5, size="460 × 630 m, 3,350 m from home",
         rule="It glows where you move.", short="Plants light up near movement, yours and theirs. Stand still and you go dark.",
         lead="A glowing jungle that shows every path taken through it. You can see what stalks you, and it can see where you went.",
         hazard="Venom stronger than spore poison, plants that grab, a trail of light behind you", answer="The Swamp: antivenom from frog glands, and fire for the vines"),
    dict(id="fp", name="Frozen Peaks", abbr="FP", tier=5, size="590 × 500 m, 2,650 m from home",
         rule="Cold.", short="Warmth runs down away from a fire. Blizzards hide everything, tracks in the snow show everything.",
         lead="Snow keeps a record: every creature leaves tracks, and so do you. Between blizzards you can read the region like a map.",
         hazard="Cold that drains warmth, blizzards, thin ice", answer="The Green Hills and Highlands: a coat of bear fur and wool"),
    dict(id="ds", name="Desert", abbr="DS", tier=5, size="410 × 660 m, 2,750 m from home",
         rule="The sand listens.", short="Burrowers feel footsteps. Rock is safe, sand is not, and running is the loudest thing you can do.",
         lead="The first creatures that come from below. Crossing open sand is a choice of pace: walk and take longer in the heat, or run and be heard.",
         hazard="Heat and thirst by day, burrowers under open sand, sandstorms", answer="The Green Hills: water gourds; the Rocky Hills: knowing to move from rock to rock"),
    dict(id="lv", name="Lava Mountains", abbr="LV", tier=6, size="530 × 580 m, 2,850 m from home",
         rule="Fire.", short="Lava, vents on a timer and falling ash. Most things here do not burn, and you do.",
         lead="The last region before the tower. Everything learned so far is asked for at once, on ground that is trying to kill you too.",
         hazard="Lava, timed vents, ash that hides, burning", answer="The Frozen Peaks: a frost core that cools you, and frost rounds that crack hot stone"),
]

# title, text, reference line (filled from the research)
RULES = [
    ("Further from home, less left alone", "In the Mushroom Forest nothing hunts you by day. Each tier moves one step up the ladder, and night moves everything up one more.", "Monster Hunter: World builds its first monsters as tutorials with simple attacks and easy tells."),
    ("Provoked means you did something", "You hurt it, fired close to it, stayed after the warning, took what it guards or ran at it. Walk away and a territorial creature calms in a few seconds.", "Halo's rule after its 2002 playtests: if it is not totally obvious, it is too subtle."),
    ("A warning before every hit", "A pose and a sound for at least half a second, and a recovery after. A hit during some warnings cancels the attack.", "The one published timing found: Dark Souls 3 gives at least 0.34 s of signal. A weak player needs far more, so these numbers are ours to tune."),
    ("Two to four moves each", "Every creature picks from a short list by distance and by what you are doing, each move with its own warning. The depth comes from here, not from more creatures.", "Halo 2 ran about 30 character types on one shared tree, with the differences in data."),
    ("Soft, shelled, stone", "Three kinds of body you can tell apart by looking. Soft: every gun works. Shelled: small rounds do half until the plate breaks off. Stone: only the weak point counts.", "Deep Rock Galactic has three armour kinds; Helldivers 2 shipped its armoured Charger too hard and softened it in patches. Armour needs two answers: the right gun or the right angle."),
    ("Weak points and parts that break", "A weak point takes double. A broken part removes a move: no sac, no spit; a torn wing, no flight.", "Doom Eternal's weak points that remove an attack were praised. Its one enemy with a single allowed answer, the Marauder, was the most criticised."),
    ("The gun is loud, the axe is quiet", "Shots wake bats, call wolves and bring patrols. The axe saves rounds, makes no noise and finishes anything staggered.", "Resident Evil 4: a shot to the leg drops them to their knees, a kick finishes. Hunt: Showdown's Hive costs you noise, not health."),
    ("Groups fight as groups", "Packs circle and take turns. Lines put a shield in front of shooters. Herds run together. Kill the leader and the rest break.", "Halo's Grunts run when their Elite dies. Kingdoms of Amalur limits who may attack with a budget held by one manager, and scales difficulty by that budget alone."),
    ("Creatures deal with each other", "Predators chase prey, goblins fear trolls, spiders take goblins. You can use it: lead one into another.", "Monster Hunter: World lets you lead one monster into another's den; critics praised its living ecosystems."),
    ("Night and elites", "Night adds one creature of its own and makes elites common. An elite is the same model with one extra move you can see, and it drops double.", "Risk of Rain 2 spends a spawn budget on elites instead of fixed counts."),
    ("A miniboss is a giant of something you know", "The same creature, larger, with two more moves, a lair and a chest. It comes back some days later.", "God of War's nine Valkyries share one skeleton and a move pool; each uses a different part of it. Elden Ring shows the cost of repeating a boss unchanged."),
    ("A boss is called with what its region drops", "The altar asks for a drop from each creature of the region, so the whole roster matters. Three phases, each asking something new, on moves you already learned.", "Mike Stout: a boss is a test of what came before. Deep Rock Galactic's Dreadnought waits in a cocoon until the players choose to start."),
]

BOSS_LEAD = ("One boss a region, called at its altar with offerings, and one miniboss with a lair (the Mushroom Forest has the boss only, as you chose). "
             "Eight of the ten bosses stand on models that are already installed. Each phase changes what you have to do, not only how much health is left.")

# family, home, visits, model, what changes away from home
FAMILIES = []  # filled in regions.py after the rosters exist

AI_LEAD = ("Every creature is one shared brain with a few switchable parts, so a new creature is mostly new numbers and a new model. "
           "Size is S for days, M for about a week, L for more; rough guesses, not estimates. The last column counts creatures on this page that use the piece.")

# piece, what it adds, state today, size
AI = [
    ("Temper and moods", "The ladder above as one shared state on top of every tree: calm, warn, fight, flee, go home. What provokes and what calms are numbers per creature.", "New", "M"),
    ("Hearing and noise", "Gunshots, sprinting, horns and squeals as noise with a radius. The axe and a crouch are quiet.", "New: shots are published, only farm animals listen", "M"),
    ("Move sets", "A data list of moves per creature (range band, weight, cooldown, warning, effect, recovery) and one chooser. Replaces one-attack trees.", "New", "M"),
    ("Charge, leap and dive", "Committed moves: a warning, a fixed line, a recovery where it ends. One piece for the boar's charge, the wolf's lunge and the bat's dive.", "New", "M"),
    ("Ambush and sleep", "Buried, asleep, hanging or disguised until a trigger, with a short warning on waking.", "New", "S"),
    ("Hazard zones", "Clouds, puddles and web on the ground from one pooled system; fire and ice later.", "New", "M"),
    ("Status effects", "Poison, slow and hex on the player; burn, chill and venom later.", "Rides on the effects system planned for mushrooms", "S"),
    ("Hit zones and breakable parts", "Soft, shelled and stone zones, weak points, and parts with their own health that switch a move off.", "Head weak spots exist", "M"),
    ("Flying", "A ground path with a hover height, swoops and perches. No 3D pathfinding.", "New", "M"),
    ("Rooted", "No movement: turns to aim, opens and closes.", "Reuses the ranged tree", "S"),
    ("Packs, lines and herds", "Group shapes on top of the attack slots: circle and take turns, shield in front of shooters, run together. A leader, and a break when it dies.", "Attack slots and the waiting ring exist", "M"),
    ("Caster kit", "A chant with a visible thread to its target, interrupted by any hit; a ward on an ally; a totem that can be shot.", "Projectiles exist", "M"),
    ("Camps and alarms", "A lookout, a horn, a camp that wakes, sleepers at night, a chest when it is cleared.", "New", "M"),
    ("Food chain", "Creatures as targets for each other: predators chase prey, kinds that hate each other fight.", "Target weights exist; enemies are not targets yet", "M"),
    ("Day and night schedule", "Who is out when: dusk arrivals, sleeping spots by day, everything back at dawn.", "Spawn areas with respawn exist", "S"),
    ("Boss kit", "Phases picked by health, a move set per phase, arena props, summons from the region's roster, the altar and its offerings.", "New", "L"),
    ("Swimming", "A water path with a submerged state: only a wake shows until it surfaces. From the Swamp on.", "New, not needed for the forests", "M"),
    ("Burrowing", "A ground path with a hidden state and a mound that shows where it is. From the Desert on.", "New, not needed for the forests", "M"),
]
BUILT = ("Already built and reused as they are: the melee tree with attack slots and the waiting ring, the ranged tree with straight and lobbed shots, "
         "sight and the alert shout, elites, stagger classes, head weak spots, spawn cards and pools, enemy voices and footsteps, night eye glow, "
         "and the central tick that thinks for every enemy 15 times a second.")
AI_LAYERS = [
    ("Senses", "Sight (built), hearing (new). Two special ones later: light for night creatures, footsteps for burrowers."),
    ("Temper", "One shared mood state above everything: it decides whether the creature fights at all."),
    ("A role tree", "Melee and ranged exist. The pieces above plug into them; a wholly new tree is the last resort."),
    ("A move set", "The creature's list of moves as data. A new attack is a new line, not new code."),
    ("A body", "Hit zones, armour kind, weak points and breakable parts set on the prefab's colliders."),
    ("Shared services", "Attack slots, hazard zones, projectiles, noise, groups and the day and night schedule run once for everyone, never per creature."),
    ("Three data files per creature", "Its stats, its move set and its temper. The trolls of the Highlands are the Dark Forest's troll with different files."),
]
ORDER = [
    ("Temper, hearing and small game", "The ladder and noise on the deer and rabbit, which only flee. Cheapest way to prove both."),
    ("Tusker", "Charge, the warning stage, fleeing when hurt."),
    ("Shroomling and Spitbloom", "Ambush, hazard zones, poison, the rooted shooter and its armour window."),
    ("Dusk Bats", "Flying, roosts that wake to noise."),
    ("Wolves", "Packs, move sets, the day and night schedule, pursuit."),
    ("Old Cap", "The boss kit on the first boss."),
    ("Dark Forest", "Camps and alarms on the goblins that exist, then the shaman, the troll, spiders, the food chain, the Warchief and the Night Wing."),
]

ANSWERED = [
    ("Designed from zero for all ten regions", "The Forest Bestiary rosters are replaced; that page stays as a record."),
    ("4 to 6 roaming creatures a region", "Counting prey, night and cross-region ones. The miniboss and the boss come on top."),
    ("Fewer, stronger types, deeper behaviour, more beasts", "For the two forests."),
    ("Still fixed", "Mushroom creatures and the rattling chest in the first forest; goblin camps, a horn lookout, lone trolls and night spiders in the second; swimmers from the Swamp and burrowers from the Desert; no elements for you in the forests."),
    ("The Mushroom Forest has an altar boss and an open crossing", "No miniboss guards the stream."),
    ("Creatures start out harmless", "At the beginning they act like prey and attack only when provoked."),
    ("Robots are designed later", "Nothing here covers them; the night rows leave room."),
]
FOOTER = "A proposal, not the design: agreed picks go into the ideas file first. Prices and store facts were read on 6 December 2026 and change with sales."

QUESTIONS = []  # filled at the end of regions.py
