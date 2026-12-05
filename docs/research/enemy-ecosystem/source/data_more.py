# Second pass (2026-12-01, evening): the user's follow-up answers, the clip check, the map, night and elites, one trip, other games.
import data as D
from data import M, LIL, DD, NH, SYN

T = {t["id"]: t for t in D.TYPES}

# ---- changes to existing sheets
T["bloodfly"]["variant"] = "Elite: Spitter. It hangs still at 10 m, its tail swells for 1 s, and it spits a slow glowing glob (8 damage). This is the forest's flying shooter. The plain ones leave at night; Spitters stay."
T["carrier"]["hp"] = 20
T["carrier"]["answer"] = "Kill them far away: one pistol round each. Shoot the glowing stalk and it pops at once and sets off the ones beside it. Never use the axe."
T["stalker"]["variant"] += " Elites also sidestep when you aim at them for long (the model has a dodge clip)."

MOTION = {
    "stalker": "Measured on the owned spider: two bite clips (2.0 s and 3.8 s), a 1 s sidestep of 2.5 m, strafes in every direction, and a dig-in (2.6 s) and surface (3.0 s) pair. It has no leap clip. See the tunnelling question under Decide.",
    "deepspider": "The same rig as the Night Stalker: bites, sidestep, dig-in and surface. No leap and no spit clip: the web shot reuses the long bite clip.",
    "brood": "The same rig as the Night Stalker, so no new clips: her moves are the spider's, bigger.",
    "bloodfly": "Measured on the owned mosquito: two sting clips of about 3 s with the strike near 1.2 s, a rise from the ground, strafes. Nothing lunges in the clips: the dart is moved by code and the clips are trimmed to the strike.",
    "stump": "Measured: its plain idle barely moves, which is the disguise. Attacks last 0.8 to 1.0 s with the hit at 0.45 s: slow them a little to reach the 0.8 s warning. No stand-up clip; it uses its fidget.",
    "oldcap": "The owned Giant has two near-identical attacks with the hit at 0.33 s: too fast and too few for this fight, so it is a stand-in only. The Giant Mushroom lists three attacks, a run and turns, but no roar or burst clip: the call and the spore burst borrow a pose.",
    "troll": "Neither the Lil_Pupinduy troll nor the owned Cyclops lists a throw clip. Check after buying; the fallback is the attack from the top with the rock put in its hand.",
    "spitter": "The Enemy Plant lists a spittle clip and a bite. The owned N-hance Plant only bites (hit at 0.45 s).",
    "shroomling": "The store list covers every move: enter, attack left and right, spore attack, and a spore prop that explodes.",
    "carrier": "Store list: two attacks, enter, wait. The swelling stalk is scaled in code on its separate stalk parts.",
    "mimic": "The store list covers it: open, enter, attack, attraction (the tongue).",
    "boar": "The store list covers it: headbutt, tusk strike, idle to battle (the paw and snort), turns.",
    "bats": "The store list covers it: sleep, wakes up, fly slow and fast, bite, claw, death fall.",
    "chief": "Store list: sits on the throne, rises, a roar, two attacks, and jump clips for the leap.",
    "rootmother": "The store list covers every move: sleep, awake, cast, attack, spittle, eat; roots uprise and strike twice.",
}
for k, v in MOTION.items():
    T[k]["motion"] = v

# ---- new sheets
LANTERN = dict(id="lantern", region="df", slot="Day and night", name="Lanternfly", klass="Flying shooter", domain="Air", temper="Aggressive", element="Spore",
    size="0.9 m, flies above head height", hp=30, dmg=8, speed="Faster than your walk", threat=3, state="The Bloodfly's body and code, with a spit",
    does="Glows in the dim forest. Two or three keep 10 to 14 m away on different sides, hang still, swell and spit a slow glowing glob.",
    answer="Its light gives it away. It must hold still to spit: that is your shot. Trees stop globs.",
    teaches="Looking up while the goblins are in front of you.",
    tells="A glow and a higher buzz. It stops and its tail swells for 1 s before it spits.",
    attacks=[("Glob", "10 to 14 m, slow", "1.0 s", 8, "Leaves a small glowing puddle for 3 s.")],
    weak="The swollen tail takes double while it charges a spit.",
    synergy="Shoots over the goblin line and lights you up for the Archers.",
    drops="Glow gland.", ai=["Flying legs", "Ranged tree (built)", "Hazard zone"],
    motion="The same rig as the mosquito: the spit reuses a sting clip, held still.",
    models=[
        M("Alien Mosquito Type 2", "s_270214", 6, DD, "14 clips", "Glowing wings and tail, on the same rig as the owned Type 1. Last updated 2023, unrated.", "270214"),
        M("Alien Mosquito Type 1 with a glowing material", "r_dd_mosquito", 0, DD, "14 clips", "Owned. Free, but the glow has to be made.", owned=True, sid="269695"),
        M("Forest Drake", "r_nh_forestdrake", 0, NH, "6 clips", "Owned. A small drake instead of an insect.", owned=True),
    ])
