using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimRogue
{
    public sealed partial class Wallet : IExposable
    {
        // The wallet follows the protagonist across new worlds, saves and prestige.
        internal string checkpointId = Guid.NewGuid().ToString("N");
        public int rp, mp;
        public Dictionary<SkillDef, Passion> purchased = new Dictionary<SkillDef, Passion>();
        public List<SkillDef> passions = new List<SkillDef>();
        public void ExposeData()
        {
            Scribe_Values.Look(ref checkpointId, "reincarnationCheckpointId");
            SaveProgress();
            SavePrestige();
            // Older saves omitted these values when they equaled the original defaults.
            Scribe_Values.Look(ref rp, "rp", 5, forceSave: true);
            Scribe_Values.Look(ref mp, "mp", 50, forceSave: true);
            Scribe_Collections.Look(ref purchased, "purchasedPassions", LookMode.Def, LookMode.Value);
            Scribe_Collections.Look(ref passions, "reservedPassions", LookMode.Def);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (!Guid.TryParseExact(checkpointId, "N", out _))
                    checkpointId = Guid.NewGuid().ToString("N");
                if (purchased == null) purchased = new Dictionary<SkillDef, Passion>();
                if (passions == null) passions = new List<SkillDef>();
                passions.RemoveAll(d => d == null);
            }
        }
    }

    public sealed partial class RogueRun
    {
        private Wallet wallet;
        private int launchesSeen;
        private bool shipEnding;
        internal bool EndingLife => shipEnding;
        private HashSet<int> settled = new HashSet<int>();
        private List<Thing> parcels = new List<Thing>();
        private bool openingPending;
        private int genePurchases;
        // Half of one prestige basis point on 1 MP is exactly 1/20,000 RP.
        private const int RPUnits = 20000;
        private int lastRPDay, rpFractionUnits;

        // Prestige credits only complete hundreds of MP. Each one adds one basis point.
        private static decimal RecoveryRate(long creditedMP, bool longRoad=false) =>
            (1m + (creditedMP / 100) / 100m) * (longRoad ? 0.5m : 1m);
        private static string RecoveryPercent(long creditedMP, bool longRoad=false) =>
            RecoveryRate(creditedMP,longRoad).ToString("0.###")+"%";
        private bool LongRoad => memory!=null || openingPending ? wallet.nextChallenges.Contains("road") : ChallengeActive("road");
        private decimal DailyRP(int cap) => cap * RecoveryRate(wallet.prestigeMP,LongRoad) / 100m;
        private decimal PartialRP => rpFractionUnits / (decimal)RPUnits;

        // Count elapsed days in this world. No credit for time at full capacity.
        private void RecoverRP()
        {
            int day=(Now-started)/Day;
            if(day<=lastRPDay) return;
            int cap=MP;
            if(Running("pricepower")!=null){lastRPDay=day;return;}
            decimal credit=PartialRP+(day-lastRPDay)*DailyRP(cap);
            lastRPDay=day;
            wallet.rp=(int)Math.Min(cap,wallet.rp+credit);
            rpFractionUnits=wallet.rp==cap ? 0 : (int)((credit%1m)*RPUnits);
        }

        public Pawn Hero => hero;
        public bool Active => hero != null || memory != null;
        public int Life => life;
        // During setup the balance is a preview of the next life after reservations.
        public int RP => openingPending || memory!=null ? MP : wallet?.rp ?? 0;
        public int MP => wallet == null ? 0 : Math.Max(0, wallet.mp - wallet.deposit - wallet.upgrades.Values.Sum() - LegacyPassionCost * wallet.passions.Count - wallet.purchased.Values.Sum(PassionPrice));
        public bool Here => hero != null && !hero.Dead && hero.Spawned && hero.Map == Find.CurrentMap && memory == null;

        private void InitializeEconomy()
        {
            if (wallet == null) wallet = new Wallet();
            started = Find.TickManager.TicksGame;
            InitProgress();
            launchesSeen = Find.StoryWatcher.statsRecord.colonistsLaunched;
            foreach (var q in Find.QuestManager.QuestsListForReading)
                if (q.State == QuestState.EndedSuccess && (StoryName(q)!=null || VqeLine.For(q)!=null)) settled.Add(q.id);
        }

        public override void LoadedGame()
        {
            // Prototype 1 saves have the hero reference but no currency or quest history.
            if (wallet != null)
            {
                InitProgress();
                // A checkpoint from before trait tracking may contain event traits.
                memory?.RestoreInnateTraits(wallet);
                ReleaseRemovedPowers();
                if(VoidUniverseActive && combinedAwakening<0 && memory==null) TrackVoidUniverse();
                if(lastRPDay<0) lastRPDay=Math.Max(0,(Now-started)/Day);
            }
            if (Active && wallet == null) InitializeEconomy();
        }

        private void ExposeEconomy()
        {
            SaveLife();
            SaveShopCart();
            SaveEvents();
            SaveChallenges();
            SaveTrialHistory();
            Scribe_Values.Look(ref lastRPDay,"lastRPDay",-1,true);
            Scribe_Values.Look(ref rpFractionUnits,"rpFractionUnits",-1);
            if (Scribe.mode==LoadSaveMode.LoadingVars && rpFractionUnits<0)
            {
                Scribe_Values.Look(ref rpFractionUnits,"rpTenThousandths",-1);
                if (rpFractionUnits<0)
                {
                    Scribe_Values.Look(ref rpFractionUnits,"rpHundredths");
                    rpFractionUnits*=100;
                }
                rpFractionUnits*=RPUnits/10000;
                // Older Long Road saves never advanced the daily clock. Start at load.
                if(challenges?.Contains("road")==true) lastRPDay=-1;
            }
            Scribe_Deep.Look(ref board,"rogueTrials");
            if(board==null) board=new TrialBoard();
            Scribe_Values.Look(ref openingPending, "openingImprint");
            Scribe_Values.Look(ref genePurchases, "genePurchases");
            Scribe_Deep.Look(ref wallet, "imprintWallet");
            Scribe_Collections.Look(ref priorPassions, "priorPassions", LookMode.Def, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && priorPassions == null)
                priorPassions = new Dictionary<SkillDef, Passion>();
            Scribe_Values.Look(ref launchesSeen, "launchesSeen");
            Scribe_Values.Look(ref shipEnding, "shipEnding");
            Scribe_Collections.Look(ref expandedQuestWins,"expandedQuestWins",LookMode.Value,LookMode.Value);
            Scribe_Collections.Look(ref settled, "settledQuests", LookMode.Value);
            Scribe_Collections.Look(ref parcels, "paidGoods", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                expandedQuestWins??=new Dictionary<string,int>();
                if (settled == null) settled = new HashSet<int>();
                if (parcels == null) parcels = new List<Thing>();
            }
        }

        public override void GameComponentTick()
        {
            if (hero == null || hero.Dead || memory != null || wallet == null) return;
            if (startingMechsPending && hero.Spawned) DeployStartingMechs();
            int tick = Find.TickManager.TicksGame;
            if (tick % 60 == 0) TrackSkillPeaks();
            RecoverRP();
            MatureChallenges();
            if (tick % 60 == 0 && parcels.Count > 0 && hero.Spawned) Deliver();
            if (tick % 250 != 0)
            {
                if (tick-started==Contract.Days*GenDate.TicksPerDay) CheckContracts();
                return;
            }
            if(raidPawns.Count>0) PruneRaidPawns();
            if(goldenAgeUntil>tick) ApplyGoldenAge();
            TrackColony();
            TickTrials();
            TickPandora();
            CheckContracts();
            foreach (var quest in Find.QuestManager.QuestsListForReading)
                Settle(quest);
        }

        internal Caravan DeliveryCaravan
        {
            get
            {
                if (!WorldRendererUtility.WorldSelected || hero == null || hero.Dead || memory != null || changingWorld) return null;
                var caravan = hero.GetCaravan();
                return caravan is { Spawned: true, IsPlayerControlled: true } && caravan.ContainsPawn(hero) ? caravan : null;
            }
        }

        internal bool MapDelivery => !WorldRendererUtility.WorldSelected && Here;

        internal bool Buy(ShopCart cart)
        {
            if (TrialShopLocked || !cart.Valid || cart.Cost < 1 || cart.Cost > RP || cart.Count == 0) return false;
            var caravan = DeliveryCaravan;
            if (caravan == null ? !MapDelivery : !cart.TryPack(caravan)) return false;
            if(Running("wealth") is TrialState wealth) wealth.wealth+=(float)cart.Silver;
            wallet.rp -= cart.Cost;
            foreach(var row in cart.rows) RememberPurchase(row.item);
            if (caravan != null)
            {
                cart.rows.Clear();
                return true;
            }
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
