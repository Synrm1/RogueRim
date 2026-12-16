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
        private const int Day=GenDate.TicksPerDay;
        private TrialState trials=new TrialState();
        internal Trial ActiveTrial => Trial.Get(trials.id);
        internal IEnumerable<Trial> TrialOffers => trials.offers.Select(Trial.Get).Where(t=>t!=null);
        internal int TrialStreak => trials.streak;
        internal int StreakBonus => trials.streak>=10 ? 25 : Math.Min(4,trials.streak)*5;
        internal int TrialReward(Trial t) => PreviewRP(ActiveTrial==t ? trials.earned : Trial.Reward(t.rp,100+StreakBonus));
        internal int TrialTarget(Trial t) => t.Target(trials.scale);
        internal int TrialDays => Math.Max(0,(int)Math.Ceiling(((trials.next==0 ? started+15*Day : trials.next)-Now)/(double)Day));
        internal int TrialTime => ActiveTrial==null ? 0 : Math.Max(0,trials.start+ActiveTrial.days*Day-Now);
        internal float TrialProgress => trials.progress;
        internal bool TrialShopLocked => trials.id=="reject" || trials.id=="shop" || trials.id=="mortal";
        internal bool TrialPsyLocked => trials.id=="psy" || trials.id=="mortal";
        private bool SuspendsPowers => trials.id=="flesh" || trials.id=="mortal";
        private Map TrialMap => Find.Maps.FirstOrDefault(m=>m.uniqueID==trials.mapId);
        private static List<Pawn> People => PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists;
        private static bool Tech(string key) => DefDatabase<ResearchProjectDef>.GetNamedSilentFail(key)?.IsFinished==true;
        private static bool UsingPower() => Find.Maps.Any(m=>m.IsPlayerHome && m.powerNetManager.AllNetsListForReading
            .Any(net=>net.powerComps.Any(c=>c.PowerOn && c.PowerOutput<0 && c.parent.Faction==Faction.OfPlayer)));
        private static bool RaidsEnabled => Find.Storyteller.difficulty.allowBigThreats && Find.Storyteller.difficulty.threatScale>0;
        private static bool CanRaid(Map map)
        {
            if(map==null || !RaidsEnabled) return false;
            Rand.PushState();
            try
            {
                var def=IncidentDefOf.RaidEnemy;
                var p=StorytellerUtility.DefaultParmsNow(def.category,map);
                p.forced=true;
                return def.TargetAllowed(map) && def.Worker.CanFireNow(p);
            }
            finally { Rand.PopState(); }
        }

        // Eligibility is checked again on acceptance. Never roll against the player's
        // viewing map or unlock an objective solely because a DLC definition exists.
        private bool EligibleTrial(Trial t,Map map)
        {
            if (map==null || !map.IsPlayerHome || (trials.cooldowns.TryGetValue(t.id,out int until) && Now<until)) return false;
            if(t.group==TrialGroup.Community) return CommunityEligible(t);
            bool Solo() => People.Count==1 && People.Contains(hero);
            bool HasPowers() => ModsConfig.AnomalyActive && wallet.shardUpgrades.Count>0;
            bool HasPsy() => ModsConfig.RoyaltyActive && hero.GetPsylinkLevel()>0 &&
                hero.abilities.abilities.Any(a=>a.def.IsPsycast);
            switch(t.id)
            {
                case "last": return Solo() && RaidsEnabled;
                case "solo": return Solo();
                case "society": return People.Count>=15;
                case "mood": return People.Count>0;
                case "drugs": return Find.Maps.Any(m=>m.IsPlayerHome && m.listerThings.ThingsInGroup(ThingRequestGroup.Drug)
                    .Any(d=>Recreational(d.def) && !d.IsForbidden(Faction.OfPlayer)));
                case "psy": return HasPsy();
                case "flesh": return HasPowers();
                case "mortal": return HasPowers() && HasPsy();
                case "shop": case "reject": return MP>0;
                case "power": return Tech("Electricity") && map.powerNetManager.AllNetsListForReading.Any(n=>n.powerComps.Count>0);
                case "components": return Tech("Fabrication");
                case "medicine": return Tech("MedicineProduction");
                case "science": return DefDatabase<ResearchProjectDef>.AllDefs.Where(p=>!p.IsFinished && p.knowledgeCost==0)
                    .Sum(p=>Math.Max(0,p.Cost-p.ProgressReal))>=TrialTarget(t);
                case "scrap": return RaidsEnabled && Find.FactionManager.OfMechanoids!=null;
                case "base": return Find.WorldObjects.Settlements.Any(s=>s.Faction?.HostileTo(Faction.OfPlayer)==true);
                case "untouched": case "blood": case "army": return RaidsEnabled;
                case "wrath": case "horde": return CanRaid(map);
                case "migration": return map.Tile.Layer==Find.WorldGrid.Surface && Find.WorldGrid.Surface.TilesCount>100;
                case "drone": if (hero.gender==Gender.None || hero.GetStatValue(StatDefOf.PsychicSensitivity)<=0) return false; break;
                case "flare": if(!Tech("Electricity")) return false; break;
            }
            if(t.group==TrialGroup.Calamity) return CanStartConditions(t,map);
            return true;
        }

        private void RollTrials(Map map)
        {
            trials.offers.Clear();
            trials.next=Now+15*Day;
            // At a developed colony the full 40/30/20/8/2 tier weights apply.
            float development=Math.Min(1f,map.wealthWatcher.WealthTotal/300000f+People.Count/30f+
                (Tech("MicroelectronicsBasics")?.15f:0)+(Tech("Fabrication")?.2f:0));
            trials.scale=development>=.9f ? 120 : development>=.7f ? 110 : 100;
            var pool=Trial.All.Where(t=>EligibleTrial(t,map)).ToList();
            while(pool.Count>0 && trials.offers.Count<3)
            {
                var groups=pool.GroupBy(t=>t.tier).ToList();
                var group=groups.RandomElementByWeight(g=>Trial.Weights[(int)g.Key]*
                    ((int)g.Key<2 ? 1f : (float)Math.Pow(.2f+.8f*development,(int)g.Key-1)));
                var pick=group.RandomElement();
                trials.offers.Add(pick.id);pool.Remove(pick);
            }
            if(trials.offers.Count>0)
                Messages.Message("New Rogue Trials available. Choose one in Quests → Rogue Trials.",MessageTypeDefOf.PositiveEvent,false);
        }

        internal string TrialBlock(Trial t)
        {
            if(t==null || ActiveTrial!=null || !trials.offers.Contains(t.id) || Now>=trials.next) return "Offer expired";
            if(!Here || !hero.Map.IsPlayerHome) return "Return home";
            if(!EligibleTrial(t,hero.Map)) return "Unavailable";
            if(t.id=="power" && UsingPower()) return "Switch off power";
            if(t.id=="delegate" && hero.CurJob?.workGiverDef!=null) return "Stop working";
            return null;
        }

        internal void AcceptTrial(Trial t)
        {
            if(TrialBlock(t)!=null) return;
            Map map=hero.Map;
            var old=trials;
            trials=new TrialState { id=t.id,start=Now,next=old.next,streak=old.streak,cooldowns=old.cooldowns,scale=old.scale,
                earned=Trial.Reward(t.rp,100+StreakBonus),mapId=map.uniqueID,origin=map.Tile.tileId,
                wealth=map.wealthWatcher.WealthTotal,threat=Find.Storyteller.difficulty.threatScale,
                raidPoints=StorytellerUtility.DefaultThreatPointsNow(map) };
            if(t.id=="migration") trials.oldHomes=Find.Maps.Where(m=>m.IsPlayerHome).Select(m=>m.Tile.tileId).ToList();
            if(t.id=="recruits") trials.recruits=People.Select(p=>p.thingIDNumber).ToList();
            if(t.group==TrialGroup.Community) StartCommunity(t);
            if((t.group==TrialGroup.Calamity && !StartConditions(t,map)) ||
                ((t.id=="horde" || t.id=="wrath") && !LaunchTrialRaid(map)))
            {
                EndConditions();
                trials=old;
                Messages.Message("The trial could not start. Your choices and streak are unchanged.",MessageTypeDefOf.RejectInput,false);
                return;
            }
            if(SuspendsPowers) SuspendAnomaly();
            Messages.Message("Rogue Trial accepted  ·  "+t.title,MessageTypeDefOf.NeutralEvent,false);
            CheckTrial();
        }

        internal void AbandonTrial(Trial t)
        {
            if (t!=null && ActiveTrial==t) FinishTrial(false,"abandoned");
        }
        private void FinishTrial(bool success,string why)
        {
            Trial t=ActiveTrial;
            if(t==null)return;
            var last=trials;
            bool restore=SuspendsPowers;
            trials=new TrialState { streak=success ? last.streak+1 : 0, cooldowns=last.cooldowns,
                next=Math.Max(Now,last.next) };
            EndConditions(last);
            if(restore && !hero.Dead && memory==null) ApplyUpgrades(hero,wallet,true);
            if(!success)
            {
                Messages.Message(t.title+" failed  ·  "+why+". Trial streak reset.",MessageTypeDefOf.NegativeEvent,false);
                return;
            }
            trials.cooldowns[t.id]=Now+30*Day;
            // Only RP that fits the current wallet generates MP. This also prevents
            // the bonus itself from raising the cap used to calculate the reward.
            // Prestige already scales the credited RP. Applying it again to the
            // derived MP would exceed the trial's 10% conversion.
            int received=CreditRP(t.title,last.earned);
            int bonus=Trial.Reward(received,10);
            wallet.mp+=bonus;earnedMP+=bonus;
            Messages.Message("Trial complete  ·  +"+bonus+" permanent MP  ·  Streak "+trials.streak,MessageTypeDefOf.PositiveEvent,false);
        }

        private void TickTrials()
        {
            if(trials.next==0) trials.next=started+15*Day;
            if(ActiveTrial!=null){CheckTrial();return;}
            if(Now<trials.next)return;
            trials.offers.Clear();
            var map=hero.MapHeld;
            if(map==null || !map.IsPlayerHome)map=Find.Maps.FirstOrDefault(m=>m.IsPlayerHome);
            if(map!=null) RollTrials(map);
        }

        private void CheckTrial()
        {
            var t=ActiveTrial;
            if(t==null)return;
            if(Find.Storyteller.difficulty.threatScale+.0001f<trials.threat ||
                ((t.group==TrialGroup.Combat || t.id=="wrath" || t.id=="last" || t.id=="defense") && !RaidsEnabled && t.id!="base"))
            { FinishTrial(false,"difficulty reduced");return; }
            var map=TrialMap;
            if(t.group==TrialGroup.Calamity && !ConditionsIntact(map))
            { FinishTrial(false,"condition ended early");return; }
            if(t.id=="solo" || t.id=="last")
                if(People.Count!=1 || !People.Contains(hero)){FinishTrial(false,"another colonist joined");return;}
            if(t.id=="power" && UsingPower()){FinishTrial(false,"electricity used");return;}
            if(t.id=="wealth" && map!=null) trials.progress=Math.Max(0,map.wealthWatcher.WealthTotal-trials.wealth);
            if(t.id=="migration")
            {
                trials.progress=0;
                if(map==null && !Find.WorldObjects.Settlements.Any(s=>s.Faction==Faction.OfPlayer && s.Tile.Layer==Find.WorldGrid.Surface && s.Tile.tileId==trials.origin))
                    foreach(var m in Find.Maps.Where(m=>m.IsPlayerHome && m.Tile.Layer==Find.WorldGrid.Surface && !trials.oldHomes.Contains(m.Tile.tileId)))
                        if(m.Tile.Layer.ApproxDistanceInTiles(trials.origin,m.Tile.tileId)>=100)
                            trials.progress=Math.Max(trials.progress,m.wealthWatcher.WealthTotal);
            }
            if(t.id=="mood" || t.id=="society")
            {
                var moods=People.Where(p=>p.needs?.mood!=null).Select(p=>p.needs.mood.CurLevel).ToList();
                bool good=moods.Count>0 && moods.Average()>(t.id=="mood"?.8f:.75f) && (t.id!="society" || People.Count>=15);
                if(!good) trials.holdSince=-1;
                else if(trials.holdSince<0)trials.holdSince=Now;
                trials.progress=trials.holdSince<0?0:(Now-trials.holdSince)/(float)Day;
            }
            if(t.group==TrialGroup.Community && !CheckCommunity(t)) return;
            if(t.id=="horde" || t.id=="wrath" || t.id=="last" || t.id=="untouched" || t.id=="defense")
            {
                if(map==null || !map.IsPlayerHome){FinishTrial(false,"home lost");return;}
                TrackRaids(map);
            }
            bool met=trials.progress>=TrialTarget(t);
            if(TrialTime==0)FinishTrial(met,"time expired");
            else if(!t.survival && met)FinishTrial(true,null);
        }
    }
}
