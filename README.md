# Rim Rogue · Prototype 2

A character-focused roguelike scenario for RimWorld 1.7.5028. Play as one pawn across successive worlds, earn RP from objectives and spend it on items.

## Install and play

1. Close RimWorld. If you installed Prototype 1, move its RimRogue folder outside Mods. Both builds use the same package ID so existing runs can load.
2. Extract this archive into RimWorld's Mods folder. The mod metadata belongs at Mods/RimRogue/About/About.xml.
3. Enable Rim Rogue · Prototype 2. Start a new colony with the Rim Rogue scenario, or load a Prototype 1 Rim Rogue save.
4. Open **Rim Rogue** on the bottom bar. A new run starts at **0 RP / 500 MP**.

The first life starts alone and naked. Skills, XP, passions, traits and the wallet follow the protagonist across planets. Each rebirth generates a fresh world. Equipment, clothing, inventory and the previous colony stay behind.

## The item shop

Search by item name or definition ID. Choose a material or quality where supported, enter a quantity and add it to the cart. The catalog comes from the active game's generatable items and packable buildings with positive market value. The contents depend on your expansions and mods. Catalog items with variable contents use the game generator.

One RP buys 10 silver of market value. The shop prepares the actual items, adds their values together, and rounds the final RP charge up once. Five steel cost 1 RP. Five steel plus one industrial medicine cost 3 RP. Remove an unwanted cart row with ×. Closing the tab clears the unpaid cart.

Check out while the protagonist is standing on the map you have open. Goods arrive near them. If the area is full, paid stacks wait in the current world's delivery queue and retry as space opens up.

## Quests and events

| Objective | Reward |
|---|---|
| Survive 60 days on one planet | 30 RP, repeatable each year |
| Protagonist kills 10 pawns | 5 RP, followed by a 30-day cooldown on that world |
| Complete the Void Awakening quest with Anomaly | +500 MP capacity and the run continues |
| Launch an occupied colony ship | +1,000 MP capacity and a new life after the credits |

RP rewards fill the wallet up to available MP. Timers and kill progress start fresh on each planet. Migrated Prototype 1 runs begin their new objectives when loaded.

Timed quests appear in the Quests tab. Major-quest payouts, event purchases and new passion purchases are disabled until their amounts are specified.

## Between lives

Choose **Begin life** to reincarnate alone on a new planet. Earlier saves keep their wallet and purchased passions. For an existing passion purchase, **Refund passion upgrades** releases the original 25 MP reservation.

The outline's trait shop, permanent genotype purchases, escalating xenogene prices and Archonexus ending remain future work.

## Source

The archive includes the compiled assembly and C# source. To rebuild on Windows with PowerShell 7, run `./Source/Build.ps1 -RimWorldPath 'path/to/RimWorld'` from the mod folder.