PATROL = dict(id="patrol", region="df", slot="Rare patrol", name="Patrol Machine", klass="Rare hunter with a gun", domain="Ground", temper="Attacks on sight", element="",
    size="2 m", hp=600, dmg=25, speed="Your walk. It never runs", threat=5, state="Your idea of 1 December. Reuses the ranged tree; the laser lock is new",
    does="Rare, from the Deep Forest on. Some time after you leave a place where you killed creatures, one may come to look at the bodies. If it sees you it locks on and fires.",
    answer="Hear it, hide, wait: out of its sight it searches a few seconds and goes back to its route. Later, with better guns: the eye, or the power cell on its back, while it reloads.",
    teaches="Some things are not for you yet. And a question with no answer given: who is tidying this forest?",
    tells="Even footsteps, a hum and a red light between the trees; the creatures go quiet (suggested). Before each burst, a red laser and a beep for 0.7 s.",
    attacks=[("Rifle burst", "up to 40 m", "0.7 s lock", "25 a round, three rounds", "Breaking line of sight breaks the lock. Two bursts can kill a starter."),
             ("Reload", "after four bursts", "2.5 s", 0, "The opening."),
             ("Rifle butt", "2 m", "0.5 s", 20, "If you hug it.")],
    weak="Suggested: the body takes a quarter; the eye and the power cell on its back take double.",
    synergy="Suggested: nothing attacks it, and it attacks nothing but you. Goblins stand still while it walks through their camp.",
    drops="Suggested: a machine part found nowhere else.",
    ai=["Ranged tree (built), straight shots", "Laser lock", "Search, then back to its route", "Comes to corpses after a delay"],
    variant="Later regions: pairs, and a spider droid. In the AI Lord's regions robots and zombies are the residents.",
    motion="Not checked: the Sidekick robot needs the owned rifle clips put on it and watched.",
    models=[
        M("Sidekick Sci-Fi Robots", "r_syn_robot1", 0, SYN, "Kevin Iglesias rifle clips (owned)", "Owned, twelve looks. The goblin archers' ranged code already fires straight shots.", owned=True),
        M("Battle Robot", "s_302965", 5, LIL, "19 clips: shoot, reload, awakening, hibernation, AOE attack", "Its own shooting and reload clips. Last updated 2024, Built-in materials.", "302965"),
    ])
i = next(k for k, t in enumerate(D.TYPES) if t["id"] == "bats")
D.TYPES.insert(i, LANTERN)
D.TYPES.append(PATROL)

D.BUY.append(("Alien Mosquito Type 2", DD, 6, "Lanternfly", "270214", False))

# ---- answers and questions
ANSWERED = [
    ("The roster and its cost", "Keep all ten Mushroom Forest creatures. The creature step is re-estimated at 290 to 440 hours (it was 120 to 190) and is in the plan for you to check."),
    ("Buying", "All seven packs for both forests, $60.50. The Lanternfly's model is an eighth at $6."),
    ("Swimmers and burrowers", "Left for the Swamp and the Desert."),
    ("Elements for the player", "None in the two forests. They start in the Swamp."),
    ("A setting for players who fear spiders", "No."),
    ("Shooters", "Every biome has creatures that shoot, on the ground and in the air. The elite Bloodfly spits, and the Deep Forest gets the Lanternfly."),
    ("Robots and zombies", "They live in the AI Lord's regions only. A terminator patrol is a rare, deadly visitor from the Deep Forest on: laser, beep, then a burst. Written up in the ideas file."),
]
D.QUESTIONS = [q for q in D.QUESTIONS if q[0] != "q.buy"] + [
    ("q.tunnel", "The owned spider has no leap clip, but it can dig in and surface. Change the Night Stalker's signature move?", [
        ("Tunnel strike", "It digs down, a dust trail runs toward you, the ground cracks for a second, and it comes up where you stood. Then it takes time to climb out: your opening. Uses the clips it has. My pick."),
        ("Keep the leap", "A short hop moved by code, played with its sidestep clip. Less convincing."),
        ("Both", "Tunnel strike for the Stalker, a hop for the elite.")]),
    ("q.gate", "Valheim adds its night creatures to the first region only after the first boss dies. Do the same with the Sporecarriers?", [
        ("Yes, after Old Cap falls", "The first nights have Stalkers only. Bursting ants join once the guardian is beaten. My pick."),
        ("No, both from the first night", "As decided: two night creatures from the start."),
        ("By day count", "Sporecarriers join from day 4, whatever the player has done.")]),
]

