using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimRogue
{
    internal static partial class Hooks
    {
        static void Harvested(Pawn __0,Thing __1)
        {
            if(__0?.Faction==Faction.OfPlayer && __1?.def?.IsNutritionGivingIngestible==true)
                RogueRun.Live?.TrialCount("harvest",__1.stackCount);
        }
        static void Recruited(Pawn __0,Faction __1)
        {
            if(__1==Faction.OfPlayer && __0.IsFreeColonist) RogueRun.Live?.TrialRecruit(__0);
        }
        static void SettlementBefore(Settlement __0,out bool __state)
        {
            __state=(RogueRun.Live?.Running("base")!=null || RogueRun.Live?.Running("conquer")!=null) && __0.Faction?.HostileTo(Faction.OfPlayer)==true &&
                __0.Map?.mapPawns.FreeColonistsSpawned.Count>0;
        }
        static void SettlementGone(Settlement __0,bool __state)
        {
            if(!__state || !__0.Destroyed)return;
            RogueRun.Live?.TrialCount("base",1);
            RogueRun.Live?.MarkTrial("conquer",__0.ID.ToString());
        }
        static void RaidStarted(IncidentWorker_Raid __instance,IncidentParms __0,List<Pawn> __1,bool __2,bool __result)
        {
            if(!__result || __2 || !(__instance is IncidentWorker_RaidEnemy))return;
            var run=RogueRun.Live;
            run?.RememberRaid(__1);
            run?.RecordRaiders(__1);
            run?.TrialRaid(__0,__1);
        }
        static void TrialHurt(Pawn __instance,DamageInfo __0,float __1)
        {
            if(__1<=0)return;
            var run=RogueRun.Live;
            run?.TrialDamage(__instance);
            if(__0.Instigator!=null && __instance.HostileTo(Faction.OfPlayer))
                run?.CheckAttack(__0.Instigator,false);
        }
        static void MoodBreak(Pawn ___pawn,bool __result,bool __4)
        {
            if(__result && __4 && ___pawn.IsFreeColonist) RogueRun.Live?.TrialViolation("breaks","mental break");
        }
        static void Ate(Thing __instance,Pawn __0)
        {
            if(__0?.IsFreeColonist!=true)return;
            RogueRun.Live?.CheckDiet(__instance);
            if(RogueRun.Recreational(__instance.def))
                RogueRun.Live?.TrialViolation("drugs","recreational drug use");
        }
        static bool CastBlocked(Ability a)
        {
            var run=RogueRun.Live;
            return run!=null && run.Hero==a.pawn && run.CastRestricted(a.def);
        }
        static void CastAllowed(Psycast __instance,ref AcceptanceReport __result)
        {
            if(CastBlocked(__instance))__result="Psycasts suspended by Rogue Trial";
        }
        static void DisablePsycast(Psycast __instance,ref string __0,ref bool __result)
        {
            if(CastBlocked(__instance)){__result=true;__0="Psycasts suspended by Rogue Trial";}
        }
    }

    public sealed partial class RogueRun
    {
        internal static bool Recreational(ThingDef d) => d?.ingestible?.drugCategory==DrugCategory.Social ||
            d?.ingestible?.drugCategory==DrugCategory.Hard;
        internal void TrialCount(string key,float amount)
        {
            if(amount>0 && Running(key) is TrialState state && TrialTime(state)>0) state.progress+=amount;
        }
        internal void TrialViolation(string key,string reason)
        {
            if(Running(key) is TrialState state && TrialTime(state)>0) FinishTrial(state,false,reason);
        }
        internal void RecordRaiders(List<Pawn> pawns)
        {
            if(pawns!=null) foreach(var pawn in pawns)
                if(pawn?.RaceProps.Humanlike==true)formerRaiders.Add(pawn.thingIDNumber);
        }
        internal void TrialRecruit(Pawn pawn)
        {
            if(ResolvingInstantMiracle)
            {
                // The rescue trial also polls the roster. Remove the pending
                // rescue so it cannot bypass the exclusion on the next tick.
                formerRaiders.Remove(pawn.thingIDNumber);
                Running("refuge")?.rescued.Remove(pawn.thingIDNumber);
                return;
            }
            if(formerRaiders.Remove(pawn.thingIDNumber))MarkTrial("raider",pawn.thingIDNumber.ToString());
            var trials=Running("refuge");
            if(trials!=null && trials.rescued.Remove(pawn.thingIDNumber) && !trials.recruits.Contains(pawn.thingIDNumber))
            {
                trials.recruits.Add(pawn.thingIDNumber);
                TrialCount("refuge",1);
            }
            trials=Running("recruits");
            if(trials!=null && !trials.recruits.Contains(pawn.thingIDNumber))
            {
                trials.recruits.Add(pawn.thingIDNumber);
                TrialCount("recruits",1);
            }
        }
        internal void TrialProduct(Thing item,RecipeDef recipe)
        {
            if(ActiveCount==0)return;
            if(item is Pawn mech && recipe!=null && !recipe.mechResurrection && recipe.gestationCycles>0 &&
                StarterMech.TierFor(recipe) is MechTier.High or MechTier.Ultra)
                MarkTrial("heavymech",mech.thingIDNumber.ToString());
            Made(item,recipe);
            if(item.def==ThingDefOf.ComponentIndustrial)TrialCount("components",item.stackCount);
            if(item.def.IsMedicine)TrialCount("medicine",item.stackCount);
            if(!item.TryGetQuality(out var q)) return;
            if(q>=QualityCategory.Masterwork)TrialCount("master",1);
            if(q==QualityCategory.Legendary)TrialCount("legend",1);
        }
    }
}
