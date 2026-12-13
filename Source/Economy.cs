using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed class Wallet : IExposable
    {
        public int rp = 5, mp = 50;
        public bool supplyStartUnlocked;
        public List<SkillDef> passions = new List<SkillDef>();
        public void ExposeData()
        {
            Scribe_Values.Look(ref rp, "rp", 5);
            Scribe_Values.Look(ref mp, "mp", 50);
            Scribe_Values.Look(ref supplyStartUnlocked, "supplyStartUnlocked");
            Scribe_Collections.Look(ref passions, "reservedPassions", LookMode.Def);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (passions == null) passions = new List<SkillDef>();
                passions.RemoveAll(d => d == null);
            }
        }
    }

    public sealed partial class RogueRun
    {
        private Wallet wallet;
        private int yearStart, killsAtStart, killReady, launchesSeen;
        private bool shipEnding;
        private HashSet<int> settled = new HashSet<int>();
        private List<Thing> parcels = new List<Thing>();
        private bool supplyStart;
        private Window betweenLives;

        public Pawn Hero => hero;
        public bool Active => hero != null || memory != null;
        public int Life => life;
        public int RP => wallet?.rp ?? 0;
        public int MP => wallet == null ? 0 : wallet.mp - PassionCost * wallet.passions.Count;
        public int Days => Math.Max(0, Find.TickManager.TicksGame - yearStart) / GenDate.TicksPerDay;
        public int Cooldown => Math.Max(0, killReady - Find.TickManager.TicksGame);
        public int Kills => Math.Max(0, HumanKills - killsAtStart);
        public bool SuppliesUnlocked => wallet?.supplyStartUnlocked == true;
        public bool Here => hero != null && !hero.Dead && hero.Spawned && hero.Map == Find.CurrentMap && memory == null;
        private int HumanKills => hero?.records?.GetAsInt(RecordDefOf.KillsHumanlikes) ?? 0;

        private void InitializeEconomy()
        {
            if (wallet == null) wallet = new Wallet();
            yearStart = Find.TickManager.TicksGame;
            launchesSeen = Find.StoryWatcher.statsRecord.colonistsLaunched;
            killsAtStart = HumanKills;
            foreach (var q in Find.QuestManager.QuestsListForReading)
                if (q.State == QuestState.EndedSuccess) settled.Add(q.id);
        }

        public override void LoadedGame()
        {
            // Prototype 1 saves have the hero reference but no currency or quest history.
            if (Active && wallet == null) InitializeEconomy();
        }

        private void ExposeEconomy()
        {
            Scribe_Deep.Look(ref wallet, "imprintWallet");
            Scribe_Collections.Look(ref priorPassions, "priorPassions", LookMode.Def, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && priorPassions == null)
                priorPassions = new Dictionary<SkillDef, Passion>();
            Scribe_Values.Look(ref yearStart, "survivalStarted");
            Scribe_Values.Look(ref launchesSeen, "launchesSeen");
            Scribe_Values.Look(ref shipEnding, "shipEnding");
            Scribe_Values.Look(ref killsAtStart, "killBaseline");
            Scribe_Values.Look(ref killReady, "killReadyTick");
            Scribe_Collections.Look(ref settled, "settledQuests", LookMode.Value);
            Scribe_Collections.Look(ref parcels, "paidGoods", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (settled == null) settled = new HashSet<int>();
                if (parcels == null) parcels = new List<Thing>();
            }
        }

        public override void GameComponentTick()
        {
            if (hero == null || hero.Dead || memory != null || wallet == null) return;
            int tick = Find.TickManager.TicksGame;
            if (tick % 60 == 0 && parcels.Count > 0 && hero.Spawned) Deliver();
            if (tick % 250 != 0) return;
            while (tick - yearStart >= GenDate.TicksPerYear)
            {
                yearStart += GenDate.TicksPerYear;
                Award("Survived one year", 30, true);
            }
            if (tick < killReady) killsAtStart = HumanKills;
            else if (Kills >= 10)
            {
                killsAtStart = HumanKills;
                killReady = tick + 30 * GenDate.TicksPerDay;
                Award("Ten humanlike kills", 5, false);
            }
            foreach (var quest in Find.QuestManager.QuestsListForReading)
            {
                if (quest.State != QuestState.EndedSuccess || !settled.Add(quest.id)) continue;
                if (quest.root?.defName == "EndGame_VoidAwakening")
                {
                    wallet.mp += 500;
                    Messages.Message("Void awakening complete · Capacity +500 MP.", MessageTypeDefOf.PositiveEvent, false);
                }
                else if (quest.EverAccepted && !quest.hidden && quest.acceptanceExpireTick > 0)
                    Award(quest.name, MajorReward(quest), true);
            }
        }

        internal static int MajorReward(Quest q) => q.challengeRating >= 3 ? 35 : q.challengeRating == 2 ? 20 : 10;

        private void Award(string reason, int reward, bool unlock)
        {
            int gained = Math.Min(reward, MP - wallet.rp);
            wallet.rp += gained;
            bool first = unlock && !wallet.supplyStartUnlocked;
            if (unlock) wallet.supplyStartUnlocked = true;
            Messages.Message(reason + " · +" + gained + " RP" + (gained < reward ? " (capacity reached)" : "") +
                (first ? " · Provisioned landing unlocked." : "."), MessageTypeDefOf.PositiveEvent, false);
        }

        internal bool Buy(ShopCart cart)
        {
            if (!Here || cart.Cost < 1 || cart.Cost > RP || cart.Count == 0) return false;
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

        internal bool BuyEvent(IncidentDef incident, int price)
        {
            if (!Here || RP < price) return false;
            IIncidentTarget target = incident.targetTags.Contains(IncidentTargetTagDefOf.World) ? (IIncidentTarget)Find.World : hero.Map;
            var parms = StorytellerUtility.DefaultParmsNow(incident.category, target);
            if (!incident.Worker.CanFireNow(parms) || !incident.Worker.TryExecute(parms)) return false;
            wallet.rp -= price;
            return true;
        }

        internal bool BuyRain()
        {
            if (!Here || RP < 8) return false;
            var map = hero.Map;
            var rain = DefDatabase<WeatherDef>.GetNamed("Rain");
            if (map.weatherDecider.ForcedWeather != null || map.weatherManager.curWeather == rain ||
                !map.Biome.baseWeatherCommonalities.Any(w => w.weather == rain && w.commonality > 0) ||
                !rain.temperatureRange.Includes(map.mapTemperature.OutdoorTemp)) return false;
            map.weatherManager.TransitionTo(rain);
            wallet.rp -= 8;
            return true;
        }

        private bool AwaitShipCredits()
        {
            if (wallet == null || hero == null) return false;
            int launches = Find.StoryWatcher.statsRecord.colonistsLaunched;
            if (!shipEnding && launches > launchesSeen)
            {
                launchesSeen = launches;
                shipEnding = true;
                wallet.mp += 1000;
                wallet.supplyStartUnlocked = true;
                RecordDeath(hero);
            }
            if (!shipEnding) return false;
            var credits = Find.WindowStack.WindowOfType<Screen_Credits>();
            if (credits == null || !credits.wonGame) return false;
            credits.exitToMainMenu = false;
            return true;
        }

        private void ChooseLanding()
        {
            if (!SuppliesUnlocked) { BeginNextLife(); return; }
            var box = new Dialog_MessageBox("Your archotech imprint holds two landing patterns. Choose how to arrive on the next planet.",
                "Naked landing", () => StartWith(false), "Provisioned · 3 meals, 2 medicine", () => StartWith(true),
                title: "Choose your next start", layer: WindowLayer.Super);
            box.closeOnCancel = false;
            betweenLives = box;
            Find.WindowStack.Add(box);
        }
        private void StartWith(bool provisions)
        {
            supplyStart = provisions;
            BeginNextLife();
        }
    }
}