# ---- the map: name, world x, world z, by day, at night
MAP = dict(x0=270.0, z1=620.0, metres=320.0)
POIS = [
    ("The Ring", 375, 377, "3 Shroomlings asleep among brown caps", "They stay buried"),
    ("The Wallow", 334, 428, "2 Tuskers, 3 Rabbits, berry bushes by the pond", "Animals gone. A Stalker pair passes after midnight"),
    ("The Fire Pit", 372, 460, "Nothing hostile. A Rattlebox about one day in six", "Sanity and roasting only: Stalkers come here too"),
    ("Hive Log", 449, 441, "3 Bloodflies and their nest", "2 Spitters stay, glowing"),
    ("The Deep End", 532, 434, "1 Spitbloom, 2 Shroomlings, the best patch. Elites likelier", "Night caps sprout from dusk. Stalkers surface here first"),
    ("Spitbloom Hollow", 494, 364, "2 Spitblooms, 2 Shroomlings, rare caps, a chest", "Blooms shut. The first Sporecarrier swarm leaves the logs here after 22:00"),
    ("The Crossing", 424, 492, "Old Cap and a ring of 6 sleeping Shroomlings", "Old Cap sleeps standing and wakes if you step in"),
]
BRIDGE = (380, 322)

# ---- elites and night: creature, what the elite adds, what it does at night
ELITES = [
    ("Rabbit", "None", "Hides"),
    ("Tusker", "Old boar: three charges instead of two", "Sleeps at the Wallow; wakes if shot"),
    ("Shroomling", "Toadstool (from rare kinds): a slam, twice the health", "Stays buried; still pops if its cap is picked"),
    ("Spitbloom", "Uprooted: walks toward you", "Bulb shut. Asleep unless you step within 3 m"),
    ("Bloodfly", "Spitter: hovers and spits", "Plain ones leave; Spitters stay, glowing"),
    ("Night Stalker", "Webspitter: a web shot, and it sidesteps", "Night only. Underground again at dawn"),
    ("Sporecarrier", "Bloated: a wider cloud", "Night only"),
    ("Old Cap", "None; it returns weaker", "Asleep on its feet"),
    ("Goblins", "The built elite: twice the health, half again the damage, larger, violet eyes", "Inside the lit camps, half of them asleep; the Lookout is awake"),
    ("Troll", "Elder: throws two rocks in a row", "Sleeps sitting, snoring from far; wakes at 10 m or at a shot"),
    ("Lanternfly", "Bright one: its puddle lasts longer", "More of them, and easier to see"),
    ("Canopy Bats", "None", "Fly free instead of roosting"),
    ("Deep Stalker", "Matriarch: lays one egg sac", "Night only"),
    ("Patrol Machine", "Later regions: pairs, a spider droid", "Day or night"),
]

# ---- one trip on paper
TRIP = [
    ("The Ring", "Pick four caps; one Shroomling wakes", "2", "8"),
    ("The Wallow", "One rabbit, one Tusker. The shots bring three Bloodflies", "9", "20 to 30"),
    ("Spitbloom Hollow", "Two Spitblooms, two Shroomlings, the chest", "8 to 10", "15 to 25"),
    ("The Deep End (optional)", "One Spitbloom, two Shroomlings, the best patch", "6", "10 to 15"),
]

