# Rim Rogue

A RimWorld 1.7 mod about one colonist living successive lives on different planets. The repository includes the compiled assembly.

## Install

1. Enable [Harmony for RimWorld](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) before Core.
2. Replace the previous Rim Rogue folder with this repository folder under RimWorld's Mods directory. Keep only one copy. The path should end in `Mods/RogueRim-main/About/About.xml` when using the GitHub ZIP.
3. Enable **Rim Rogue** after Core and your expansions. Start a new colony with the **Rim Rogue** scenario. The first life is a solo naked start. All Rim Rogue candidates and rerolls start without traits or passions. You choose upgrades in the opening shop.
4. Open the **Rim Rogue** tab on the bottom bar. **Options → Mod settings → Rim Rogue** controls item, trait, gene and scenario exclusions.

## Lives and points

You begin at **0 RP / 500 MP**. RP pays for purchases during play. Your available MP caps your RP. Reserving MP below your current balance discards excess RP. Refunds restore capacity. They cannot restore discarded RP.

The first life opens with a guide to survival, rebirth and point limits. At the start and between lives, choose passions, traits and permanent genes. A minor passion reserves 100 MP and a major passion reserves 500 MP total. Trait prices use rarity, degree and strength. Drawbacks grant MP that must be available to give back when refunded. The initial trait limit follows the game's generation range. In **Traits**, confirm **Add trait slot** to spend 250 MP permanently for one additional slot across all future lives. Choosing the trait itself costs extra. Mods that replace trait generation independently may use different limits.

With Biotech, endogenes cost **200 MP per complexity plus 500 MP per archite**. Xenogenes start at **100 RP per complexity** with a 100 RP minimum. Each purchase multiplies the complexity price by 1.2 for this life. Round up, then add **250 RP per archite**. Archogenes unlock through Archonexus, or through the ship ending when Ideology is disabled.

Your protagonist keeps their skills, passions, traits, endogenes, Anomaly abilities and void touched status. Each new world generates a fresh pawn at the original age. Old possessions, relationships, health conditions, titles, xenogenes, psylinks and psycasts stay behind. A new scenario can supply fresh gear and conditions. History records the previous planet, time, outcome and actual points gained. For saves created before age tracking, the first load supplies the age baseline.

From life 2 onward, the protagonist skips random starting health conditions such as addictions, tolerance, scars and disease. Companions still roll their own health conditions. Scenario effects and inherited upgrades still apply.

After a life ends, preview a scenario or keep the free solo start. Scenario MP returns when that life ends. The estimate sums the normal market value of defined starting and scattered goods, fixed animals and mechs, divides by ten and rounds up. Colonists, random pets, research and custom scripted assets have no fixed price in this estimate. The picker reads scenario definitions with standard starting pawn configuration. Custom scenarios requiring their own setup pages may need separate compatibility work.

The game saves a checkpoint before replacing the world. Load it to retry selection or generation.

## Quests and purchases

