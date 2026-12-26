# Rim Rogue

A RimWorld 1.7 mod about one colonist living successive lives on different planets. The repository includes the compiled assembly.

Disclaimer: Yes this is AI coded by Astra 6.2 and 6.3

## Install

1. Enable [Harmony for RimWorld](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) before Core.
2. Replace the previous Rim Rogue folder with this repository folder under RimWorld's Mods directory. Keep only one copy. The path should end in `Mods/RogueRim-main/About/About.xml` when using the GitHub ZIP.
3. Enable **Rim Rogue** after Core and your expansions. Start a new colony with the **Rim Rogue** scenario. The first life is a solo naked start. All Rim Rogue candidates and rerolls start without traits or passions. You choose upgrades in the opening shop.
4. Open the **Rim Rogue** tab on the bottom bar. **Options → Mod settings → Rim Rogue** controls item, trait, gene and scenario exclusions, Anomaly prices and exclusions, and starting mechanoid prices.

Every Rim Rogue tab has a celestial banner, including the subtabs under Items, Quests and Legacy. Overview keeps the blue planet, Traits keeps the purple planet and Prestige keeps the golden eclipse. Xenogenes and Endogenes share the Biotech helix, which gains an archotech core when you unlock archogenes. The ideology controls, Anomaly event filter and official expansion scenarios also show their [DLC artwork](Textures/RimRogue/ExpansionSkies.png).

## Lives and points

Your first life starts with **0 MP**. Earn **permanent MP** from Rogue Trials, Colony Legacy, story quests, Corruption Contracts and supported Vanilla Quests Expanded campaigns. It carries across lives until prestige. **Each prestige leaves you with 500 MP** before reservations. Drawbacks grant **temporary MP** only while selected and contribute nothing to prestige.

Each life starts with **RP equal to available MP** after reservations. With no drawbacks selected, you begin your first life with **0 RP**. Daily RP recovery starts at **1% of available MP** and increases permanently with prestige. You recover RP after each full day. Fractional points carry over. At the starting rate, 150 available MP restores 3 RP every two days. Recovery stops at full RP and unspent RP expires at reincarnation.

Hover over the **RP / MP** balance to see permanent MP, temporary drawback MP, reservations, the scenario deposit and your RP limit. During a life it also shows daily recovery and the time until your next RP when you are below the limit.

The first life opens with a guide to survival, rebirth and point limits. At the start and between lives, choose passions, traits and permanent genes. A minor passion reserves 25 MP. A major passion reserves 100 MP total, so upgrading a purchased minor passion costs 75 more MP. Trait prices use rarity, degree and strength. Drawbacks grant temporary MP that must be available to give back when refunded. The initial trait limit follows the game's generation range. The first victory in each required story ending adds one permanent trait slot and one permanent quest slot. With all expansions enabled, you can earn five extra slots. Repeat victories keep paying permanent MP and advancing their own rewards. Trait slots cannot be purchased. Mods that replace trait generation independently may use different limits.

With Biotech, endogenes cost **200 MP per complexity plus 500 MP per archite**. Xenogenes start at **200 RP per complexity** with a 100 RP minimum. Each purchase multiplies the complexity price by 1.2 for this life. Round up, then add **250 RP per archite**. Archogenes unlock through Archonexus, or through the ship ending when Ideology is disabled.

In **Xenogenes** or **Endogenes**, click **+** beside each gene, then open **Gene lists** to name and save your selection. **Use owned** selects your current xenogenes or reserved endogenes. Both shops share saved lists across lives. Click a saved name to load it, then review the cost and metabolic efficiency before confirming. Owned genes are skipped. Prerequisites on the list are bought first. You can remove unavailable genes from the selection without changing the saved list. Saving under an existing name asks before overwriting it.

Both gene shops lock purchases at **−5 metabolic efficiency** or lower. A purchase can take you to −5, but cannot take you below it. Refund a purchased endogene that lowers efficiency or complete Archonexus to regain room. Between lives, the shop counts the genes the protagonist will carry into the next life.

Your protagonist keeps their skills, passions, selected traits, endogenes, Anomaly abilities and void touched status. Each new world generates a fresh pawn at the original age. Possessions outside the vault, relationships, health conditions, titles, xenogenes, temporary psylink levels and temporary psycasts stay behind. Scenarios still supply gear, forced health conditions and required implants such as the Mechanitor's mechlink. The returning protagonist skips random starting injuries, addictions and optional implants. Companions follow normal scenario generation. History records the previous planet, time, outcome and actual points gained. For saves created before age tracking, the first load supplies the age baseline.

**Event traits last one life.** A trait granted to the protagonist by a mod event stays active through saves and reloads during that life. It grants no temporary or permanent MP, uses no permanent trait slot and disappears on death or forced reincarnation. Only drawbacks selected in Rim Rogue grant temporary MP. This also applies when a mod grants a vanilla trait.

Rim Rogue tracks starting traits, Biotech growth moments, inherited endogenes and MP or Shard selections separately. Other traits added directly during play are treated as temporary because RimWorld does not record which event added them. Earlier saves have no record of starting or growth traits, so those untracked traits may also disappear on the next rebirth. Companion traits are unchanged.

From life 2 onward, the protagonist skips random starting health conditions such as addictions, tolerance, scars and disease. Companions still roll their own health conditions. Scenario effects and inherited upgrades still apply.

Every reincarnation fills the protagonist’s visible needs once, including mood, food and rest. Companions keep their usual starting needs. Loading a save does not refill them.

The protagonist keeps work priorities, self-tend and hostility response across lives. RimWorld’s manual priorities checkbox applies to the whole colony. Each companion keeps their own assignments. Switching to checkbox mode preserves the underlying numbers for when you turn manual priorities back on. Work the new pawn cannot perform stays disabled.

**Scenario pricing.** Between lives, keep the free **Solo start** or preview a scenario and its price breakdown. Solo start already gives you the naked, lone-survivor start, so Rim Rogue hides Naked Brutality in its picker and settings. The vanilla new-game menu is unchanged. A scenario temporarily reserves MP for one life. Switching choices releases the previous reservation, and the full reservation returns when the life ends.

| Starting advantage or drawback | Effect on the temporary MP reservation |
| --- | --- |
| Starting pawns | The protagonist is free. Each extra starting pawn adds 100 MP. Candidates left behind cost nothing. |
| Silver and supplies | Add starting and scattered silver to the market value of defined goods, fixed animals and mechs. Use the specified material and quality. Divide the total by 10 and round up. |
| Faction technology | Each tech level above Solo adds 50 MP. Each level below Solo subtracts 50 MP. |
| Starting research | Compare the total research points with Solo. Each 25 points above or below Solo adds or subtracts 1 MP, rounded to the nearest whole MP. Faction projects, scenario grants and prerequisites count once each. |
| Scenario modifiers | Benefits increase the reservation and drawbacks reduce it. For example, a starting gravship adds 250 MP and pursuing mechanoids subtract 150 MP. Required implants use their market value divided by 10. |

The minimum price is **0 MP**. Modifiers include forced health conditions, companion traits and needs, common stat changes, building restrictions, recognized incidents and game conditions. Pawn effects scale with their chance and the number of affected starters. For example, Crashlanded with three pawns, 800 silver and 8,561.4 silver worth of supplies costs **1,128 MP** after adding 200 MP for companions and deducting 9 MP for possible cryptosleep sickness.

Modded scenarios using standard scenario parts follow the same rules. Random pets, effects with unclear benefits and custom scripts have no fixed price. Scenarios that require custom setup pages may need separate compatibility work.

**Starting structures.** On reincarnation, scenarios with a required landing site take priority over your biome selection. Vanilla Expanded Framework scenarios such as Cargo Cult use the framework's own starting structure selection. Vanilla Gravship Expanded uses the first compatible layout from its ship picker when the scenario has no ship selected.

**Peak skill levels.** Rim Rogue remembers the highest base level your protagonist has reached in each skill. A skill that falls from 16 to 13 still plays at 13 for the rest of the life unless you train it again. On reincarnation it returns to 16 with zero progress toward 17. If you finish at your peak, you keep your current progress toward the next level. Gene aptitude bonuses do not raise the recorded peak.

Peaks survive saving, forced reincarnation and prestige. **Mortal Beginnings** still starts you at zero for one life. You can set new records during that challenge. Companions are unaffected. For existing saves, tracking begins with the skill levels available when the save loads.

**Overview** and the **Passions** picker use RimWorld’s skill order, including the display positions set by mods. Read down the left column of Overview, then the right. The order stays the same as skills level up. Between lives, **Passions** shows the inherited peak beside each skill, before temporary modifiers. Gold ticks on the Overview bars mark peak base levels. Hover over a skill for its current level, base level, aptitude, peak and XP. Above 20 the bar stays full and the tooltip gives exact numbers.

Tabs remember searches, filters, sort order and scroll positions as you switch. Items keeps separate views for All, Favorites and Recent. In-life shop views last until you reload a save or start a new life. Setup tabs remember their own positions while the between-lives window is open.

To end a run early, open **Rim Rogue → Overview → Force reincarnate**. Confirming ends the current life and opens the usual between-lives menu. Change your traits, passions or other choices, then select **Begin life** when ready. Normal inheritance and vault storage apply. Unfinished trials expire without rewards. Cancel the confirmation to continue the current life unchanged.

If the vault has space and is accessible, the confirmation flags equipped or carried stacks worth at least 500 silver, unique weapons and masterwork or legendary gear. **Review vault** returns to the Vault tab with the life still running. You choose what to store.

