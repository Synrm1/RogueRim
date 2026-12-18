using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    // No pawn references leave this world. The archive stores only readable text.
    internal sealed class LegacyMember : IExposable
    {
        internal int id, tenure, kills, rescues, masterpieces;
        internal bool died, raisedChild, specialist, mechanitor, psychic, recruited;
        internal string name, role, relation;
        internal List<float> moods=new List<float>();
        internal const int Samples=240; // ten days of hourly observations
        public LegacyMember() {}
        public void ExposeData()
        {
            Scribe_Values.Look(ref id,"id");
            Scribe_Values.Look(ref tenure,"tenure");
            Scribe_Values.Look(ref kills,"kills");
            Scribe_Values.Look(ref rescues,"rescues");
            Scribe_Values.Look(ref masterpieces,"masterpieces");
            Scribe_Values.Look(ref died,"died");
            Scribe_Values.Look(ref raisedChild,"raisedChild");
            Scribe_Values.Look(ref specialist,"specialist");
            Scribe_Values.Look(ref mechanitor,"mechanitor");
            Scribe_Values.Look(ref psychic,"psychic");
            Scribe_Values.Look(ref recruited,"recruited");
            Scribe_Values.Look(ref name,"name");
            Scribe_Values.Look(ref role,"role");
            Scribe_Values.Look(ref relation,"relation");
            Scribe_Collections.Look(ref moods,"moods",LookMode.Value);
            if(Scribe.mode==LoadSaveMode.PostLoadInit) moods??=new List<float>();
        }
    }

    public sealed partial class RogueRun
    {
        private Dictionary<int,int> joined=new Dictionary<int,int>();
        private HashSet<int> young=new HashSet<int>(), bornHere=new HashSet<int>(), raisedHere=new HashSet<int>();
        private int lastLoss=-1, lossCount, peakPopulation, lastMoodHour=-1;
        private HashSet<int> friendsAtDeath;
        private List<LegacyMember> companions=new List<LegacyMember>();
        private readonly Dictionary<int,LegacyMember> roster=new Dictionary<int,LegacyMember>();
        internal int RecruitsThisLife => companions.Count(m=>m.recruited);
        internal int LossesThisLife => lossCount;
        internal int PeakPopulation => Math.Max(1,peakPopulation);

        private void SaveColony()
        {
            Scribe_Collections.Look(ref joined,"memberSince",LookMode.Value,LookMode.Value);
            Scribe_Collections.Look(ref young,"youngColonists",LookMode.Value);
            Scribe_Collections.Look(ref bornHere,"bornHere",LookMode.Value);
            Scribe_Collections.Look(ref raisedHere,"raisedHere",LookMode.Value);
            Scribe_Values.Look(ref lastLoss,"lastCompanionDeath",-1);
            Scribe_Values.Look(ref lossCount,"legacyLosses");
            Scribe_Values.Look(ref peakPopulation,"legacyPeak");
            Scribe_Values.Look(ref lastMoodHour,"legacyMoodHour",-1);
            Scribe_Collections.Look(ref companions,"legacyCompanions",LookMode.Deep);
            if(Scribe.mode!=LoadSaveMode.PostLoadInit)return;
            joined??=new Dictionary<int,int>();
            young??=new HashSet<int>(); bornHere??=new HashSet<int>(); raisedHere??=new HashSet<int>();
            companions??=new List<LegacyMember>();
            roster.Clear();
            foreach(var m in companions)roster[m.id]=m;
        }

        internal bool Companion(Pawn p) => p!=null && p!=hero && p.IsFreeColonist &&
            PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoLodgers.Contains(p);

        internal void ColonyBirth(Pawn baby)
        {
            if(baby.RaceProps.Humanlike && baby.Faction==Faction.OfPlayer && !baby.IsSlave && !baby.IsPrisoner)
                bornHere.Add(baby.thingIDNumber);
        }

        private bool CloseFriend(Pawn p) => p!=hero && p.relations!=null && hero.relations!=null &&
            hero.relations.OpinionOf(p)>=75 && p.relations.OpinionOf(hero)>=75;
        internal void RememberFriends() => friendsAtDeath=new HashSet<int>(Colonists().Where(CloseFriend).Select(p=>p.thingIDNumber));

        private LegacyMember Member(Pawn p)
        {
            int id=p.thingIDNumber;
            if(roster.TryGetValue(id,out var m))return m;
            int since=joined.TryGetValue(id,out int tick) ? tick : Now;
            m=new LegacyMember{id=id,name=p.LabelShortCap,role="Colonist",relation="Companion",
                recruited=since-started>250 && !bornHere.Contains(id)};
            companions.Add(m);
            roster[id]=m;
            return m;
        }

        internal void CompanionDied(Pawn pawn)
        {
            var m=Member(pawn);
            m.died=true;
            lossCount++;
            lastLoss=Now;
            Leave(m.id);
            TrialViolation("shepherd","a colonist died");
        }

        private void Leave(int id)
        {
            if(roster.TryGetValue(id,out var m) && joined.TryGetValue(id,out int since))
            {
                m.tenure+=Math.Max(0,Now-since);
                m.moods.Clear();
            }
            joined.Remove(id);
            young.Remove(id);
        }

        internal void LegacyKill(Pawn victim,DamageInfo? damage)
        {
            if(damage?.Instigator is Pawn killer && victim!=killer &&
                (victim.Faction?.HostileTo(Faction.OfPlayer)==true || victim.HostileTo(Faction.OfPlayer)) &&
                Companion(killer)) Member(killer).kills++;
        }
        internal void LegacyRescue(Pawn rescuer,Pawn target)
        {
            if(target==hero && target!=null && !target.Dead && target.Downed && Companion(rescuer))
                Member(rescuer).rescues++;
        }
        internal void LegacyCraft(Pawn maker,Thing item)
        {
            if(item is MinifiedThing minified) item=minified.InnerThing;
            if(item!=null && item.TryGetQuality(out var grade) && grade==QualityCategory.Legendary &&
                Companion(maker))Member(maker).masterpieces++;
        }

        private void RememberMember(Pawn pawn,LegacyMember m)
        {
            m.name=pawn.LabelShortCap;
            m.died=false;
            var best=pawn.skills?.skills.Where(s=>!s.TotallyDisabled).OrderByDescending(s=>s.Level).FirstOrDefault();
            if(best!=null)
            {
                m.role=best.def.LabelCap+" "+best.Level;
                if(best.Level>=20)m.specialist=true;
            }
            if(ModsConfig.BiotechActive && MechanitorUtility.IsMechanitor(pawn)) m.mechanitor=true;
            if(ModsConfig.RoyaltyActive && pawn.GetPsylinkLevel()>=6)m.psychic=true;
            if(hero.Dead)return;
            bool Related(PawnRelationDef def)=>pawn.relations?.DirectRelationExists(def,hero)==true;
            m.relation=Related(PawnRelationDefOf.Spouse) ? "Spouse" :
                LovePartnerRelationUtility.LovePartnerRelationExists(pawn,hero) ? "Partner" :
                Related(PawnRelationDefOf.Parent) ? "Child" :
                hero.relations?.DirectRelationExists(PawnRelationDefOf.Parent,pawn)==true ? "Parent" :
                CloseFriend(pawn) ? "Close friend" : "Companion";
        }

        private void TrackColony()
        {
            // Passengers can briefly disappear from PawnsFinder during a map transfer.
            if(GravshipInFlight)return;
            var group=Colonists();
            peakPopulation=Math.Max(peakPopulation,group.Count);
            var present=new HashSet<int>(group.Select(p=>p.thingIDNumber));
            foreach(int id in joined.Keys.Where(id=>!present.Contains(id)).ToList())Leave(id);
            int hour=(Now-started)/GenDate.TicksPerHour;
            bool sample=hour!=lastMoodHour;
            lastMoodHour=hour;
            foreach(var p in group)
            {
                int id=p.thingIDNumber;
                bool arrived=!joined.ContainsKey(id);
                if(arrived)joined[id]=Now-started<=250 ? started : Now;
                if(p==hero)continue;
                var m=Member(p);
                if(arrived || sample) RememberMember(p,m);
                if(sample && p.needs?.mood!=null)
                {
                    if(m.moods.Count>=LegacyMember.Samples)m.moods.RemoveAt(0);
                    m.moods.Add(p.needs.mood.CurLevel);
                }
                if(!ModsConfig.BiotechActive)continue;
                if(!p.DevelopmentalStage.Adult()) young.Add(id);
                else if(young.Remove(id) && raisedHere.Add(id))
                {
                    TrialCount("generation",1);
                    foreach(var parent in group)
                        if(parent!=hero && (p.GetFather()==parent || p.GetMother()==parent))
                            Member(parent).raisedChild=true;
                }
            }
        }

        internal sealed class LegacyReport
        {
            internal readonly List<string> rewards=new List<string>(), people=new List<string>();
            internal int total, projected, eligible, nextTicks=int.MaxValue;
            internal string nextName, mood;
            internal static string DaysLeft(int ticks)
            {
                int days=Math.Max(1,(int)Math.Ceiling(ticks/(double)Day));
                return days+(days==1 ? " day" : " days");
            }
            internal void Add(string label,int points)
            {
                total+=points;
                rewards.Add(label+"  +"+points);
            }
        }

        // Previews do not settle rewards or mutate the wallet's fractional prestige credit.
        internal LegacyReport ProjectLegacy() => SummarizeLegacy(false);

        private LegacyReport SummarizeLegacy(bool archived)
        {
            var report=new LegacyReport();
            var current=Colonists().Where(p=>p!=hero && !p.Dead).ToDictionary(p=>p.thingIDNumber);
            var eligible=current.Values.Where(p=>joined.TryGetValue(p.thingIDNumber,out var since) &&
                Now-since>=60*Day).ToList();
            report.eligible=eligible.Count;
            var moods=new List<float>();
            int moodMembers=0;
            foreach(var m in companions)
            {
                bool active=current.TryGetValue(m.id,out var p) && joined.ContainsKey(m.id);
                int ticks=active ? Math.Max(0,Now-joined[m.id]) : 0;
                int remaining=60*Day-ticks;
                var badges=new List<string>();
                int points=0;
                void Award(string title,int value){points+=value;badges.Add(title+" +"+value);}
                if(active && remaining<=0)
                {
                    Award("Survivor",15);
                    if(ticks>=180*Day) Award("Three years",30);
                    if(m.specialist || p.skills?.skills.Any(s=>!s.TotallyDisabled && s.Level>=20)==true)
                        Award("Specialist",25);
                    if(hero.Dead && friendsAtDeath!=null ? friendsAtDeath.Contains(m.id) : CloseFriend(p))Award("Friend",30);
                    if(m.raisedChild)Award("Raised own child",50);
                    if(m.mechanitor || (ModsConfig.BiotechActive && MechanitorUtility.IsMechanitor(p)))Award("Mechanitor",25);
                    if(m.psychic || (ModsConfig.RoyaltyActive && p.GetPsylinkLevel()>=6))Award("Psylink 6",50);
                    if(m.rescues>0)Award("Rescuer",15);
                    if(m.kills>=50)Award("50 hostile kills",25);
                    if(bornHere.Contains(m.id) && raisedHere.Contains(m.id)) Award("Colony-born adult",100);
                    if(p.needs?.mood!=null)
                    {
                        moodMembers++;
                        if(m.moods.Count==LegacyMember.Samples)moods.Add(m.moods.Average());
                    }
                    if(p.relations!=null)
                        foreach(var link in p.relations.DirectRelations)
                            if(link.def==PawnRelationDefOf.Spouse && link.otherPawn.thingIDNumber>m.id && eligible.Contains(link.otherPawn))
                                report.Add(m.name+" and "+link.otherPawn.LabelShortCap+" married",25);
                    report.Add(m.name,points);
                }
                if(active && remaining>0 && remaining<report.nextTicks)
                {
                    report.nextTicks=remaining;
                    report.nextName=m.name;
                }
                string status=m.died ? "Died" : !active ? "Left" : remaining>0 ?
                    archived ? "Under 60 days" : "Qualifies in "+LegacyReport.DaysLeft(remaining) : "Eligible";
                var story=new List<string>();
                if(m.rescues>0) story.Add("Rescued the protagonist "+m.rescues+"×");
                if(m.masterpieces>0) story.Add("Legendary crafts "+m.masterpieces);
                if(m.kills>0) story.Add("Hostile kills "+m.kills);
                string line=m.name+"  ·  "+m.role+"  ·  "+m.relation+"  ·  "+((ticks+m.tenure)/(double)Day).ToString("0.#")+" days  ·  "+status;
                if(story.Count>0)line+="\n"+string.Join("  ·  ",story);
                if(badges.Count>0)line+="\n"+string.Join("  ·  ",badges);
                report.people.Add(line);
            }
            if(Now-started>=60*Day)
            {
                if(moodMembers>0)
                {
                    if(moods.Count==moodMembers)
                    {
                        float average=moods.Average();
                        report.mood="Ten-day mood  "+average.ToString("0.#%")+"  ·  Goal above 80%";
                        if(average>.8f)report.Add("Ten-day mood above 80%",100);
                    }
                    else report.mood="Recording ten days of companion mood";
                }
                if(lastLoss<0 || Now-lastLoss>=60*Day)report.Add("A year without a companion death",100);
                if(Now-started>=300*Day)report.Add("Five years survived",250);
            }
            report.projected=PreviewMP(report.total);
            return report;
        }

        private string ColonyLegacy()
        {
            TrackColony();
            foreach(var p in Colonists().Where(p=>p!=hero))RememberMember(p,Member(p));
            var report=SummarizeLegacy(true);
            int paid=EarnMP(report.total);
            string details="Peak population  "+PeakPopulation+"  ·  Recruited  "+RecruitsThisLife+"  ·  Lost  "+LossesThisLife;
            if(report.rewards.Count>0)details+="\nBase permanent MP  ·  "+string.Join("  ·  ",report.rewards);
            if(paid>report.total) details+="\nEarnings bonuses  +"+(paid-report.total)+" permanent MP";
            if(report.people.Count>0)details+="\n\nCompanions remembered\n"+string.Join("\n\n",report.people);
            return "  ·  Legacy +"+paid+" permanent MP\n"+details;
        }
    }
}
