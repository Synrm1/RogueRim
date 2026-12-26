using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimRogue
{
    internal static partial class Hooks
    {
        private static void ObserveTrials(Action<Type,string,string,string> watch)
        {
            ObserveTrialWarnings(watch);
            ObserveMilestones(watch);
            watch(typeof(Building_FermentingBarrel),"TakeOutBeer",nameof(TrialBeer),null);
            watch(typeof(Frame),"CompleteConstruction",nameof(BuiltFrame),nameof(BeforeTrialFrame));
            watch(typeof(Mineable),"DestroyMined",nameof(AfterMining),nameof(BeforeMining));
            watch(typeof(Pawn_RecordsTracker),"Increment",nameof(TamedAnimal),null);
            watch(typeof(TradeDeal),"TryExecute",nameof(AfterTrade),nameof(BeforeTrade));
            watch(typeof(Caravan_PathFollower),"TryEnterNextPathTile",nameof(AfterTravel),nameof(BeforeTravel));
            watch(typeof(Pawn_RelationsTracker),"AddDirectRelation",nameof(NewCouple),null);
            watch(typeof(TendUtility),"DoTend",null,nameof(Treatment));
            watch(typeof(Bill_Medical),"Notify_IterationCompleted",null,nameof(Operation));
            if(ModsConfig.IdeologyActive)
            {
                watch(typeof(Pawn_IdeoTracker),"SetIdeo",nameof(AfterConversion),nameof(BeforeConversion));
                watch(typeof(RitualOutcomeEffectWorker_FromQuality),"GetOutcome",nameof(RitualResult),null);
            }
            if(ModsConfig.RoyaltyActive)
            {
                watch(typeof(QuestPart_GiveRoyalFavor),"Notify_QuestSignalReceived",nameof(QuestHonor),null);
                watch(typeof(Tradeable_RoyalFavor),"ResolveTrade",nameof(TributeHonor),null);
            }
            if(ModsConfig.AnomalyActive)
                watch(typeof(ResearchManager),"FinishProject",nameof(AfterResearch),null);
            if(ModsConfig.OdysseyActive)
            {
                watch(typeof(WorldComponent_GravshipController),"TakeoffEnded",null,nameof(LeavingByGravship));
                watch(typeof(WorldComponent_GravshipController),"LandingEnded",nameof(Landed),nameof(BeforeLanding));
            }
        }

        static void BeforeTrialFrame(Frame __instance,out (Map map,IntVec3 cell) __state) =>
            __state=(__instance.Map,__instance.Position);
        static void BuiltFrame(Frame __instance,Pawn __0,(Map map,IntVec3 cell) __state)
        {
            if(__instance.Destroyed && __0?.Faction==Faction.OfPlayer)
            {
                var run=RogueRun.Live;
                // Floors finish as terrain, so there is no building to pass to the workshop.
                if(__instance.def.entityDefToBuild is TerrainDef floor)
                {
                    if(run?.Running("build")==null || __state.map==null ||
                        !(floor.IsFloor || floor.designationCategory==DesignationCategoryDefOf.Floors)) return;
                    var grid=__state.map.terrainGrid;
                    var cell=__state.cell;
                    var placed=floor.isFoundation ? grid.FoundationAt(cell) :
                        floor.temporary ? grid.TempTerrainAt(cell) : grid.TopTerrainAt(cell);
                    if(placed==floor) run.TrialCount("build",1);
                    return;
                }
                var def=__instance.def.entityDefToBuild as ThingDef;
                run?.Built(def);
                if(run!=null && run.ActiveCount>0 && __state.map!=null && def!=null)
                    run.WorkshopProduct(__state.cell.GetFirstThing(__state.map,def));
            }
        }

        // Compare actual stacks, including yield merged into a stack on the ground.
        private static int Stock(Map map,ThingDef def) => map.listerThings.ThingsOfDef(def).Sum(t=>t.stackCount);
        static void BeforeMining(Mineable __instance,Pawn __0,out (Map map,ThingDef def,int count) __state)
        {
            __state=default;
            if(__0?.Faction!=Faction.OfPlayer || RogueRun.Live?.Running("mine")==null)return;
            var def=__instance.def.building?.mineableThing;
            Map map=__instance.Map;
            if(def!=null && map!=null)__state=(map,def,Stock(map,def));
        }
        static void AfterMining((Map map,ThingDef def,int count) __state)
        {
            if(__state.map!=null)RogueRun.Live?.TrialCount("mine",Stock(__state.map,__state.def)-__state.count);
        }
        static void TamedAnimal(RecordDef __0,Pawn ___pawn)
        {
            if(__0==RecordDefOf.AnimalsTamed && ___pawn.IsFreeColonist)RogueRun.Live?.TrialCount("tame",1);
        }

        static void BeforeTrade(TradeDeal __instance,out float __state)
        {
            __state=0;
            if(RogueRun.Live?.Running("sales")==null || TradeSession.giftMode || TradeSession.TradeCurrency!=TradeCurrency.Silver)return;
            foreach(var item in __instance.AllTradeables)
                if(!item.IsCurrency && item.ActionToDo==TradeAction.PlayerSells)
                    __state+=Math.Abs(item.CountToTransfer)*item.GetPriceFor(TradeAction.PlayerSells);
        }
        static void AfterTrade(bool __result,bool __0,float __state)
        {
            if(!__result || !__0 || TradeSession.giftMode)return;
            var run=RogueRun.Live;
            run?.TrialViolation("embargo","trade completed");
            run?.TrialCount("sales",__state);
        }
        static void BeforeTravel(Caravan ___caravan,out PlanetTile __state) => __state=___caravan.Tile;
        static void AfterTravel(Caravan ___caravan,PlanetTile __state)
        {
            if(___caravan.IsPlayerControlled && __state.Valid && ___caravan.Tile.Valid && ___caravan.Tile!=__state)
                RogueRun.Live?.TrialCount("travel",1);
        }
        static void NewCouple(Pawn ___pawn,PawnRelationDef __0,Pawn __1)
        {
            if(__0!=PawnRelationDefOf.Lover || !___pawn.IsFreeColonist || __1?.IsFreeColonist!=true)return;
            var run=RogueRun.Live;
            if(run?.Running("lovers")!=null && !___pawn.relations.FamilyByBlood.Contains(__1))
                run.TrialCount("lovers",1);
        }
        static void Treatment(Pawn __0,Pawn __1,Medicine __2) =>
            RogueRun.Live?.CheckTreatment(__0,__1,__2!=null);
        static void Operation(Bill_Medical __instance,Pawn __0,List<Thing> __1) =>
            RogueRun.Live?.CheckTreatment(__0,__instance.GiverPawn,__1?.Any(t=>t.def.IsMedicine)==true);

        static void BeforeConversion(Pawn ___pawn,out Ideo __state) => __state=___pawn.Ideo;
        static void AfterConversion(Pawn ___pawn,Ideo __0,Ideo __state)
        {
            var run=RogueRun.Live;
            if(run==null || run.ResolvingInstantMiracle || run.Running("convert")==null || __state==null || __state==__0 || __0==null ||
                ___pawn==run.Hero || ___pawn.Ideo!=__0 || __0!=run.Hero.Ideo || ___pawn.MapHeld==null)return;
            run.MarkTrial("convert",___pawn.thingIDNumber.ToString());
        }
        static void RitualResult(LordJob_Ritual __1,RitualOutcomePossibility __result)
        {
            if(__result?.Positive==true && __1?.lord?.faction==Faction.OfPlayer && __1.Ritual?.ideo!=null)
                RogueRun.Live?.MarkTrial("ritual",__1.lord.loadID.ToString());
        }
        static void QuestHonor(QuestPart_GiveRoyalFavor __instance,Signal __0)
        {
            if(__0.tag!=__instance.inSignal || RogueRun.Live?.Running("honor")==null)return;
            var recipient=__instance.giveToAccepter ? __instance.quest?.AccepterPawn : __instance.giveTo;
            if(recipient==null)__0.args.TryGetArg("CHOSEN",out recipient);
            if(recipient?.IsFreeColonist==true && recipient.royalty!=null)
                RogueRun.Live.TrialCount("honor",__instance.amount);
        }
        static void TributeHonor(Tradeable_RoyalFavor __instance)
        {
            if(__instance.ActionToDo==TradeAction.PlayerBuys && TradeSession.playerNegotiator?.IsFreeColonist==true)
                RogueRun.Live?.TrialCount("honor",Math.Abs(__instance.CountToTransfer));
        }
        static void AfterResearch(ResearchProjectDef __0)
        {
            if(__0.knowledgeCost>0 && __0.IsFinished) RogueRun.Live?.MarkTrial("forbidden",__0.defName);
        }
        // TakeoffEnded abandons unanchored maps. LandingEnded clears the controller's map.
        static void LeavingByGravship(Map ___map,Gravship ___gravship,bool ___mapHasGravAnchor)
        {
            var run=RogueRun.Live;
            if(run!=null && ___map!=null && ___gravship!=null)
                run.TrialsDepart(___map,!___mapHasGravAnchor || ___gravship.ContainsPawn(run.Hero));
        }
        static void BeforeLanding(Map ___map,out Map __state) => __state=___map;
        static void Landed(Map __state) => RogueRun.Live?.TrialsLand(__state);
    }
}
