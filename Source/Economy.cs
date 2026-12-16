using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class Wallet : IExposable
    {
        public int rp, mp = 500;
        public Dictionary<SkillDef, Passion> purchased = new Dictionary<SkillDef, Passion>();
        public List<SkillDef> passions = new List<SkillDef>();
        public void ExposeData()
        {
            SaveProgress();
            SavePrestige();
            // Older saves omitted these values when they equaled the original defaults.
            Scribe_Values.Look(ref rp, "rp", 5, forceSave: true);
            Scribe_Values.Look(ref mp, "mp", 50, forceSave: true);
            Scribe_Collections.Look(ref purchased, "purchasedPassions", LookMode.Def, LookMode.Value);
            Scribe_Collections.Look(ref passions, "reservedPassions", LookMode.Def);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (purchased == null) purchased = new Dictionary<SkillDef, Passion>();
                if (passions == null) passions = new List<SkillDef>();
                passions.RemoveAll(d => d == null);
            }
        }
    }

    public sealed partial class RogueRun
    {
        private Wallet wallet;
        private int yearStart, killsAtStart, carriedKills, killReady, launchesSeen;
        private bool shipEnding;
        internal bool EndingLife => shipEnding;
        private HashSet<int> settled = new HashSet<int>();
        private List<Thing> parcels = new List<Thing>();
        private bool openingPending;
        private int genePurchases;

        public Pawn Hero => hero;
        public bool Active => hero != null || memory != null;
        public int Life => life;
        public int RP => wallet?.rp ?? 0;
        public int MP => wallet == null ? 0 : Math.Max(0, wallet.mp - wallet.deposit - wallet.upgrades.Values.Sum() - LegacyPassionCost * wallet.passions.Count - wallet.purchased.Values.Sum(PassionPrice));
        public int Days => Math.Max(0, Find.TickManager.TicksGame - yearStart) / GenDate.TicksPerDay;
        public int Cooldown => Math.Max(0, killReady - Find.TickManager.TicksGame);
        public int Kills => carriedKills + Math.Max(0, PawnKills - killsAtStart);
        public bool Here => hero != null && !hero.Dead && hero.Spawned && hero.Map == Find.CurrentMap && memory == null;
        private int PawnKills => hero?.records?.GetAsInt(RecordDefOf.Kills) ?? 0;
        private int legacyKillBaseline;

        private void InitializeEconomy()
        {
            if (wallet == null) wallet = new Wallet();
            yearStart = Find.TickManager.TicksGame;
            InitProgress();
            launchesSeen = Find.StoryWatcher.statsRecord.colonistsLaunched;
            killsAtStart = PawnKills;
            foreach (var q in Find.QuestManager.QuestsListForReading)
                if (q.State == QuestState.EndedSuccess) settled.Add(q.id);
        }

        public override void LoadedGame()
        {
            // Prototype 1 saves have the hero reference but no currency or quest history.
            if (wallet != null)
            {
                InitProgress();
                ReleaseRemovedPowers();
            }
            if (Active && wallet == null) InitializeEconomy();
            else if (hero != null && killsAtStart < 0)
            {
                int previousProgress = Math.Max(0, hero.records.GetAsInt(RecordDefOf.KillsHumanlikes) - legacyKillBaseline);
                killsAtStart = Math.Max(0, PawnKills - previousProgress);
            }
        }

        private void ExposeEconomy()
        {
            SaveGoals();
            Scribe_Deep.Look(ref trials,"rogueTrials");
            if(trials==null) trials=new TrialState();
            Scribe_Values.Look(ref openingPending, "openingImprint");
            Scribe_Values.Look(ref genePurchases, "genePurchases");
            Scribe_Deep.Look(ref wallet, "imprintWallet");
            Scribe_Collections.Look(ref priorPassions, "priorPassions", LookMode.Def, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && priorPassions == null)
                priorPassions = new Dictionary<SkillDef, Passion>();
            Scribe_Values.Look(ref yearStart, "survivalStarted");
            Scribe_Values.Look(ref launchesSeen, "launchesSeen");
            Scribe_Values.Look(ref shipEnding, "shipEnding");
            Scribe_Values.Look(ref killsAtStart, "pawnKillBaseline", -1);
            Scribe_Values.Look(ref carriedKills, "carriedMinorKills");
            if (Scribe.mode == LoadSaveMode.LoadingVars && killsAtStart < 0)
                Scribe_Values.Look(ref legacyKillBaseline, "killBaseline");
            Scribe_Values.Look(ref killReady, "killReadyTick");
            Scribe_Collections.Look(ref settled, "settledQuests", LookMode.Value);
            Scribe_Collections.Look(ref majorRewards, "majorQuestOffers", LookMode.Value, LookMode.Deep);
            Scribe_Collections.Look(ref parcels, "paidGoods", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (settled == null) settled = new HashSet<int>();
                if (majorRewards == null) majorRewards = new Dictionary<int,MajorReward>();
                if (parcels == null) parcels = new List<Thing>();
            }
        }

        public override void GameComponentTick()
        {
            if (hero == null || hero.Dead || memory != null || wallet == null) return;
            int tick = Find.TickManager.TicksGame;
            if (tick % 60 == 0 && parcels.Count > 0 && hero.Spawned) Deliver();
            if (tick % 250 != 0)
            {
                if (tick-started==Contract.Days*GenDate.TicksPerDay) CheckContracts();
                return;
            }
            if(RoyalShop && ModsConfig.RoyaltyActive && lastLink!=hero.GetPsylinkLevel()) RestoreCasts(hero);
            if(raidPawns.Count>0) PruneRaidPawns();
            TrackColony();
            TickTrials();
            CheckContracts();
            while (tick - yearStart >= GenDate.TicksPerYear)
            {
                yearStart += GenDate.TicksPerYear;
                Award("Survived one year", 30);
            }
            if (tick < killReady) killsAtStart = PawnKills;
            else if (Kills >= 10)
            {
                carriedKills = 0;
                killsAtStart = PawnKills;
                killReady = tick + 30 * GenDate.TicksPerDay;
                Award("Ten pawn kills", 5);
            }
            CheckGoals();
            foreach (var quest in Find.QuestManager.QuestsListForReading) Settle(quest);
        }

        private void Award(string reason, int reward, int bonusMP = 0)
        {
            if(trials.id=="reject") reward=0;
            // Increase capacity before crediting the RP from the same quest.
            bonusMP=EarnMP(bonusMP);
            CreditRP(reason,reward,bonusMP);
        }

        private int CreditRP(string reason,int amount,int bonusMP=0)
        {
            int reward=Scaled(amount,wallet.rpFraction,out int fraction);
            int gained = Math.Min(reward, Math.Max(0, MP - wallet.rp));
            if(reward>0 && gained==reward) wallet.rpFraction=fraction;
            wallet.rp += gained;
            earnedRP += gained;
            string bonus = bonusMP > 0 ? " · +" + bonusMP + " permanent MP" : "";
            Messages.Message(reason + " · +" + gained + " RP" + bonus + (gained < reward ? " (capacity reached)." : "."), MessageTypeDefOf.PositiveEvent, false);
            return gained;
        }

        internal bool Buy(ShopCart cart)
        {
            if (TrialShopLocked || !Here || cart.Cost < 1 || cart.Cost > RP || cart.Count == 0) return false;
            if(trials.id=="wealth") trials.wealth+=(float)cart.Silver;
            wallet.rp -= cart.Cost;
            cart.TransferTo(parcels);
            Deliver();
            return true;
        }

        private void Deliver()
        {
            for (int i = parcels.Count - 1; i >= 0; i--)
            {
                var item = parcels[i];
                if (item == null || item.Destroyed || item.Spawned ||
                    GenPlace.TryPlaceThing(item, hero.Position, hero.Map, ThingPlaceMode.Near))
                    parcels.RemoveAt(i);
            }
        }
        internal int Pending => parcels.Count;

        private bool AwaitShipCredits()
        {
            if (wallet == null || hero == null) return false;
            int launches = Find.StoryWatcher.statsRecord.colonistsLaunched;
            if (!shipEnding && launches > launchesSeen)
            {
                launchesSeen = launches;
                Story("Ship launch");
            }
            if (!shipEnding) return false;
            if (ShipCountdown.CountingDown || ArchonexusCountdown.CountdownActivated) return true;
            var credits = Find.WindowStack.WindowOfType<Screen_Credits>();
            if (credits == null || !credits.wonGame) return false;
            credits.exitToMainMenu = false;
            return true;
        }

    }
}
