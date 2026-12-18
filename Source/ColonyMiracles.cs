using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    [DefOf]
    internal static class MiracleDefs
    {
        public static HediffDef RimRogue_GoldenAge;
        public static GameConditionDef RimRogue_Paradise;
        static MiracleDefs() => DefOfHelper.EnsureInitializedInCtor(typeof(MiracleDefs));
    }

    internal static partial class Hooks
    {
        // Use the viewed colony's outdoor temperature, leaving indoor heating and the world climate intact.
        static void ParadiseTemperature(Map ___map,ref float __result)
        {
            if(___map?.gameConditionManager?.ConditionIsActive(MiracleDefs.RimRogue_Paradise)==true)
                __result=21f;
        }
    }

    public sealed partial class RogueRun
    {
        private int goldenAgeUntil;
        private static string DaysRemaining(int ticks) => Math.Max(1,(int)Math.Ceiling(ticks/(double)Day))+"d remaining";

        private static bool GrowCrops(Map map)
        {
            bool changed=false;
            foreach(var plant in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant).OfType<Plant>())
            {
                if(!plant.sown || plant.Growth>=1f || !plant.def.plant.Harvestable)continue;
                plant.Growth=1f;
                changed=true;
            }
            return changed;
        }

        private static bool InspireColony()
        {
            bool changed=false;
            foreach(var pawn in Colonists())
            {
                var handler=pawn.mindState?.inspirationHandler;
                if(handler==null || handler.Inspired || pawn.needs?.mood==null)continue;
                var def=handler.GetRandomAvailableInspirationDef();
                if(def!=null && handler.TryStartInspiration(def,"Divine Inspiration",false))changed=true;
            }
            return changed;
        }

        private bool BeginGoldenAge()
        {
            if(!Colonists().Any())return false;
            goldenAgeUntil=Now+15*Day;
            ApplyGoldenAge();
            return true;
        }

        private void ApplyGoldenAge()
        {
            // Late recruits share the original deadline.
            foreach(var pawn in Colonists())
            {
                if(pawn.health.hediffSet.HasHediff(MiracleDefs.RimRogue_GoldenAge))continue;
                var boon=pawn.health.AddHediff(MiracleDefs.RimRogue_GoldenAge);
                boon.TryGetComp<HediffComp_Disappears>().ticksToDisappear=goldenAgeUntil-Now;
            }
        }

        private bool RecruitPrisoners()
        {
            bool changed=false;
            foreach(var pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_PrisonersOfColony.ToList())
            {
                if(!pawn.RaceProps.Humanlike || pawn.guest?.Recruitable!=true || pawn.IsSubhuman ||
                    pawn.IsQuestLodger() || WildManUtility.IsWildMan(pawn))continue;
                RecruitUtility.Recruit(pawn,Faction.OfPlayer,hero);
                if(pawn.IsFreeColonist) changed=true;
            }
            return changed;
        }

        private static bool StartParadise(Map map)
        {
            var climate=GameConditionMaker.MakeCondition(MiracleDefs.RimRogue_Paradise,60*Day);
            map.gameConditionManager.RegisterCondition(climate);
            return map.gameConditionManager.ActiveConditions.Contains(climate);
        }

        private static bool MakePeace()
        {
            bool changed=false;
            var player=Faction.OfPlayer;
            foreach(var faction in Find.FactionManager.AllFactionsListForReading.ToList())
            {
                if(faction.IsPlayer || faction.defeated || !faction.HasGoodwill ||
                    faction.def.PermanentlyHostileTo(player.def) || player.def.PermanentlyHostileTo(faction.def))continue;
                int before=faction.PlayerGoodwill;
                if(before>=0 || Find.GoodwillSituationManager.GetMaxGoodwill(faction)<0)continue;
                // The natural goodwill bonus varies with the proposed gain. Find the
                // smallest gift that actually reaches neutral after rounding.
                int gain=1;
                while(gain < -before && faction.CalculateAdjustedGoodwillChange(player,gain)<-before)gain++;
                faction.TryAffectGoodwillWith(player,gain,false,false);
                if(faction.PlayerGoodwill>before)changed=true;
            }
            return changed;
        }

        private bool ConvertColony()
        {
            bool changed=false;
            var faith=hero.Ideo;
            foreach(var pawn in Colonists())
            {
                if(pawn.ideo==null || pawn.Ideo==faith)continue;
                pawn.ideo.SetIdeo(faith);
                if(pawn.Ideo==faith)changed=true;
            }
            return changed;
        }

        private static bool RestoreMechs(Map map)
        {
            bool changed=false;
            foreach(var corpse in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>().ToList())
            {
                var mech=corpse.InnerPawn;
                if(mech==null || !mech.RaceProps.IsMechanoid || mech.Faction!=Faction.OfPlayer || !mech.Dead)continue;
                if(ResurrectionUtility.TryResurrect(mech,new ResurrectionParams{
                    restoreMissingParts=true,gettingScarsChance=0f,noLord=true
                }))changed=true;
            }
            foreach(var mech in map.mapPawns.SpawnedColonyMechs.ToList())
            {
                var set=mech.health.hediffSet;
                foreach(var part in set.GetMissingPartsCommonAncestors().ToList())
                {
                    mech.health.RestorePart(part.Part);
                    changed=true;
                }
                foreach(var injury in set.hediffs.OfType<Hediff_Injury>().ToList())
                {
                    mech.health.RemoveHediff(injury);
                    changed=true;
                }
                if(MechRepairUtility.IsMissingWeapon(mech))
                {
                    MechRepairUtility.GenerateWeapon(mech);
                    changed=true;
                }
                var battery=mech.needs?.TryGetNeed<Need_MechEnergy>();
                if(battery!=null && battery.CurLevel<battery.MaxLevel)
                {
                    battery.CurLevel=battery.MaxLevel;
                    changed=true;
                }
            }
            return changed;
        }

        private bool ReadyGravship(Map map)
        {
            bool changed=false;
            foreach(var engine in map.listerBuildings.AllBuildingsColonistOfClass<Building_GravEngine>())
            {
                if(engine.cooldownCompleteTick>Now)
                {
                    engine.cooldownCompleteTick=Now;
                    changed=true;
                }
                foreach(var facility in engine.GravshipComponents)
                {
                    if(!facility.parent.Spawned || !facility.Props.providesFuel || !facility.CanBeActive)continue;
                    var tank=facility.parent.TryGetComp<CompRefuelable>();
                    if(tank==null || tank.FuelPercentOfMax>=1f)continue;
                    float before=tank.Fuel;
                    tank.Refuel(tank.Props.fuelCapacity-before);
                    if(tank.Fuel>before)changed=true;
                }
            }
            return changed;
        }
    }
}
