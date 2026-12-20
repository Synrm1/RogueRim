using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed partial class EventOffer
    {
        private static IncidentDef FindDef(string key) => DefDatabase<IncidentDef>.GetNamedSilentFail(key);
        private static EventOffer Native(string key,string group,string name,int price,int days,EventGlyph icon,string text,
            string incident,bool risky=false,Faction faction=null,TraderKindDef trader=null)
        {
            var def=FindDef(incident);
            bool forced=days==0;
            return new EventOffer(key,group,name,price,days,icon,text,
                m=>IncidentBlock(def,m,forced,faction,trader),m=>
                {
                    var p=Parameters(def,m,forced,faction,trader);
                    return def.Worker.CanFireNow(p) && def.Worker.TryExecute(p);
                },risky,faction!=null ? FactionKey(faction)+"/"+trader?.defName : trader?.defName,faction,trader);
        }

        // Keep faction preferences across worlds without confusing different factions
        // using the same template or a reused world-object ID.
        private static string FactionKey(Faction faction)
        {
            int ordinal=Find.FactionManager.AllFactions.Count(f=>f.def==faction.def && f.loadID<faction.loadID);
            return faction.def.defName+"/"+ordinal;
        }

        private static IncidentParms Parameters(IncidentDef def,Map map,bool forced=false,Faction faction=null,TraderKindDef trader=null)
        {
            IIncidentTarget target=def.targetTags.Contains(IncidentTargetTagDefOf.World) ? (IIncidentTarget)Find.World : map;
            var p=StorytellerUtility.DefaultParmsNow(def.category,target);
            p.forced=forced;
            if(faction!=null)p.faction=faction;
            if(trader!=null)p.traderKind=trader;
            return p;
        }

        private static string IncidentBlock(IncidentDef def,Map map,bool forced,Faction faction=null,TraderKindDef trader=null)
        {
            if(def?.category==null || def.targetTags==null)return "Event not installed";
            if(expansions.ContainsKey(def.defName) && ExpansionBlock(def,map) is string unavailable)return unavailable;
            var p=Parameters(def,map,forced,faction,trader);
            if(!def.TargetAllowed(p.target))return "Unsupported map";
            if(faction!=null)
            {
                if(faction.defeated || faction.temporary || !Find.FactionManager.AllFactions.Contains(faction))return "Faction unavailable";
                if(trader!=null && faction.HostileTo(Faction.OfPlayer))return "Caravan is hostile";
                if(trader==null && (!faction.HostileTo(Faction.OfPlayer) ||
                    (def.Worker is IncidentWorker_PawnsArrive arrival && !arrival.FactionCanBeGroupSource(faction,p,false))))
                    return "Faction cannot raid here";
            }
            if(!forced)
            {
                if(def.category==IncidentCategoryDefOf.ThreatBig && !Find.Storyteller.difficulty.allowBigThreats)return "Major threats disabled";
                if(def.allowedBiomes?.Count>0 && !def.allowedBiomes.Contains(map.Biome) || def.disallowedBiomes?.Contains(map.Biome)==true)
                    return "Unsuitable biome";
                if(GenDate.DaysPassedSinceSettle<def.earliestDay)return "Requires day "+def.earliestDay;
                if(p.points>0 && p.points<def.minThreatPoints)return "Needs "+def.minThreatPoints+" threat points";
            }
            if(def==IncidentDefOf.RaidFriendly && !Find.FactionManager.AllFactionsVisible.Any(f=>!f.IsPlayer && !f.defeated &&
                f.PlayerRelationKind==FactionRelationKind.Ally))return "Requires an ally";
            if(def.Worker.CanFireNow(p))return null;
            switch(def.defName)
            {
                case "RaidFriendly":return "No eligible aid or attack";
                case "HerdMigration":return "No suitable herd or route";
                case "Infestation":return "No infestation site";
                case "MeteoriteImpact":return "No suitable impact site";
                case "AmbrosiaSprout":return "No suitable ground";
                default:return "Conditions not met";
            }
        }

        private static IEnumerable<ThingDef> OrePool()
        {
            var resources=new[]{ThingDefOf.Gold,ThingDefOf.Jade,ThingDefOf.Silver,ThingDefOf.Uranium,ThingDefOf.Plasteel};
            return DefDatabase<ThingDef>.AllDefs.Where(d=>d.mineable && !d.MadeFromStuff && d.building?.mineableThing!=null && !d.building.mineablePreventMeteorite &&
                resources.Contains(d.building.mineableThing)).GroupBy(d=>d.building.mineableThing).Select(g=>g.First());
        }

        private sealed class PreciousImpact : IncidentWorker_MeteoriteImpact
        {
            protected override List<Thing> GenerateMeteorContents(IncidentParms parms)
            {
                var ore=OrePool().RandomElement();
                return Enumerable.Range(0,ThingSetMaker_Meteorite.MineablesCountRange.RandomInRange)
                    .Select(_=>ThingMaker.MakeThing(ore)).ToList();
            }
        }

        internal enum Pool { Positive, Negative, Void }
        private static EventOffer Random(string key,string name,int price,int days,Pool pool,EventGlyph icon,string text) =>
            new EventOffer(key,pool==Pool.Void?"Anomaly":"Random events",name,price,days,icon,text,
                m=>PoolBlock(m,pool),m=>DrawIncident(m,pool,true),pool!=Pool.Positive);

        private static string PoolBlock(Map m,Pool pool) => DrawIncident(m,pool,false) ? null :
            pool==Pool.Void ? "No eligible major threat" : "No eligible "+(pool==Pool.Positive?"positive":"negative")+" event";

        // Evaluate loaded definitions at draw time. A broken or context-specific mod incident
        // must not disable other valid entries or prevent a purchase from being checked.
        internal static bool DrawIncident(Map map,Pool pool,bool execute)
        {
            var defs=DefDatabase<IncidentDef>.AllDefsListForReading.ToList();
            if(execute)defs.Shuffle();
            foreach(var d in defs)
            {
                try
                {
                    if(pool==Pool.Void ? !(d.IsAnomalyIncident && d.category==IncidentCategoryDefOf.ThreatBig) :
                        !MatchesEvent(d,pool==Pool.Positive))continue;
                    if(d.targetTags==null || !d.TargetAllowed(map) || d.Worker.BaseChanceThisGame<=0f)continue;
                    if(expansions.ContainsKey(d.defName) && ExpansionBlock(d,map)!=null)continue;
                    var p=StorytellerUtility.DefaultParmsNow(d.category,map);
                    if(d.Worker.CanFireNow(p) && (!execute || d.Worker.TryExecute(p)))return true;
                }
                catch(Exception e){Report(d.defName,e);}
            }
            return false;
        }

        internal static void Report(string key,Exception error) =>
            Log.WarningOnce("[Rim Rogue] Event "+key+" is unavailable. "+error,GenText.StableStringHash("RimRogue.Event."+key));

        internal static bool MatchesEvent(IncidentDef def, bool positive)
        {
            if(From(def,VeePackage) || From(def,LeoPackage))
                return expansions.TryGetValue(def.defName,out var entry) && entry.pool==(positive?Pool.Positive:Pool.Negative);
            if (def.category == null || def.category == IncidentCategoryDefOf.Special ||
                def.category == IncidentCategoryDefOf.GiveQuest) return false;
            if (def.letterDef == LetterDefOf.PositiveEvent) return positive;
            if (def.letterDef == LetterDefOf.NegativeEvent || def.letterDef == LetterDefOf.ThreatSmall ||
                def.letterDef == LetterDefOf.ThreatBig || def.category == IncidentCategoryDefOf.ThreatSmall ||
                def.category == IncidentCategoryDefOf.ThreatBig) return !positive;
            // Some core workers choose a letter in code instead of declaring it on the def.
            switch (def.defName)
            {
                case "ResourcePodCrash": case "PsychicSoothe": case "SelfTame":
                case "FarmAnimalsWanderIn": case "WandererJoin": return positive;
                case "PsychicDrone": case "ShortCircuit": case "CropBlight": return !positive;
                default: return false;
            }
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

}