# ---- other games (checked by search on 2026-12-01)
REFS = [
    ("Valheim", [
        ("The first region has three hostile creatures (Boar, Neck, Greyling); night Greydwarfs come only after the first boss dies, and leave at dawn.", "https://valheim.fandom.com/wiki/Spawn_zones"),
        ("A one-star creature has twice the health and 1.5 times the damage, two stars three times and twice; drops double per star.", "https://gamever.io/knowledge-base/stars-and-the-hidden-group-penalty-how-valheim-scales-enemies"),
        ("The Black Forest adds a Greydwarf that heals others and a Troll that walks alone, one at a time; bosses are summoned with drops from their own region.", "https://valheim.fandom.com/wiki/Black_Forest")]),
    ("Escape from Duckov", [
        ("Night brings much more lethal enemies and loot found only then; a guide lists a spider robot that appears only at night on the first map.", "https://www.gamegrin.com/reviews/escape-from-duckov-review/"),
        ("Beginner guides tell new players to sleep through the night.", "https://www.keengamer.com/articles/guides/escape-from-duckov-30-beginner-and-advanced-tips-to-help-you-get-started/")]),
    ("Grounded", [
        ("Orb Weavers keep to a small area and nap by day; Wolf Spiders roam from late afternoon to early morning and mostly sleep by day.", "https://grounded.wiki.gg/wiki/Wolf_Spider")]),
    ("Deep Rock Galactic", [
        ("The flying Mactera hovers, puffs its abdomen for a second and must stay still to fire; the abdomen takes triple.", "https://deeprockgalactic.wiki.gg/wiki/Mactera_Spawn"),
        ("The Exploder has 20 health and hisses first; a killing headshot prevents the blast. Swarmers have 12 health.", "https://deeprockgalactic.wiki.gg/wiki/Glyphid_Exploder"),
        ("The Praetorian's front plates block damage until broken; its rear is soft.", "https://deeprockgalactic.wiki.gg/wiki/Glyphid_Praetorian")]),
    ("Enemy design writing", [
        ("Mike Stout: each enemy asks \"can you avoid my damage?\" and \"can you hit me?\", and shows exactly what it is about to do.", "https://gamedeveloper.com/design/enemy-attacks-and-telegraphing")]),
]
CHANGED = [
    ("Sporecarrier health 35 to 20", "A swarm must not cost a magazine. Deep Rock's swarmers have 12 health."),
    ("Elites drop double", "Valheim pays the player back for the tougher fight."),
    ("Flying shooters hold still and swell before they fire", "Deep Rock's flyers work this way; the Spitter and the Lanternfly now do."),
    ("A new question: gate the second night creature", "Valheim keeps night creatures out of its first region until the first boss dies."),
    ("No change, noted as a risk", "Valheim's first region has three hostile creatures; ours has five and a guardian. You chose to keep them."),
    ("Could not confirm", "Any developer statement on Duckov's nights, and whether its night loot is really better: players disagree."),
]
# name, publisher, price, clips and date, verdict, picture
SWEEP = [
    ("Mosquito - Game ready character", "Feyloom", 15, "13 clips: flight and ground sets, take-off, landing. Updated 2026-03", "The best flyer of the sweep, but more cartoon than the owned mosquito. It can perch and take off.", "s_362580"),
    ("Spider - Game ready character", "Feyloom", 15, "11 clips: jump, jump attack, block, two attacks. Updated 2026-04", "A chunky hand-painted spider that has the leap clip the owned one lacks. A different look from the Desk Dragons spiders.", "s_371500"),
    ("Leech - Game ready", "Feyloom", 15, "8 clips: walk, run, three attacks, hit, death. Updated 2026-05", "A slug or larva for a later swarm.", "s_362978"),
    ("Poly HP - ViciousRat", "Downrain DC", 6.99, "8 clips. Updated 2025-07", "A rat swarm. A simpler look than Lil_Pupinduy.", "s_311085"),
    ("Poly HP - DoomGnat", "Downrain DC", 7.99, "6 clips. Updated 2026-03", "A toothy flying gnat, not cute.", "s_370172"),
    ("Poly HP - AbyssWasp", "Downrain DC", 6.99, "6 clips, no named sting. Updated 2025-07", "The only acceptable wasp found.", "s_309108"),
    ("SI - Animated Deer and Fawn", "Sheepintry", 15, "45 clips: attacks, hits, eat, sleep, swim. Updated 2025-03", "A smooth-shaded deer instead of the faceted one, a little cute. A boar twin exists.", "s_314554"),
    ("Forest Animals - Stylized Fantasy Characters", "Holotna", 9.99, "7 clips each. Updated 2024-12", "Boar, badger, fox, wolf and bear in one pack; slightly toony. No rabbit or deer.", "s_302344"),
]
SWEEP_NOTE = ("Outside the six publishers you named: about 7,000 store cards and 1,800 product pages read. Nothing clearly beats the current picks. "
              "No swooping bird, no wasp with a sting clip and no glowing firefly passed your rules. These are gap fillers: all unrated, none with an AI notice, all listing URP. "
              "Style was judged from store pictures only. Dropped: the best bird found (a raven at $39.99, over the cap), realistic insects, chibi packs, and two packs with an AI notice.")


