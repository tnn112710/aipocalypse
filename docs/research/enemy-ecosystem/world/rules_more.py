# World Bestiary: what came from the three research runs of 2026-12-06 (references, store sweep, Unity tests).
import os, re

HERE = os.path.dirname(os.path.abspath(__file__))

REFS_LEAD = ("81 references on how other games build enemies, read at the source on 6 December 2026 unless marked. Each line says what the game does and what this proposal "
             "borrows or avoids. The full notes, with what could not be verified, are in references.md beside this page's sources.")
SECTIONS = {"A": "Enemy roles in shooters", "B": "Creature ecosystems", "C": "Bosses and minibosses", "D": "Reusable enemy AI", "E": "Guides on enemy design"}


def _refs():
    out, cur = [], None
    for line in open(os.path.join(HERE, "references.md"), encoding="utf-8"):
        m = re.match(r"## ([A-E])\. ", line)
        if m:
            cur = (SECTIONS[m.group(1)], [])
            out.append(cur)
            continue
        if line.startswith("## "):
            cur = None
        m = re.match(r"- \*\*\[[A-E]\d+\] (.+?)\*\* — (.*)$", line.strip())
        if not (m and cur):
            continue
        title, body = m.group(1), m.group(2)
        urls = re.findall(r"https?://[^\s;)]+", body)
        body = re.sub(r"\s*\((?:https?://[^)]*)\)\s*$", "", body).replace("`", "")
        cut = re.search(r"\b(Borrow|Avoid)\b[^.]*?:", body)
        what, take = (body[:cut.start()], body[cut.start():]) if cut else (body, "")
        first = re.split(r"(?<=[.!?])\s+(?=[A-Z\"“])", what.strip())
        what = " ".join(first[:2]).strip()
        if len(what) > 300:
            what = first[0].strip()
        cur[1].append((title, (what + " " + take).strip(), urls))
    return out


REFS = _refs()

LIGHT_LEAD = "Not on this page. The test that stands the candidates in the WorldMap forest at noon, dusk and night was stopped at your request before its captures were reviewed. The portraits and pose sheets on each row are offscreen renders of the installed models on a grey background, so they show shape and clips, not how a model sits in the game's light."
LIGHT = []        # (image key in light/, caption)
LIGHT_NOTES = []  # (title, [(bold, text)])

