using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private bool GravshipInFlight => board.flightStart>=0;

        private bool WaitForLanding(Trial t,TrialState state)
        {
            if((t.Raid || t.Calamity || t.id=="pandora") && state.mapId==board.flightFrom)return true;
            // Don't count missing passengers as departures, or an empty map as a failed hold.
            return t.rule==TrialRule.Hold || t.id is "wealth" or "migration" or "solo" or "deathless"
                or "delegate" or "shepherd" or "school" or "refuge";
        }

        internal void TrialsDepart(Map origin,bool movingHome)
        {
            if(GravshipInFlight)return;
            board.flightStart=Now;
            // A launch from an anchored settlement without the protagonist leaves its trials in place.
            board.flightFrom=movingHome ? origin.uniqueID : -1;
            if(!movingHome)return;
            foreach(var state in board.active.ToArray())
            {
                if(state.mapId!=board.flightFrom)continue;
                var t=Trial.Get(state.id);
                if(t.Raid)
                {
                    // Check the actual wave before Odyssey despawns the defenders and attackers.
                    // The last enemy may have fallen since our previous 250-tick check.
                    RecordClearedWave(origin,state);
                    if(state.raiders.Count>0)
                        FinishTrial(state,false,"left by gravship during an active attack");
                    else CheckTrial(state);
                }
                if(t.Calamity && board.active.Contains(state))
                {
                    if(!TrialConditionsIntact(origin,state))
                    {
                        FinishTrial(state,false,"condition ended early");
                        continue;
                    }
                    EndConditions(state);
                    state.conditions.Clear();
                }
            }
        }

        internal void TrialsLand(Map destination)
        {
            if(destination==null)return;
            MarkTrial("nomad",destination.Biome?.defName);
            if(!GravshipInFlight)return;
            int from=board.flightFrom;
            int elapsed=Math.Max(0,Now-board.flightStart);
            // Resolve deadlines crossed since the previous poll before counting the new map.
            foreach(var state in board.active.ToArray())
                if(TrialTime(state)==0 && WaitForLanding(Trial.Get(state.id),state))CheckTrial(state);
            board.flightStart=board.flightFrom=-1;
            foreach(var state in board.active.ToArray())
            {
                var t=Trial.Get(state.id);
                if(t.rule==TrialRule.Hold && state.holdSince>=0)state.holdSince+=elapsed;
                if(state.mapId!=from || (!t.Raid && !t.Calamity && t.id!="pandora"))continue;
                state.mapId=destination.uniqueID;
                if(t.Calamity && !StartConditions(t,destination,state))
                    FinishTrial(state,false,"could not resume calamity after landing");
            }
            // The departing map can remain a home. Never count cached ship wealth on both maps.
            if(Running("wealth")!=null)
                foreach(var map in Find.Maps)
                    if(map.IsPlayerHome)map.wealthWatcher.ForceRecount();
        }
    }
}