With the optional [[NL] Facial Animation - WIP](https://steamcommunity.com/sharedfiles/filedetails/?id=1635901197) mod, the protagonist keeps their current head shape, eyes, eyelids, eyebrows, mouth, skin details and colors across death and forced reincarnation. Each eye can keep a different color. Keep any face packs you used enabled so their features remain available.

The game saves a checkpoint before replacing the world. Load it to retry selection or generation. By default, each reincarnation creates a separate checkpoint.

To save disk space, enable **Options → Mod settings → Rim Rogue → Overwrite reincarnation saves**. The next reincarnation creates a **Rim Rogue - Reincarnation** checkpoint for that playthrough. Each later reincarnation replaces it, including forced reincarnations. Other playthroughs have their own checkpoints. Existing numbered saves, manual saves and autosaves stay untouched. Turn the setting off to resume separate saves. RimWorld may keep its usual backup in commitment mode.

### Colony Legacy

Open **History** to see the permanent MP you would earn by ending this life, who qualifies next and how each companion contributes. **Force reincarnate** shows the estimate again before you confirm, along with unfinished trials, contracts and vault usage. Reincarnation pays Legacy once. Expand a past life in History to read its memorial, including companions who died or left. Only the protagonist returns.

A free companion must still be alive and in the colony after at least **60 continuous days** of membership. Each milestone pays once per eligible companion per life unless the table specifies otherwise. These are base permanent MP amounts before earnings bonuses.

| Milestone | Permanent MP |
| --- | ---: |
| Remain a member for 60 days | 15 |
| Remain a member for three years | 30 more |
| Reach level 20 in a skill | 25 |
| Have mutual opinion of at least +75 with the protagonist | 30 |
| Be married to another eligible companion | 25 per couple |
| Raise a biological child to adulthood | 50 per qualifying parent |
| Be born and raised to adulthood in the colony | 100 per qualifying child |
| Become a mechanitor | 25 |
| Reach psylink level 6 | 50 |
| Rescue the downed protagonist | 15 |
| Reach 50 hostile kills | 25 |

If eligible companions average **above 80% mood over the last ten days**, the colony earns another **100 permanent MP**. The calculation uses hourly samples and requires a full ten days of readings.

Solo and group runs can both earn **100 permanent MP** for finishing with 60 consecutive days without a companion death and **250 permanent MP** for surviving at least five years. The protagonist’s death ends the evaluation without counting as a casualty.

## Quests and purchases

Clicking **Quests** always opens **Rogue Trials** first. Select **Story quests** beside it to see the endings and supported campaigns. Ordinary RimWorld quests still offer their normal rewards and grant no Rim Rogue points.

- Filter items and genes by category, source mod or expansion, and affordability. Gene shops also filter by complexity. Both exclude Starjack astrogenes and the randomizer that creates them. Other Starjack genes remain available. Skin tones have color previews.
- Star items to find them under **Favorites**, check **Recent** for past purchases or sort by base RP price. Material and quality affect the final price.
- Hold **Ctrl** and click **Add to cart** or a cart row’s **+** to add **10** items. Hold **Shift** for **100**, or **Ctrl + Shift** for **1,000**. These shortcuts follow RimWorld’s increment keybindings and leave your typed quantity unchanged. A regular click uses the entered quantity on **Add to cart** or adds one on **+**.
- Use **Add max** to spend the remaining cart budget on an item, or edit quantities in the cart. The cart survives closing the menu and reloading a save. A new life clears the cart.
- **Shopping lists** lets you save named carts with materials, quality and quantities. Select **Overwrite** next to a saved list to replace it with your current cart. You can review the replacement before confirming. Your cart stays intact. Loading a list adds it to the current cart at current prices. If anything is unavailable or the combined cost exceeds your RP, the cart stays unchanged. Favorites, recent purchases and lists carry between lives.
- Select an item and click **View information** beside its name to open RimWorld’s info card. The card uses the selected material and shows base stats. Quality affects the shop estimate.
- Items cost 1 RP per 10 silver, rounded up for the cart. Repeated additions of the same item, material and quality share a row. Gene banks, xenogerms, psycast trainers, skilltrainers, the psylink neuroformer and unique weapons are excluded by default. Uncheck individual items in mod settings to make them available.
- On the world map, cart purchases go directly into the protagonist’s own caravan inventory, even if another caravan is selected. If the protagonist is outside a player-controlled caravan, return to their local map for normal delivery.
- **Buy & install one** purchases a single compatible artificial part or implant for the protagonist, separately from the cart. The price is the single-item RP cost plus 20%, rounded up. Choose a location if prompted and confirm the purchase. Normal cart purchases still deliver the item without installing it.
- Weather and random quests cost 50 RP, caravans 100, orbital traders 200 and psychic pulses 250. **Events → Random events** offers a positive event for 200 RP or a negative event for 100 RP. Only a successful event costs RP.
- Story quests pay permanent MP on each new completion. Void Awakening and Mechhive each award **500 permanent MP** and let you keep playing. Void Awakening also awards 1 Shard and unlocks the Anomaly shop. Ship Launch and Royal Ascent each award 1,000 permanent MP. Archonexus awards 2,000 permanent MP. Those three endings start rebirth.
- The **Anomaly** tab appears between lives after your first Void Awakening or combined Void Universe finale. It stays unlocked through prestige, even if you spend every Shard. The shop includes creepjoiner powers from other mods. Anomaly traits never use regular trait slots. Refunding a Shard purchase returns its Shards without changing MP or RP. By default, Disturbing and Void Fascination grant MP while selected.
- Each Mechhive victory, including the combined Void Universe ending, grants **1 NanoMachine Point** and **+1 permanent bandwidth**. With Biotech, spend points on [starting mechanoids](#starting-mechanoids) between lives.
- The **Psycasts** tab appears after your first Royal Ascent and stays unlocked across lives and prestiges. Either Expanded branch counts. Temporary psylink upgrades cost 500 RP per level. Vanilla psycasts cost 200 RP per level of the ability. RP purchases last for the current life. With Vanilla Psycasts Expanded, the configured level limit applies and individual psycasts are unavailable for purchase.
- **Psycasts → Erase Heat** clears all of the protagonist’s neural heat for 1 RP per heat, rounded to the nearest whole RP with halves rounded up. You need enough RP for the full cost. This also works with Vanilla Psycasts Expanded.

### Events

Open **Events** on the protagonist’s map. Search across categories by name, faction or effect. Star an event to pin it at the top and keep it in **Favorites** between lives. Combine **Affordable** with **Available** to show events you can start now. Hover over an icon’s row for the full description, requirements and cooldown. **Review** opens a confirmation before a dangerous event starts.

Each event has its own icon. **Trading caravan** shows one row for all factions. Choose a faction in the upper dropdown, then choose one of its trader types below. **Orbital trader**, **Change weather**, **Targeted Provocation**, **Psychic soothe** and **Psychic drone** each have a single variation picker. Changing a selection is free. **Call** or a confirmed **Review** starts the selected event.

Search and filters narrow the choices inside each row. A star saves the exact variation, including the caravan’s faction and trader type. If only one choice matches, it appears as a label. Clear the filters to see all choices again.

RP is deducted only when an event starts. Cooldowns use in-game days and reset with each life. All variants of Targeted Provocation share one cooldown. Purchased events give no direct MP. Purchased raids never replace required trial waves. The usual restrictions on Rogue purchases still apply.

| Event | RP | Cooldown | Effect |
| --- | ---: | ---: | --- |
| Distress Signal | 100 | 5 days | A wounded stranger crashes nearby in a transport pod. |
| Wanderer | 300 | 10 days | A wanderer requests permission to join. |
| Wandering Specialist | 500 | 15 days | An adult with a usable skill at level 13 or higher asks to join. |
| Family Reunion | 300 | 10 days | An available living relative or spouse of a colonist on the map asks to join. Hostile, occupied and faction leader pawns are excluded. |
| Mercenary Company | 300 | 10 days | Fighters from a non-hostile faction defend this map for three days, then leave. Their strength budget is 65% of the map’s current storyteller threat points, with a minimum of 350 and no upper cap from Rim Rogue. |
| Animal Migration | 75 | 5 days | A herd crosses the map when the biome and route permit it. |
| Farm Animals | 150 | 5 days | Domesticated animals join the colony. |
| Meteorite | 150 | 5 days | A meteorite lands with a random mineral deposit. |
| Precious Meteorite | 400 | 15 days | A meteorite brings gold, jade, silver, uranium or plasteel. |
| Ambrosia Bloom | 100 | 5 days | Ambrosia sprouts on suitable ground during growing season. |
| Resource Pod Crash | 150 | 5 days | Supply pods bring random goods. |
| Provocation | 50 | 5 days | Trigger a raid at the storyteller’s current strength. |
| Targeted Provocation | 150 | 5 days | Choose an eligible hostile faction to raid you. |
| Manhunter Pack | 75 | 5 days | Maddened animals hunt people on the map. |
| Infestation | 100 | 5 days | Insects emerge at a suitable site, possibly inside your base. |
| Mechanoid Cluster | 150 | 5 days | A mechanoid cluster lands nearby. Requires Royalty. |
| Allied Reinforcements | 350 | 10 days | Request military aid during an attack. Requires an eligible ally. |
| Stranger in the Night | 400 | 15 days | A creepjoiner arrives with the usual hidden risks. Requires Anomaly. |
| Void Provocation | 100 | 5 days | Trigger a random eligible major Anomaly threat. Requires Anomaly. |
| Pandora’s Box | 100 | 15 days | Start two positive and two negative events. If an earlier event blocks a later draw, the remaining draws retry hourly at home during this life at no extra cost. |

The shop uses RimWorld’s incident and quest systems. Compatible modded factions, traders, wildlife and incidents can appear through the same rules. Random events use loaded incident categories and letter types. Void Provocation checks for major incidents flagged as Anomaly threats. Availability can vary with the storyteller, map, biome, threat points and installed mods.

### Optional event packs

Enable [Vanilla Events Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=1938420742) with Vanilla Expanded Framework, [Leo - Events](https://steamcommunity.com/sharedfiles/filedetails/?id=3730168769), or both. In **Events**, select the mod in the category dropdown or search by event name or effect. The shop uses each mod’s own incident worker. A mod’s settings, expansions, starting day, storyteller and map can limit availability.

**Benefits** and **threats** can also appear in their respective random draws. **Mixed** events require review and are available by direct selection only. The selection excludes world events, quest stages and incidents that need a prior trigger. Purchases spend RP and award no permanent MP. To earn permanent MP from these events, accept one of the optional [calamity trials](#calamity-trials).

#### Vanilla Events Expanded

| Event | RP | Cooldown | Outcome |
| --- | ---: | ---: | --- |
| Crop sprout | 100 | 5 days | Benefit — A patch of wild crops sprouts on suitable soil. |
| Animal pod crash | 75 | 5 days | Benefit — A wounded animal crashes nearby. Treat it before it dies. |
| Cargo pods (apparel) | 125 | 5 days | Benefit — Recover random worn clothing from a cargo pod. |
| Cargo pods (weapon) | 225 | 10 days | Benefit — A cargo pod delivers random weapons in varying condition. |
| Caravan animals wander in | 350 | 15 days | Benefit — Pack animals join the colony carrying goods from a lost caravan. |
| Battle animals wander in | 275 | 10 days | Benefit — A group of combat animals joins. You must keep them fed. |
| Wild men wander in | 175 | 10 days | Mixed — Several wild people enter the map. Taming them takes work. |
| Hunting party | 75 | 5 days | Mixed — Visitors hunt local wildlife. They may take game you need. |
| Meteorite shower | 325 | 15 days | Mixed — Several meteorites strike nearby. Impacts can kill pawns and damage buildings. |
| Shuttle crash | 275 | 10 days | Mixed — A shuttle crashes with survivors, salvage and flammable fuel. Expect injuries and impact damage. |
| Orbital ship crash | 300 | 15 days | Mixed — Wreckage from an orbital battle falls across the map. Watch for explosions and salvage. |
| Psychic stimulation | 200 | 7 days | Benefit — A psychic wave fills recreation for one age group. |
| Psychic overdrive | 300 | 10 days | Benefit — A psychic wave boosts work speed for one gender. |
| Psychic hum | 75 | 5 days | Threat — A disturbing hum affects half the free colonists on this map. |
| Manhunter animal | 40 | 5 days | Threat — A single manhunting animal enters the map. |
| Earthquake | 75 | 10 days | Threat — An earthquake of unpredictable strength can damage your settlement. |
| Drought | 75 | 10 days | Threat — Rain stops, outdoor crops struggle and fires spread faster. |

#### Leo - Events

| Event | RP | Cooldown | Outcome |
| --- | ---: | ---: | --- |
| Gift | 150 | 10 days | Benefit — A friendly faction sends supplies as a gift. |
| Silver shower | 8+ | 10 days | Benefit — A shattered pod scatters silver across the map. The amount scales with threat points. |
| Mass inspiration | 400 | 15 days | Benefit — Several eligible colonists receive inspirations at once. |
| Nutrient rain | 200 | 10 days | Benefit — A brief rain immediately advances plant growth across the map. |
| Vegetative spurt | 250 | 10 days | Benefit — Plants grow faster for the duration of the spurt. |
| Research breakthrough | 325 | 15 days | Benefit — Advance a current research project by 10–20%. |
| Sudden epiphany | 225 | 10 days | Benefit — A colonist gains a level in a randomly chosen eligible skill. |
| Anima bloom | 300 | 15 days | Benefit — New anima grass sprouts around an existing anima tree. |
| Gauranlen bloom | 225 | 15 days | Benefit — Gauranlen connections stop decaying and pruning speeds up. |
| Psychic calm | 200 | 7 days | Benefit — Reduce social fights and prisoner unrest temporarily. |
| Mechanoid throttling | 250 | 10 days | Mixed — Slow nearby mechanoids and weaken their aim and fire rate, including friendly mechs. |
| Psychic echo | 100 | 7 days | Mixed — Double the effect of both good and bad mood thoughts. |
| Predator pass | 75 | 5 days | Mixed — A group of hungry predators passes through your territory. |
| Washed-up flotsam | 150 | 10 days | Mixed — River debris brings supplies, remains and possible survivors. |
| Ship crash | 225 | 15 days | Mixed — Orbital wreckage and an escape pod strike the map. Be ready for a threat. |
| Rat infestation | 50 | 5 days | Threat — Rats swarm your stored food. |
| Psychic aggression | 50 | 5 days | Threat — Inflame social conflict and prisoner resistance. |
| Dry spell | 50 | 10 days | Threat — Clear skies persist and plants grow more slowly. |
| Dimensional jitter | 75 | 10 days | Threat — Pawns can teleport short distances without warning. |
| Ember fallout | 75 | 10 days | Threat — Falling embers burn exposed pawns and can ignite unroofed crops, items and structures. |

Silver Shower costs 8 RP or the current storyteller threat points divided by 50, rounded to the nearest RP, whichever is higher. That gives you a 20% discount from the usual silver price for collecting the scattered drops.

### Vanilla Quests Expanded

Each enabled campaign pays **250 permanent MP** in stages before the usual prestige bonus. Open **Quests → Story quests** and hover over a campaign for its breakdown. Progress is saved for this life. Each new life starts fresh and keeps the permanent MP already earned. The campaigns are optional and grant no RP, slots or prestige credit. Finishing one continues the current life.

| Campaign | Main-story stages and base permanent MP | Total |
| --- | --- | ---: |
| The Generator | ARC prototype +25 · Abandoned ARC +50 · Ancient ARC +75 · Inventor’s shelter +100 | 250 |
| Cryptoforge | Scanning for the Cryptoforge +25 · Cryptoforge stern +50 · Cryptoforge bow +50 · Legendary cryptoforge +125 | 250 |
| Operation Deadlife | First ancient silo +25 · Second ancient silo +50 · Third ancient silo +75 · Ancient ICBM launch site +100 | 250 |
| Ancients | Supersoldier lab +15 · Intercepted supersoldier vault +30 · Infested supersoldier lab +45 · Reconnaissance request +60 · Final assignment +100 | 250 |
| Drone Factory | Drone scrapyard +50 · Drone emergence +75 · The drone factory +125 | 250 |

The Cryptoforge stern and bow pay equally in either order. Deadlife pays for the first three distinct successful silo quests. Drone Factory pays for the first scrapyard clear. Later repeats, failed or expired attempts, the Generator’s follow-up ARC sites and the Ancient Research Vault side quest grant no permanent MP.

## Rogue Trials

Browse **128 standard trials** and up to **4 optional calamity trials** from [event packs](#optional-event-packs).

[Trial rarity](#trial-rarity) · [Wealth scaling](#wealth-scaling) · [Task targets](#task-targets-by-wealth) · [Combat](#combat-trials) · [Production](#production-trials) · [Colony](#colony-trials) · [Restriction](#restriction-trials) · [Calamity](#calamity-trials) · [Ordeals](#ordeals) · [Community](#community-trials) · [Exploration](#exploration-trials) · [DLC](#dlc-trials)

- **Offers** — Each new life and every **5-day refresh** gives you up to **5 offers plus 1 per extra quest slot**. Three slots give 5 offers, four give 6, and eight give 10. Earning a slot mid-life adds one eligible offer without rerolling your existing choices or changing the refresh date. The board aims for one combat trial, one production or research trial, one colony trial and one restriction. Other eligible trials fill the remaining spots. Accept trials at home. Active trials keep their progress, timers and restrictions across refreshes.
- **Slots** — Start with **3 quest slots**. The first win for each distinct required ending adds one permanent slot, up to eight with all five endings. Empire and Deserters share the Royal Ascent slot. Optional mod endings grant no slots.
- **Availability** — Offers check relevant research, skills, buildings, map conditions and enabled expansions. Hover over a disabled action for its reason. Trials that enforce the same restriction cannot run together.
- **Tracking** — Use **Pin to map** to follow an accepted trial while playing. Trial cards show remaining objectives and, for scheduled attacks, wave timing and strength. You get a reminder with one day left. The game warns about actions such as trading during Isolationism or ordering work that risks a restriction.
- **Miracles** — Divine Intervention warns which active combat trials you will forfeit by dismissing their attackers. Absolute Loyalty recruits and Divine Revelation conversions do not advance the matching trial objectives. Crops grown with Bountiful Harvest still count when harvested.
- **Rewards** — The tables list **base permanent MP** at starting wealth. The offer shows the current payout including wealth, quality and prestige. The game rounds to the nearest whole MP, with halves rounded up. [Prestige Challenges](#prestige-challenges) apply to that payout. Your RP balance has no effect. Completed trials have a 30-day cooldown.
- **Progress** — Saving and loading preserves progress within the same life. Lowering the threat scale fails active trials. Failing or abandoning a trial pays nothing. Each trial’s reward is independent of previous wins or losses.
- **Time and risk** — Long commitments, dangerous conditions and multiple raids pay more permanent MP. The Shepherd starts at **150 permanent MP** for 60 days. At an 80% wealth bonus it pays **270 permanent MP** for 79 days. You can finish a task early, so a long deadline alone carries less weight than a mandatory survival period.
- **Reincarnation** — Death and forced reincarnation end all unfinished trials without rewards. Each new life starts with fresh offers and empty quest slots. Progress, timers, restrictions and cooldowns from the previous life expire. Permanent MP already earned and unlocked quest slots carry over.

The **time limit** starts at acceptance. Only new progress counts. When an objective calls for consecutive days, finish that stretch within the time limit. For example, at its starting difficulty A Place Called Home gives you 35 days to maintain high mood for 5 days in a row.

### Gravship travel with Odyssey

Active trials keep their progress, pins, deadlines, difficulty and permanent MP rewards when the protagonist moves by gravship. If the ship leaves an anchored settlement without the protagonist, that settlement keeps its local trials.

- **Raids** — Defeat the current attackers before lifting off. Leaving an active trial attack forfeits that trial. You can fly between waves. The next attack follows the original schedule and point budget at the new home. A wave due in flight waits for landing, provided the trial has time left.
- **Calamities** — Trial conditions follow the ship for the remaining time. Unrelated conditions stay on their original maps. Ending a trial condition early still fails the trial.
- **Travel time** — The deadline keeps running. Time aboard the ship neither breaks nor advances a consecutive mood or population goal. Passenger lists are checked again after landing.
- **Prosperity** — Wealth is measured across all home maps. Moving the same cargo between homes does not count as growth.
- **Sky Nomad** counts each distinct landing biome once. **The Great Migration** still requires abandoning the original settlement and establishing a new home at least 100 tiles away. **Wanderlust** counts caravan travel only.

### Trial rarity

Rarity tells you how often to expect a trial and how much of your colony’s attention it demands. Hover over a card for the impact and over the payout for the calculation.

| Tier | What to expect | Example | Base permanent MP | Offer weight |
| --- | --- | --- | ---: | ---: |
| Common | A side task that fits into daily work | Stockpiler | 5–10 | 40 |
| Uncommon | A small commitment that needs some attention | Blood Tribute | 12–24 | 30 |
| Rare | A plan, specialist, facility or research unlock | Factory Order | 25–49 | 17 |
| Epic | A demanding project or battle | Ghost Division | 50–90 | 8 |
| Legendary | A crisis or undertaking that tests the whole colony | The Gauntlet | 100–200 | 4 |
| Mythical | A commitment that can change the course of the entire life | The Great Migration | 225–350 | 1 |

The weights apply to eligible tiers in each draw at full colony development. Category slots, eligibility, preference for fresh offers and colony development all affect the odds. Developing colonies see fewer high-tier offers. Within the chosen tier, each remaining candidate has an equal chance.

**The requirement determines the tier.** For example, Scholarly Pursuits starts at Common for 250 research and moves to Uncommon at 1,000, Rare at 4,000 and Epic at 8,000. Paradise rises to Rare at 75% mood and Epic at 85%. A Legendary-quality item is an Epic workshop project. Legendary trials strain the colony across multiple fronts, and Mythical trials can force a change of plans, such as giving up your settlement or remaining alone for a year.

The tier sets a minimum base reward before wealth, prestige and challenge bonuses. The catalog below lists each trial’s starting tier and reward. As the board scales, accepting an offer locks in the tier, requirements and wealth bonus for that attempt.

### Wealth scaling

All trials use RimWorld’s storyteller wealth curve. **Offers adjust as your colony grows. Accepting a trial locks in its objective, deadline, raid budget and wealth bonus.** Later gains and losses leave accepted trials unchanged.

Rim Rogue combines the storyteller wealth of all player homes. Under normal settings, items and pawns count at full value and buildings count at half value. With wealth-independent progress mode enabled, RimWorld supplies a time-based estimate instead.

The game’s curve converts this total into wealth points. In vanilla RimWorld 1.7, those points start rising above 14,000 silver and reach 4,200 at 1,000,000 silver. Rim Rogue uses the following formulas, with `p` limited to the range 0–1.

- `p = wealth points / 4,200`
- **Permanent MP** multiplier before prestige = `1 + 1.5 × √p` (up to 2.5×).
- **Large orders** such as research and crops = `minimum + (maximum − minimum) × p^1.25`. The exponent keeps early workloads manageable.
- **Smaller orders and consecutive days** = `minimum + (maximum − minimum) × p`. Longer consecutive goals add the same number of days to the deadline.
- **Survival** times grow by up to 60% in proportion to `√p`. Utopia uses the consecutive-day formula for its duration. **Deadline** trials shorten their time limit by up to 30% in proportion to `√p`.
- **The Great Migration** multiplies its wealth target by the permanent MP multiplier.

### Task targets by wealth

The first board of each life reserves a practical offer from Stockpiler, Arms Dealer and Scholarly Pursuits when eligible. All three start at 15 days. Arms Dealer allows more time at higher grades.

These examples show how the formula works between the starting and maximum values. The game rounds goals, quality requirements, days and permanent MP to playable values.

| Storyteller wealth | Wealth bonus | Stockpiler crops | Scholarly Pursuits research | Scholarly Pursuits permanent MP before prestige |
| ---: | ---: | ---: | ---: | ---: |
| 10,000 | +0% | 100 | 250 | 10 |
| 20,000 | +14.1% | 113 | 277 | 11 |
| 30,000 | +23.1% | 146 | 341 | 12 |
| 50,000 | +34.6% | 225 | 500 | 14 |
| 70,000 | +43.2% | 318 | 684 | 14 |
| 100,000 | +53.5% | 473 | 991 | 15 |
| 200,000 | +78.7% | 1,077 | 2,195 | 21 |
| 400,000 | +113.4% | 2,534 | 5,094 | 53 |
| 700,000 | +138.9% | 4,141 | 8,291 | 119 |
| 1,000,000 | +150% | 5,000 | 10,000 | 125 |

<details>
<summary>Task targets at starting and maximum wealth</summary>

| Trial | Starting target | Maximum target |
| --- | ---: | ---: |
| Stockpiler | 100 | 5,000 |
| Industrialist | 3 | 75 |
| Arms Dealer | 2 Awful or better | 1 Legendary |
| Factory Order and Flak Detail | 2 Industrial items, Awful or better | 1 Legendary Industrial item |
| Orbital Arsenal and Vacuum Rated | 1 Spacer item, Awful or better | 1 Legendary Spacer item |
| Pharmaceutical Empire | 5 | 200 |
| Master Craftsman | 1 | 5 |
| Prosperity | 1,000 | 60,000 |
| Paradise | Above 65% mood for 2 days | Above 90% mood for 12 days |
| Sanctuary | 1 | 5 |
| Scholarly Pursuits | 250 | 10,000 |
| Utopia (days) | 10 | 40 |
| Perfect Society (days) | 5 | 30 |
| School of Excellence | 2 | 5 |
| A Place Called Home (days) | 5 | 30 |
| No One Left Behind | 1 | 5 |
| The Next Generation | 1 | 3 |
| Civilization (days) | 15 | 60 |
| Feast of Kings | 50 Simple or better | 500 Lavish |
| Blacksmith | 5 Awful or better | 1 Legendary |
| Merchant Prince | 1,500 | 35,000 |
| Gold Rush | 500 | 5,000 |
| Architect | 50 | 350 |
| Animal Kingdom | 3 | 12 |
| Cultural Renaissance | 5 Awful or better | 1 Legendary |
| Monster Hunter | 3 | 8 |
| A Second Chance | 2 | 6 |
| Wanderlust | 50 | 200 |
| Machine Lord | 5 | 15 |
| Holy Dominion | 3 | 10 |
| Divine Celebration | 3 | 8 |
| Imperial Tribute | 10 | 40 |
| Containment Specialist | 3 | 6 |
| Forbidden Knowledge | 3 | 6 |
| Sky Nomad | 3 | 8 |
| World Conqueror | 5 | 10 |
| Master Tailor | 5 Awful or better | 1 Legendary |
| Weapons of War | 3 designs | 6 designs |
| Bionic Revolution | 2 parts | 6 parts |
| Golden Touch | 2,500 silver | 5,000 silver |
| Master Distiller | 50 drinks | 150 drinks |
| Field Surgeon | 3 surgeries | 8 surgeries |
| Gene Collector | 10 genes | 20 genes |
| Designer Life | 8 genes | 12 genes |
| Heavy Industry | 1 mech | 3 mechs |
| The Promised Land | 20 days | 30 days |

</details>

The trial lists below show starting values. Check the offer in-game for the exact requirement and permanent MP payout.

### Combat trials

**Raid trials send the first attack immediately**, except The Four Horsemen, which opens with a disease outbreak. Abandoning a trial leaves its attackers on the map. Extermination targets an existing settlement.

Against the Odds uses 150% of the storyteller’s current threat budget and a deadline that falls from 10 days to 7. Other single raids combine the trial’s base points, your colony’s wealth points and the storyteller’s current threat budget. The storyteller also considers population, difficulty and recent setbacks. Check the raid points on the offer before accepting.

Multi-wave trials start with the storyteller’s current threat points multiplied by `1 + 0.3 × √p`. The minimum starting budget before this multiplier is 100 points for ordinary waves, 300 for Night of Terror, 500 for The Gauntlet, The Price of Power, The Final Bastion, Heaven’s Wrath and Ragnarök, and 850 for Siege Masters. Each additional force adds 20% of the first force’s strength.

**Specialist raids** check for a suitable hostile faction and the required equipment, genes and powers. The Swarm needs a hostile tribal faction. The Hunt draws predators from the local biome. The raid budget determines squad size. Special equipment, abilities and training apply only to the trial attackers.

Bloodlust gives its fighters 40% more speed and melee damage and reduces pain by 70% for one day. Juggernauts take 40% less damage for one day. Ghost Division starts with two hours of psychic invisibility. Civil War copies combat skills and equipment quality from local colonists, repeating the roster when the raid is larger. Siege Masters sends two siege groups at once, each with its own mortar supplies.

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Blood Tribute | Uncommon | Defeat a 150-point raid at home. | Single raid | 10 days | 12 |
| Scrapyard | Rare | Defeat a 350-point mechanoid raid at home. | Single raid | 15 days | 25 |
| Untouchable | Uncommon | Defeat a 200-point raid without the protagonist taking damage. | Single raid | 15 days | 18 |
| Extermination | Rare | Defeat a hostile settlement. | Deadline | 20 days | 35 |
| One Man Army | Rare | Defeat a 600-point raid at home. | Single raid | 20 days | 30 |
| Longshot | Rare | Defeat snipers with sniper rifles and at least 12 Shooting. | Squad size, 330 base points | 10 days | 30 |
| Mindstorm | Rare | Defeat psycasters who use Burden and Stun. Requires Royalty. | Squad size, 360 base points | 10 days | 40 |
| Steel Vanguard | Epic | Defeat elite soldiers on go-juice with at least 16 Shooting and Melee. | Squad size, 440 base points | 10 days | 55 |
| Endless Horde | Legendary | Defeat 3 raids. Each victory immediately starts the next wave. | Waves | 30 days | 110 |
| Against the Odds | Rare | Defeat a raid at 150% of storyteller threat. | Single raid and deadline | 10 days | 35 |
| Trial by Fire | Rare | Win the raid without firing ranged weapons. | Single raid | 10 days | 35 |
| Flawless Victory | Epic | Win the raid without any colonist taking damage. | Single raid | 10 days | 70 |
| Gladiator | Rare | Defeat the raid with only the protagonist fighting. | Single raid | 10 days | 40 |
| Monster Hunter | Uncommon | Hunt and kill 3 wild predators. | Quantity | 20 days | 15 |
| Shield Wall | Rare | Defeat heavily armored melee raiders equipped with shield belts. | Single raid | 10 days | 35 |
| Demolition Crew | Rare | Defeat a squad armed with explosives and grenades. | Single raid | 10 days | 40 |
| The Blackout | Epic | Defeat an industrial raid during a solar flare. | Single raid | 10 days | 65 |
| Ghost Division | Epic | Defeat elite raiders who use invisibility. Requires Royalty. | Single raid | 10 days | 60 |
| Scorched Earth | Rare | Defeat a raid armed with incendiary weapons. | Single raid | 10 days | 35 |
| Juggernauts | Epic | Defeat heavily armored minigunners with enhanced durability. | Single raid | 10 days | 65 |
| The Swarm | Epic | Defeat a tribal horde at 250% of normal threat points. | 250% threat | 10 days | 65 |
| Bloodlust | Epic | Defeat swift melee raiders with reduced pain and increased damage. | Single raid | 10 days | 50 |
| Behind Enemy Lines | Epic | Repel a drop-pod raid targeting the heart of your colony. | Single raid | 10 days | 65 |
| The Hunt | Uncommon | Defeat a pack of manhunting predators. | Single raid | 10 days | 20 |
| Siege Masters | Legendary | Break two simultaneous sieges with mortars and ammunition. | Two siege camps | 15 days | 110 |
| The Immortals | Epic | Defeat robust, fast-healing raiders with reduced pain. Requires Biotech. | Single raid | 10 days | 60 |
| Civil War | Epic | Defeat a force mirroring your colonists’ combat skills and gear quality. | Single raid | 10 days | 75 |

### Production trials

**Weapon, armor, tailoring and art orders** use all seven grades from Awful through Legendary. Every item must meet or exceed the stated minimum. Armor orders accept armor and armored headgear. Quantities grow with wealth through Excellent. Masterwork orders require one-fifth of the usual quantity, rounded to the nearest item with a minimum of two. Legendary orders require one item and a relevant crafter or artist with Inspired Creativity or a quality-boosting role.

**Industrial and Spacer orders** require a completed research project at that tier or higher and an unlocked recipe for a matching item. The finished item's technology level must match the order exactly. For example, a Spacer charge rifle counts for Orbital Arsenal. An Industrial assault rifle counts for Factory Order. Both can also count toward Arms Dealer if they meet its quality requirement.

Rim Rogue checks recipes on your current home map when offering a crafting order and again when you accept it. A qualified colonist must be able to reach a usable workbench, with power if needed. Modded recipes and workbenches use the same checks. You can gather ingredients after accepting.

**Feast of Kings** uses the game's meal tier, including for modded meals. Simple orders accept any available cook. Fine orders require Cooking 6 and Lavish orders require Cooking 8. Better meals count toward lower tiers. A batch of four meals counts as four. For pemmican, 16 pieces count as one Simple meal.

The minimum grade is the nearest whole number to `6 × √p`, starting at zero for Awful. Each step adds one-sixth of the starting time and 25% of the original base reward. Meal orders use steps 0, 3 and 6. The trial uses the larger of the adjusted reward and the tier minimum before applying wealth. Legendary-quality orders have a minimum of 55 base permanent MP. Industrial and Spacer weapons at that grade earn 62.5 and 75 base permanent MP respectively.

Ordinary gear and artwork reach Rare at Excellent and Epic at Masterwork. Industrial orders reach Epic at Excellent and Spacer orders at Good. Meal orders progress from Common for Simple to Uncommon for Fine, Rare for Lavish and Epic for 300 or more Lavish meals.

| Minimum item grade | Meal tier at the same wealth | Arms Dealer, Factory Order and Master Tailor days | Other gear and art days | Item quality bonus | Meal days / bonus |
| --- | --- | ---: | ---: | ---: | ---: |
| Awful | Simple | 15 | 20 | +0% | 15 / +0% |
| Poor | Simple | 18 | 23 | +25% | 15 / +0% |
| Normal | Fine | 20 | 27 | +50% | 23 / +75% |
| Good | Fine | 23 | 30 | +75% | 23 / +75% |
| Excellent | Fine | 25 | 33 | +100% | 23 / +75% |
| Masterwork | Lavish | 28 | 37 | +125% | 30 / +150% |
| Legendary | Lavish | 30 | 40 | +150% | 30 / +150% |

Walking Fortress requires a matching powered suit and helmet. Weapons of War counts each weapon design once. Golden Touch uses the market value of a single finished item. Master Distiller counts drinks produced by recipes and beer collected from fermenting barrels. The Golden Age and Master of All each require four distinct categories. Hover over the active order to see the remaining categories.

Merchant Prince counts the sale price of goods in completed silver trades and excludes gifts. Hover over Jack of All Trades to see which categories you still need.

Industrialist and Pharmaceutical Empire require an available recipe, a suitable workbench and a colonist who meets the skill requirements. Master Craftsman requires level 12 in Crafting or Artistic, or a creativity inspiration. Divine Inspiration requires a creativity inspiration or an ideology role that improves production quality.

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Stockpiler | Common | Harvest 100 units of edible crops. | Quantity | 15 days | 5 |
| Industrialist | Rare | Manufacture 3 components. | Quantity | 15 days | 25 |
| Arms Dealer | Uncommon | Craft 2 weapons (Awful or better). | Quantity, quality and time | 15 days | 12 |
| Factory Order | Rare | Craft 2 Industrial weapons (Awful or better). | Quantity, quality and time | 15 days | 25 |
| Flak Detail | Rare | Craft 2 pieces of Industrial armor (Awful or better). | Quantity, quality and time | 20 days | 27 |
| Orbital Arsenal | Rare | Craft 1 Spacer weapon (Awful or better). | Quantity, quality and time | 20 days | 30 |
| Vacuum Rated | Rare | Craft 1 piece of Spacer armor (Awful or better). | Quantity, quality and time | 20 days | 32 |
| Pharmaceutical Empire | Rare | Produce 5 units of medicine. | Quantity | 20 days | 25 |
| Master Craftsman | Rare | Craft 1 item of masterwork quality or better. | Quantity | 30 days | 35 |
| Divine Inspiration | Epic | Craft a legendary item. | Deadline | 45 days | 60 |
| Feast of Kings | Common | Cook 50 meals (Simple or better). | Quantity, meal tier and time | 15 days | 8 |
| Blacksmith | Uncommon | Craft 5 pieces of armor (Awful or better). | Quantity, quality and time | 20 days | 13 |
| Merchant Prince | Uncommon | Sell goods for 1,500 silver. | Quantity | 30 days | 15 |
| Gold Rush | Common | Mine 500 units of raw resources. | Quantity | 15 days | 6 |
| Jack of All Trades | Rare | Make a weapon, apparel, a meal, furniture and art. | Deadline | 15 days | 25 |
| Cultural Renaissance | Uncommon | Create 5 works of art (Awful or better). | Quantity, quality and time | 20 days | 13 |
| Master Tailor | Uncommon | Sew 5 pieces of clothing (Awful or better). | Quantity, quality and time | 15 days | 13 |
| Weapons of War | Rare | Craft 3 different Industrial or higher ranged weapon types. | Quantity | 25 days | 35 |
| Walking Fortress | Epic | Make a matching powered armor suit and helmet. | Deadline | 30 days | 55 |
| Bionic Revolution | Rare | Make 2 bionic body parts. | Quantity | 30 days | 35 |
| Golden Touch | Rare | Produce one item worth at least 2,500 silver. | Value | 25 days | 30 |
| Master Distiller | Rare | Produce 50 alcoholic drinks. | Quantity | 20 days | 25 |
| The Golden Age | Epic | Make a weapon, armor, artwork and furniture of Masterwork quality or better. | Deadline | 45 days | 90 |

### Colony trials

**Paradise** scales both requirements with storyteller wealth. Using the wealth fraction `p` above, the mood threshold is `65 + 25 × p` percent and the required streak is `2 + 10 × p` days. Both round to whole numbers. At 400,000 wealth, keep average mood above 79% for 8 consecutive days within 21 days. Reaching or dropping below the threshold resets the streak. The deadline always allows 13 extra days. Accepting the trial locks both targets. Trials already in progress before this change keep their 80% threshold.

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Prosperity | Common | Increase total wealth across all home maps by 1,000 silver. | Quantity | 15 days | 5 |
| Paradise | Uncommon | Keep average colonist mood above 65% for 2 consecutive days. | Mood and consecutive days | 15 days | 12 |
| Sanctuary | Uncommon | Recruit 1 new colonist. | Quantity | 30 days | 15 |
| Scholarly Pursuits | Common | Generate 250 research points. | Quantity | 15 days | 10 |
| Utopia | Epic | Avoid all colonist mental breaks for 10 days. | Survival | 10 days | 50 |
| Perfect Society | Epic | Keep at least 15 colonists and maintain average mood above 75% for 5 consecutive days. | Hold | 20 days | 65 |
| Architect | Common | Construct 50 buildings, structures or floor tiles. Each completed tile counts once. | Quantity | 15 days | 6 |
| Animal Kingdom | Uncommon | Tame 3 wild animals. | Quantity | 20 days | 15 |
| Field Surgeon | Rare | Perform 3 successful surgeries without any failures. | Quantity | 20 days | 35 |
| Transhumanism | Epic | Install 3 beneficial artificial parts in the same companion. | Deadline | 30 days | 55 |

### Restriction trials

Follow the restriction for the full time limit. Diet trials check meal ingredients, including grains such as rice. Natural Selection allows tending without medicine. Ironman applies to the protagonist’s own treatment.

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Abstinence | Common | No colonist may consume recreational drugs. | Survival | 15 days | 6 |
| Self-Reliance | Uncommon | Go without Rogue purchases. | Survival | 15 days | 15 |
| Primitive | Rare | Use no powered devices. Switch them off before accepting. | Survival | 15 days | 35 |
| Isolation | Rare | Remain the only colonist. | Survival | 30 days | 35 |
| Severed Connection | Rare | The protagonist cannot use psycasts (Royalty). | Survival | 30 days | 30 |
| Mortal Flesh | Rare | Suspend purchased Anomaly powers and beneficial traits. | Survival | 30 days | 35 |
| Rejection of the System | Rare | Go without Rogue purchases. | Survival | 30 days | 40 |
| Pacifism | Rare | No colonist may kill a humanlike pawn. | Survival | 15 days | 35 |
| Isolationism | Uncommon | Do not trade with any faction. | Survival | 30 days | 18 |
| Vegetarian | Uncommon | No colonist may eat meat or food containing meat. | Survival | 20 days | 15 |
| Carnivore | Rare | No colonist may eat vegetables or food containing vegetables. | Survival | 20 days | 25 |
| Natural Selection | Rare | Use no medicine, including herbal medicine. | Survival | 20 days | 40 |
| Ironman | Uncommon | Only the protagonist may treat their own wounds and illnesses. | Survival | 20 days | 15 |

### Calamity trials

The listed conditions begin immediately. Survive the full time limit with the conditions active. Ending them early fails the trial.

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Eternal Night | Uncommon | Survive an eclipse. | Survival | 10 days | 12 |
| Nuclear Winter | Epic | Survive a volcanic winter. | Survival | 30 days | 55 |
| Contamination | Epic | Survive toxic fallout. | Survival | 15 days | 55 |
| Psychic Torment | Rare | Survive a severe psychic drone targeting the protagonist’s gender. | Survival | 10 days | 35 |
| Technological Collapse | Epic | Survive a solar flare. | Survival | 15 days | 65 |
| Apocalypse | Legendary | Survive an eclipse, toxic fallout and a solar flare at once. | Survival | 15 days | 135 |
| Dust Bowl | Rare | Survive a drought that threatens outdoor crops and increases fire risk (Vanilla Events Expanded). | Survival | 10 days | 30 |
| Parched Earth | Uncommon | Survive clear skies and slow plant growth during a dry spell (Leo - Events). | Survival | 10 days | 15 |
| Unstable Ground | Rare | Survive dimensional jitter and unpredictable short-range teleports (Leo - Events). | Survival | 4 days | 30 |
| Rain of Fire | Epic | Survive ember fallout that burns exposed pawns and ignites unroofed supplies (Leo - Events). | Survival | 5 days | 55 |

The four optional trials use the installed mod’s conditions. Accepting one starts the hazard for free. Buying the same event in **Events** cannot complete the trial or start a second copy. The full survival period is required to earn the listed permanent MP, adjusted for wealth, prestige and challenges.

### Ordeals

The Last Man Standing, Wrath of the System, Mortal Rebellion, The Price of Power, The Final Bastion and Heaven’s Wrath require surviving the full time limit, even if you defeat the last wave early. Mortal Rebellion disables Rogue purchases, miracles, shop-bought psycasts and purchased Anomaly powers. The Long Winter starts all three conditions immediately.

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| The Last Man Standing | Mythical | Remain solo for 60 days and defeat 5 raids, 10 days apart. | Waves | 60 days | 275 |
| Wrath of the System | Legendary | Defeat 6 increasingly strong raids, 5 days apart. | Waves | 30 days | 150 |
| The Great Migration | Mythical | Abandon your settlement, found a new one at least 100 tiles away and reach 100,000 wealth there. | Quantity | 60 days | 300 |
| True Mortal | Mythical | Go without Rogue purchases, psycasts and purchased Anomaly powers. | Survival | 60 days | 225 |
| The Long Winter | Legendary | Survive volcanic winter, a cold snap and an eclipse together. | Survival | 30 days | 150 |
| World Conqueror | Mythical | Destroy 5 hostile settlements. | Quantity | 90 days | 300 |
| Mortal Rebellion | Mythical | Survive 5 raids, 6 days apart. No shops, miracles or purchased powers. | Waves | 30 days | 275 |
| A World Without Death | Mythical | Keep 10+ colonists. No colonist or prisoner may die. | Survival | 120 days | 350 |
| Pandora’s Box | Legendary | Survive 15 days of random negative events, one every 3 days. | Fixed schedule | 15 days | 125 |
| The Four Horsemen | Legendary | Survive a disease outbreak, toxic fallout, a psychic drone and an elite raid. | Elite raid | 15 days | 160 |
| The Perfect Soldier | Legendary | Defeat augmented, genetically enhanced combat psycasters. Requires Biotech and Royalty. | Single raid | 15 days | 125 |
| The Gauntlet | Legendary | Defeat 5 specialist squads in succession. Each victory triggers the next attack. Requires Royalty. | Waves | 30 days | 180 |
| The Price of Power | Legendary | Survive 30 days without RP recovery and repel 6 increasingly strong raids. | Waves | 30 days | 175 |
| The Promised Land | Legendary | Maintain 20 colonists, 85% average mood, impressive bedrooms and 30 days of food for 20 days. | Consecutive days | 45 days | 185 |
| The Final Bastion | Legendary | Survive a 15-day solar flare and repel 3 industrial raids. | Waves | 15 days | 175 |
| Master of All | Legendary | Make a Legendary weapon, armor, artwork and furniture within 60 days. | Fixed goal | 60 days | 200 |
| Heaven’s Wrath | Legendary | Survive toxic fallout, volcanic winter and a psychic drone for 15 days. Defeat 2 elite raids. | Waves | 15 days | 190 |
| Ragnarök | Legendary | Repel simultaneous mechanoid, industrial and genetically enhanced armies. Requires Biotech. | Three armies | 20 days | 200 |

**Ordeal schedules**

- **Pandora’s Box** draws a random negative event immediately and every three days through day 12. Survive through day 15.
- **The Four Horsemen** starts with illness. Fallout begins on day 3, a psychic drone on day 6 and an elite assault on day 9. Win the battle by day 15.
- **The Gauntlet** sends snipers, shielded melee fighters, demolition crews, psycasters and super soldiers. Each wave starts when you defeat the previous squad.
- **The Price of Power** suspends daily RP recovery for 30 days. Six attacks arrive five days apart. Missed recovery stays lost when the trial ends.
- **The Promised Land** requires all colonists to have beds in bedrooms with at least 50 impressiveness. Shared bedrooms for couples count. Food reserves use stored human-edible nutrition and the colonists’ daily needs. Breaking any requirement resets the consecutive-day counter.
- **The Final Bastion** sends attacks on days 0, 5 and 10. **Heaven’s Wrath** sends elite attacks on days 0 and 5.
- **Ragnarök** brings all three armies at once. Clear every force to claim the reward.

### Community trials

A Second Chance can appear while you are solo. Captured raiders from earlier in the same life qualify if you recruit them during the trial. The other community trials require companions. Guests do not count.

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| The Shepherd | Legendary | Keep at least 5 of your original colonists and avoid all colonist deaths for 60 days. | Survival | 60 days | 150 |
| The Delegator | Epic | Keep at least one companion and leave all work assignments to companions. The protagonist can still eat and sleep. | Survival | 30 days | 65 |
| Strength in Numbers | Legendary | Defeat 3 raids, 5 days apart. Keep the protagonist out of combat. | Waves | 60 days | 110 |
| School of Excellence | Epic | Have 2 different colonists newly reach level 20, each in a different skill. | Quantity | 120 days | 85 |
| A Place Called Home | Epic | Keep at least 10 colonists above 80% mood for 5 consecutive days. | Hold | 35 days | 75 |
| No One Left Behind | Epic | Rescue 1 downed outsider unrelated to your colonists, then recruit them. | Quantity | 120 days | 65 |
| The Next Generation | Epic | Raise 1 child to adulthood in the colony (Biotech). | Quantity | 300 days | 90 |
| Civilization | Epic | Keep at least 30 colonists for 15 consecutive days. | Hold | 45 days | 90 |
| A Second Chance | Rare | Recruit 2 former enemy raiders. | Quantity | 45 days | 35 |
| Matchmaker | Rare | Form a new couple between two unrelated colonists. | Deadline | 60 days | 30 |

### Exploration trials

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Wanderlust | Uncommon | Travel 50 world tiles by caravan. | Quantity | 20 days | 12 |
| Diplomatic Mission | Rare | Turn a neutral faction into an ally. | Deadline | 30 days | 25 |
| Peace Treaty | Rare | Make peace with a hostile faction. | Deadline | 30 days | 35 |

Diplomatic Mission and Peace Treaty record eligible factions when you accept. Only a change in relations with one of those factions counts.

### DLC trials

Each trial requires its expansion. Machine Lord requires a mechanitor and a gestator. Containment Specialist counts newly contained entities and needs a holding platform. Sky Nomad requires a grav engine. Psychic Ascension requires room for two more psylink levels. The two Ideology trials require an active ideology.

#### Biotech

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Machine Lord | Rare | Construct 5 new mechanoids. Resurrections do not count. | Quantity | 60 days | 35 |
| Gene Collector | Rare | Extract 10 distinct genes in a gene extractor. | Quantity | 45 days | 35 |
| Designer Life | Rare | Assemble and implant a xenogerm with at least 8 genes. | Quantity | 30 days | 40 |
| Machine Supremacy | Epic | Defeat the raid using only your controlled mechanoids. | Single raid | 10 days | 55 |
| Heavy Industry | Rare | Gestate 1 High or Ultra Mechtech mechanoid. | Quantity | 30 days | 40 |

#### Ideology

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Holy Dominion | Rare | Convert 3 different pawns to the protagonist’s ideology. | Quantity | 60 days | 25 |
| Divine Celebration | Uncommon | Complete 3 rituals with positive outcomes. | Quantity | 60 days | 18 |

#### Royalty

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Imperial Tribute | Rare | Earn 10 honor from quests or tribute. | Quantity | 60 days | 35 |
| Psychic Ascension | Epic | Gain 2 psylink levels on the protagonist without buying them. | Deadline | 60 days | 60 |
| Psychic Brotherhood | Epic | Have 3 companions with psylinks of level 3 or higher. | Deadline | 45 days | 70 |
| Mind Over Matter | Epic | Win the raid using only melee attacks and psycasts. | Single raid | 10 days | 55 |

#### Anomaly

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Containment Specialist | Epic | Capture and contain 3 different entity types. | Quantity | 60 days | 55 |
| Forbidden Knowledge | Rare | Complete 3 Anomaly research projects. | Quantity | 60 days | 35 |
| The Living Dead | Epic | Defeat a massive horde of shamblers. | Single raid | 10 days | 50 |
| Containment Breach | Legendary | Stop all mobile hostile entities as they escape from your holding platforms. | All eligible captives | 10 days | 100 |
| Dark Sciences | Rare | Complete 3 different psychic rituals successfully. | Deadline | 30 days | 40 |
| Night of Terror | Legendary | Survive 10 days of unnatural darkness and defeat 3 sightstealer waves. | Waves | 10 days | 125 |

Gene Collector tracks distinct genes from extraction. Designer Life requires a xenogerm assembled and implanted during the same trial. Machine Supremacy requires at least one controlled mech to fight. Firing a turret or having a colonist attack fails it. Mind Over Matter allows melee and psycasts. Containment Breach immediately releases all mobile hostile captives on the map and requires at least two. Night of Terror sends sightstealers on days 0, 3 and 6.

#### Odyssey

| Trial | Tier | Objective | Scaling | Time limit | Base permanent MP |
| --- | --- | --- | --- | ---: | ---: |
| Sky Nomad | Epic | Land a gravship in 3 different biomes. | Quantity | 60 days | 55 |

## Story milestones

The **Legacy** tab appears between lives after your first unlock. Each milestone persists through rebirth. You can see unlocked benefits and active contract timers under **Quests → Story quests**.

- **Ship Launch — Interstellar Inheritance.** Your first Ship Launch unlocks the **Biome** tab between lives. Each Ship Launch also adds one Sub Space Vault slot, starting with the first launch. Use **Rim Rogue → Vault** while alive to move a stack, worn apparel or equipped gear into storage for free. Select **Repair** beside a damaged item to restore its full HP for **100 RP per slot**, regardless of stack size. The item stays in the vault. Trials that suspend purchases also suspend repairs. Withdrawals go to the protagonist's inventory. Only stored items cross worlds. You can review stored items between lives. Slots only come from ship launches.
- **Royal Ascent — Imperial Legacy.** Each base-game Royal Ascent earns one permanent psylink level up to the game's limit and one random permanent psycast at that new level. After the sixth ascent, every completion draws from all remaining vanilla psycasts across levels 1–6 without repeats. Once you have them all, each completion still pays 1,000 permanent MP. Permanent levels and powers cannot be purchased or refunded. Honor and titles reset. Vanilla Psycasts Expanded manages its own powers and level limit, including progression beyond level 6.
- **Mechhive — Machine Sovereignty.** In Odyssey, destroying or scavenging the orbital Mechhive’s Cerebrex core counts as the same ending. The first win unlocks an optional starting mechlink. Each win adds **1 NanoMachine Point** and **+1 permanent bandwidth**. The bandwidth bonus also applies if the protagonist gains a mechlink during play. Mechanoids require Biotech. Without it, you still earn permanent MP and the first-win trait and quest slots.
- **Archonexus — Transcendence.** With Biotech, each completion adds **+1 permanent metabolic efficiency** to the protagonist. The first completion also unlocks archogenes. Implants and artificial parts last only for the current life.
- **Void Awakening — Beyond Humanity.** Each completion grants **1 Shard**. Unspent Shards carry over between lives. Sign Corruption Contracts between lives. Survive 60 days in a single life to lift their colony-wide penalties and earn permanent MP. You can sign them again between lives.

### Starting mechanoids

After your first Mechhive win, open **Legacy → Mechanitor** between lives and enable **Start each life with a mechlink**. Use **+** to reserve a mech for every new life. You can select multiple copies. Use **−** to remove one copy and recover exactly what you paid for it. Turning the mechlink off pauses deployment and keeps your selections.

Each mech costs its **bandwidth + research level** in NanoMachine Points by default, with a minimum of 1 point per mech. A Militor costs **1** (1 bandwidth + 0 Basic), so you can start with one after your first victory.

| Research tier | Added cost |
| --- | ---: |
| Basic | 0 |
| Standard | 1 |
| High | 2 |
| Ultra | 3 |
| Custom or unrecognized | 1 |

Rim Rogue reads the research requirements on mech gestation recipes, including those from mods. Search by mech, tier or mod. Hover over a mech to see the calculation. **Options → Mod settings → Rim Rogue → Mechanoids** lets you change both multipliers, edit each tier or set a price for a specific model. **Formula** restores that model’s calculated price. Changes apply to future purchases.

The protagonist receives fresh mechs on arrival, subject to available bandwidth. If a mech cannot deploy or its mod is missing, you can reclaim its points between lives. Both your squad and unspent points survive prestige. Previous Mechhive wins on existing saves count automatically. Prestige itself grants no NanoMachine Points.

### Void Universe

With [DLC Collaboration – Void Universe](https://steamcommunity.com/sharedfiles/filedetails/?id=3587277884), trigger Void Awakening on the Cerebrex core’s map and finish the combined finale. Your colony continues, so you can use any alliance benefits you earned.

The combined finale counts as **Void Awakening and Mechhive** for prestige. Each pays 500 permanent MP before bonuses, for 1,000 permanent MP total. You earn **1 Shard**, **1 NanoMachine Point**, **+1 permanent bandwidth** and any first-win slots still available for those two endings. Defeating the same core separately, before or after resolving the Void, pays the Mechhive portion only once. Starting the finale or choosing an alliance earns nothing by itself.

### Modded endings

**Quests → Story quests** lists detected endings. All payouts below are permanent MP before your prestige bonus and repeat on each victory.

| Ending | Permanent MP | Permanent powers |
| --- | ---: | --- |
| Vanilla Factions Expanded – Empire (Royal Parade) | 1,000 | +3 permanent psylink levels |
| Vanilla Factions Expanded – Deserters (destroy the flagship) | 3,000 | +1 permanent psylink level |
| Other detected mod victories that continue the current life | 500 | None |
| Other detected mod victories that end the current life | 1,000 | None |

Either Expanded branch completes Royal Ascent for the current prestige cycle. They share one first-win trait slot and one first-win quest slot. Each level above the vanilla cap of 6 becomes one random permanent psycast without repeats while powers remain. At level 5, Empire gives one level and two permanent psycasts. With Vanilla Psycasts Expanded, both branches grant levels only, including beyond level 6.

Other mod endings are optional for prestige and grant no trait or quest slots. Rim Rogue discovers standard endgame quest nodes and generated endgame parts. Mods that directly start a custom victory countdown or show winning credits can appear on first victory. If the credits return you to play and the protagonist remains alive in the world, you keep playing. A forced exit or the protagonist departing triggers rebirth. Cancelled countdowns, ordinary quest completions and menu credits give no rewards. Mods with private victory screens or custom transitions may need individual support.

### Prestige

After your first ending, including a recognized modded ending, open **Legacy → Prestige** between lives to see the requirements and preview the exchange. To prestige, complete each required story ending available with your enabled expansions once per cycle. **Quests → Story quests** also shows which endings still count toward this cycle. You can wait and earn more MP before prestiging.

- Prestige refunds every MP purchase, including passions, traits and purchased endogenes. Prestige removes drawback traits and their temporary MP, and cancels unfinished contracts. Completed contracts contribute their permanent MP to the sacrifice. Scenario and biome choices reset. This gives you the full underlying MP balance.
- Keep **500 MP**. Every full 100 MP sacrificed permanently adds **0.1% to MP earnings** and **0.01 percentage points to daily RP recovery**. The recovery rate has no cap. Your RP balance still stops at your available MP.
- For example, 8,259 MP after refunds leaves 7,759 MP to sacrifice. That raises the permanent MP earnings bonus to **+7.7%** and daily RP recovery from **1% to 1.77%**. Sacrificing 1,199 MP at a later prestige brings those totals to **+8.8%** and **1.88%**.
- Milestones, extra trait and quest slots, vault contents, Shards, NanoMachine Points and purchases made with either currency persist. You keep the protagonist's own progress. Every required ending must be completed again after prestige. Extra completions from previous cycles do not count.
- Refunds and temporary MP adjustments earn no bonus.

After you prestige, **Apotheosis** summarizes the cycle you just finished. It shows lives, elapsed years, companions recruited and lost, peak population, permanent MP earned, the highest-earning colony, endings and the rewards from prestige. Expand the entry in **History** to revisit it.

### Prestige Challenges

After your first prestige, choose optional challenges under **Legacy → Challenges** between lives. Each selection lasts one life. The combined bonus is capped at **+50% permanent MP**.

You receive normal rewards immediately. The game sets aside the extra percentage of permanent MP earned since arrival, after wealth and prestige bonuses. **Survive 30 full days** to collect that amount once. Later payouts include the bonus immediately. Fractional credit carries between payouts in the same life. Ending the life early forfeits only the pending bonus. Refunds, deposits and temporary MP never contribute.

For example, with a +25% challenge, earning 200 permanent MP in the first 30 days pays 200 immediately and another 50 on day 30. A later reward of 100 permanent MP pays 125 immediately.

| Challenge | Extra permanent MP | Effect for this life |
| --- | ---: | --- |
| Mortal Beginnings | +25% | Start with zero base skill levels and keep passions. Afterward, recover your lifetime peaks, including any new records from the challenge. At equal levels, keep the better XP progress. |
| Sealed Vault | +10% | No deposits, repairs or withdrawals. Stored items stay safe. |
| Forsaken | +15% | Miracles are unavailable. |
| Genetic Purity | +15% | Suspend purchased endogenes and close the xenogene shop. Gene reservations stay in place. Requires Biotech. |
| The Long Road | +25% | Begin with full RP. Daily RP recovery is halved after prestige bonuses. At the base rate, 100 available MP restores 1 RP every two days. |
| A True Mortal | +30% | Suspend inherited psylinks, psycasts, Anomaly powers, beneficial Anomaly traits and Void touched. Requires Royalty or Anomaly. Miracles remain available unless you take Forsaken. |

### Miracle Points

Every prestige permanently increases your maximum by **1 Miracle Point**, plus **1 more for each full 10,000 Max Points sacrificed** in that prestige. The 500 Max Points you keep do not count. Sacrificing 9,999 earns 1 Miracle Point, 10,000 earns 2, and 20,000 earns 3. Leftover amounts do not carry into the next prestige.

The **Miracle** tab appears after your first prestige. Open **Rim Rogue → Miracle** to see your available and maximum Miracle Points. They refill when you start a new life, including forced reincarnation. Loading a save keeps your current balance. Confirm a miracle to use it. If there are no valid targets, you keep your points. Of the 17 miracles, 13 work with the base game. The other four appear when their expansions are enabled. Golden Age and Paradise show the time remaining and cannot be stacked.

| Miracle | Cost | Effect |
| --- | --- | --- |
| Divine Intervention | 1 Miracle Point | Dismisses active raiders from the map you are viewing. |
| Second Chance | 1 Miracle Point | Arms one automatic resurrection for the protagonist's next death this life. It survives a reload. Voluntary reincarnation and story endings still work normally. |
| Perfect Restoration | 1 Miracle Point | Heals harmful conditions and regrows missing body parts across your colony. Installed parts and signed Corruption Contracts stay in place. |
| Eternal Youth | 1 Miracle Point | Reverses the biological age of adult colonists over 21 to 21. Younger colonists and chronological ages are unchanged. |
| Rewrite Reality | 1 Miracle Point | Ends harmful conditions affecting the current map. Regional effects can end on other maps too. An ongoing source can create a new condition. |
| Collective Enlightenment | 2 Miracle Points | Gives every free colonist except the protagonist two levels in each enabled skill, up to 20. Passions stay unchanged. |
| Awakening | 2 Miracle Points | Requires Royalty. Gives each companion on the map you are viewing a first psylink or one more level up to their cap. The protagonist is excluded. |
| Genesis | 3 Miracle Points | Changes exposed natural soil on the current map to rich soil. Floors, water, sand and rock stay intact. |
| Bountiful Harvest | 1 Miracle Point | Fully grows planted crops on the current map. Colonists still need to harvest them. |
| Divine Inspiration | 2 Miracle Points | Gives each eligible colonist a random inspiration using RimWorld’s selection rules. Existing inspirations stay in place. |
| Golden Age | 3 Miracle Points | Grants +50% global work speed and +20 mood across the colony for 15 days. New recruits share the remaining time. |
| Absolute Loyalty | 2 Miracle Points | Recruits eligible prisoners across the colony, including caravans. Unwavering prisoners and wild people who require taming are excluded. |
| Paradise | 3 Miracle Points | Holds the outdoor temperature on the current map at 21°C for 60 days. Indoor heating and cooling still work. |
| Universal Peace | 3 Miracle Points | Raises negative goodwill to at least neutral with each faction that can reach it. Permanent enemies, factions blocked by a goodwill cap and friendly relations are unchanged. |
| Machine Ascension | 2 Miracle Points | Requires Biotech. Repairs and recharges colony mechs on the current map and resurrects those with a corpse still present there. |
| Divine Revelation | 2 Miracle Points | Requires Ideology and an active belief system. Converts all colonists to the protagonist’s ideology. |
| Celestial Voyage | 1 Miracle Point | Requires Odyssey. Fills connected gravship fuel tanks on the current map and clears the launch cooldown. |

### Choosing a starting biome

After launching a ship, choose **Biome** between lives. Every biome is free. **Random location** is the default each time. The game picks a random valid settlement site within your chosen biome. If none exists, it selects a random location. Biomes never award or spend RP or MP. Scenario reservations still use MP.

### Choosing an ideology for the next life

With Ideology enabled, **the protagonist keeps their current ideology by default** after death or forced reincarnation. The new player faction adopts that ideology, even if the previous colony followed a different one. Fluid ideologies retain their development points and reform count.

To change beliefs, select **Load ideology** at the bottom of the between-lives menu. RimWorld’s saved ideology browser opens above the menu. If the saved mod list differs, the game shows its mismatch warning in front. Going back leaves your selection unchanged.

Use **Change ideology** to choose a different file or **Reset** to keep the protagonist’s current beliefs. Keep the selected file available until the next world starts. The new ideology becomes the default for future lives unless the protagonist converts or you choose another file.

### Anomaly shop

With Anomaly enabled, open **Options → Mod settings → Rim Rogue → Anomaly**. Search by upgrade name, internal definition name or source mod. Creepjoiner abilities from other mods appear automatically and start at 1 Shard.

- Use **−** and **+** to adjust an upgrade's price. On an MP drawback, **+** switches the bonus to a 1 Shard cost.
- Check **Exclude** to hide an upgrade from future purchases. Previously purchased upgrades remain available for refunds at their original price and currency.
- **Default** restores one price. **Reset default prices** restores all prices, including entries outside the current search, and keeps your exclusions.

| Default Shards | Upgrade |
|---:|---|
| 1 | Occultist, Deadlife Dust, Shape Flesh, Transmute Steel and other creepjoiner abilities unless listed below |
| 2 | Joyous, Unnatural Healing, Psychic Slaughter |
| 3 | Body Mastery, Perfect Memory |
| 5 | Void Touched |

### Corruption Contracts

Each signed penalty affects the protagonist and every other colonist, including starting companions, new recruits and colonists traveling away from home. Guests and prisoners are excluded. A colonist who leaves the colony loses the penalties. Perfect Restoration cannot remove them.

Survive 60 days in one life to automatically lift the penalties and earn permanent MP once per contract. Recruits join the existing timer. Colony size never multiplies the reward. An early reincarnation pays nothing and restarts unfinished timers unless you cancel between lives. Completed contracts can be signed again between lives for a fresh 60-day term. The rewards count toward prestige and receive the usual prestige bonus. Completing all eight together earns 500 permanent MP before that bonus, the same as one Void Awakening.

| Contract | Penalty | Base permanent MP after 60 days |
|---|---|---:|
| Hollow Hunger | Hunger rises 30% faster | +30 MP |
| The Long Vigil | Rest falls 40% faster | +50 MP |
| Echo of Agony | Pain rises by 20 percentage points | +80 MP |
| Fading Ink | Learn skills 30% more slowly | +40 MP |
| Grave Chill | Gain immunity 25% more slowly | +60 MP |
| Leaden Shadow | Move 15% more slowly | +70 MP |
| Fractured Will | Mental break threshold rises by 10 percentage points | +70 MP |
| Borrowed Hands | Global work speed falls by 25% | +100 MP |

## Testing and building

Enable development mode and open **Rim Rogue → Dev**. Use a spare save because these actions change the run.

- **Add MP** adds the positive whole number you enter as permanent MP. The default is 1,000. Earnings bonuses do not multiply it. Use **Fill RP** separately to refill RP.
- **Prestige** asks for confirmation, ends the life and opens the between-lives menu. It skips the ending and MP requirements, sets permanent MP to 500 and applies the usual upgrade reset, sacrifice bonus and Miracle Point rewards.
- **Unlock everything** asks for confirmation and grants missing first-win milestones for enabled story endings, including trait and quest slots. It opens Miracles and Challenges and gives one Miracle Point if you have no capacity yet. Your colony keeps running. You get no story MP, purchases or additional prestige count. Repeating the action does not stack milestones.
- You can still simulate individual endings for their usual rewards or select **End life**.

To rebuild on Windows, run `./Source/Build.ps1` in PowerShell 7. Pass `-RimWorldPath` and `-HarmonyPath` for a custom game directory and a path to the 1.7 Harmony mod's `0Harmony.dll`.
