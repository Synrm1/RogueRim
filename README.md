# Rim Rogue

A RimWorld 1.7 mod about one colonist living successive lives on different planets. The repository includes the compiled assembly.

Disclaimer: Yes this is AI coded by Astra 6.2 and 6.3

## Install

1. Enable [Harmony for RimWorld](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) before Core.
2. Replace the previous Rim Rogue folder with this repository folder under RimWorld's Mods directory. Keep only one copy. The path should end in `Mods/RogueRim-main/About/About.xml` when using the GitHub ZIP.
3. Enable **Rim Rogue** after Core and your expansions. Start a new colony with the **Rim Rogue** scenario. The first life is a solo naked start. All Rim Rogue candidates and rerolls start without traits or passions. You choose upgrades in the opening shop.
4. Open the **Rim Rogue** tab on the bottom bar. **Options → Mod settings → Rim Rogue** controls item, trait, gene and scenario exclusions, plus Anomaly prices and exclusions.

## Lives and points

You begin at **0 RP / 500 MP**. RP pays for purchases during play. Your available MP caps your RP. **Permanent MP** carries across lives and counts toward prestige. **Temporary MP** from drawbacks lasts only while the trait is selected and contributes nothing to prestige. Reserving MP below your current balance discards excess RP. Refunds restore capacity. They cannot restore discarded RP.

The first life opens with a guide to survival, rebirth and point limits. At the start and between lives, choose passions, traits and permanent genes. A minor passion reserves 100 MP and a major passion reserves 500 MP total. Trait prices use rarity, degree and strength. Drawbacks grant temporary MP that must be available to give back when refunded. The initial trait limit follows the game's generation range. The first victory in each required story ending adds one permanent trait slot. With all expansions enabled, you can earn five extra slots. Repeat victories keep paying permanent MP and advancing their own rewards. Trait slots cannot be purchased. Mods that replace trait generation independently may use different limits.

With Biotech, endogenes cost **200 MP per complexity plus 500 MP per archite**. Xenogenes start at **200 RP per complexity** with a 100 RP minimum. Each purchase multiplies the complexity price by 1.2 for this life. Round up, then add **250 RP per archite**. Archogenes unlock through Archonexus, or through the ship ending when Ideology is disabled.

Both gene shops lock purchases at **−5 metabolic efficiency** or lower. A purchase can take you to −5, but cannot take you below it. Refund a purchased endogene that lowers efficiency or complete Archonexus to regain room. Between lives, the shop counts the genes the protagonist will carry into the next life.

Your protagonist keeps their skills, passions, traits, endogenes, Anomaly abilities and void touched status. Each new world generates a fresh pawn at the original age. Possessions outside the vault, relationships, health conditions, titles, xenogenes, temporary psylink levels and temporary psycasts stay behind. Scenarios still supply gear, forced health conditions and required implants such as the Mechanitor's mechlink. The returning protagonist skips random starting injuries, addictions and optional implants. Companions follow normal scenario generation. History records the previous planet, time, outcome and actual points gained. For saves created before age tracking, the first load supplies the age baseline.

From life 2 onward, the protagonist skips random starting health conditions such as addictions, tolerance, scars and disease. Companions still roll their own health conditions. Scenario effects and inherited upgrades still apply.

After a life ends, preview a scenario or keep the free solo start. Scenario MP returns when that life ends. The estimate sums the normal market value of defined starting and scattered goods, fixed animals and mechs, divides by ten and rounds up. Colonists, random pets, research and custom scripted assets have no fixed price in this estimate. The picker reads scenario definitions with standard starting pawn configuration. Custom scenarios requiring their own setup pages may need separate compatibility work.

To end a run early, open **Rim Rogue → Overview → Force reincarnate**. Confirming ends the current life and opens the usual between-lives menu. Change your traits, passions or other choices, then select **Begin life** when ready. Normal inheritance and vault storage apply. Any active trial fails without a reward. Cancel the confirmation to continue the current life unchanged.

The game saves a checkpoint before replacing the world. Load it to retry selection or generation.

### Colony Legacy

After 60 days, reincarnation awards permanent MP for the colony you leave behind. Hover over the life in **History** for the breakdown. The displayed MP total already includes Legacy and prestige. Companions stay in their own world. Only the protagonist returns.

Each surviving free companion who has been a member for at least 60 continuous days earns **10 MP**. Each of these bonuses can also apply.

