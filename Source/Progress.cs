using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimRogue
{
    internal enum QuestGroup { Survival, Combat, Production, Crafting, Colony, World }

    internal class Goal
    {
        public readonly QuestGroup group;
        public readonly string key, title, task;
        public readonly int target, reward, days;
        public Goal(QuestGroup group, string key, string title, string task, int target, int reward, int days)
        { this.group = group; this.key = key; this.title = title; this.task = task; this.target = target; this.reward = reward; this.days = days; }

        internal bool Enabled => key=="court" ? ModsConfig.RoyaltyActive : key=="role" ? ModsConfig.IdeologyActive :
            key=="overseer" || key=="raised" ? ModsConfig.BiotechActive : key=="KillsEntities" ? ModsConfig.AnomalyActive :
            key!="orbit" || ModsConfig.OdysseyActive;

        internal static readonly Goal[] All = {
            new Goal(QuestGroup.Colony, "friend","Kindred spirits","Reach mutual +75 opinion with a companion",1,15,-1),
            new Goal(QuestGroup.Colony, "vows","Wedding bells","Have a married couple in the colony",1,15,-1),
            new Goal(QuestGroup.Crafting, "artisan","In good hands","Have a companion make a masterwork or better",1,15,30),
            new Goal(QuestGroup.Survival, "medic","On the mend","Have companions perform 15 tends",15,10,15),
            new Goal(QuestGroup.Combat, "watch","Standing guard","Have companions defeat 10 hostiles",10,10,15),
            new Goal(QuestGroup.Survival, "FiresExtinguished","Bucket brigade","Extinguish 25 fires",25,5,15),
            new Goal(QuestGroup.World, "court","At court","Have a colonist with a royal title",1,10,-1),
            new Goal(QuestGroup.Colony, "role","A calling","Have a colonist hold an ideology role",1,10,-1),
            new Goal(QuestGroup.Production, "overseer","Helping hands","Control 3 mechs with one mechanitor",1,15,-1),
            new Goal(QuestGroup.Colony, "raised","Coming of age","Raise a child to adulthood in the colony",1,25,60),
            new Goal(QuestGroup.Combat, "KillsEntities","In the dark","Kill 10 entities",10,10,15),
            new Goal(QuestGroup.World, "orbit","Above the rim","Have a colonist on an orbital map",1,20,-1),
            new Goal(QuestGroup.Survival, "year","Another orbit","Survive 60 days",60,30,0),
            new Goal(QuestGroup.Combat, "kills","Bloodied","Kill 10 pawns",10,5,30),
            new Goal(QuestGroup.Survival, "stand","Back on your feet","Recover from being downed",1,3,15),
            new Goal(QuestGroup.Combat, "KillsMechanoids","Scrap heap","Destroy 10 mechanoids",10,15,30),
            new Goal(QuestGroup.Combat, "bugs","Exterminator","Kill 20 insects",20,10,30),
            new Goal(QuestGroup.Production, "PlantsHarvested","Bumper crop","Harvest 500 plants",500,5,15),
            new Goal(QuestGroup.Production, "MealsCooked","Kitchen shift","Cook 100 meals",100,5,15),
            new Goal(QuestGroup.Production, "ThingsConstructed","Brick by brick","Build 100 structures",100,5,15),
            new Goal(QuestGroup.Production, "CellsMined","Into the mountain","Mine 250 tiles",250,5,15),
            new Goal(QuestGroup.Survival, "TimesTendedOther","Steady hands","Tend 25 injuries or illnesses",25,5,15),
            new Goal(QuestGroup.Colony, "research","Breakthrough","Finish 5 research projects",5,10,30),
            new Goal(QuestGroup.Crafting, "Excellent","Fine workmanship","Create 5 excellent items",5,10,30),
            new Goal(QuestGroup.Crafting, "Masterwork","Master artisan","Create a masterwork",1,15,30),
            new Goal(QuestGroup.Crafting, "Legendary","One for the ages","Create a legendary item",1,50,60),
            new Goal(QuestGroup.Colony, "PrisonersRecruited","Second chances","Recruit 3 prisoners",3,10,30),
            new Goal(QuestGroup.Colony, "rescue","Good neighbors","Rescue 5 downed outsiders",5,10,30),
            new Goal(QuestGroup.World, "sell","Open for business","Sell goods worth 5,000 silver",5000,10,30),
            new Goal(QuestGroup.Production, "AnimalsTamed","Animal whisperer","Tame 10 animals",10,5,30),
            new Goal(QuestGroup.Colony, "child","New generation","Have a child",1,20,60),
            new Goal(QuestGroup.World, "travel","Long haul","Travel 100 world tiles",100,10,30),
            new Goal(QuestGroup.World, "visit","Diplomatic circuit","Visit 3 foreign settlements",3,10,30),
            new Goal(QuestGroup.World, "encounter","Off the beaten path","Complete 3 world encounters",3,15,30),
            new Goal(QuestGroup.Survival, "five","Putting down roots","Survive 5 years in one life",300,100,-1),
            new Goal(QuestGroup.World, "ally","Common ground","Form an alliance",1,15,0),
            new Goal(QuestGroup.Colony, "population","A thriving colony","Reach 10 colonists",10,25,-1)
        };
        internal static readonly Dictionary<string,Goal> Index = All.ToDictionary(g => g.key);
    }

    internal sealed class StoryGoal
    {
        internal readonly string name, objective;
        internal readonly int reward;
        internal readonly bool endsLife;
        internal readonly Func<Wallet,int> Wins;
        private StoryGoal(string name,string objective,int reward,Func<Wallet,int> wins,bool endsLife=true)
        { this.name=name; this.objective=objective; this.reward=reward; Wins=wins; this.endsLife=endsLife; }

        internal static readonly StoryGoal[] All = {
            new StoryGoal("Void awakening","Complete the Void awakening quest.",500,w=>w.awakenings,false),
            new StoryGoal("Ship launch","Launch a ship with colonists aboard.",1000,w=>w.shipLaunches),
            new StoryGoal("Royal ascent","Leave the planet with the Imperial court.",1000,w=>w.royalAscents),
            new StoryGoal("Archonexus","Activate the Archonexus core.",2000,w=>w.archonexusWins),
            new StoryGoal("Mechhive","Destroy or scavenge the Cerebrex core in the orbital mechhive.",1000,w=>w.mechhiveWins)
        };
        internal bool Enabled => name=="Mechhive" ? ModsConfig.OdysseyActive : name=="Void awakening" ? ModsConfig.AnomalyActive :
            name=="Royal ascent" ? ModsConfig.RoyaltyActive : name!="Archonexus" || ModsConfig.IdeologyActive;

        internal string Unlock(RogueRun owner)
        {
            if (name=="Mechhive")
                return ModsConfig.BiotechActive ? "Optional starting mechlink  ·  +1 bandwidth per win  ·  +"+owner.BandwidthBonus+" earned" :
                    "Biotech required for the mechlink and bandwidth";
            if (name=="Ship launch")
                return "Biome choice  ·  +1 vault slot per launch  ·  "+owner.VaultSlots+" earned"+
                    (ModsConfig.BiotechActive && !ModsConfig.IdeologyActive ? "  ·  Unlocks archogenes" : "");
            if (name=="Royal ascent")
            {
                if (RogueRun.Expanded) return "+1 permanent psylink level  ·  Level "+owner.LinkLevel;
                if (owner.AllCastsEarned) return "All permanent psycasts earned  ·  Level "+owner.LinkLevel+" (max)";
                if (owner.LinkLevel>=owner.LevelLimit) return "Random permanent psycast from any level  ·  Level "+owner.LinkLevel+" (max)";
                return "+1 permanent psylink level and a random permanent psycast  ·  Level "+owner.LinkLevel;
            }
            if (name=="Archonexus")
                return ModsConfig.BiotechActive ? "+1 metabolic efficiency per ending  ·  +"+owner.MetabolicBonus+" earned  ·  "+
                    (owner.Archogenes ? "Archogenes unlocked" : "Unlocks archogenes") : "";
            return "+1 Shard per ending  ·  "+owner.Shards+" available  ·  Anomaly shop and contracts";
        }
    }

    public sealed partial class Wallet
    {
        internal long firstAge = -1, firstChrono;
        internal DevelopmentalStage firstStage;
        internal bool archo;
        internal int awakenings, archonexusWins;
        internal Dictionary<string,int> shardUpgrades = new Dictionary<string,int>();
        internal IEnumerable<string> UpgradeKeys => upgrades.Keys.Concat(shardUpgrades.Keys);
        internal int shipLaunches, royalAscents;
        internal List<AbilityDef> permanentCasts = new List<AbilityDef>();
        internal int deposit, mechhiveWins;
        internal bool startWithMechlink;
        internal int EndingSlots => StoryGoal.All.Count(s=>s.Wins(this)>0);
        internal string scenario;
        internal string biome;
        internal List<string> history = new List<string>();
        internal Dictionary<string,int> upgrades = new Dictionary<string,int>();
        private void SaveProgress()
        {
            SaveLegacy();
            SaveEndings();
            Scribe_Values.Look(ref firstAge, "firstAge", -1L);
            Scribe_Values.Look(ref firstChrono, "firstChrono");
            Scribe_Values.Look(ref firstStage, "firstStage");
            Scribe_Values.Look(ref awakenings, "voidAwakenings");
            Scribe_Values.Look(ref archonexusWins, "archonexusCompletions");
            Scribe_Collections.Look(ref shardUpgrades, "shardUpgrades", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref shipLaunches, "shipLaunches");
            Scribe_Values.Look(ref royalAscents, "royalAscents");
            Scribe_Collections.Look(ref permanentCasts,"permanentPsycasts",LookMode.Def);
            Scribe_Values.Look(ref archo, "archogenes");
            Scribe_Values.Look(ref deposit, "scenarioDeposit");
            Scribe_Values.Look(ref mechhiveWins, "mechhiveWins");
            Scribe_Values.Look(ref startWithMechlink, "startWithMechlink");
            Scribe_Values.Look(ref scenario, "scenarioChoice");
            Scribe_Values.Look(ref biome, "biomeChoice");
            Scribe_Collections.Look(ref upgrades, "upgrades", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref history, "history", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                history = history ?? new List<string>();
                upgrades = upgrades ?? new Dictionary<string,int>();
                shardUpgrades = shardUpgrades ?? new Dictionary<string,int>();
                permanentCasts = permanentCasts ?? new List<AbilityDef>();
                permanentCasts.RemoveAll(a=>a==null);
                foreach (var key in upgrades.Keys.Where(k=>k.StartsWith("contract/") || k.StartsWith("implant/") || k.StartsWith("link/") || k.StartsWith("cast/")).ToList())
                    upgrades.Remove(key);
            }
        }
    }

    public sealed partial class RogueRun
    {
        private int started = -1, earnedRP, earnedMP;
        internal string outcome;
        internal List<string> History => wallet.history;
        private Dictionary<string,int> counts = new Dictionary<string,int>(), ready = new Dictionary<string,int>();
        private HashSet<int> allies = new HashSet<int>(), visits = new HashSet<int>(), rescues = new HashSet<int>(), sites = new HashSet<int>();
        private float saleFraction;
        private int Now => Find.TickManager.TicksGame;

        // A new world has its own clock and can reuse pawn, settlement and faction IDs.
        // Only portable counters and durations travel through world generation.
        private MinorQuestCarryover pendingGoals;
        private sealed class MinorQuestCarryover
        {
            private readonly Dictionary<string,int> progress, cooldowns;
            private readonly float fraction;
            private readonly int survivalTicks, kills, killCooldown;

            internal MinorQuestCarryover(RogueRun old)
            {
                int now=old.Now;
                progress=old.counts.Where(kv=>kv.Value>0 && Goal.Index.TryGetValue(kv.Key,out var g) && g.days>=0)
                    .ToDictionary(kv=>kv.Key,kv=>kv.Value);
                // Negative entries mark goals completed once in the departing life.
                cooldowns=old.ready.Where(kv=>kv.Value>now).ToDictionary(kv=>kv.Key,kv=>kv.Value-now);
                fraction=old.saleFraction;
                survivalTicks=Math.Max(0,now-old.yearStart);
                kills=old.Progress("kills");
                killCooldown=old.Cooldown;
            }

            internal void Restore(RogueRun next)
            {
                int now=next.Now;
                next.counts=progress;
                next.ready=cooldowns.ToDictionary(kv=>kv.Key,kv=>now+kv.Value);
                next.saleFraction=fraction;
                // Leave the real arrival time alone for trials, contracts and Colony Legacy.
                next.yearStart=now-survivalTicks;
                next.carriedKills=kills;
                next.killReady=now+killCooldown;
            }
        }

        internal static RogueRun Live
        {
            get
            {
                if (Current.ProgramState != ProgramState.Playing) return null;
                var r = Current.Game?.GetComponent<RogueRun>();
                return r?.hero != null && !r.changingWorld && r.wallet != null && r.memory == null ? r : null;
            }
        }
        private void InitProgress()
        {
            if (started < 0) started = yearStart;
            if (wallet.firstAge < 0 && hero != null)
            {
                wallet.firstAge = hero.ageTracker.AgeBiologicalTicks;
                wallet.firstChrono = hero.ageTracker.AgeChronologicalTicks;
                wallet.firstStage = hero.DevelopmentalStage;
            }
        }

        private void SaveGoals()
        {
            SaveColony();
            Scribe_Values.Look(ref started,"arrival",-1);
            Scribe_Values.Look(ref earnedRP,"earnedRP");
            Scribe_Values.Look(ref earnedMP,"earnedMP");
            Scribe_Values.Look(ref outcome,"lifeOutcome");
            Scribe_Values.Look(ref saleFraction,"saleFraction");
            Scribe_Collections.Look(ref counts,"progress",LookMode.Value,LookMode.Value);
            Scribe_Collections.Look(ref ready,"cooldowns",LookMode.Value,LookMode.Value);
            Scribe_Collections.Look(ref allies,"allies",LookMode.Value);
            Scribe_Collections.Look(ref visits,"visits",LookMode.Value);
            Scribe_Collections.Look(ref rescues,"rescues",LookMode.Value);
            Scribe_Collections.Look(ref sites,"encounters",LookMode.Value);
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            counts = counts ?? new Dictionary<string,int>();
            ready = ready ?? new Dictionary<string,int>();
            allies = allies ?? new HashSet<int>();
            visits = visits ?? new HashSet<int>();
            rescues = rescues ?? new HashSet<int>();
            sites = sites ?? new HashSet<int>();
        }

        private void Archive()
        {
            if (wallet == null) return;
            // Keep the partial kill count even if the pawn is gone on checkpoint load.
            carriedKills=Progress("kills");
            killsAtStart=PawnKills;
            outcome = outcome ?? "Death";
            string legacy=ColonyLegacy();
            wallet.history.Add("Life " + life + "  ·  " + game.World.info.name + "  ·  " +
                (Math.Max(0, Now - started) / (double)GenDate.TicksPerDay).ToString("0.0") + " days\n" +
                outcome + "  ·  +" + earnedRP + " RP  ·  +" + earnedMP + " permanent MP"+legacy);
            wallet.deposit = 0;
            wallet.scenario = null;
            wallet.biome = null;
            wallet.rp = Math.Min(wallet.rp,MP);
        }

        internal int Progress(string key)
        {
            if (key == "year") return Days;
            if (key == "kills") return Cooldown > 0 ? 0 : Kills;
            if (key == "five") return (Now - started) / GenDate.TicksPerDay;
            if (key == "population") return PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoLodgers.Count;
            if (key == "ally") return allies.Count;
            return counts.TryGetValue(key, out int n) ? n : 0;
        }
        internal int Remaining(string key)
        {
            if (key == "kills") return Cooldown;
            if (!ready.TryGetValue(key, out int tick)) return 0;
            return tick < 0 ? -1 : Math.Max(0,tick - Now);
        }
        internal void Advance(string key, int amount = 1)
        {
            if (amount <= 0 || !Goal.Index.TryGetValue(key,out var goal) || !goal.Enabled || Remaining(key) != 0 || memory != null) return;
            int n = (counts.TryGetValue(key,out int prev) ? prev : 0) + amount;
            if (n < goal.target) { counts[key] = n; return; }
            counts[key] = 0;
            if (goal.days != 0) ready[key] = goal.days < 0 ? -1 : Now + goal.days * GenDate.TicksPerDay;
            Award(goal.title,goal.reward);
        }
        internal void Sold(float amount)
        {
            if (Remaining("sell") != 0) return;
            saleFraction += amount;
            int silver = (int)saleFraction;
            saleFraction -= silver;
            Advance("sell",silver);
        }
        internal void Visit(Settlement settlement)
        {
            if (settlement?.Faction == null || settlement.Faction.IsPlayer || Remaining("visit") != 0 || !visits.Add(settlement.ID)) return;
            Advance("visit");
            if (Progress("visit")==0) visits.Clear();
        }
        internal void Rescue(Pawn p)
        {
            CommunityRescue(p);
            if (Remaining("rescue") == 0 && rescues.Add(p.thingIDNumber)) Advance("rescue");
        }

        private void CheckGoals()
        {
            if (Remaining("five") == 0 && Progress("five") >= 300) Advance("five",300);
            if (Remaining("population") == 0 && Progress("population") >= 10) Advance("population",10);
            foreach (var f in Find.FactionManager.AllFactionsVisible)
                if (!f.IsPlayer && f.PlayerRelationKind == FactionRelationKind.Ally && allies.Add(f.loadID)) Advance("ally");
        }

        internal void RememberSite(int id) => sites.Add(id);
        internal bool HasEnding(StoryGoal story) => story.Wins(wallet)>0;
        internal void Settle(Quest q)
        {
            if (q.State != QuestState.EndedSuccess || memory != null || !settled.Add(q.id)) return;
            // Previously cached offers must not award points or advance the encounter goal.
            if (PassiveQuest(q))
            {
                ForgetOffer(q.id);
                sites.Remove(q.id);
                return;
            }
            switch (q.root?.defName)
            {
                case "EndGame_VoidAwakening": Story("Void awakening"); return;
                case "EndGame_RoyalAscent":
                case ModEndings.Empire:
                case ModEndings.Deserters: ModEndings.Signal(this,q.root); return;
                case "EndGame_ArchonexusVictory_ThirdCycle": Story("Archonexus"); return;
                case "Gravcore_Mechhive": Story("Mechhive"); return;
            }
            if (ModEndings.IsFinale(q)) return; // The actual endgame signal decides victory.
            if (Major(q))
            {
                var reward = RewardFor(q);
                Award(q.name, reward.RP, reward.MP);
            }
            if (sites.Remove(q.id) || q.PartsListForReading.OfType<QuestPart_SpawnWorldObject>().Any(p=>p.worldObject is Site))
                Advance("encounter");
        }
        internal void Story(string ending)
        {
            if (wallet == null || memory != null) return;
            bool empire=ending==ModEndings.Empire, deserters=ending==ModEndings.Deserters;
            if(empire || deserters) ending="Royal ascent";
            var story=StoryGoal.All.FirstOrDefault(s=>s.name==ending);
            if(story==null || !story.Enabled) return;
            bool first=!HasEnding(story);
            // Unlocks persist. Each distinct completion still pays its full reward.
            if(ending=="Void awakening") wallet.awakenings++;
            if(ending=="Archonexus") wallet.archonexusWins++;
            if(ending=="Mechhive") wallet.mechhiveWins++;
            string casts=ending=="Royal ascent" ? GrantRoyalAscent(empire,deserters) : "";
            if(ending=="Ship launch") wallet.shipLaunches++;
            if(ending=="Archonexus" || (ending=="Ship launch" && !ModsConfig.IdeologyActive)) wallet.archo=true;
            int amount=EarnMP(deserters ? ModEndings.DeserterReward : story.reward);
            string milestone=ending=="Ship launch" ? "  ·  Vault slots "+VaultSlots+(first?"  ·  Biome choice unlocked":"") :
                ending=="Mechhive" && ModsConfig.BiotechActive ? "  ·  +1 bandwidth (+"+BandwidthBonus+" total)" :
                ending=="Void awakening" ? "  ·  +1 Shard ("+Shards+" available)" :
                ending=="Archonexus" && ModsConfig.BiotechActive ? "  ·  +1 metabolic efficiency (+"+MetabolicBonus+" total)" :
                ending=="Royal ascent" ? "  ·  Permanent psylink level "+LinkLevel : "";
            if(casts.Length>0) milestone+="  ·  "+casts;
            if(empire) ending="Royal ascent (Empire)";
            if(deserters) ending="Royal ascent (Deserters)";
            if(first) milestone+="  ·  +1 trait slot";
            Messages.Message(ending + " · +" + amount + " permanent MP"+milestone+".",MessageTypeDefOf.PositiveEvent,false);
            if (!story.endsLife) return;
            EndStoryLife(ending);
        }
    }
}