# ---- spares: creatures ready to step in if one is cut. name, role, steps in for, model, picture, price (0 = owned)
BENCH = {
    "mf": [
        ("Snapturnip", "A plant you pull up that bites back", "Shroomling, as the thing that surprises a picker", "Lil_Pupinduy Biting plant, 15 clips", "s_357282", 5),
        ("Old Stump", "A stump that stands up when you reach for its cap", "Shroomling or Rattlebox", "N-hance Stump Ent, 10 clips, tested in the forest", "r_nh_stumpent", 0),
        ("Forest Imp", "A lurker that harasses and backs off behind trees", "Bloodfly, if flyers go", "N-hance Forest Imp, 22 clips (not yet read)", "r_nh_forestimp", 0),
        ("Bat swarm", "Night flyers that swoop one at a time", "Sporecarrier", "Lil_Pupinduy Bat, bought anyway for the Deep Forest", "s_376784", 0),
        ("Night Wolf", "Circles in the dark and howls for a second one", "Night Stalker, if spiders go", "Lil_Pupinduy Wolf, 14 clips, 4.8 from 6 ratings", "s_301727", 5),
        ("Moss Giant", "A rock guardian with a mossy back", "Old Cap", "N-hance Giant, tested at 2.2 times size; only two attack clips", "r_nh_giant", 0),
    ],
    "df": [
        ("Feral goblin", "A wilder tribe: fast, bare, with axes", "Brute, or more goblin variety", "Lil_Pupinduy Goblin Warrior, 34 clips", "s_368394", 6),
        ("Kobold pack", "Small stabbers in fours", "Goblin Grunt as the fodder", "Lil_Pupinduy Kobold, 18 clips (N-hance Kobolds are owned, not imported)", "s_325079", 5),
        ("Grave Skeletons", "Sword and bow skeletons at old burial mounds", "A second faction if goblins need relief", "Synty Sidekick skeletons, owned", "r_syn_skeleton1", 0),
        ("Werewolf", "One strong night hunter instead of a pack", "Deep Stalker, if spiders go", "Lil_Pupinduy Werewolf, 16 clips, 4.9 from 8 ratings (N-hance one is owned)", "s_304410", 5),
        ("Forest Drake", "A small flyer that bites", "Lanternfly or Canopy Bats", "N-hance Forest Drake, 6 clips", "r_nh_forestdrake", 0),
        ("Cyclops", "A one-eyed giant", "Troll, if the bought troll disappoints", "N-hance Cyclops, tested at 1.8 times size; no throw clip", "r_nh_cyclops", 0),
        ("Walking Ent", "A slow tree that blocks paths", "Old Stump or the boss", "N-hance Ent, owned (Lil_Pupinduy Ent, $6, has a healing clip)", "r_nh_ent", 0),
    ],
}
# what holds the design up, and what goes first
KEEPERS = [
    ("Hard to cut", "Shroomling (your monster mushroom), Night Stalker (the night), Old Cap or another guardian (your crossing rule), the built goblins, Lookout (camps make no sense without him), Troll (your rule)."),
    ("Safest to cut first", "Goblin Sapper (already on the bench), Brood Mother (already later), Rattlebox, Old Stump, Canopy Bats."),
    ("Cut with care", "Bloodfly and Lanternfly are the only flyers and, with their elites, the only flying shooters you asked for. Spitbloom is the only ranged creature by day in the first forest. Sporecarrier is the only reason not to stand still at night."),
    ("What a cut saves", "A creature that only uses shared pieces saves about 10 to 15 hours. Cutting every flyer saves the flying legs too (20 to 30 hours). Cutting Old Cap saves the most (50 to 80 hours), but your crossing rule needs a guardian."),
]