| Achievement among eligible companions | Extra MP |
| --- | ---: |
| At least one level 20 skill | 25 per specialist |
| Married to another eligible companion | 25 per couple |
| Born in the colony and raised to adulthood there | 100 per child |
| Mutual opinion of at least +75 with the protagonist | 20 per friend |
| Average mood above 80% | 100 |

Solo and group runs both earn **100 MP** for finishing with 60 consecutive days without a companion death and **250 MP** for surviving at least five years. The protagonist's death ends the evaluation without counting as a casualty.

## Quests and purchases

Companions can earn minor quest rewards through friendship, marriage, tending patients, defending the colony and crafting masterworks. Extinguishing 25 fires also pays RP. Enabled expansions add objectives for holding a royal title, filling an ideology role, controlling mechs, raising a child, defeating entities and reaching orbit.

- The Quests page has separate Minor, Major, Story and Rogue Trials tabs. Minor quests are grouped into Survival, Combat, Production, Crafting, Colony and World. Major quests include visible non-story objectives, even those with no acceptance deadline or threat points. Only successful completion pays. Hover over a major quest for the calculation.
- **Passive quests** give no RogueRim RP, MP or world encounter credit. These include Mechanoid Signal, The Gravship tracker, Strange Signal (monolith arrival), reliquary pilgrim visits, ordinary wanderer arrivals, the starting mechanitor mech and delayed reward deliveries. Vanilla rewards and follow-up missions are unchanged. The exclusion uses quest IDs, so translations and unrelated quests with similar titles are unaffected.
- Threat RP equals a quarter of the rounded threat points, rounded again to whole RP. Add the best reward package at 1 RP per 10 silver (rounded up), 3 RP per goodwill and 10 RP per honor. You can pick a different package without lowering your payout. If none of those rewards are offered, the longest recognized task duration pays 2 RP per day, rounded to the nearest RP. The acceptance window does not count.
- Bonus MP is 10% of the combined RP, rounded to the nearest whole MP. Nearest rounding breaks ties upward. MP increases capacity before the RP is credited. A new quest's original offer survives acceptance and reloading. For quests already accepted before updating, only the reward information still in the save can be used.
- Unfinished minor quest counters and remaining cooldowns carry across lives, including forced reincarnation and story endings. For example, 80 of 100 meals leaves 20 to cook in the next life. **Another orbit** adds survival time across lives. **Putting down roots** still requires five years in one life. Colony population reflects your current colony, and once-per-life goals reset with each world.
- Colony work counts across free colonists. Visits count distinct foreign settlements per set. World encounters count successful site quests. Progress carries over as a number, while each world tracks its own pawns, factions and settlements.
- Filter items and genes by category, source mod or expansion, and affordability. Gene shops also filter by complexity. Skin tones have color previews.
- Items cost 1 RP per 10 silver, rounded up for the cart. Repeated additions of the same item, material and quality share a row. Gene banks, xenogerms and psycast trainers are excluded by default. Uncheck them individually in mod settings to make them available. Skill neurotrainers remain available.
- **Buy & install one** purchases a single compatible artificial part or implant for the protagonist, separately from the cart. The price is the single-item RP cost plus 20%, rounded up. Choose a location if prompted and confirm the purchase. Normal cart purchases still deliver the item without installing it.
- Weather and random quests cost 50 RP, caravans 100, orbital traders 200 and psychic pulses 250. **Events → Random events** offers a positive event for 200 RP or a negative event for 100 RP. Only a successful event costs RP.
- Story quests pay their full permanent MP reward on each new completion, including after a shop has unlocked. Void awakening awards 500 MP and 1 Shard each time and opens the Anomaly shop without ending the life. Ship Launch, Royal Ascent and Mechhive each award 1,000 MP. Archonexus awards 2,000 MP. These four endings start rebirth.
- Spend Shards in **Anomaly** between lives. The shop includes creepjoiner powers from other mods. Anomaly traits never use regular trait slots. Refunding a Shard purchase returns its Shards without changing MP or RP. By default, Disturbing and Void Fascination grant MP while selected.
- Royal Ascent opens temporary psylink upgrades at 500 RP per level. Vanilla psycasts cost 200 RP per level of the ability. RP purchases last for the current life. With Vanilla Psycasts Expanded, the configured level limit applies and individual psycasts are unavailable for purchase.
- **Psycasts → Erase Heat** clears all of the protagonist’s neural heat for 1 RP per heat, rounded to the nearest whole RP with halves rounded up. You need enough RP for the full cost. This also works with Vanilla Psycasts Expanded.

