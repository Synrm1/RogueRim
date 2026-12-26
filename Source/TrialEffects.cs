using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private static IEnumerable<GameConditionDef> Conditions(Trial t)
        {
            if(t.conditionIncident!=null)yield return EventOffer.ExpansionIncident(t.conditionIncident)?.gameCondition;
            if(t.id=="longwinter") yield return GameConditionDefOf.ColdSnap;
            if(t.id=="longwinter" || t.id=="night" || t.id=="apocalypse") yield return GameConditionDefOf.Eclipse;
            if(t.id is "longwinter" or "winter" or "heavenswrath") yield return GameConditionDefOf.VolcanicWinter;
            if(t.id is "toxic" or "apocalypse" or "heavenswrath" or "horsemen") yield return GameConditionDefOf.ToxicFallout;
            if(t.id is "drone" or "heavenswrath" or "horsemen") yield return GameConditionDefOf.PsychicDrone;
            if(t.id is "flare" or "apocalypse" or "blackout" or "bastion") yield return DefDatabase<GameConditionDef>.GetNamedSilentFail("SolarFlare");
            if(t.id=="nightterror" && ModsConfig.AnomalyActive) yield return GameConditionDefOf.UnnaturalDarkness;
        }

        private static string ConditionRequirement(Trial t,Map map)
        {
            if(t.conditionIncident!=null && EventOffer.ExpansionTrialBlock(t.conditionIncident,map) is string blocked)return blocked;
            var active=new List<GameCondition>();
            map.gameConditionManager.GetAllGameConditionsAffectingMap(map,active);
            foreach(var d in Conditions(t))
            {
                if(d==null)return "Missing game condition";
                foreach(var a in active)
                    if(a.def==d || !a.def.CanCoexistWith(d) || !d.CanCoexistWith(a.def))
                        return "Wait for "+a.def.label+" to end";
            }
            return null;
        }

        private bool StartConditions(Trial t,Map map,TrialState trials)
        {
            try
            {
                // The destination after a gravship flight can have different rules.
                if(t.conditionIncident!=null && ConditionRequirement(t,map)!=null)return false;
                var stages=Conditions(t);
                if(t.id=="horsemen") stages=stages.Take((Now-trials.start)/(3*Day)).Skip(trials.conditions.Count);
                foreach(var def in stages)
                {
                    if(t.id=="horsemen" && map.gameConditionManager.ConditionIsActive(def))return false;
                    // Allow one polling interval for the trial to settle before natural expiration.
                    var condition=GameConditionMaker.MakeCondition(def,TrialTime(trials)+251);
                    if(condition is GameCondition_PsychicEmanation drone)
                    {
                        drone.gender=hero.gender;
                        drone.level=PsychicDroneLevel.BadHigh;
                    }
                    // RegisterCondition adds to the map before running a mod's Init.
                    // Track it first so the caller can clean up a failed start.
                    trials.conditions.Add(condition.uniqueID);
                    map.gameConditionManager.RegisterCondition(condition);
                    if(!map.gameConditionManager.ActiveConditions.Contains(condition))return false;
                }
                return TrialConditionsIntact(map,trials);
            }
            catch(Exception ex) when(t.conditionIncident!=null)
            {
                EventOffer.Report(t.conditionIncident,ex);
                return false;
            }
        }

        private static bool TrialConditionsIntact(Map map,TrialState trials) => map!=null && map.IsPlayerHome &&
            (trials.id=="horsemen" && trials.conditions.Count==0 || EffectsActive(map,trials));

        private static bool EffectsActive(Map map,TrialState trials) => trials.conditions.Count>0 &&
            trials.conditions.All(id=>map.gameConditionManager.ActiveConditions.Any(c=>c.uniqueID==id && !c.Expired));

        private static void EndConditions(TrialState state)
        {
            if(state.conditions.Count==0)return;
            var map=Find.Maps.FirstOrDefault(m=>m.uniqueID==state.mapId);
            if(map==null)return;
            foreach(var c in map.gameConditionManager.ActiveConditions.Where(c=>state.conditions.Contains(c.uniqueID)).ToList())
                c.End();
        }

        // The raid hook runs synchronously inside TryExecute. Keep the pawns
        // attached to their own wave, even if two trials attack the same map.
        private TrialState spawningTrialRaid;
        private bool LaunchTrialRaid(Map map,TrialState state)
        {
            if(state.id=="breach")return BreachContainment(map,state);
            if(!CanRaid(map))return false;
            // A faction or edge spawn can fail to resolve. Only retry a rejected
            // incident when it generated no attackers.
            for(int attempt=0;attempt<3;attempt++)
            {
                int previous=state.raiders.Count;
                if(TryWave(map,state))
                {
                    if(state.raiders.Count==previous) return false;
                    state.wave++;
                    state.nextWave=Now+Trial.Get(state.id).WaveDays*Day;
                    return true;
                }
                if(state.raiders.Count!=previous) break;
            }
            return false;
        }
        private bool TryWave(Map map,TrialState state)
        {
            var def=IncidentDefOf.RaidEnemy;
            var parms=StorytellerUtility.DefaultParmsNow(def.category,map);
            parms.forced=true;
            parms.points=WavePoints(state.raidPoints,state.wave);
            parms.raidStrategy=RaidStrategyDefOf.ImmediateAttack;
            parms.raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn;
            var trial=Trial.Get(state.id);
            if(state.id is "livingdead" or "nightterror")return LaunchEntities(map,state,parms.points);
            if(state.id=="hunt")return LaunchPredators(map,state,parms.points);
            if(trial.SpecialistRaid && !PlanSpecialists(trial,parms,state.wave))return false;
            if(state.id=="scrap")
            {
                parms.faction=Find.FactionManager.OfMechanoids;
                if(parms.faction==null)return false;
            }
            spawningTrialRaid=state;
            try
            {
                return def.Worker.TryExecute(parms);
            }
            finally {spawningTrialRaid=null;}
        }

        internal void TrialRaid(IncidentParms parms,List<Pawn> pawns)
        {
            var state=spawningTrialRaid;
            if(state==null || pawns.NullOrEmpty() || parms.target!=TrialMap(state))return;
            state.raiders.AddRange(pawns);
            if(Trial.Get(state.id).SpecialistRaid)EquipSpecialists(state,pawns);
        }
        internal void TrialDamage(Pawn pawn)
        {
            if(Running("flawless") is TrialState perfect && perfect.raiders.Count>0 && pawn.IsFreeColonist)
                perfect.hurt=true;
            if(pawn==hero && Running("untouched") is TrialState state && state.raiders.Count>0)
                state.hurt=true;
        }
        private static bool AttackersRemain(Map map,TrialState state) => state.raiders.Any(p=>
            p!=null && !p.Dead && !p.Downed && (p.HostileTo(Faction.OfPlayer) || p.InAggroMentalState) && p.MapHeld==map);

        private static void RecordClearedWave(Map map,TrialState state)
        {
            if(state.raiders.Count>0 && !AttackersRemain(map,state))
            {
                state.progress=state.wave;
                state.raiders.Clear();
            }
        }
        private void TrackRaids(Map map,Trial t,TrialState state)
        {
            RecordClearedWave(map,state);
            if(UsesCombatCasts(state) && TrialTime(state)>0) CastInBattle(map,state);
            if(TrialTime(state)==0 || state.wave>=state.goal || Now<state.nextWave)return;
            if(t.WaveDays==0 && !t.Simultaneous && state.raiders.Count>0)return;
            if(!LaunchTrialRaid(map,state))state.nextWave=Now+GenDate.TicksPerHour;
        }

        private void SuspendAnomaly()
        {
            foreach(var key in wallet.shardUpgrades.Keys)
            {
                var k=key.Split('/');
                if(k[0]=="a")
                {
                    var def=DefDatabase<AbilityDef>.GetNamedSilentFail(k[1]);
                    if(def!=null && hero.abilities.GetAbility(def)!=null)hero.abilities.RemoveAbility(def);
                }
                else if(k[0]=="t")
                {
                    var trait=hero.story.traits.allTraits.FirstOrDefault(a=>a.def.defName==k[1] && a.Degree==int.Parse(k[2]));
                    if(trait!=null)hero.story.traits.RemoveTrait(trait);
                }
                else if(k[0]=="v")
                {
                    var effect=hero.health.hediffSet.hediffs.FirstOrDefault(h=>h.def.defName==k[1]);
                    if(effect!=null)hero.health.RemoveHediff(effect);
                }
            }
            hero.Notify_DisabledWorkTypesChanged();
        }
    }
}
