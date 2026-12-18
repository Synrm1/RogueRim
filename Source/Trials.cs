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
        private TrialBoard board=new TrialBoard();
        private const int OfferPeriod=5*Day;
        internal int QuestSlots => 3+wallet.EndingSlots;
        internal int ActiveCount => board.active.Count;
        internal IEnumerable<Trial> ActiveTrials => board.active.Select(a=>Trial.Get(a.id));
        internal IEnumerable<Trial> TrialOffers => board.offers.Select(Trial.Get).Where(t=>t!=null);
        internal TrialState Running(string id)
        {
            foreach(var state in board.active) if(state.id==id) return state;
            return null;
        }

        private int TrialPayout(Trial t,double scale,out int remainder) =>
            Trial.Reward(Scaled(t.Earnings(scale),wallet.trialFraction,out remainder),10);
        // Include all home maps so moving the protagonist to an outpost cannot lower the challenge.
        internal double TrialScale
        {
            get
            {
                float silver=0;
                foreach(var map in Find.Maps)
                    if(map.IsPlayerHome) silver+=map.PlayerWealthForStoryteller;
                return TrialWealth.Scale(silver);
            }
        }
        internal float TrialThreat()
        {
            if(!Here || !hero.Map.IsPlayerHome || !RaidsEnabled) return 0;
            // Previewing an offer must not advance the game's random sequence.
            Rand.PushState();
            try { return StorytellerUtility.DefaultThreatPointsNow(hero.Map); }
            finally { Rand.PopState(); }
        }
        internal int TrialReward(Trial t) => TrialPayout(t,Running(t.id)?.scale ?? TrialScale,out _);
        internal int TrialTarget(Trial t) => Running(t.id)?.goal ?? t.Target(TrialScale);
        internal int TrialDays => Math.Max(0,(int)Math.Ceiling((board.next-Now)/(double)Day));
        internal int TrialTime(TrialState state) => Math.Max(0,state.start+state.duration*Day-Now);
        internal Trial ShopRestriction => Running("rebellion")!=null ? Trial.Get("rebellion") :
            Running("mortal")!=null ? Trial.Get("mortal") :
            Running("reject")!=null ? Trial.Get("reject") : Running("shop")!=null ? Trial.Get("shop") : null;
        internal bool TrialShopLocked => ShopRestriction!=null;
        internal bool HasCalamity => ActiveTrials.Any(t=>t.Calamity);
        internal bool TrialPsyLocked => Running("psy")!=null || Running("mortal")!=null;
        private bool SuspendsPowers => Running("rebellion")!=null || Running("flesh")!=null || Running("mortal")!=null;
        private static Map TrialMap(TrialState state) => Find.Maps.FirstOrDefault(m=>m.uniqueID==state.mapId);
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

        private static bool CanMake(Map map,string product)
        {
            var recipe=DefDatabase<RecipeDef>.GetNamedSilentFail("Make_"+product);
            return recipe!=null && recipe.AvailableNow &&
                recipe.AllRecipeUsers.Any(d=>map.listerBuildings.ColonistsHaveBuilding(d)) &&
                People.Any(p=>p.skills!=null && !p.skills.GetSkill(SkillDefOf.Crafting).TotallyDisabled &&
                    recipe.PawnSatisfiesSkillRequirements(p));
        }

        private static bool SkilledArtisan(Pawn p,bool legendary)
        {
            if(p.skills==null) return false;
            var crafting=p.skills.GetSkill(SkillDefOf.Crafting);
            var art=p.skills.GetSkill(SkillDefOf.Artistic);
            int level=Math.Max(crafting.TotallyDisabled ? -1 : crafting.Level,art.TotallyDisabled ? -1 : art.Level);
            if(level<0) return false;
            if(p.InspirationDef==InspirationDefOf.Inspired_Creativity) return true;
            if(!legendary) return level>=12;
            // Ordinary quality rolls stop at masterwork without a production bonus.
            return ModsConfig.IdeologyActive && p.Ideo?.GetRole(p)?.def.roleEffects?
                .OfType<RoleEffect_ProductionQualityOffset>().Any(e=>e.offset>0)==true;
        }

        // Eligibility is checked again on acceptance. Never roll against the player's
        // viewing map or unlock an objective solely because a DLC definition exists.
        private bool EligibleTrial(Trial t,Map map)
        {
            if (map==null || !map.IsPlayerHome || Running(t.id)!=null || (board.cooldowns.TryGetValue(t.id,out int until) && Now<until)) return false;
            if(t.Raid && !RaidsEnabled) return false;
            if(t.group==TrialGroup.Community) return CommunityEligible(t);
            bool Solo() => People.Count==1 && People.Contains(hero);
            bool HasPowers() => ModsConfig.AnomalyActive && wallet.shardUpgrades.Count>0;
            bool HasPsy() => ModsConfig.RoyaltyActive && hero.GetPsylinkLevel()>0 &&
                hero.abilities.abilities.Any(a=>a.def.IsPsycast);
            switch(t.id)
            {
                case "melee": case "flawless": case "odds": return CanRaid(map);
                case "gladiator": return Running("defense")==null && CanRaid(map);
                case "rebellion": return !secondChanceArmed && CanRaid(map);
                case "deathless": return Colonists().Count>=10;
                case "conquer": return Find.WorldObjects.Settlements.Count(s=>s.Faction?.HostileTo(Faction.OfPlayer)==true)>=TrialTarget(t);
                case "predator": return map.mapPawns.AllPawnsSpawned.Any(p=>p.RaceProps.Animal && p.RaceProps.predator && p.Faction==null);
                case "mine": return CanWork(SkillDefOf.Mining) && map.listerThings.AllThings.Any(item=>item.def.building?.mineableThing!=null);
                case "build": return CanWork(SkillDefOf.Construction);
                case "tame": return CanWork(SkillDefOf.Animals);
                case "feast": return People.Any(p=>p.skills?.GetSkill(SkillDefOf.Cooking).Level>=6 && !p.skills.GetSkill(SkillDefOf.Cooking).TotallyDisabled);
                case "art": return CanWork(SkillDefOf.Artistic);
                case "armor": return CanWork(SkillDefOf.Crafting);
                case "jack": return CanWork(SkillDefOf.Artistic) && CanWork(SkillDefOf.Crafting) && CanWork(SkillDefOf.Construction) && CanWork(SkillDefOf.Cooking);
                case "machines": return ModsConfig.BiotechActive && People.Any(p=>MechanitorUtility.IsMechanitor(p)) &&
                    map.listerBuildings.AllBuildingsColonistOfClass<Building_MechGestator>().Any();
                case "convert": case "ritual": return ModsConfig.IdeologyActive && !Find.IdeoManager.classicMode && hero.Ideo!=null;
                case "honor": return ModsConfig.RoyaltyActive && hero.royalty!=null;
                case "link": return ModsConfig.RoyaltyActive && LevelLimit-hero.GetPsylinkLevel()>=2;
                case "contain": return ModsConfig.AnomalyActive && map.listerBuildings.AllBuildingsColonistOfClass<Building_HoldingPlatform>().Any();
                case "forbidden": return ModsConfig.AnomalyActive && DefDatabase<ResearchProjectDef>.AllDefs.Count(d=>d.knowledgeCost>0 && !d.IsFinished)>=TrialTarget(t);
                case "nomad": return ModsConfig.OdysseyActive && map.listerBuildings.ColonistsHaveBuilding(ThingDefOf.GravEngine);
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
                case "harvest": return People.Any(p=>p.skills?.GetSkill(SkillDefOf.Plants).TotallyDisabled==false);
                case "components": return CanMake(map,"ComponentIndustrial");
                case "medicine": return CanMake(map,"MedicineIndustrial");
                case "arms": return People.Any(p=>p.skills?.GetSkill(SkillDefOf.Crafting).TotallyDisabled==false);
                case "master": case "legend": return People.Any(p=>SkilledArtisan(p,t.id=="legend"));
                case "science": return People.Any(p=>p.skills?.GetSkill(SkillDefOf.Intellectual).TotallyDisabled==false &&
                    !p.WorkTypeIsDisabled(WorkTypeDefOf.Research)) &&
                    DefDatabase<ResearchProjectDef>.AllDefs.Where(p=>!p.IsFinished && p.knowledgeCost==0)
                    .Sum(p=>Math.Max(0,p.Cost-p.ProgressReal))>=TrialTarget(t);
                case "scrap": return RaidsEnabled && Find.FactionManager.OfMechanoids!=null;
                case "base": return Find.WorldObjects.Settlements.Any(s=>s.Faction?.HostileTo(Faction.OfPlayer)==true);
                case "untouched": case "blood": case "army":
                case "wrath": case "horde": return CanRaid(map);
                case "migration": return map.Tile.Layer==Find.WorldGrid.Surface && Find.WorldGrid.Surface.TilesCount>100;
                case "drone": if (hero.gender==Gender.None || hero.GetStatValue(StatDefOf.PsychicSensitivity)<=0) return false; break;
                case "flare": if(!Tech("Electricity")) return false; break;
            }
            if(t.Calamity) return CanStartConditions(t,map);
            return true;
        }

        private void RollTrials(Map map,int next)
        {
            board.offers.Clear();
            board.next=next;
            // At a developed colony the full 40/30/20/8/2 tier weights apply.
            double scale=TrialScale;
            float development=Math.Min(1f,(float)scale+People.Count/30f+
                (Tech("MicroelectronicsBasics")?.15f:0)+(Tech("Fabrication")?.2f:0));
            var pool=Trial.All.Where(t=>EligibleTrial(t,map)).ToList();
            // Leave room for a practical, non-combat objective on an early board.
            if(Now-started<OfferPeriod || Rand.Chance(Math.Min(1f,(float)(1.1*(1-scale*scale)))))
            {
                var starters=pool.Where(t=>t.id=="science" || t.id=="harvest" || t.id=="arms" || t.id=="wealth").ToList();
                if(starters.Count>0)
                {
                    var starter=starters.RandomElement();
                    board.offers.Add(starter.id);
                    pool.Remove(starter);
                }
            }
            while(pool.Count>0 && board.offers.Count<3)
            {
                var groups=pool.GroupBy(t=>t.tier).ToList();
                var group=groups.RandomElementByWeight(g=>Trial.Weights[(int)g.Key]*
                    ((int)g.Key<2 ? 1f : (float)Math.Pow(.2f+.8f*development,(int)g.Key-1)));
                var pick=group.RandomElement();
                board.offers.Add(pick.id);pool.Remove(pick);
            }
            if(board.offers.Count>0)
                Messages.Message("New Rogue Trials available. Find them in Quests → Rogue Trials.",MessageTypeDefOf.PositiveEvent,false);
        }

        internal string TrialBlock(Trial t)
        {
            if(t==null || !board.offers.Contains(t.id) || Now>=board.next) return "Offer expired";
            if(ActiveCount>=QuestSlots) return "Slots full";
            if(!Here || !hero.Map.IsPlayerHome) return "Return home";
            if(!EligibleTrial(t,hero.Map)) return "Unavailable";
            if(t.id=="power" && UsingPower()) return "Switch off power";
            if(t.id=="delegate" && hero.CurJob?.workGiverDef!=null) return "Stop working";
            return null;
        }

        internal void AcceptTrial(Trial t,int raidPoints)
        {
            if(TrialBlock(t)!=null || (t.Raid && raidPoints<=0)) return;
            Map map=hero.Map;
            double scale=TrialScale;
            var trials=new TrialState { id=t.id,start=Now,scale=scale,goal=t.Target(scale),duration=t.Days(scale),
                minQuality=t.MinimumQuality(scale),
                mapId=map.uniqueID,origin=map.Tile.tileId,
                wealth=map.wealthWatcher.WealthTotal,threat=Find.Storyteller.difficulty.threatScale,
                raidPoints=t.Raid ? raidPoints : 0 };
            if(t.id=="migration") trials.oldHomes=Find.Maps.Where(m=>m.IsPlayerHome).Select(m=>m.Tile.tileId).ToList();
            if(t.id=="recruits") trials.recruits=People.Select(p=>p.thingIDNumber).ToList();
            StartActivity(t,trials);
            if(t.group==TrialGroup.Community) StartCommunity(t,trials);
            if((t.Calamity && !StartConditions(t,map,trials)) ||
                (t.Raid && !LaunchTrialRaid(map,trials)))
            {
                EndConditions(trials);
                Messages.Message("The trial could not start. Your offers are unchanged.",MessageTypeDefOf.RejectInput,false);
                return;
            }
            bool wasSuppressed=SuspendsPowers;
            board.active.Add(trials);
            board.offers.Remove(t.id);
            if(!wasSuppressed && SuspendsPowers) SuspendAnomaly();
            Messages.Message("Rogue Trial accepted  ·  "+t.title,MessageTypeDefOf.NeutralEvent,false);
            CheckTrial(trials);
        }

        internal void AbandonTrial(Trial t)
        {
            if(t!=null && Running(t.id) is TrialState state) FinishTrial(state,false,"abandoned");
        }

        private void FinishTrial(TrialState last,bool success,string why)
        {
            bool suppressed=SuspendsPowers;
            if(!board.active.Remove(last)) return;
            Trial t=Trial.Get(last.id);
            EndConditions(last);
            if(suppressed && !SuspendsPowers && !hero.Dead && memory==null) ApplyUpgrades(hero,wallet,true);
            if(!success)
            {
                Messages.Message(t.title+" failed  ·  "+why+".",MessageTypeDefOf.NegativeEvent,false);
                return;
            }
            board.cooldowns[t.id]=Now+30*Day;
            int bonus=TrialPayout(t,last.scale,out wallet.trialFraction);
            wallet.mp+=bonus;earnedMP+=bonus;
            Messages.Message(t.title+" complete  ·  +"+bonus+" permanent MP",MessageTypeDefOf.PositiveEvent,false);
        }

        private void EnsureTrials()
        {
            if(board.next>Now && board.next<=Now+OfferPeriod) return;
            var map=hero.MapHeld;
            if(map==null || !map.IsPlayerHome)map=Find.Maps.FirstOrDefault(m=>m.IsPlayerHome);
            if(map==null)return;
            int cycle=Math.Max(0,Now-started)/OfferPeriod;
            RollTrials(map,started+(cycle+1)*OfferPeriod);
        }

        private void TickTrials()
        {
            if(ActiveCount>0)
                foreach(var state in board.active.ToArray()) CheckTrial(state);
            EnsureTrials();
        }

        private void CheckTrial(TrialState trials)
        {
            var t=Trial.Get(trials.id);
            if(t==null || !board.active.Contains(trials))return;
            if(Find.Storyteller.difficulty.threatScale+.0001f<trials.threat ||
                (t.Raid && !RaidsEnabled))
            { FinishTrial(trials,false,"difficulty reduced");return; }
            var map=TrialMap(trials);
            if(t.Calamity && !ConditionsIntact(map,trials))
            { FinishTrial(trials,false,"condition ended early");return; }
            if(t.id=="solo" || t.id=="last")
                if(People.Count!=1 || !People.Contains(hero)){FinishTrial(trials,false,"another colonist joined");return;}
            if(t.id=="power" && UsingPower()){FinishTrial(trials,false,"electricity used");return;}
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
            if(!CheckActivity(trials))return;
            if(t.group==TrialGroup.Community && !CheckCommunity(t,trials)) return;
            if(t.Raid)
            {
                if(map==null || !map.IsPlayerHome){FinishTrial(trials,false,"home lost");return;}
                if(trials.hurt){FinishTrial(trials,false,t.id=="flawless" ? "a colonist took damage" : t.id=="defense" ? "the protagonist fought" : "the protagonist took damage");return;}
                TrackRaids(map,t,trials);
            }
            bool met=trials.progress>=trials.goal;
            if(t.id=="gladiator" && met && !trials.fought)
            { FinishTrial(trials,false,"the protagonist did not fight");return; }
            if(TrialTime(trials)==0)FinishTrial(trials,met,"time expired");
            else if(!t.survival && met)FinishTrial(trials,true,null);
        }
    }
}