## Rogue Trials

Open **Quests → Rogue Trials** after 15 days in a life. Pick one of three offers at home or let them expire. Offers refresh every 15 days while idle. Taking a trial closes the other two offers. If a trial lasts beyond the refresh date, the next choices arrive when the trial ends.

- The 43 trials range from Common to Mythical. Offers depend on your colony, research and enabled expansions. More developed colonies see tougher offers and some production, combat, research and wealth targets rise by up to 20%. The target stays fixed once offered.
- Only progress made after acceptance counts. Check the card before confirming. Some trials immediately start raids or disasters. Others temporarily restrict purchases or powers.
- Wins add 5% to the next RP reward per consecutive win, up to 20%. At ten wins the bonus reaches 25%. Completed trials have a 30-day cooldown.
- **MP equals 10% of the RP you actually receive**, rounded to the nearest point with halves rounded up. A 75 RP offer after one win pays 79 RP and 8 MP if you have room. If you can only hold 15 more RP, you get 15 RP and 2 MP. Hover over the reward to check your current limit.
- Skipping a set keeps your streak. Failure, abandonment, lowering threat scale or death resets it. Progress survives saving and loading. Each new life starts its own 15-day wait.

### Community trials

These optional offers appear in the same rotation once you have companions. Guests do not count. Solo colonies keep their existing trial pool. The usual streak bonus, RP cap and 10% MP payout apply.

| Trial | Objective | Base RP |
| --- | --- | ---: |
| The Shepherd | Keep five original colonists for 60 days without a casualty. | 200 |
| The Delegator | Leave work assignments to others for 30 days. Eating and sleeping are fine. | 150 |
| Strength in Numbers | Defeat three new home raids without the protagonist fighting in them. | 250 |
| School of Excellence | Five different colonists newly master five different skills at level 20. | 300 |
| A Place Called Home | Keep at least ten colonists above 80% mood for 30 consecutive days. | 250 |
| No One Left Behind | Rescue five unrelated outsiders and recruit them. | 200 |
| The Next Generation | Raise three children to adulthood with Biotech. | 500 |
| Civilization | Maintain a population of at least 30 for 60 consecutive days. | 500 |

## Story milestones

The **Legacy** tab appears between lives after your first unlock. Each milestone persists through rebirth. You can see unlocked benefits and active contract timers under **Quests → Story quests**.

- **Ship Launch — Interstellar Inheritance.** Your first Ship Launch unlocks the **Biome** tab between lives. Each Ship Launch also adds one Sub Space Vault slot, starting with the first launch. Use **Rim Rogue → Vault** while alive to move a stack, worn apparel or equipped gear into storage for free. Withdrawals go to the protagonist's inventory. Only stored items cross worlds. You can review stored items between lives. Slots only come from ship launches.
- **Royal Ascent — Imperial Legacy.** Each base-game Royal Ascent earns one permanent psylink level up to the game's limit and one random permanent psycast at that new level. After the sixth ascent, every completion draws from all remaining vanilla psycasts across levels 1–6 without repeats. Once you have them all, each completion still pays 1,000 permanent MP. Permanent levels and powers cannot be purchased or refunded. Honor and titles reset. Vanilla Psycasts Expanded manages its own powers and level limit, including progression beyond level 6.
- **Mechhive — Machine Sovereignty.** In Odyssey, destroying or scavenging the orbital Mechhive’s Cerebrex core counts as the same ending. With Biotech, each victory permanently adds 1 bandwidth to the protagonist. After your first victory, open **Legacy → Mechanitor** between lives to enable **Start each life with a mechlink**. The toggle starts off and remembers your choice. If you acquire a mechlink during a life, the bonus applies then too. Odyssey players without Biotech still earn the MP and first-win trait slot.
- **Archonexus — Transcendence.** With Biotech, each completion adds **+1 permanent metabolic efficiency** to the protagonist. The first completion also unlocks archogenes. Implants and artificial parts last only for the current life.
- **Void Awakening — Beyond Humanity.** Each completion grants **1 Shard**. Unspent Shards carry over between lives. Sign Corruption Contracts between lives. Survive 60 days in a single life to lift their colony-wide penalties and earn permanent MP. You can sign them again between lives.

