using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed partial class EventOffer
    {
        private const string VeePackage="vanillaexpanded.vee", LeoPackage="leo.eventsexpanded";

        // Only independent home-map incidents. A mixed outcome requires confirmation
        // and is excluded from both random pools, even if its letter looks positive.
        private sealed class Expansion
        {
            internal readonly string id,effect;
            internal readonly EventGlyph icon;
            internal readonly int price,days;
            internal readonly Pool? pool;
            internal bool Vanilla => id.StartsWith("VEE_",StringComparison.Ordinal);
            internal Expansion(string id,int price,int days,EventGlyph icon,Pool? pool,string effect)
            {
                this.id=id; this.price=price; this.days=days;
                this.icon=icon; this.pool=pool; this.effect=effect;
            }
        }

        private static readonly Dictionary<string,Expansion> expansions=new Expansion[]
        {
            new Expansion("VEE_CropSprout",100,5,EventGlyph.Crops,Pool.Positive,
                "A patch of wild crops sprouts on suitable soil."),
            new Expansion("VEE_AnimalPodCrash",75,5,EventGlyph.AnimalRescue,Pool.Positive,
                "A wounded animal crashes nearby. Treat it before it dies."),
            new Expansion("VEE_Cargopodsapparel",125,5,EventGlyph.Apparel,Pool.Positive,
                "Recover random worn clothing from a cargo pod."),
            new Expansion("VEE_Cargopodsweapons",225,10,EventGlyph.Weapons,Pool.Positive,
                "A cargo pod delivers random weapons in varying condition."),
            new Expansion("VEE_CaravanAnimalsWanderIn",350,15,EventGlyph.PackAnimals,Pool.Positive,
                "Pack animals join the colony carrying goods from a lost caravan."),
            new Expansion("VEE_BattleAnimalsWanderIn",275,10,EventGlyph.BattleAnimals,Pool.Positive,
                "A group of combat animals joins. You must keep them fed."),
            new Expansion("VEE_WildMenWanderIn",175,10,EventGlyph.WildPeople,null,
                "Several wild people enter the map. Taming them takes work."),
            new Expansion("VEE_HuntingParty",75,5,EventGlyph.Hunters,null,
                "Visitors hunt local wildlife. They may take game you need."),
            new Expansion("VEE_MeteoriteShower",325,15,EventGlyph.Shower,null,
                "Several meteorites strike nearby. Impacts can kill pawns and damage buildings."),
            new Expansion("VEE_ShuttleCrash",275,10,EventGlyph.ShuttleCrash,null,
                "A shuttle crashes with survivors, salvage and flammable fuel. Expect injuries and impact damage."),
            new Expansion("VEE_SpaceBattle",300,15,EventGlyph.SpaceBattle,null,
                "Wreckage from an orbital battle falls across the map. Watch for explosions and salvage."),
            new Expansion("VEE_PsychicStimulation",200,7,EventGlyph.Stimulation,Pool.Positive,
                "A psychic wave fills recreation for one age group."),
            new Expansion("VEE_PsychicOverdrive",300,10,EventGlyph.Overdrive,Pool.Positive,
                "A psychic wave boosts work speed for one gender."),
            new Expansion("VEE_PsychicHum",75,5,EventGlyph.Hum,Pool.Negative,
                "A disturbing hum affects half the free colonists on this map."),
            new Expansion("VEE_ManhunterSingleArrival",40,5,EventGlyph.Manhunter,Pool.Negative,
                "A single manhunting animal enters the map."),
            new Expansion("VEE_Earthquake",75,10,EventGlyph.Quake,Pool.Negative,
                "An earthquake of unpredictable strength can damage your settlement."),
            new Expansion("VEE_Drought",75,10,EventGlyph.Drought,Pool.Negative,
                "Rain stops, outdoor crops struggle and fires spread faster."),
            new Expansion("LE_Gift",150,10,EventGlyph.Gift,Pool.Positive,
                "A friendly faction sends supplies as a gift."),
            new Expansion("LE_SilverShower",8,10,EventGlyph.Silver,Pool.Positive,
                "A shattered pod scatters silver across the map. The amount scales with threat points."),
            new Expansion("LE_MassInspiration",400,15,EventGlyph.Inspiration,Pool.Positive,
                "Several eligible colonists receive inspirations at once."),
            new Expansion("LE_NutrientRain",200,10,EventGlyph.Nutrients,Pool.Positive,
                "A brief rain immediately advances plant growth across the map."),
            new Expansion("LE_VegetativeSpurt",250,10,EventGlyph.Growth,Pool.Positive,
                "Plants grow faster for the duration of the spurt."),
            new Expansion("LE_ResearchBreakthrough",325,15,EventGlyph.Research,Pool.Positive,
                "Advance a current research project by 10–20%."),
            new Expansion("LE_SuddenEpiphany",225,10,EventGlyph.Epiphany,Pool.Positive,
                "A colonist gains a level in a randomly chosen eligible skill."),
            new Expansion("LE_AnimaBloom",300,15,EventGlyph.Anima,Pool.Positive,
                "New anima grass sprouts around an existing anima tree."),
            new Expansion("LE_GauranlenBloom",225,15,EventGlyph.Gauranlen,Pool.Positive,
                "Gauranlen connections stop decaying and pruning speeds up."),
            new Expansion("LE_PsychicCalm",200,7,EventGlyph.Calm,Pool.Positive,
                "Reduce social fights and prisoner unrest temporarily."),
            new Expansion("LE_MechanoidThrottling",250,10,EventGlyph.Throttling,null,
                "Slow nearby mechanoids and weaken their aim and fire rate, including friendly mechs."),
            new Expansion("LE_PsychicEcho",100,7,EventGlyph.Echo,null,
                "Double the effect of both good and bad mood thoughts."),
            new Expansion("LE_PredatorPasses",75,5,EventGlyph.Predators,null,
                "A group of hungry predators passes through your territory."),
            new Expansion("LE_WashedUpFlotsam",150,10,EventGlyph.Flotsam,null,
                "River debris brings supplies, remains and possible survivors."),
            new Expansion("LE_ShipCrash",225,15,EventGlyph.ShipCrash,null,
                "Orbital wreckage and an escape pod strike the map. Be ready for a threat."),
            new Expansion("LE_RatInfestation",50,5,EventGlyph.Rats,Pool.Negative,
                "Rats swarm your stored food."),
            new Expansion("LE_PsychicAggression",50,5,EventGlyph.Aggression,Pool.Negative,
                "Inflame social conflict and prisoner resistance."),
            new Expansion("LE_DrySpell",50,10,EventGlyph.DrySpell,Pool.Negative,
                "Clear skies persist and plants grow more slowly."),
            new Expansion("LE_DimensionalJitter",75,10,EventGlyph.Jitter,Pool.Negative,
                "Pawns can teleport short distances without warning."),
            new Expansion("LE_EmberFallout",75,10,EventGlyph.Embers,Pool.Negative,
                "Falling embers burn exposed pawns and can ignite unroofed crops, items and structures."),
        }.ToDictionary(e=>e.id);

        private static bool From(IncidentDef d,string package) =>
            string.Equals(d?.modContentPack?.PackageIdPlayerFacing,package,StringComparison.OrdinalIgnoreCase);

        internal static IncidentDef ExpansionIncident(string id)
        {
            if(!expansions.TryGetValue(id,out var entry))return null;
            var d=FindDef(id);
            return From(d,entry.Vanilla?VeePackage:LeoPackage) && d.category!=null &&
                d.targetTags?.Contains(IncidentTargetTagDefOf.Map_PlayerHome)==true &&
                !d.targetTags.Contains(IncidentTargetTagDefOf.World) ? d : null;
        }

        private static IEnumerable<EventOffer> ExpansionOffers(Map map)
        {
            foreach(var e in expansions.Values)
            {
                var def=ExpansionIncident(e.id);
                if(def==null || def.baseChance<=0f)continue;
                int price=e.price;
                if(e.id=="LE_SilverShower")
                {
                    // Leo drops roughly a quarter of the threat points in silver
                    // (minimum 100). Discount the shop rate by 20% for collection.
                    Rand.PushState();
                    try {price=Math.Max(price,TrialWealth.Round(StorytellerUtility.DefaultThreatPointsNow(map)/50d));}
                    finally {Rand.PopState();}
                }
                yield return Native(e.id,e.Vanilla?"Vanilla Events Expanded":"Leo - Events",
                    def.LabelCap,price,e.days,e.icon,e.effect,e.id,e.pool!=Pool.Positive);
            }
        }

        // Both mods can disable incidents after definitions have loaded. Check
        // again at purchase, including when the player left a confirmation open.
        private static string ExpansionBlock(IncidentDef d,Map map)
        {
            if(ExpansionIncident(d.defName)!=d || d.baseChance<=0f || d.Worker.BaseChanceThisGame<=0f)
                return "Event disabled";
            if(d.defName=="VEE_PsychicHum" && map.mapPawns.FreeColonistsCount<2)
                return "Needs 2 colonists";
            if(d.gameCondition!=null)
            {
                if(GameCondition.MapExcludedByFilter(d.gameCondition,map))return "Unsupported map";
                var active=new List<GameCondition>();
                map.gameConditionManager.GetAllGameConditionsAffectingMap(map,active);
                foreach(var c in active)
                {
                    if(c.def==d.gameCondition)return "Already active";
                    if(!c.def.CanCoexistWith(d.gameCondition) || !d.gameCondition.CanCoexistWith(c.def))
                        return "Wait for "+c.def.label+" to end";
                }
            }
            // VEE shares a world-wide growth multiplier with its multi-stage events.
            if(d.defName=="VEE_Drought" &&
                (Find.Maps.Any(m=>m.gameConditionManager.ConditionIsActive(d.gameCondition) ||
                    m.gameConditionManager.ActiveConditions.Any(c=>PurpleCondition(c.def.defName))) ||
                 Find.World.gameConditionManager.ActiveConditions.Any(c=>PurpleCondition(c.def.defName))))
                return "Climate event active";
            if((d.defName=="VEE_Drought" || d.defName=="LE_DrySpell" || d.defName=="LE_VegetativeSpurt") &&
                map.gameConditionManager.ActiveConditions.Any(c=>c.def.defName is "VEE_Drought" or "LE_DrySpell" or "LE_VegetativeSpurt"))
                return "Plant event active";
            return null;
        }

        private static bool PurpleCondition(string name) =>
            name is "VEE_Whiteout" or "VEE_Scorch" or "VEE_LongNight" or "VEE_PsychicBloom" or "PsychicRain";

        internal static string ExpansionTrialBlock(string id,Map map)
        {
            Rand.PushState();
            try
            {
                var def=ExpansionIncident(id);
                if(def?.gameCondition?.defName!=id || !(def.Worker is IncidentWorker_MakeGameCondition))
                    return "Missing event condition";
                return IncidentBlock(def,map,false);
            }
            catch(Exception e){Report(id,e);return "Event unavailable";}
            finally {Rand.PopState();}
        }
    }
}
