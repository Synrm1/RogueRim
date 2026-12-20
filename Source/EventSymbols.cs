using System;
using UnityEngine;
using Verse;

namespace RimRogue
{
    // 64px cells in EventSymbols, read from the top left across 16 columns.
    internal enum EventGlyph
    {
        Distress, Wanderer, Specialist, Family, Mercenaries, Migration, Livestock, Meteorite,
        Precious, Ambrosia, Pods, Raid, Target, Pack, Infestation, Cluster,
        Allies, Stranger, Void, Pandora, Caravan, Orbital, Soothe, Drone,
        Quest, Positive, Negative, Clear, Clouds, Rain, Storm, Snow,
        Fog, Wind, Crops, AnimalRescue, Apparel, Weapons, PackAnimals, BattleAnimals,
        WildPeople, Hunters, Shower, ShuttleCrash, SpaceBattle, Stimulation, Overdrive, Hum,
        Manhunter, Quake, Drought, Gift, Silver, Inspiration, Nutrients, Growth,
        Research, Epiphany, Anima, Gauranlen, Calm, Throttling, Echo, Predators,
        Flotsam, ShipCrash, Rats, Aggression, DrySpell, Jitter, Embers, Bulk,
        Arms, Exotic, Chains, Shaman, Imperial, Tribute
    }

    internal sealed partial class EventOffer
    {
        // Show the delivery method on the row and the cargo in the trader menu.
        // Unknown trader kinds retain the caravan or orbital symbol.
        internal EventGlyph VariantIcon
        {
            get
            {
                if(Trader==null)return Icon;
                string id=Trader.defName;
                switch(id.Substring(id.LastIndexOf('_')+1))
                {
                    case "BulkGoods": return EventGlyph.Bulk;
                    case "CombatSupplier":
                    case "WarMerchant": return EventGlyph.Arms;
                    case "Exotic": return EventGlyph.Exotic;
                    case "PirateMerchant":
                    case "Slaver": return EventGlyph.Chains;
                    case "ShamanMerchant": return EventGlyph.Shaman;
                    case "TraderGeneral":
                    case "Empire": return EventGlyph.Imperial;
                    case "TributeCollector": return EventGlyph.Tribute;
                    default: return Icon;
                }
            }
        }

        private static EventGlyph WeatherIcon(WeatherDef weather)
        {
            // Check precipitation on the definition so custom weather works too.
            string id=weather.defName;
            bool Has(string part) => id.IndexOf(part,StringComparison.OrdinalIgnoreCase)>=0;
            if(weather.snowRate>0 || Has("snow") || Has("blizzard"))return EventGlyph.Snow;
            if(Has("thunder") || Has("flashstorm") || Has("lightning"))return EventGlyph.Storm;
            if(weather.rainRate>0 || Has("rain"))return EventGlyph.Rain;
            if(Has("fog") || Has("mist"))return EventGlyph.Fog;
            if(Has("wind") || Has("sandstorm") || Has("dust"))return EventGlyph.Wind;
            return Has("clear") || Has("sunny") ? EventGlyph.Clear : EventGlyph.Clouds;
        }
    }

    internal static partial class RogueUI
    {
        private static readonly Texture2D eventSymbols = ContentFinder<Texture2D>.Get("RimRogue/EventSymbols");

        internal static void EventIcon(Rect area, EventGlyph glyph) =>
            Paint(area, (int)glyph % 16 * 64, (int)glyph / 16 * 64, 64, 64, Color.white, eventSymbols);

        internal static FloatMenuOption EventOption(string label, EventGlyph glyph, string hint, Action select)
        {
            int x = (int)glyph % 16, y = (int)glyph / 16;
            return new FloatMenuOption(label, select, eventSymbols, Color.white)
            {
                iconTexCoords = new Rect(x / 16f, 1 - (y + 1) / 8f, 1 / 16f, 1 / 8f),
                tooltip = new TipSignal(hint)
            };
        }
    }
}