### Modded endings

**Quests → Story quests** lists detected endings. All payouts below are permanent MP before your prestige bonus and repeat on each victory.

| Ending | Permanent MP | Permanent powers |
| --- | ---: | --- |
| Vanilla Factions Expanded – Empire (Royal Parade) | 1,000 | +1 psylink level and 3 random psycasts |
| Vanilla Factions Expanded – Deserters (destroy the flagship) | 3,000 | 1 random psycast, no psylink increase |
| Other detected mod victories | 1,000 | None |

Either Expanded branch completes Royal Ascent for the current prestige cycle. They share one first-win trait slot. A Deserters victory before your first permanent psylink banks a level-one power. Gain a temporary or permanent psylink to use it. Powers are drawn without repeats while eligible powers remain. With Vanilla Psycasts Expanded the two branches draw from its own powers.

Other mod endings are optional for prestige and grant no trait slots. Rim Rogue discovers standard endgame quest nodes and generated endgame parts. Mods that directly start a custom victory countdown or show winning credits can appear on first victory. Mods with entirely private victory screens need individual support. Ordinary quest completions and opening the credits from a menu do not qualify.

### Prestige

Complete each required story ending available with your enabled expansions once. **Quests → Story quests** shows which endings still count toward this cycle. Between lives, open **Legacy → Prestige** to review the exact exchange and confirm. You can wait and earn more MP before prestiging.

- Prestige refunds every MP purchase, including passions, traits and purchased endogenes. Prestige removes drawback traits and their temporary MP, and cancels unfinished contracts. Completed contracts contribute their permanent MP to the sacrifice. Scenario and biome choices reset. This gives you the full underlying MP balance.
- Keep **500 MP** and **up to 500 RP**. All remaining MP is sacrificed. Every full 100 MP sacrificed adds **0.1%** permanently to RP and MP earnings. The part below 100 is discarded each time. Excess RP is lost and contributes nothing.
- For example, 8,259 MP after refunds leaves 7,759 MP to sacrifice, adding **7.7%**. A later 1,199 MP sacrifice adds 1.1%, bringing the total to **8.8%**.
- Milestones, extra trait slots, vault contents, Shards and Shard purchases persist. You keep the protagonist's own progress. Every required ending must be completed again after prestige. Extra completions from previous cycles do not count.
- Fractional earnings accumulate separately for RP and MP. Major quest bonuses apply to both base rewards. Rogue Trial MP stays at 10% of the boosted RP actually received, rounded to the nearest whole point. Refunds and temporary MP adjustments earn no bonus.

### Miracle Points

Every prestige permanently increases your maximum by **1 Miracle Point**, plus **1 more for each full 10,000 Max Points sacrificed** in that prestige. The 500 Max Points you keep do not count. Sacrificing 9,999 earns 1 Miracle Point, 10,000 earns 2, and 20,000 earns 3. Leftover amounts do not carry into the next prestige.

The **Miracle** tab appears after your first prestige. Open **Rim Rogue → Miracle** to see your available and maximum Miracle Points. They refill when you start a new life, including forced reincarnation. Loading a save keeps your current balance. Confirm a miracle to use it. If there are no valid targets, you keep your points.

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

### Choosing a starting biome

After launching a ship, choose **Biome** between lives. Every biome is free. **Random location** is the default each time. The game picks a random valid settlement site within your chosen biome. If none exists, it selects a random location. Biomes never award or spend RP or MP. Scenario reservations still use MP.

### Choosing an ideology for the next life

With Ideology enabled, select **Load ideology** at the bottom of the between-lives menu. RimWorld opens its standard saved ideology browser. Your selection becomes the starting ideology of the protagonist and player faction in the next world. It applies for one life only.

Use **Change ideology** to pick another file or **Clear** to restore the scenario default before you select **Begin life**. Keep the saved ideology file available until the new world starts.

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

Enable development mode for **Rim Rogue → Dev**. Use a spare save. You can fill RP, add MP, reset cooldowns, simulate story endings or end the life. These commands change the run.

To rebuild on Windows, run `./Source/Build.ps1` in PowerShell 7. Pass `-RimWorldPath` and `-HarmonyPath` for a custom game directory and a path to the 1.7 Harmony mod's `0Harmony.dll`.
