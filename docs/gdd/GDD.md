# Game Design Document — aipocalypse

Release title: **Hasta la Vista, M.A.Y.B.E**; "aipocalypse" is the development codename and namespace ([official/IDENTITY.md](official/IDENTITY.md)). Backup names and naming notes: [ONE_PAGE.md](ONE_PAGE.md).

Design intent, split into topic files. Technical implementation is documented in [ARCHITECTURE.md](../technicals/ARCHITECTURE.md); the development schedule is in [ROADMAP.md](../ROADMAP.md).

Start with [CORE.md](CORE.md). The current loop combines a farm and safe daytime meadow, exploration unlocked by repairing the bridge, and required defense on raid nights against thieves and attackers. Cute robot services provide trading, deposits and a free daily box; more stations come from robots found in the meadow and rescued beyond the river.

A developer burned out by compulsory AI productivity hears emergency sirens, is swallowed by light from his PC and wakes on a farm, unaware it is an AI sandbox. **Tokens** are the universal currency for supplies and upgrades.

There is one way to win: defeat the ultimate AI boss, at the end of an Unleashed Loadout gauntlet in the final zone (post-EA-launch). It offers Ending 1 (reality in 2018 and another chance) or Ending 2 (stay in the home he built). The time-travel mechanism, detailed presentation and replay rules remain open. See [STORY.md](STORY.md) for the premise, reveal order and ending structure.

Beyond the river, open regions ranked by difficulty each have their own terrain, enemy mix and a summonable boss whose first kill grants a **Boss Ring**; a final zone opens once every region boss is beaten. Broken robots rescued out there open stations at home. Nights follow the **3-period Forecast Board** spun each morning (Evening, Midnight, Late night — all empty means a quiet night; waves inside scheduled periods fight until cleared). Enemy types the player provokes (zombies, robots…) hold a grudge and join the raids, and a Threat level that follows the player's results sets how hard they are ([RAIDS.md](RAIDS.md)). Blood Moons occur every 10 days, with an eclipse replacing the Blood Moon every 30 days. Growth uses a strict 4-way split (Token Upgrade Tree for body/techniques/HUD, Rescued Robots for stations/automation, Outer-zone loot/crafting for the 11-gun ladder/gear/fences, Boss Rings for rule-bending powers); perk cards, Luck and the cat are extras for later. See the [major-event calendar](CORE.md#major-event-calendar).

## Reading the draft

- [official/](official/README.md) holds the finalized design: rules the user confirmed as final, with no open items. Everything else in this folder is working draft.
- Current direction records the user's choices. Sections labelled **proposals**, **retained draft** or **open** are not additional confirmed rules.
- [IDEAS.md](IDEAS.md) contains unapproved suggestions, extras for later, parked designs and rejected ideas. Older discussion history is in git.
- A design decision does not mean that the feature is implemented. Follow the roadmap and technical docs for implementation status, and confirm gameplay work against the user's prompt.

## Working on the design (agents)

- **Questions first.** When the user shares ideas, don't jump into designing: ask clarifying questions, validate, and suggest fixes for bottlenecks. Ideas often arrive in parts ("more to come").
- **IDEAS.md first.** New ideas and suggestions go into [IDEAS.md](IDEAS.md). Change the topic files above only when the user says to document an idea there; only the user promotes to `official/`.
- **Tags.** Keep the user's markers. `(???)` means "needs adjusting to fit the game": treat it as an open question and suggest fixes. `[TBD]` topics are postponed: don't push for a decision until the user reopens them. No priority tags (MoSCoW).
- **Options with a recommendation.** Offer choices and say which one you'd pick and why.
- **Reference other games when it adds signal:** game, the mechanic, what worked or didn't, what to borrow or avoid. Verify specifics (numbers, exact mechanics, reception) with a web search instead of memory. One or two lines each; in IDEAS.md inline under the idea as `Ref: <Game> — <mechanic>; <takeaway>`.
- **The player is a learner** (pillar 5): a weak non-expert, not a soldier. Prefer abilities as learned techniques that remove novice penalties (more recoil, jams, slower work) over gear perks; never lock the core verbs (move, shoot, aim, reload). Open: is today's tuning the novice start or the trained end?
- **Grounded tone & no AI flavor in content.** Keep the game mostly grounded survival-cozy throughout, with corporate/AI jokes very restrained; rely on quiet environmental clues (sparks on kills, mossy ruins, friendly robots) and save the overt AI reveal for the late game / final zone. Enemy robots are seen from the Dark Forest on but never explained; what is saved for late is who sends them (user, 2026-12-06). Write dialogue, item names and descriptions as plain survival content; the user decides later how much the AI theme shows. If an idea seems to need it, ask instead of writing it in.
- Keep design docs short and precise.

## Topics

| File | Covers | Status |
| --- | --- | --- |
| [ONE_PAGE.md](ONE_PAGE.md) | The whole game on one page: concept, loop, win/lose, controls, scope, look, audience, done criteria | Summary of CORE; scope and done are proposals |
| [CORE.md](CORE.md) | Pitch, pillars, places, loop, bridge and river, day/night, raid schedule, Blood Moons, eclipses, sleep and sanity, player, HUD earned back through upgrades, companions, failure and endings | Current direction; detailed rules open |
| [STORY.md](STORY.md) | Compulsory AI productivity and siren opening, the boss route out, hidden sandbox training and the 2018/stay endings | Opening and ending structure agreed; detailed staging, time travel and replay rules open |
| [RAIDS.md](RAIDS.md) | Who raids and how hard: enemy types and who can raid, wave power and the Threat level, raids at the farm while the player is away, losing a raid, region bosses in raids, anti-grinding | Agreed 2026-11-07; balance values open |
| [FARM_AND_ECONOMY.md](FARM_AND_ECONOMY.md) | Tokens, roaming animals, physical product drops, crops, food, fishing, robot trading, deposits, daily stock, the daily box, robots and simple crafting | Direction agreed; rates, prices and service rules open |

Further topic files (player, weapons, enemies, night fights, world, UI, art and audio) get added here as each area is designed. Keep unresolved choices explicit rather than filling them with assumed mechanics or balance numbers.
