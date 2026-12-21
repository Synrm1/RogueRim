using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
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
            new StoryGoal("Mechhive","Destroy or scavenge the Cerebrex core in the orbital mechhive.",500,w=>w.mechhiveWins,false)
        };
        internal bool Enabled => name=="Mechhive" ? ModsConfig.OdysseyActive : name=="Void awakening" ? ModsConfig.AnomalyActive :
            name=="Royal ascent" ? ModsConfig.RoyaltyActive : name!="Archonexus" || ModsConfig.IdeologyActive;

        internal string Unlock(RogueRun owner)
        {
            if (name=="Mechhive")
                return ModsConfig.BiotechActive ? "Starting mechlink  ·  +1 bandwidth and +1 NanoMachine Point per win" :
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
        // Inherent traits are separate from the MP and Shard shops and survive prestige.
        internal List<RememberedTrait> innateTraits = new List<RememberedTrait>();
        // Store def names so a temporarily disabled mod can't erase its skill records.
        private Dictionary<string,int> peakSkillLevels = new Dictionary<string,int>();
        internal int SkillPeak(SkillRecord skill) => peakSkillLevels.TryGetValue(skill.def.defName,out int peak)
            ? Math.Max(peak,skill.levelInt) : skill.levelInt;
        internal int RecordPeak(SkillDef skill,int level)
        {
            if(skill?.defName==null) return level;
            if(peakSkillLevels.TryGetValue(skill.defName,out int peak) && peak>=level) return peak;
            peakSkillLevels[skill.defName]=level;
            return level;
        }
        internal Dictionary<string,int> upgrades = new Dictionary<string,int>();
        private void SaveProgress()
        {
            SaveLegacy();
            SaveStartingMechs();
            SaveShopLists();
            SavePawnSettings();
            SaveCycles();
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
            Scribe_Collections.Look(ref innateTraits, "innateTraits", LookMode.Deep);
            Scribe_Collections.Look(ref peakSkillLevels,"peakSkillLevels",LookMode.Value,LookMode.Value);
            Scribe_Collections.Look(ref history, "history", LookMode.Value);
            Scribe_Collections.Look(ref engravings, "historyEngravings", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                engravings = engravings ?? new Dictionary<int,string>();
                history = history ?? new List<string>();
                innateTraits ??= new List<RememberedTrait>();
                peakSkillLevels ??= new Dictionary<string,int>();
                innateTraits.RemoveAll(t=>t?.Def==null);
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
        private int started = -1, earnedMP;
        internal string outcome;
        internal List<string> History => wallet.history;
        internal IReadOnlyDictionary<int,string> Engravings => wallet.engravings;
        private int Now => Find.TickManager.TicksGame;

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
            if(memory==null) TrackSkillPeaks();
            else memory.RestorePeakLevels(wallet);
            if (started < 0) started = Now;
            if (wallet.firstAge < 0 && hero != null)
            {
                wallet.firstAge = hero.ageTracker.AgeBiologicalTicks;
                wallet.firstChrono = hero.ageTracker.AgeChronologicalTicks;
                wallet.firstStage = hero.DevelopmentalStage;
            }
        }

        private void SaveLife()
        {
            SaveColony();
            Scribe_Values.Look(ref started,"arrival",-1);
            Scribe_Values.Look(ref earnedMP,"earnedMP");
            Scribe_Values.Look(ref outcome,"lifeOutcome");
            Scribe_Values.Look(ref combinedAwakening,"voidUniverseAwakening",-1);
            Scribe_Values.Look(ref combinedHive,"voidUniverseHive",-1);
        }

        private void Archive()
        {
            if (wallet == null) return;
            outcome = outcome ?? "Death";
            string legacy=ColonyLegacy();
            RecordCycleLife();
            wallet.history.Add("Life " + life + "  ·  " + game.World.info.name + "  ·  " +
                (Math.Max(0, Now - started) / (double)GenDate.TicksPerDay).ToString("0.0") + " days\n" +
                outcome + "  ·  +" + earnedMP + " permanent MP"+legacy);
            wallet.deposit = 0;
            wallet.scenario = null;
            wallet.biome = null;
            wallet.rp = 0;
        }

        private static string StoryName(Quest q)
        {
            switch(q.root?.defName)
            {
                case "EndGame_VoidAwakening": return "Void awakening";
                case "EndGame_RoyalAscent": return "Royal ascent";
                case ModEndings.Empire:
                case ModEndings.Deserters: return q.root.defName;
                case "EndGame_ArchonexusVictory_ThirdCycle": return "Archonexus";
                case "Gravcore_Mechhive": return "Mechhive";
                default: return null;
            }
        }

        internal bool HasEnding(StoryGoal story) => story.Wins(wallet)>0;
        internal void Settle(Quest q)
        {
            if (memory!=null || q.State!=QuestState.EndedSuccess) return;
            if(settled.Contains(q.id))return;
            if(q.id==combinedAwakening && VoidUniverseActive)
            {
                CompleteVoidUniverse();
                return;
            }
            if(VqeLine.For(q) is VqeLine line)
            {
                CompleteExpandedQuest(q,line);
                return;
            }
            string ending=StoryName(q);
            if (ending!=null && settled.Add(q.id)) Story(ending);
        }
        private string GrantMilestone(string ending,bool empire,bool deserters)
        {
            if(ending=="Void awakening") wallet.awakenings++;
            if(ending=="Archonexus") wallet.archonexusWins++;
            if(ending=="Mechhive") wallet.mechhiveWins++;
            if(ending=="Ship launch") wallet.shipLaunches++;
            if(ending=="Archonexus" || (ending=="Ship launch" && !ModsConfig.IdeologyActive)) wallet.archo=true;
            return ending=="Royal ascent" ? GrantRoyalAscent(empire,deserters) : "";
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
            string casts=GrantMilestone(ending,empire,deserters);
            wallet.cycle.Ending(empire ? "Empire" : deserters ? "Deserters" : story.name);
            int amount=EarnMP(deserters ? ModEndings.DeserterReward : story.reward);
            string milestone=ending=="Ship launch" ? "  ·  Vault slots "+VaultSlots+(first?"  ·  Biome choice unlocked":"") :
                ending=="Mechhive" && ModsConfig.BiotechActive ? "  ·  +1 permanent bandwidth  ·  +1 NanoMachine Point ("+NanoAvailable+" available)" :
                ending=="Void awakening" ? "  ·  +1 Shard ("+Shards+" available)" :
                ending=="Archonexus" && ModsConfig.BiotechActive ? "  ·  +1 metabolic efficiency (+"+MetabolicBonus+" total)" :
                ending=="Royal ascent" ? "  ·  Permanent psylink level "+LinkLevel : "";
            if(casts.Length>0) milestone+="  ·  "+casts;
            if(empire) ending="Royal ascent (Empire)";
            if(deserters) ending="Royal ascent (Deserters)";
            if(first) milestone+="  ·  +1 trait slot and +1 quest slot";
            Messages.Message(ending + " · +" + amount + " permanent MP"+milestone+".",MessageTypeDefOf.PositiveEvent,false);
            if (!story.endsLife) return;
            EndStoryLife(ending);
        }
    }
}
