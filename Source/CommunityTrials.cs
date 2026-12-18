using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private string CommunityRequirement(Trial t)
        {
            if(t.id=="raider")return null;
            var group=Colonists();
            if(group.Count<2)return "Requires a companion";
            switch(t.id)
            {
                case "shepherd": return group.Count>=5 ? null : "Requires 5 colonists";
                case "school": return group.Count>=TrialTarget(t) ? null : "Requires "+TrialTarget(t)+" colonists";
                case "lovers": return group.Any(p=>p.DevelopmentalStage.Adult() && group.Any(o=>o!=p && o.DevelopmentalStage.Adult() &&
                    !p.relations.FamilyByBlood.Contains(o) && !LovePartnerRelationUtility.LovePartnerRelationExists(p,o))) ? null : "Requires unrelated adults who are not already partners";
                case "home": return group.Count(p=>p.needs?.mood!=null)>=10 ? null : "Requires 10 colonists with moods";
                case "generation": return ModsConfig.BiotechActive && group.Count(p=>p!=hero && !p.DevelopmentalStage.Adult())>=TrialTarget(t) ? null : "Requires "+TrialTarget(t)+" young companions";
                case "civilization": return group.Count>=30 ? null : "Requires 30 colonists";
                default: return null;
            }
        }

        private void StartCommunity(Trial t,TrialState trials)
        {
            if(t.id=="shepherd") trials.recruits=Colonists().Select(p=>p.thingIDNumber).ToList();
            if(t.id=="school") foreach(var p in Colonists()) RecordMastery(p,trials);
        }

        private void RecordMastery(Pawn p,TrialState trials)
        {
            trials.recruits.Add(p.thingIDNumber);
            if(p.skills==null) return;
            foreach(var s in p.skills.skills)
                if(s.Level>=20) trials.priorMastery.Add(p.thingIDNumber+"/"+s.def.defName);
        }

        // Reassign a multi-skilled expert when someone else can only fill their slot.
        private int NewMasters(List<Pawn> group,TrialState trials)
        {
            var experts=new Dictionary<SkillDef,Pawn>();
            bool Match(Pawn p,HashSet<SkillDef> seen)
            {
                if(p.skills==null) return false;
                foreach(var s in p.skills.skills)
                {
                    if(!trials.newMastery.Contains(p.thingIDNumber+"/"+s.def.defName) || !seen.Add(s.def)) continue;
                    if(experts.TryGetValue(s.def,out var other) && !Match(other,seen)) continue;
                    experts[s.def]=p;
                    return true;
                }
                return false;
            }
            foreach(var p in group)
            {
                if(!trials.recruits.Contains(p.thingIDNumber)) RecordMastery(p,trials);
                // Natural skill decay after reaching 20 does not revoke the achievement.
                if(p.skills!=null)
                    foreach(var s in p.skills.skills)
                    {
                        if(s.Level<20) continue;
                        string key=p.thingIDNumber+"/"+s.def.defName;
                        if(!trials.priorMastery.Contains(key) && !trials.newMastery.Contains(key)) trials.newMastery.Add(key);
                    }
                Match(p,new HashSet<SkillDef>());
                if(experts.Count==5) break;
            }
            return experts.Count;
        }

        internal void CheckWork(Pawn p)
        {
            if(p==hero) TrialViolation("delegate","the protagonist started work");
        }

        internal void CheckCombat(Pawn p)
        {
            if(p==hero && Running("defense") is TrialState trials && trials.raiders.Count>0 && p.MapHeld==TrialMap(trials))
                trials.hurt=true;
        }

        internal void CommunityRescue(Pawn outsider)
        {
            var trials=Running("refuge");
            if(trials==null || trials.rescued.Contains(outsider.thingIDNumber)) return;
            var group=Colonists();
            if(outsider.relations!=null && (outsider.relations.FamilyByBlood.Any(group.Contains) ||
                outsider.relations.DirectRelations.Any(r=>r.def==PawnRelationDefOf.Spouse && group.Contains(r.otherPawn)))) return;
            trials.rescued.Add(outsider.thingIDNumber);
        }

        private bool CheckCommunity(Trial t,TrialState trials)
        {
            var group=Colonists();
            switch(t.id)
            {
                case "delegate":
                    if(group.Count<2 || hero.CurJob?.workGiverDef!=null)
                    {
                        FinishTrial(trials,false,group.Count<2 ? "no companions remain" : "the protagonist started work");
                        return false;
                    }
                    break;
                case "shepherd":
                    trials.recruits.RemoveAll(id=>!group.Any(p=>p.thingIDNumber==id));
                    if(trials.recruits.Count<5){FinishTrial(trials,false,"fewer than five original colonists remain");return false;}
                    break;
                case "school":
                    trials.progress=NewMasters(group,trials);
                    break;
                case "refuge":
                    foreach(var p in group)
                        if(trials.rescued.Contains(p.thingIDNumber)) TrialRecruit(p);
                    break;
                case "home": case "civilization":
                    bool good=t.id=="home" ? group.Count(p=>p.needs?.mood?.CurLevel>.8f)>=10 : group.Count>=30;
                    if(!good) trials.holdSince=-1;
                    else if(trials.holdSince<0) trials.holdSince=Now;
                    trials.progress=trials.holdSince<0 ? 0 : (Now-trials.holdSince)/(float)Day;
                    break;
            }
            return true;
        }
    }
}
