using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed class EventOffer
    {
        internal readonly string Group, Name;
        internal readonly int Price;
        internal readonly Func<Map, bool> Execute;
        internal EventOffer(string group, string name, int price, Func<Map, bool> execute)
        { Group = group; Name = name; Price = price; Execute = execute; }

        internal static IEnumerable<EventOffer> For(Map map)
        {
            foreach (var weather in map.Biome.baseWeatherCommonalities.Where(w => w.commonality > 0).Select(w => w.weather).Distinct().OrderBy(d => d.label))
                yield return new EventOffer("Weather", weather.LabelCap, 50, m =>
                {
                    if (m.weatherDecider.ForcedWeather != null || m.weatherManager.curWeather == weather ||
                        !weather.temperatureRange.Includes(m.mapTemperature.OutdoorTemp)) return false;
                    m.weatherManager.TransitionTo(weather);
                    return true;
                });

            foreach (var faction in Find.FactionManager.AllFactionsVisible.Where(f => !f.IsPlayer && !f.defeated && !f.HostileTo(Faction.OfPlayer)))
                foreach (var kind in faction.def.caravanTraderKinds.Distinct().OrderBy(d => d.label))
                    yield return new EventOffer("Caravans", kind.LabelCap + " · " + faction.Name, 100,
                        m => !faction.defeated && !faction.HostileTo(Faction.OfPlayer) && Incident(IncidentDefOf.TraderCaravanArrival, m, kind, faction));

            foreach (var kind in DefDatabase<TraderKindDef>.AllDefs.Where(k => k.orbital && k.CalculatedCommonality > 0).OrderBy(k => k.label))
                yield return new EventOffer("Orbital traders", kind.LabelCap, 200, m => Incident(IncidentDefOf.OrbitalTraderArrival, m, kind));

            foreach (var gender in new[] {Gender.Female, Gender.Male})
            {
                yield return new EventOffer("Psychic pulses", "Psychic soothe · " + gender.GetLabel(), 250, m => Pulse(m, gender, true));
                yield return new EventOffer("Psychic pulses", "Psychic drone · " + gender.GetLabel(), 250, m => Pulse(m, gender, false));
            }
            yield return new EventOffer("Quests", "Random quest offer", 50, m => Incident(IncidentDefOf.GiveQuest_Random, m));
        }

        private static bool Incident(IncidentDef def, Map map, TraderKindDef trader = null, Faction faction = null)
        {
            IIncidentTarget target = def.targetTags.Contains(IncidentTargetTagDefOf.World) ? (IIncidentTarget)Find.World : map;
            var parms = StorytellerUtility.DefaultParmsNow(def.category, target);
            parms.forced = true;
            parms.traderKind = trader;
            parms.faction = faction;
            return def.Worker.CanFireNow(parms) && def.Worker.TryExecute(parms);
        }

        private static bool Pulse(Map map, Gender gender, bool positive)
        {
            var def = DefDatabase<IncidentDef>.GetNamed(positive ? "PsychicSoothe" : "PsychicDrone");
            var parms = StorytellerUtility.DefaultParmsNow(def.category, map);
            parms.forced = true;
            if (map.gameConditionManager.ConditionIsActive(GameConditionDefOf.PsychicDrone) ||
                map.gameConditionManager.ConditionIsActive(GameConditionDefOf.PsychicSoothe) ||
                !def.Worker.CanFireNow(parms)) return false;
            int duration = (int)Math.Round(def.durationDays.RandomInRange * GenDate.TicksPerDay);
            if (positive) new Soothe {def = def}.Apply(parms, map, duration, gender);
            else new Drone {def = def}.Apply(parms, map, duration, gender);
            return true;
        }

        private sealed class Soothe : IncidentWorker_PsychicSoothe
        {
            internal void Apply(IncidentParms p, Map m, int ticks, Gender g) => DoConditionAndLetter(p, m, ticks, g, p.points);
        }
        private sealed class Drone : IncidentWorker_PsychicDrone
        {
            internal void Apply(IncidentParms p, Map m, int ticks, Gender g) => DoConditionAndLetter(p, m, ticks, g, p.points);
        }
    }

    public sealed partial class RogueRun
    {
        internal bool BuyEvent(EventOffer offer)
        {
            if (!Here || offer == null || RP < offer.Price || !offer.Execute(hero.Map)) return false;
            wallet.rp -= offer.Price;
            return true;
        }

        internal long GenePrice(GeneDef def)
        {
            decimal cost = Math.Max(0, def.biostatCpx) * 100m;
            if (cost == 0) return 0;
            for (int i = 0; i < genePurchases && cost <= int.MaxValue; i++) cost *= 1.2m;
            return (long)decimal.Ceiling(cost);
        }

        internal bool BuyGene(GeneDef def)
        {
            if (!Here || !ModsConfig.BiotechActive || def == null || !AllowedGene(def) || hero.genes == null || hero.genes.HasGene(def) ||
                (def.prerequisite != null && !hero.genes.HasActiveGene(def.prerequisite))) return false;
            long price = GenePrice(def);
            if (price > RP || hero.genes.AddGene(def, true) == null) return false;
            wallet.rp -= (int)price;
            genePurchases++;
            return true;
        }
    }
}