- The Quests page has separate Minor, Major and Story tabs. Minor quests are grouped into Survival, Combat, Production, Crafting, Colony and World. Major quests include visible non-story quests, even those with no acceptance deadline or threat points. Only successful completion pays. Hover over a major quest for the calculation.
- Threat RP equals a quarter of the rounded threat points, rounded again to whole RP. Add the best reward package at 1 RP per 10 silver (rounded up), 3 RP per goodwill and 10 RP per honor. You can pick a different package without lowering your payout. If none of those rewards are offered, the longest recognized task duration pays 2 RP per day, rounded to the nearest RP. The acceptance window does not count.
- Bonus MP is 10% of the combined RP, rounded to the nearest whole MP. Nearest rounding breaks ties upward. MP increases capacity before the RP is credited. A new quest's original offer survives acceptance and reloading. For quests already accepted before updating, only the reward information still in the save can be used.
- Personal goals include survival, recovery, Bloodied, insect kills, having a child and caravan travel. Colony work counts across free colonists. Visits count distinct foreign settlements per set. World encounters count successful site quests. Once-only goals reset with the next world.
- Filter items and genes by category, source mod or expansion, and affordability. Gene shops also filter by complexity. Skin tones have color previews.
- Items cost 1 RP per 10 silver, rounded up for the cart. Repeated additions of the same item, material and quality share a row. Gene banks, xenogerms and psycast trainers are excluded by default. Uncheck them individually in mod settings to make them available. Skill neurotrainers remain available.
- **Buy & install one** purchases a single compatible artificial part or implant for the protagonist, separately from the cart. The price is the single-item RP cost plus 20%, rounded up. Choose a location if prompted and confirm the purchase. Normal cart purchases still deliver the item without installing it.
- Weather and random quests cost 50 RP, caravans 100, orbital traders 200 and psychic pulses 250. **Events → Random events** offers a positive event for 200 RP or a negative event for 100 RP. Only a successful event costs RP.
- Story quests pay their full MP reward on each new completion, including after a shop has unlocked. Void awakening awards 500 MP and opens the Anomaly shop without ending the life. Ship launch, Royal ascent and Archonexus award 1,000, 1,500 and 2,000 MP respectively and start rebirth.
- The Anomaly shop reads powers from creepjoiner benefit definitions, including modded additions. New ability reservations cost 400 MP, 600 for Deadlife Dust and 800 for Unnatural Healing or Psychic Slaughter. Perfect Memory costs 1,200 MP, Body Mastery 1,400 MP and Void Touched 1,800 MP. Existing supported purchases keep their original reservation until refunded. Removed powers release their reserved MP on load.
- Royal ascent opens psylink upgrades at 500 RP per level. Vanilla psycasts cost 200 RP per level of the ability. With Vanilla Psycasts Expanded, the configured level limit applies and individual psycasts are unavailable for purchase.
- **Psycasts → Erase Heat** clears all of the protagonist’s neural heat for 1 RP per heat, rounded to the nearest whole RP with halves rounded up. You need enough RP for the full cost. This also works with Vanilla Psycasts Expanded.

## Story milestones

The **Legacy** tab appears between lives after your first unlock. Each milestone persists through rebirth. You can see unlocked benefits and active contract timers under **Quests → Story quests**.

- **Ship Launch — Interstellar Inheritance.** The Sub Space Vault starts with one slot per protagonist. Use **Rim Rogue → Vault** while alive to move a stack, worn apparel or equipped gear into storage for free. Withdrawals go to the protagonist's inventory. Only stored items cross worlds. Each extra slot permanently costs 500 MP. You can also review the contents and buy slots between lives.
- **Royal Ascent — Imperial Legacy.** Reserve 1,000 MP per permanent psylink level and 400 MP per level of each selected psycast. Refund dependent psycasts before lowering the link. Honor and titles reset. With Vanilla Psycasts Expanded, choose abilities in that mod.
- **Archonexus — Transcendence.** Choose permanent bionics, implants and archotech parts only between lives. Reserve three times the normal single-item RP price in MP, without an installation surcharge. Select the body part, including the side. Refund an incompatible replacement before choosing another.
- **Void Awakening — Beyond Humanity.** Sign Corruption Contracts between lives. Early death restarts unfinished timers. Once earned, the bonus persists along with the disadvantage. Removing a contract between lives returns its bonus, so you need that much free MP.

| Contract | Penalty | Survive in one life | Temporary capacity |
|---|---|---:|---:|
| Hollow Hunger | Hunger rises 30% faster | 10 days | +150 MP |
| The Long Vigil | Rest falls 40% faster | 20 days | +250 MP |
| Echo of Agony | 20 percentage points of pain | 30 days | +400 MP |

## Testing and building

Enable development mode for **Rim Rogue → Dev**. Use a spare save. You can fill RP, add MP, reset cooldowns, simulate story endings or end the life. These commands change the run.

To rebuild on Windows, run `./Source/Build.ps1` in PowerShell 7. Pass `-RimWorldPath` and `-HarmonyPath` for a custom game directory and a path to the 1.7 Harmony mod's `0Harmony.dll`.
