using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        // This roster belongs only to this world. Only the text and MP reach the wallet.
        private Dictionary<int,int> joined=new Dictionary<int,int>();
        private HashSet<int> young=new HashSet<int>(), bornHere=new HashSet<int>(), raisedHere=new HashSet<int>();
        private int lastLoss=-1;
        private HashSet<int> friendsAtDeath;

        private void SaveColony()
        {
            Scribe_Collections.Look(ref joined,"memberSince",LookMode.Value,LookMode.Value);
            Scribe_Collections.Look(ref young,"youngColonists",LookMode.Value);
            Scribe_Collections.Look(ref bornHere,"bornHere",LookMode.Value);
            Scribe_Collections.Look(ref raisedHere,"raisedHere",LookMode.Value);
            Scribe_Values.Look(ref lastLoss,"lastCompanionDeath",-1);
            if(Scribe.mode!=LoadSaveMode.PostLoadInit) return;
            joined=joined??new Dictionary<int,int>();
            young=young??new HashSet<int>();
            bornHere=bornHere??new HashSet<int>();
            raisedHere=raisedHere??new HashSet<int>();
        }

        internal bool Companion(Pawn p) => p!=hero && p.IsFreeColonist &&
            PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoLodgers.Contains(p);

        internal void ColonyBirth(Pawn baby)
        {
            if(baby.RaceProps.Humanlike && baby.Faction==Faction.OfPlayer && !baby.IsSlave && !baby.IsPrisoner)
                bornHere.Add(baby.thingIDNumber);
        }
        internal void CompanionDied(Pawn pawn)
        {
            lastLoss=Now;
            joined.Remove(pawn.thingIDNumber);
            young.Remove(pawn.thingIDNumber);
            TrialViolation("shepherd","a colonist died");
        }

        private bool CloseFriend(Pawn p) => p!=hero && p.relations!=null && hero.relations!=null &&
            hero.relations.OpinionOf(p)>=75 && p.relations.OpinionOf(hero)>=75;

        // Dying can change opinions before the scenario receives the death notification.
        internal void RememberFriends() => friendsAtDeath=new HashSet<int>(Colonists().Where(CloseFriend).Select(p=>p.thingIDNumber));

        private static int Couples(List<Pawn> members)
        {
            int count=0;
            foreach(var p in members)
                if(p.relations!=null)
                    foreach(var relation in p.relations.DirectRelations)
                        if(relation.def==PawnRelationDefOf.Spouse && relation.otherPawn.thingIDNumber>p.thingIDNumber &&
                            members.Contains(relation.otherPawn)) count++;
            return count;
        }

        private void TrackColony()
        {
            var group=Colonists();
            var present=new HashSet<int>(group.Select(p=>p.thingIDNumber));
            foreach(int id in joined.Keys.Where(id=>!present.Contains(id)).ToList())
            {
                joined.Remove(id);
                young.Remove(id);
            }
            foreach(var p in group)
            {
                int id=p.thingIDNumber;
                if(!joined.ContainsKey(id)) joined[id]=Now-started<=250 ? started : Now;
                if(ModsConfig.BiotechActive && p!=hero)
                {
                    if(!p.DevelopmentalStage.Adult()) young.Add(id);
                    else if(young.Remove(id) && raisedHere.Add(id))
                    {
                        Advance("raised");
                        TrialCount("generation",1);
                    }
                }
            }
            if(ModsConfig.RoyaltyActive && Remaining("court")==0 && group.Any(p=>p.royalty?.AllTitlesForReading.Count>0)) Advance("court");
            if(ModsConfig.IdeologyActive && Remaining("role")==0 && group.Any(p=>p.Ideo?.GetRole(p)!=null)) Advance("role");
            if(ModsConfig.BiotechActive && Remaining("overseer")==0 && group.Any(p=>p.mechanitor?.ControlledPawns.Count>=3)) Advance("overseer");
            if(ModsConfig.OdysseyActive && Remaining("orbit")==0 && group.Any(p=>p.MapHeld?.Tile.Layer.Def==PlanetLayerDefOf.Orbit)) Advance("orbit");
            if(Remaining("vows")==0 && Couples(group)>0) Advance("vows");
            if(Remaining("friend")==0 && group.Any(CloseFriend)) Advance("friend");
        }

        private string ColonyLegacy()
        {
            if(Now-started<60*Day) return "";
            var survivors=Colonists().Where(p=>p!=hero && !p.Dead &&
                joined.TryGetValue(p.thingIDNumber,out int since) && Now-since>=60*Day).ToList();
            var lines=new List<string>();
            int total=0;
            void Add(string label,int count,int rate)
            {
                if(count<=0) return;
                total+=count*rate;
                lines.Add(label+"  ·  "+count+" × "+rate+" MP");
            }
            Add("Survivors",survivors.Count,10);
            Add("Level 20 specialists",survivors.Count(p=>p.skills?.skills.Any(s=>s.Level>=20)==true),25);
            Add("Married couples",Couples(survivors),25);
            Add("Colony-born children raised",survivors.Count(p=>bornHere.Contains(p.thingIDNumber) && raisedHere.Contains(p.thingIDNumber)),100);
            Add("Close friends",survivors.Count(p=>hero.Dead && friendsAtDeath!=null ?
                friendsAtDeath.Contains(p.thingIDNumber) : CloseFriend(p)),20);
            var moods=survivors.Where(p=>p.needs?.mood!=null).Select(p=>p.needs.mood.CurLevel);
            if(moods.DefaultIfEmpty().Average()>.8f) Add("Average mood above 80%",1,100);
            if(lastLoss<0 || Now-lastLoss>=60*Day) Add("A year without a companion death",1,100);
            if(Now-started>=300*Day) Add("Five years survived",1,250);
            int paid=EarnMP(total);
            return "  ·  Legacy +"+paid+" MP\nColony Legacy  ·  "+paid+" permanent MP included in this life’s earnings\n"+
                "Companions must survive 60 days in the colony.\n"+
                (total==0 ? "No qualifying bonuses." : string.Join("\n",lines))+
                (paid==total ? "" : "\nPrestige bonus  ·  +"+(paid-total)+" MP");
        }
    }
}
