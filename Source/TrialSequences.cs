using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private bool BeginTrialThreat(Trial t,Map map,TrialState state)
        {
            if(t.id=="pandora")
            {
                if(!DrawMisfortune(map,true))return false;
                state.progress=1;
                state.nextWave=Now+3*Day;
                return true;
            }
            if(t.id=="horsemen")
            {
                state.nextWave=Now+9*Day;
                return TrialOutbreak(map,true);
            }
            if(!t.Raid)return true;
            if(!LaunchTrialRaid(map,state))return false;
            // A second camp or army may need a different entry cell. Don't lose track
            // of an existing force if a later one needs to retry on the next poll.
            if(t.Simultaneous)
                while(state.wave<state.goal && LaunchTrialRaid(map,state)){}
            return true;
        }

        private static bool DrawMisfortune(Map map,bool execute)
        {
            if(!execute)Rand.PushState();
            try{return EventOffer.DrawIncident(map,EventOffer.Pool.Negative,execute);}
            finally{if(!execute)Rand.PopState();}
        }

        private static bool TrialOutbreak(Map map,bool execute)
        {
            if(!execute)Rand.PushState();
            try
            {
                foreach(string key in new[]{"Disease_Flu","Disease_Plague"})
                {
                    var incident=DefDatabase<IncidentDef>.GetNamedSilentFail(key);
                    if(incident==null || !incident.TargetAllowed(map))continue;
                    var parms=StorytellerUtility.DefaultParmsNow(incident.category,map);
                    parms.forced=true;
                    if(incident.Worker.CanFireNow(parms) && (!execute || incident.Worker.TryExecute(parms)))return true;
                }
                return false;
            }
            finally{if(!execute)Rand.PopState();}
        }

        private bool CheckSequence(Trial t,Map map,TrialState state)
        {
            if(map==null || !map.IsPlayerHome){FinishTrial(state,false,"home lost");return false;}
            if(TrialTime(state)==0)return true;
            if(t.id=="horsemen")
            {
                int due=Math.Min(2,(Now-state.start)/(3*Day));
                if(state.conditions.Count<due && !StartConditions(t,map,state))
                {FinishTrial(state,false,"the next disaster could not begin");return false;}
            }
            else if(state.progress<state.goal && Now>=state.nextWave)
            {
                if(!RaidsEnabled){FinishTrial(state,false,"threats disabled");return false;}
                if(DrawMisfortune(map,true))
                {
                    state.progress++;
                    state.nextWave=Now+3*Day;
                }
                else state.nextWave=Now+GenDate.TicksPerHour;
            }
            return true;
        }

        private static IEnumerable<Pawn> Escapees(Map map) =>
            map.listerBuildings.AllBuildingsColonistOfClass<Building_HoldingPlatform>()
                .Select(b=>b.HeldPawn).Where(p=>p!=null && !p.DeadOrDowned && p.HostileTo(Faction.OfPlayer)
                    && p.TryGetComp<CompHoldingPlatformTarget>()?.CurrentlyHeldOnPlatform==true);

        private static IncidentDef EntityAttack(string id) =>
            DefDatabase<IncidentDef>.GetNamedSilentFail(id=="livingdead" ? "ShamblerAssault" : "SightstealerSwarm");

        private static string EntityRequirement(Trial t,Map map)
        {
            if(!ModsConfig.AnomalyActive || Faction.OfEntities==null)return "Requires Anomaly";
            if(t.id=="breach")return Escapees(map).Take(2).Count()==2 ? null : "Requires 2 mobile hostile entities on holding platforms";
            var incident=EntityAttack(t.id);
            if(incident==null || !incident.TargetAllowed(map))return "Cannot spawn these entities here";
            if(t.id=="nightterror" && GameConditionDefOf.UnnaturalDarkness==null)return "Missing unnatural darkness";
            return null;
        }

        private static bool BreachContainment(Map map,TrialState state)
        {
            var escapees=Escapees(map).ToList();
            if(escapees.Count<2)return false;
            foreach(var pawn in escapees)
            {
                var comp=pawn.TryGetComp<CompHoldingPlatformTarget>();
                if(!comp.CurrentlyHeldOnPlatform)continue;
                comp.Escape(false);
                if(pawn.Spawned)state.raiders.Add(pawn);
            }
            if(state.raiders.Count==0)return false;
            state.wave=1;
            Find.LetterStack.ReceiveLetter("Containment Breach",state.raiders.Count+" entities have escaped containment.",
                LetterDefOf.ThreatBig,state.raiders);
            return true;
        }

        private bool LaunchEntities(Map map,TrialState state,float points)
        {
            var def=EntityAttack(state.id);
            if(def==null || !def.TargetAllowed(map))return false;
            var parms=StorytellerUtility.DefaultParmsNow(def.category,map);
            parms.forced=true;
            parms.points=points;
            parms.faction=Faction.OfEntities;
            // The sightstealer worker is not a raid worker. Take a snapshot so a
            // pre-existing or unrelated monster can never hold the trial open.
            var existing=new HashSet<Pawn>(map.mapPawns.AllPawnsSpawned);
            if(!def.Worker.TryExecute(parms))return false;
            foreach(var pawn in map.mapPawns.AllPawnsSpawned)
                if(!existing.Contains(pawn) && (state.id=="livingdead" ? pawn.IsShambler :
                    pawn.kindDef==PawnKindDefOf.Sightstealer || pawn.TryGetComp<CompSightstealer>()!=null))
                    state.raiders.Add(pawn);
            return true;
        }

        // Use RimWorld's stored human-edible nutrition, excluding unharvested plants.
        private static (int count,int rooms,float mood,float days) PromisedStats()
        {
            var people=People;
            int housed=0;
            float mood=0,food=0;
            foreach(var p in people)
            {
                var room=p.ownership?.OwnedBed?.GetRoom();
                if(room?.Role==RoomRoleDefOf.Bedroom && room.GetStat(RoomStatDefOf.Impressiveness)>=50)housed++;
                mood+=p.needs?.mood?.CurLevel ?? 0;
                food+=p.needs?.food?.FoodFallPerTick*Day ?? 0;
            }
            float stored=Find.Maps.Where(m=>m.IsPlayerHome).Sum(m=>m.resourceCounter.TotalHumanEdibleNutrition);
            return (people.Count,housed,mood/Math.Max(1,people.Count),stored/Math.Max(1f,food));
        }

        private void CheckPromisedLand(TrialState state)
        {
            var s=PromisedStats();
            if(s.count<20 || s.rooms<s.count || s.mood<.85f || s.days<30f)state.holdSince=-1;
            else if(state.holdSince<0)state.holdSince=Now;
            state.progress=state.holdSince<0 ? 0 : (Now-state.holdSince)/(float)Day;
        }
    }
}
