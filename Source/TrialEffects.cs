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
            if(t.id=="night" || t.id=="apocalypse") yield return GameConditionDefOf.Eclipse;
            if(t.id=="winter") yield return GameConditionDefOf.VolcanicWinter;
            if(t.id=="toxic" || t.id=="apocalypse") yield return GameConditionDefOf.ToxicFallout;
            if(t.id=="drone") yield return GameConditionDefOf.PsychicDrone;
            if(t.id=="flare" || t.id=="apocalypse") yield return DefDatabase<GameConditionDef>.GetNamedSilentFail("SolarFlare");
        }

        private static bool CanStartConditions(Trial t,Map map)
        {
            var active=new List<GameCondition>();
            map.gameConditionManager.GetAllGameConditionsAffectingMap(map,active);
            return Conditions(t).All(d=>d!=null && !active.Any(a=>a.def==d ||
                !a.def.CanCoexistWith(d) || !d.CanCoexistWith(a.def)));
        }

        private bool StartConditions(Trial t,Map map)
        {
            foreach(var def in Conditions(t))
            {
                // Allow one polling interval for the trial to settle before natural expiration.
                var condition=GameConditionMaker.MakeCondition(def,t.days*Day+251);
                if(condition is GameCondition_PsychicEmanation drone)
                {
                    drone.gender=hero.gender;
                    drone.level=PsychicDroneLevel.BadHigh;
                }
                map.gameConditionManager.RegisterCondition(condition);
                if(!map.gameConditionManager.ActiveConditions.Contains(condition))return false;
                trials.conditions.Add(condition.uniqueID);
            }
            return ConditionsIntact(map);
        }

        private bool ConditionsIntact(Map map) => map!=null && map.IsPlayerHome &&
            trials.conditions.All(id=>map.gameConditionManager.ActiveConditions.Any(c=>c.uniqueID==id && !c.Expired));

        private void EndConditions(TrialState state=null)
        {
            state=state??trials;
            if(state.conditions.Count==0)return;
            var map=Find.Maps.FirstOrDefault(m=>m.uniqueID==state.mapId);
            if(map==null)return;
            foreach(var c in map.gameConditionManager.ActiveConditions.Where(c=>state.conditions.Contains(c.uniqueID)).ToList())
                c.End();
        }

        private bool spawningTrialRaid;
        private bool LaunchTrialRaid(Map map)
        {
            if(!CanRaid(map))return false;
            var def=IncidentDefOf.RaidEnemy;
            var parms=StorytellerUtility.DefaultParmsNow(def.category,map);
            parms.forced=true;
            parms.points=Math.Max(100f,trials.raidPoints)*(1f+.2f*trials.wave);
            spawningTrialRaid=true;
            try
            {
                if(!def.Worker.TryExecute(parms))return false;
                trials.wave++;
                trials.nextWave=trials.start+trials.wave*5*Day;
                return true;
            }
            finally {spawningTrialRaid=false;}
        }

        internal void TrialRaid(IncidentParms parms,List<Pawn> pawns)
        {
            if(pawns.NullOrEmpty() || parms.target!=TrialMap)return;
            if(!spawningTrialRaid && trials.id!="last" && trials.id!="untouched" && trials.id!="defense")return;
            if(trials.raiders.Count==0) trials.hurt=false;
            trials.raiders.AddRange(pawns);
        }
        internal void TrialDamage(Pawn pawn)
        {
            if(pawn==hero && trials.id=="untouched" && trials.raiders.Count>0) trials.hurt=true;
        }
        private void TrackRaids(Map map)
        {
            if(trials.raiders.Count>0 && !trials.raiders.Any(p=>p!=null && !p.Dead && !p.Downed &&
                p.HostileTo(Faction.OfPlayer) && (p.MapHeld==map || p.Spawned)) &&
                !GenHostility.AnyHostileActiveThreatToPlayer(map))
            {
                if(trials.id=="wrath") trials.progress=trials.wave;
                else if(!trials.hurt) trials.progress++;
                trials.raiders.Clear();
            }
            if(TrialTime==0)return;
            if(trials.id=="horde" && trials.raiders.Count==0 && trials.wave<3 && trials.progress>=trials.wave)
                LaunchTrialRaid(map);
            if(trials.id=="wrath" && trials.wave<6 && Now>=trials.nextWave) LaunchTrialRaid(map);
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
