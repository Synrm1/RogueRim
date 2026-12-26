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
        internal const int StartingQuestSlots=3;
        internal int QuestSlots => StartingQuestSlots+wallet.EndingSlots;
        internal int TrialOfferLimit => TrialBoard.StartingOffers+(QuestSlots-StartingQuestSlots);
        internal int ActiveCount => board.active.Count;
        internal IEnumerable<Trial> ActiveTrials => board.active.Select(a=>Trial.Get(a.id));
        internal IEnumerable<Trial> TrialOffers => board.offers.Select(Trial.Get).Where(t=>t!=null);
        internal TrialState Running(string id)
        {
            foreach(var state in board.active) if(state.id==id) return state;
            return null;
        }

        private int TrialPayout(Trial t,TrialState state,out int remainder)
        {
            double scale=state?.scale ?? TrialScale;
            int bonus=state?.qualityBonus ?? t.QualityBonus(scale);
            return Trial.Reward(Scaled(t.Earnings(scale,bonus),wallet.trialFraction,out remainder),10);
        }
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
        internal int TrialReward(Trial t) => PreviewWithChallenges(TrialPayout(t,Running(t.id),out _));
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
        private static float HomeWealth() => Find.Maps.Where(m=>m.IsPlayerHome).Sum(m=>m.wealthWatcher.WealthTotal);
        private static List<Pawn> People => PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists;
        private static bool Tech(string key) => DefDatabase<ResearchProjectDef>.GetNamedSilentFail(key)?.IsFinished==true;
        private static bool PoweredHome(Map m) => m.IsPlayerHome && m.powerNetManager.AllNetsListForReading
            .Any(net=>net.powerComps.Any(c=>c.PowerOn && c.PowerOutput<0 && c.parent.Faction==Faction.OfPlayer));
        private static bool UsingPower() => Find.Maps.Any(PoweredHome);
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

        private static bool SkilledArtisan(Pawn p,bool legendary,SkillDef skill=null)
        {
            if(p.skills==null) return false;
            if(skill!=null && p.skills.GetSkill(skill).TotallyDisabled) return false;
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

        // These restrictions enforce the same rule even when their timers or
        // other objectives differ. Never pay two trials for the same restriction.
        private static bool Overlap(string a,string b)
        {
            bool Shops(string id) => id is "shop" or "reject" or "mortal" or "rebellion";
            bool Anomaly(string id) => id is "flesh" or "mortal" or "rebellion";
            bool Psychic(string id) => id is "psy" or "mortal";
            bool Solo(string id) => id is "last" or "solo";
            return Shops(a) && Shops(b) || Anomaly(a) && Anomaly(b) || Psychic(a) && Psychic(b) ||
                Solo(a) && Solo(b) || a=="defense" && b=="gladiator" || a=="gladiator" && b=="defense";
        }

        private bool EligibleTrial(Trial t,Map map) => TrialRequirement(t,map)==null;
        // The same check serves the offer pool, the disabled reason and the
        // final confirmation, including changes since the board was rolled.
        private string TrialRequirement(Trial t,Map map)
        {
            if(map==null || !map.IsPlayerHome)return "Requires a home map";
            if(Running(t.id)!=null)return "Already active";
            if(board.cooldowns.TryGetValue(t.id,out int until) && Now<until)
                return "Cooldown ends in "+TrialClock(until-Now);
            var overlap=board.active.FirstOrDefault(a=>Overlap(t.id,a.id));
            if(overlap!=null)return "Conflicts with "+Trial.Get(overlap.id).title;
            if(t.Raid && !RaidsEnabled)return "Raids are disabled";
            if(t.Raid && t.id!="breach" && !CanRaid(map))return "A raid cannot start here right now";
            if(t.Calamity && ConditionRequirement(t,map) is string conflict)return conflict;
            if(t.SpecialistRaid && SpecialistRequirement(t,map) is string problem)return problem;
            if(t.Milestone)return MilestoneRequirement(t,map);
            if(t.Workshop)return WorkshopRequirement(t,map);
            if(t.GradedOrder)return OrderRequirement(t,map);
            if(t.group==TrialGroup.Community)return CommunityRequirement(t);
            bool HasPowers() => !ChallengeActive("mortal") && ModsConfig.AnomalyActive && wallet.shardUpgrades.Count>0;
            bool HasPsy() => ModsConfig.RoyaltyActive && hero.GetPsylinkLevel()>0 &&
                hero.abilities.abilities.Any(a=>a.def.IsPsycast);
            string Need(bool met,string reason) => met ? null : reason;
            string Work(SkillDef skill) => Need(CanWork(skill),"No colonist can use "+skill.LabelCap);
            switch(t.id)
            {
                case "machinesonly":return Need(ModsConfig.BiotechActive && map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer)
                    .Any(p=>p.IsColonyMechPlayerControlled && !p.Downed && p.RaceProps.IsMechanoid &&
                    p.TryGetAttackVerb(null)!=null),"Requires a controlled combat mech here");
                case "mindover":return Need(ModsConfig.RoyaltyActive && map.mapPawns.FreeColonistsSpawned.Any(p=>!p.Downed &&
                    p.GetPsylinkLevel()>0 && p.abilities?.abilities.Any(a=>a.def.IsPsycast && (p!=hero || !CastRestricted(a.def)))==true),
                    "Requires a psycaster here");
                case "blackout":case "bastion":return Need(Tech("Electricity") && PoweredHome(map),"Requires power at this settlement");
                case "pricepower":return Need(MP>0,"Requires a positive MP capacity");
                case "livingdead":case "breach":case "nightterror":return EntityRequirement(t,map);
                case "promised":return Need(map.mapPawns.FreeColonistsSpawnedCount>=20,"Requires 20 colonists here");
                case "pandora":return Need(RaidsEnabled && DrawMisfortune(map,false),"No negative events available");
                case "horsemen":case "heavenswrath":
                    if(hero.gender==Gender.None || hero.GetStatValue(StatDefOf.PsychicSensitivity)<=0)return "Protagonist is immune to the drone";
                    return Need(t.id!="horsemen" || TrialOutbreak(map,false),"No colonists susceptible to an outbreak");
                case "rebellion": return Need(!secondChanceArmed,"Second Chance is armed");
                case "deathless": return Need(Colonists().Count>=10,"Requires 10 colonists");
                case "conquer": case "base":
                    int sites=Find.WorldObjects.Settlements.Count(s=>s.Faction?.HostileTo(Faction.OfPlayer)==true);
                    return Need(sites>=TrialTarget(t),"Hostile settlements available  "+sites+" / "+TrialTarget(t));
                case "predator": return Need(map.mapPawns.AllPawnsSpawned.Any(p=>p.RaceProps.Animal && p.RaceProps.predator && p.Faction==null),"No wild predators on this map");
                case "mine": return Work(SkillDefOf.Mining) ?? Need(map.listerThings.AllThings.Any(item=>item.def.building?.mineableThing!=null),"No mineable resources here");
                case "build": return Work(SkillDefOf.Construction);
                case "tame": return Work(SkillDefOf.Animals);
                case "feast": case "jack": case "components": case "medicine": case "master": case "legend":
                    return OrderRequirement(t,map);
                case "machines": return Need(ModsConfig.BiotechActive,"Requires Biotech") ??
                    Need(People.Any(p=>MechanitorUtility.IsMechanitor(p)),"Requires a mechanitor") ??
                    Need(map.listerBuildings.AllBuildingsColonistOfClass<Building_MechGestator>().Any(),"Requires a mech gestator here");
                case "convert": case "ritual": return Need(ModsConfig.IdeologyActive && !Find.IdeoManager.classicMode && hero.Ideo!=null,"Requires an active ideology");
                case "honor": return Need(ModsConfig.RoyaltyActive && hero.royalty!=null,"Requires Royalty");
                case "link": return Need(ModsConfig.RoyaltyActive && LevelLimit-hero.GetPsylinkLevel()>=2,"Requires room for 2 more psylink levels");
                case "contain": return Need(ModsConfig.AnomalyActive && map.listerBuildings.AllBuildingsColonistOfClass<Building_HoldingPlatform>().Any(),"Requires a holding platform here");
                case "forbidden": return Need(ModsConfig.AnomalyActive && DefDatabase<ResearchProjectDef>.AllDefs.Count(d=>d.knowledgeCost>0 && !d.IsFinished)>=TrialTarget(t),"Requires "+TrialTarget(t)+" unfinished Anomaly projects");
                case "nomad": return Need(ModsConfig.OdysseyActive && map.listerBuildings.ColonistsHaveBuilding(ThingDefOf.GravEngine),"Requires a grav engine here");
                case "last": case "solo": return Need(People.Count==1 && People.Contains(hero),"Requires a solo protagonist");
                case "society": return Need(People.Count>=15,"Requires 15 colonists");
                case "mood": return Need(People.Count>0,"Requires a colonist");
                case "drugs": return Need(Find.Maps.Any(m=>m.IsPlayerHome && m.listerThings.ThingsInGroup(ThingRequestGroup.Drug)
                    .Any(d=>Recreational(d.def) && !d.IsForbidden(Faction.OfPlayer))),"Requires accessible recreational drugs");
                case "psy": return Need(HasPsy(),"Requires a known psycast");
                case "flesh": return Need(HasPowers(),"Requires a purchased Anomaly power");
                case "mortal": return Need(HasPsy(),"Requires a known psycast") ?? Need(HasPowers(),"Requires a purchased Anomaly power");
                case "shop": case "reject": return Need(MP>0,"Requires a positive MP capacity");
                case "power": return Need(Tech("Electricity"),"Requires Electricity research") ??
                    Need(map.powerNetManager.AllNetsListForReading.Any(n=>n.powerComps.Count>0),"Requires a power grid here");
                case "harvest": return Work(SkillDefOf.Plants);
                case "science": return Need(People.Any(p=>p.skills?.GetSkill(SkillDefOf.Intellectual).TotallyDisabled==false && !p.WorkTypeIsDisabled(WorkTypeDefOf.Research)),
                    "No colonist can research") ?? Need(DefDatabase<ResearchProjectDef>.AllDefs.Where(p=>!p.IsFinished && p.knowledgeCost==0)
                    .Sum(p=>Math.Max(0,p.Cost-p.ProgressReal))>=TrialTarget(t),"Too few research points remain");
                case "scrap": return Need(Find.FactionManager.OfMechanoids!=null,"No mechanoid faction");
                case "migration": return Need(map.Tile.Layer==Find.WorldGrid.Surface && Find.WorldGrid.Surface.TilesCount>100,"Requires a surface map and room to migrate");
                case "drone": if(hero.gender==Gender.None || hero.GetStatValue(StatDefOf.PsychicSensitivity)<=0)return "Protagonist is immune to the drone";break;
                case "flare": if(!Tech("Electricity"))return "Requires Electricity research";break;
            }
            return null;
        }

        private void RollTrials(Map map,int next,bool extend)
        {
            var previous=board.offers.ToList();
            // Only grant the newly earned slots mid-cycle. Accepting an offer never refills it.
            int limit=TrialOfferLimit;
            int wanted=extend ? previous.Count+limit-board.offerLimit : limit;
            if(!extend) board.offers.Clear();
            board.offerLimit=limit;
            board.next=next;
            double scale=TrialScale;
            float development=Math.Min(1f,(float)scale+People.Count/30f+
                (Tech("MicroelectronicsBasics")?.15f:0)+(Tech("Fabrication")?.2f:0));
            var pool=Trial.All.Where(t=>!board.offers.Contains(t.id) && EligibleTrial(t,map)).ToList();
            void Pick(Func<Trial,bool> fits)
            {
                var candidates=pool.Where(fits).ToList();
                if(candidates.Count==0)return;
                var fresh=candidates.Where(t=>!previous.Contains(t.id)).ToList();
                if(fresh.Count>0)candidates=fresh;
                var tiers=candidates.GroupBy(t=>t.tier).ToList();
                var tier=tiers.RandomElementByWeight(g=>Trial.Weights[(int)g.Key]*
                    ((int)g.Key<2 ? 1f : (float)Math.Pow(.2f+.8f*development,(int)g.Key-1)));
                var pick=tier.RandomElement();
                board.offers.Add(pick.id);
                pool.Remove(pick);
            }
            if(!extend)
            {
                bool Production(Trial t) => t.group==TrialGroup.Production || t.id=="science";
                Pick(t=>t.group==TrialGroup.Combat);
                // Keep the first board practical while reserving a distinct colony goal.
                bool starter=Now-started<OfferPeriod && pool.Any(t=>t.id is "science" or "harvest" or "arms");
                Pick(t=>starter ? t.id is "science" or "harvest" or "arms" : Production(t));
                Pick(t=>t.group==TrialGroup.Colony && !Production(t));
                Pick(t=>t.group==TrialGroup.Restriction);
            }
            // Additional offers and any unavailable categories draw from the full eligible pool.
            while(pool.Count>0 && board.offers.Count<wanted)Pick(t=>true);
            if(board.offers.Count>(extend ? previous.Count : 0))
                Messages.Message("New Rogue Trials available. Find them in Quests → Rogue Trials.",MessageTypeDefOf.PositiveEvent,false);
        }

        internal string TrialBlock(Trial t)
        {
            if(GravshipInFlight)return "Wait for landing";
            if(t==null || !board.offers.Contains(t.id) || Now>=board.next) return "Offer expired";
            if(ActiveCount>=QuestSlots) return "Slots full";
            if(!Here || !hero.Map.IsPlayerHome) return "Return home";
            if(TrialRequirement(t,hero.Map) is string requirement) return requirement;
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
                minQuality=t.MinimumQuality(scale),qualityBonus=t.QualityBonus(scale),moodPercent=t.MoodPercent(scale),
                mapId=map.uniqueID,origin=map.Tile.tileId,
                wealth=t.id=="wealth" ? HomeWealth() : 0,threat=Find.Storyteller.difficulty.threatScale,
                raidPoints=t.Raid ? raidPoints : 0 };
            if(t.id=="migration") trials.oldHomes=Find.Maps.Where(m=>m.IsPlayerHome).Select(m=>m.Tile.tileId).ToList();
            if(t.id=="recruits") trials.recruits=People.Select(p=>p.thingIDNumber).ToList();
            StartActivity(t,trials);
            if(t.Milestone)StartMilestone(t,trials);
            if(t.group==TrialGroup.Community) StartCommunity(t,trials);
            if((t.Calamity && !StartConditions(t,map,trials)) ||
                !BeginTrialThreat(t,map,trials))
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
            int bonus=TrialPayout(t,last,out wallet.trialFraction);
            bonus=CreditMP(bonus);
            Messages.Message(t.title+" complete  ·  +"+bonus+" permanent MP",MessageTypeDefOf.PositiveEvent,false);
        }

        private void EnsureTrials()
        {
            if(GravshipInFlight)return;
            bool current=board.next>Now && board.next<=Now+OfferPeriod;
            if(current && board.offerLimit>=TrialOfferLimit) return;
            var map=hero.MapHeld;
            if(map==null || !map.IsPlayerHome)map=Find.Maps.FirstOrDefault(m=>m.IsPlayerHome);
            if(map==null)return;
            int cycle=Math.Max(0,Now-started)/OfferPeriod;
            RollTrials(map,current ? board.next : started+(cycle+1)*OfferPeriod,current);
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
            if(t.Raid && trials.hurt)
            { FinishTrial(trials,false,t.id=="flawless" ? "a colonist took damage" : t.id=="defense" ? "the protagonist fought" : "the protagonist took damage");return; }
            if(GravshipInFlight && WaitForLanding(t,trials))
            {
                // The deadline keeps running even when the roster or destination is unavailable.
                EvaluateTrial(t,trials);
                return;
            }
            var map=TrialMap(trials);
            if(t.Calamity && !TrialConditionsIntact(map,trials))
            { FinishTrial(trials,false,"condition ended early");return; }
            if(t.Milestone) UpdateMilestone(t,trials);
            if(t.id=="promised")CheckPromisedLand(trials);
            if(t.id=="pandora" || t.id=="horsemen")
                if(!CheckSequence(t,map,trials))return;
            if(t.id=="solo" || t.id=="last")
                if(People.Count!=1 || !People.Contains(hero)){FinishTrial(trials,false,"another colonist joined");return;}
            if(t.id=="power" && UsingPower()){FinishTrial(trials,false,"electricity used");return;}
            if(t.id=="wealth") trials.progress=Math.Max(0,HomeWealth()-trials.wealth);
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
                float threshold=t.id=="mood" ? trials.moodPercent/100f : .75f;
                bool good=moods.Count>0 && moods.Average()>threshold && (t.id!="society" || People.Count>=15);
                if(!good) trials.holdSince=-1;
                else if(trials.holdSince<0)trials.holdSince=Now;
                trials.progress=trials.holdSince<0?0:(Now-trials.holdSince)/(float)Day;
            }
            if(!CheckActivity(trials))return;
            if(t.group==TrialGroup.Community && !CheckCommunity(t,trials)) return;
            if(t.Raid)
            {
                if(map==null || !map.IsPlayerHome){FinishTrial(trials,false,"home lost");return;}
                TrackRaids(map,t,trials);
            }
            EvaluateTrial(t,trials);
        }

        private void EvaluateTrial(Trial t,TrialState trials)
        {
            bool met=trials.progress>=trials.goal;
            if(t.id=="machinesonly" && met && !trials.fought)
            { FinishTrial(trials,false,"no controlled mech fought");return; }
            if(t.id=="gladiator" && met && !trials.fought)
            { FinishTrial(trials,false,"the protagonist did not fight");return; }
            if(TrialTime(trials)==0)FinishTrial(trials,met,"time expired");
            else if(!t.survival && met)FinishTrial(trials,true,null);
            else if(!trials.warned && TrialTime(trials)<=Day)
            {
                trials.warned=true;
                Messages.Message(t.title+"  ·  One day remaining. "+TrialProgress(trials),MessageTypeDefOf.CautionInput,false);
            }
        }
    }
}