PUBLISHERS = [
    dict(name="Lil_Pupinduy (your first choice)", verdict="The main set: most first picks in every region.", points=[
        ("74 packs, 17 installed", "Sculpted, smooth and stylized, with 2 to 4 skins, effects, and clips other publishers leave out: sleeping, waking, entering, eating, roaring."),
        ("$5 to $6 a creature", "Families in one look: mushrooms, plants, wolf and werewolf, worm and larva, golem in rock, ice and lava."),
        ("Three things to avoid", "Its older cartoon packs (Enemy Goblin, Lizard, Orc, Enemy Creature); its human-shaped bosses (Vampire, Spider Queen, Infernal Demon); a few packs that still need URP materials (Wolf, Griffin, Golem, Ent, Kobold, Spider minion)."),
        ("What it does not sell", "Frogs, scorpions, yetis, birds, crabs, monkeys."),
    ]),
    dict(name="Synty Sidekick", verdict="Goblins and skeletons only, and that is enough.", points=[
        ("Three goblins are built", "Humanoid, so every Synty sword, bow, idle and emote clip fits, and the code exists."),
        ("No creatures", "Sidekick is modular people: goblins, skeletons, zombies, robots, humans. Nothing on four legs or with wings."),
        ("Robots later", "The Sci-fi Robots pack is installed for when you design them."),
    ]),
    dict(name="Desk Dragons", verdict="Three installed kinds that earn their place, and one boss.", points=[
        ("Seven meshes in 27 packs", "Each Type is the same model in another colour. Spiders, swamp monsters and the mosquito are installed."),
        ("Good fighting clips", "Dodge, a two-part special attack, pull and push, a rise out of the ground."),
        ("The Golem ($10) is a boss", "Charge, sweep, earthquake, a looping rain attack and a transformation."),
        ("Unmaintained", "Nothing released or updated since July 2024. The Spiders Bundle is rated 3.3 from 3; the singles are unrated."),
    ]),
    dict(name="N-hance", verdict="The dragons, and a few kinds nobody else has.", points=[
        ("60 clips on each dragon", "The Frost Drake and the whelps are installed."),
        ("Owned creatures are thin", "The 16 in your bundle have one attack clip each: fine as stand-ins, weak as picks."),
        ("$20 to $25 a single", "Four times Lil_Pupinduy's price, so used only where nothing else exists: hydra, scorpion, yeti, crab, monkey."),
    ]),
    dict(name="Blink", verdict="Prey animals, and the last boss.", points=[
        ("Deer, stag and moose for prey", "$14.99 each, 36 to 38 clips, smooth and stylized. They replace the faceted Malbers animals, as you asked. All from 2022, unrated."),
        ("The dragon", "Installed, 50 clips with eleven attacks: the Lava Mountains boss."),
        ("Also there, not placed", "A boss-sized version of each animal; a wolf, boar, bear and spider with eight attacks each; and four orcs ($34.99 as a bundle, rated 5.0 from 3) if you want a second people beside the goblins."),
    ]),
    dict(name="Kinds none of these sell", verdict="Frogs, goats, birds and bees still need a source.", points=[
        ("What I used instead", "A Lil_Pupinduy lizard for the Bog Toad, N-hance's ram for the goats, whelps where birds would go."),
        ("Worth a look in the wider store", "The sweep found frog, wasp, scorpion and yeti packs under $15 from publishers I have not checked for look or clips. I have not picked from them."),
    ]),
]
BUY_NOTE = ("Every pick has its own attack, hit and death clips, shows no AI-made notice on its store page, and is under your limits ($30 a pack, $50 a small bundle). "
            "Prices were read on 6 December 2026. Only the first block is needed now; the rest is here to show what the whole map costs.")
RULED_OUT = [
    ("Lil_Pupinduy Vampire Boss and Spider Queen", "Installed, with the best boss clips of the set, but a human face and body and a woman's upper body. Offered as a question, not picked."),
    ("Lil_Pupinduy Enemy Goblin, Lizard Warrior, Orc, Enemy Creature", "Its older cartoon look: too toon next to the wolf, boar and werewolf."),
    ("Feyloom and Downrain DC", "Skipped, as you asked."),
    ("N-hance owned creatures as first picks", "One attack clip each, so they stay backups; the dragons are the exception."),
    ("N-hance Kobolds Pack", "Owned, but rated 3.7 from 3, under your limit of 4."),
    ("Malbers Poly Art animals", "Excluded, as you asked: faceted next to everything else."),
    ("Magic Pig low poly, Synty POLYGON, Meshtint, ppplux8, GrigoriyArx", "Ruled out earlier: too low poly, too toon, or no animations."),
]

# creature row -> pose sheet rendered from the installed model (captions in sheets.json)
SHEETS = {"mf_boar": "sheet_lil_boar", "mf_shroom": "sheet_lil_mushroom", "mf_spit": "sheet_lil_plantboss", "mf_bat": "sheet_lil_bat", "mf_wolf": "sheet_lil_wolf",
          "mf_boss": "sheet_lil_giantmush", "df_spider": "sheet_dd_spider1", "df_boss": "sheet_lil_werewolf", "sw_bog": "sheet_dd_swamp1", "sw_fly": "sheet_dd_mosquito1",
          "hl_bear": "sheet_lil_bear", "hl_eye": "sheet_lil_hellwatcher", "jg_saber": "sheet_lil_sabertooth", "jg_spit": "sheet_lil_plant", "jg_boss": "sheet_lil_plantroot"}
