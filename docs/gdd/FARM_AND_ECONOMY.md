# Farm & Economy

Current direction for the farm, trading and crafting. [CORE.md](CORE.md) describes the daily loop. Confirmed direction is distinguished below from proposals and open rules; this is a design draft, not implementation status.

## Currency

- **Tokens are the main currency for purchases and upgrades.** Physical products, supplies and materials remain part of the economy.
- **Tokens are not a win condition:** the only win is the boss route ([STORY.md](STORY.md#ending-structure)). The farm earns what the player needs to get there.
- **Late-game Tokens** go to upgrades, rescued robots and home improvements. If that isn't enough to keep Tokens worth earning, add expensive late upgrades.

## Farm and meadow

- The yard contains the player's crops and plants; the animals live in a separate fenced **inner paddock** beside it (protecting the herd behind a second layer from outer-fence breaches; a map change, not built yet). The surrounding meadow is safe during an ordinary day: enemies stay in the outer zone unless they are chasing the player, and a chaser can follow across the bridge. Eclipse days are an exception to the ordinary daytime rhythm. The daily loop intentionally mixes **Home/Prep Days** and **Expedition Days**.
- Animals can stay in the paddock or roam freely in the meadow. Both produce; free-roaming animals produce faster.
- Animals sleep at night and produce nothing while asleep. On quiet nights, animals left outside sleep where they are.
- Before a raid, the player rings a bell and the animals walk home on their own, slowly. Interacting with an animal makes it hurry. Animals left outside during a raid can be stolen by goblins.
- Later, a dog that stays home can help bring the animals home. The player may instead take the dog exploring; exact commands and training progression remain open.

## Animal products

The animals discussed include chickens, cows, sheep and pigs. Their availability and starting roster are not fixed.

| Animal | Product direction | Still open |
| --- | --- | --- |
| Chicken | Eggs as physical drops — fast food staple & cooking ingredient | Rate, stack size and grazing multiplier |
| Cow | Milk as physical drops — solves Thirst + Hunger & dairy cooking | Pickup presentation, rate and grazing multiplier |
| Sheep | Wool as physical drops — bandages/meds & warm bedding (boosts sleep Sanity recovery) | Rate, recipes and grazing multiplier |
| Pig | Truffles (roaming-only) — high-Token luxury & gourmet Sanity food | Rate, pricing and gourmet recipes |

- Products drop as physical pickups near the animal; the player walks over to collect them, including products left out in the meadow.
- **Drops never despawn.** Each animal stops producing while its uncollected drops are at a cap, so products never pile up endlessly. The cap size is open.
- **Collection automation later:** a collector robot gathers drops. The dog's job stays bringing animals home.
- Product timing, feeding requirements, animal growth and breeding have not been designed. Neither petting nor a separate happiness meter is required by the current direction.

## Crops, plants and fishing

- Crops and plants grow inside the fence. Harvests can contribute food or be sold for money.
- Animal products, harvests and boiled/clean water support cooking and brewing (core survival support for Hunger, Thirst, Sanity and healing), or selling. Drinks such as coffee and tea also help stave off late-night Sanity drain. Exact recipes and meal/drink effects are open.
- Fishing provides fish that can be cooked or sold. Night fishing is a quiet-night activity.
- **Monster on the hook (user, 2026-11-24):** fishing sometimes hooks a monster or a boss instead of a fish, and the player must fight it. **Opt-in & telegraphed:** the home pond stays safe by day on normal bait; monsters hook **at night**, in **outer-zone waters**, or when deliberately using **special bait**, with a brief **sparking-bobber tell** letting the player cut the line or fight. Suggestions in [IDEAS.md](IDEAS.md#gacha-and-random-fun-user-2026-11-24).
- Crop selection, growth times, replanting, watering, feed crops and fertilizer are undecided. Adding farming to the core loop does not commit to every farming-simulator subsystem.

## Trading service

- A trading station at home handles selling products and buying supplies, including replacement animals.
- The service is a cute robot (Bolt, [ROBOTS.md](../technicals/ROBOTS.md)); the station layout is open.
- **Sales pay immediately.** The player can use money from today's produce to buy supplies for the same night's defense.
- **Daily stock limit:** every item the robot sells, ammunition included, has a limited stock per day. Ammunition also drops from enemies and is crafted from gunpowder (see [Rescued robots and crafting](#rescued-robots-and-crafting)).
- **Deposits:** items **and Tokens** deposited with the service robots are **100% safe** from death and lost raids; this is the home stash. What the player carries (including equipped guns and carried Tokens) is at risk.
- **Purchase delivery timing: TBD.** Immediate sale payment does not establish instant delivery of purchases or a courier schedule.
- **Upgrades** are the main way the player improves: one upgrade tree bought with Tokens (the skill tree and upgrades are the same thing, user 2026-11-29), owning the player's body, novice-to-survivor techniques, farm/daily-box perks and HUD unlocks (swimming survival, sanity per hour of sleep, better daily boxes…) — never next-tier guns or gear. Upgrade and storage services come from robots found later (below).
- **Robot bets:** Bolt and Pip offer voluntary morning dares/bets tied to the Forecast Board (opt-in stakes, never mandatory).

## Rescued robots and crafting

- **Robots:** the trading robot is home from the start, one more robot is found in the meadow, and the rest are broken robots rescued in the outer zone. Each one brought home opens a station (gunsmith, mechanic, cook, collector…) and late-game chore automation. The roster, where each is found and what each station does are decided later.
  - Ref: Enshrouded — craftspeople rescued from the world unlock crafting at the base; Escape from Duckov — bunker stations built and upgraded
- **Crafting** stays as simple as Escape from Duckov: a workbench with tiers (guns, attachments, backpacks, armor, defenses, ammunition from gunpowder) and a cooking spot for meals and drinks. Few materials and recipes.
- **Region materials & 11-gun ladder:** next-tier guns, attachments, armor and fence tiers come only from outer-zone loot and workbench crafting with region materials, never from raids or pure Token purchases, so exploring stays the way forward.

## Daily box

A small, free daily pick with a gacha feel.

- **The offer:** every morning, three closed boxes wait at the trading robot. Open one and the other two vanish. Unopened boxes stay until the next morning, then get replaced.
- **Picking wisely:** each box shows its category (ammunition, food/healing, materials, Tokens) and a rarity glow, but not what is inside. Normal boxes are always safe (with a tiny flashy jackpot chance). A **Cursed Box** visibly rattles/smokes before you pick it, so taking the gamble is voluntary.
- **Reward for fighting:** a defended raid raises one box's rarity; a won Blood Moon or eclipse guarantees a rare box the next morning. Losing a raid **ransacks the next morning's Daily Box** (no free box tomorrow).
- **Better through upgrades:** picking more than one box, better box quality, rerolls.
- **Fairness:** a rare box at least every few days, so bad luck never lasts long. No streaks, no penalty for a missed day, no real money.
- **Open:** the categories and their contents, rarity tiers, the bad-luck interval, what counts as a defended raid, and how the boxes are presented (the robot's delivery locker is a proposal).
- Ref: Risk of Rain 2 — the multishop offers three terminals, and buying from one closes the others. Hades — exit doors show the type of reward, not the exact reward.

### Presentation proposals — not confirmed rules

- A robot accepts goods through a tray or intake, scans them and shows a sale total; purchases and the daily boxes appear in a cargo compartment or delivery locker.
- A small shelter, crates and work surfaces connect the robots to farm life; new tools and storage make later station improvements visible.

## How the activities connect

The confirmed connection is simple: collect produce, harvests, fish and exploration loot; keep useful goods for food or other uses, or sell them for Tokens; deposit what must be safe; use purchases, upgrades and the daily box to support the next day and its defense.

```text
Animals / crops / fishing / water -> cooking & brewing -> Hunger, Thirst, Sanity, healing & bedding
                                  -> sales -> Tokens -> daily stock (consumables) and player/HUD Upgrade Tree
Exploration -> resources, loot, region materials, rescued robots -> 11-gun ladder, gear, fence tiers, stations & automation
Region bosses -> Boss Ring (rule-bending power + key toward final zone), Tokens and materials
Night defense -> protect animals, player and farm -> enemy loot (ammunition, scrap, Tokens), intact/better daily box
Deposits -> keep both items and Tokens 100% safe from death and raids
```

### Balance proposals — to validate

| Source | Proposed economic role |
| --- | --- |
| Animals | Recurring income; faster meadow production rewards managing their exposure |
| Crops | Harvests that reward planning and supply cooking ingredients |
| Fishing | Active income when the player chooses to spend time earning more |
| Exploration | Resources, equipment and discoveries that make going beyond the river worthwhile |
| Defense | Preserve productive assets; enemy loot and a better daily box |

- Aim for useful progress after reasonable supply, ammunition and repair spending. Ordinary survival should leave room to improve the home.
- Preserve a route to recovery after a bad night. Replacement animals and safe deposits help; other safety nets are proposals.
- Keep raw sales worthwhile. Cooking should offer a reason to keep ingredients without making processing every item compulsory.
- Stable prices, optional product orders and rare exploration materials as upgrade requirements are suggestions, not approved economy rules.
- Make the first bridge repair achievable with resources available before crossing it. Costs and the unlock sequence still need design.

## Decisions still needed

| Area | Open decision |
| --- | --- |
| Trading | Prices, daily stock sizes, purchase delivery timing and transaction rules |
| Daily box | Categories, contents, rarity tiers, bad-luck interval and presentation |
| Animal production | Rates inside and outside the paddock, feed requirements, product packaging and the drop cap |
| Animal safety | Paddock breach pacing, rescuing stolen animals, replacement prices |
| Animal progression | Starting species, truffle pricing, animal acquisition and whether breeding exists |
| Crops | Starter plants, growth, replanting and maintenance |
| Food | Meal and drink recipes, effects (including coffee/tea Sanity help) and whether cooked products can be sold |
| Fishing | Monster hook chance and exact cut-line window |
| Robots and crafting | Rescued-robot roster and where each is found, station functions, crafting tiers and recipes |
| Economy balance | Income, daily costs, recovery and the relationship between Tokens and exploration materials |
| Late-game Tokens | What absorbs Tokens late in the run (upgrades, robots, home), so they keep their value |
