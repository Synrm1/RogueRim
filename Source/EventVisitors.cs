using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimRogue
{
    internal sealed partial class EventOffer
    {
        private static IEnumerable<Pawn> Relatives(Pawn colonist) =>
            colonist.relations.FamilyByBlood.Concat(colonist.relations.DirectRelations
                .Where(link=>link.def.familyByBloodRelation || link.def==PawnRelationDefOf.Spouse)
                .Select(link=>link.otherPawn)).Distinct().Where(p=>p!=null && p!=colonist && !p.Dead && !p.Discarded &&
                !p.Spawned && p.ParentHolder==null && p.RaceProps.Humanlike && !p.Downed && !p.IsSlave &&
                !p.IsPrisoner && p.HostFaction==null && p.Faction!=Faction.OfPlayer && p.Faction?.leader!=p &&
                p.Faction?.HostileTo(Faction.OfPlayer)!=true && Find.WorldPawns.Contains(p) &&
                Find.WorldPawns.GetSituation(p)==WorldPawnSituation.Free && !QuestUtility.IsReservedByQuestOrQuestBeingGenerated(p));

        private static IEnumerable<Pawn> WithFamily(Map m) =>
            m.mapPawns.FreeColonistsSpawned.Where(p=>p.relations!=null && Relatives(p).Any());

        private static QuestScriptDef Invitation => DefDatabase<QuestScriptDef>.GetNamedSilentFail("RimRogue_Invitation");
        private static string JoinBlock(Map map,bool family)
        {
            if(Invitation==null)return "Join request unavailable";
            if(!map.IsPlayerHome || map.Tile.Layer!=Find.WorldGrid.Surface)return "Requires a surface home";
            if(family && !WithFamily(map).Any())return "No available relative";
            return Invitation.CanRun(StorytellerUtility.DefaultThreatPointsNow(map),map) ? null : "Cannot receive visitors";
        }

        private static bool RequestJoiner(Map map,bool family)
        {
            var slate=new Slate();
            slate.Set("map",map);
            slate.Set("points",StorytellerUtility.DefaultThreatPointsNow(map));
            if(family)
            {
                if(!WithFamily(map).TryRandomElement(out var host) || !Relatives(host).TryRandomElement(out var relative))return false;
                slate.Set("rimRogueRelative",relative);
            }
            return QuestUtility.GenerateQuestAndMakeAvailable(Invitation,slate)!=null;
        }

        private static IEnumerable<PawnGroupMakerParms> Companies(Map map)
        {
            float budget=Math.Max(350f,Math.Min(1200f,StorytellerUtility.DefaultThreatPointsNow(map)*.65f));
            foreach(var f in Find.FactionManager.AllFactionsVisible)
            {
                if(f.IsPlayer || f.defeated || f.temporary || f.HostileTo(Faction.OfPlayer) || !f.def.humanlikeFaction ||
                    f.def.pawnGroupMakers?.Any(g=>g?.kindDef==PawnGroupKindDefOf.Combat)!=true)continue;
                var p=new PawnGroupMakerParms{tile=map.Tile,faction=f,groupKind=PawnGroupKindDefOf.Combat,
                    points=budget,generateFightersOnly=true};
                if(PawnGroupMakerUtility.TryGetRandomPawnGroupMaker(p,out _,false))yield return p;
            }
        }

        private static bool Arrival(Map map,out IntVec3 spot) =>
            CellFinder.TryFindRandomEdgeCellWith(c=>c.Standable(map) && !c.Fogged(map) &&
                map.reachability.CanReachColony(c),map,.5f,out spot);
        private static string MercenaryBlock(Map map)
        {
            if(!map.IsPlayerHome || map.Biome.inVacuum)return "Requires a habitable home";
            if(!Companies(map).Any())return "No friendly company";
            return Arrival(map,out _) ? null : "No path into colony";
        }
        private static bool HireMercenaries(Map map)
        {
            if(!Arrival(map,out var spot) || !Companies(map).TryRandomElement(out var p))return false;
            var group=PawnGroupMakerUtility.GeneratePawns(p,false).ToList();
            if(group.Count==0)return false;
            foreach(var pawn in group)GenSpawn.Spawn(pawn,CellFinder.RandomSpawnCellForPawnNear(spot,map,8),map);
            LordMaker.MakeNewLord(p.faction,new MercenaryDuty(RogueRun.Live.Hero.Position),map,group);
            Find.LetterStack.ReceiveLetter("Mercenary Company",group.Count+" fighters from "+p.faction.Name+
                " have arrived to defend this map for three days.",LetterDefOf.PositiveEvent,group[0]);
            return true;
        }
    }

    // Use the game's normal join offer, charity rules, timeout and accept/reject signals.
    // Only the pawn supplied to this particular quest is customized.
    public sealed class InvitationRoot : QuestNode_Root_WandererJoin_WalkIn
    {
        public override Pawn GeneratePawn_NewTemp(Map map)
        {
            if(QuestGen.slate.TryGet("rimRogueRelative",out Pawn family))return family;
            var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Villager,
                tile:map.Tile,forceGenerateNewPawn:true,developmentalStages:DevelopmentalStage.Adult,
                validatorPostGear:p=>p.skills?.skills.Any(s=>!s.TotallyDisabled)==true));
            var skills=pawn.skills.skills.Where(s=>!s.TotallyDisabled).OrderByDescending(s=>s.Level).ToList();
            // Account for innate skill offsets without erasing existing experience.
            var best=skills.FirstOrDefault(s=>s.Level>=13 || s.levelInt+13-s.Level<=20) ?? skills.First();
            if(best.Level<13)best.EnsureMinLevelWithMargin(Math.Min(20,best.levelInt+13-best.Level));
            if(!pawn.IsWorldPawn())Find.WorldPawns.PassToWorld(pawn);
            return pawn;
        }
    }

    public sealed class MercenaryDuty : LordJob
    {
        private IntVec3 post;
        public MercenaryDuty(){}
        internal MercenaryDuty(IntVec3 post){this.post=post;}
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref post,"guardPost");
        }
        public override StateGraph CreateGraph()
        {
            var graph=new StateGraph();
            var guard=new LordToil_HuntEnemies(post);
            var leave=new LordToil_ExitMap();
            graph.AddToil(guard);
            graph.AddToil(leave);
            var done=new Transition(guard,leave);
            done.AddTrigger(new Trigger_TicksPassed(3*GenDate.TicksPerDay));
            done.AddPreAction(new TransitionAction_EndAllJobs());
            graph.AddTransition(done);
            return graph;
        }
    }
}
