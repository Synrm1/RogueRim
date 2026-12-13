using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Profile;

namespace RimRogue
{
    public sealed class RebirthPart : ScenPart
    {
        public override void Notify_PawnDied(Corpse corpse)
        {
            Current.Game.GetComponent<RogueRun>()?.RecordDeath(corpse?.InnerPawn);
        }
    }

    public sealed partial class RogueRun : GameComponent
    {
        private readonly Game game;
        private Pawn hero;
        private LifeMemory memory;
        private int life = 1;
        private Dialog_MessageBox deathDialog;
        private bool changingWorld;

        public RogueRun(Game game) { this.game = game; }

        public override void StartedNewGame()
        {
            if (!game.Scenario.AllParts.Any(part => part is RebirthPart)) return;
            hero = game.InitData.startingAndOptionalPawns[0];
            InitializeEconomy();
            Find.LetterStack.ReceiveLetter("Rim Rogue · Life " + life,
                hero.Name.ToStringShort + " stands on " + Find.World.info.name +
                ". This life ends when they die. Their skills and traits will follow them to the next planet.",
                LetterDefOf.NeutralEvent, hero);
        }

        public void RecordDeath(Pawn dead)
        {
            if (dead == null || dead != hero || memory != null) return;
            memory = new LifeMemory(dead);
            foreach (var kv in priorPassions) memory.RemoveImprint(kv.Key, kv.Value);
        }

        public override void GameComponentUpdate()
        {
            if (Current.ProgramState != ProgramState.Playing || changingWorld || AwaitShipCredits()) return;
            // Also catches deaths that produce no corpse, including off-map deaths.
            if (memory == null && hero != null && hero.Dead) RecordDeath(hero);
            if (memory == null || (betweenLives != null && Find.WindowStack.IsOpen(betweenLives)) || (deathDialog != null && Find.WindowStack.IsOpen(deathDialog))) return;
            Find.TickManager.Pause();
            deathDialog = new Dialog_MessageBox(
                (shipEnding ? "Ship launched. The archotech imprint gained 1,000 MP on " : memory.name.ToStringShort + " has died on ") + Find.World.info.name +
                ". Choose a landing for the next life. Skills, passions and traits survive the crossing.",
                "Begin life " + (life + 1), ChooseLanding, "Passion upgrades", OpenImprints, title: "Rim Rogue · Life " + life + " ended",
                layer: WindowLayer.Super);
            deathDialog.forcePause = true;
            deathDialog.closeOnCancel = false;
            Find.WindowStack.Add(deathDialog);
        }

        private void BeginNextLife()
        {
            if (changingWorld) return;
            changingWorld = true;
            // Store the completed life before dismantling its world. A loaded
            // checkpoint presents the same choice even if the corpse was destroyed.
            var checkpoint = "Rim Rogue - Life " + life + " - " + Guid.NewGuid().ToString("N").Substring(0, 10);
            GameDataSaveLoader.SaveGame(checkpoint);
            if (!SaveGameFilesUtility.SavedGameNamedExists(checkpoint))
            {
                changingWorld = false;
                Find.WindowStack.Add(new Dialog_MessageBox("Rim Rogue could not write the end-of-life save. Check your save folder and free space, then try again."));
                return;
            }

            var previous = game.World.info;
            var factions = previous.factions?.ToList();
            var storyteller = game.storyteller;
            var commitment = game.Info.permadeathMode;
            var classicIdeology = ModsConfig.IdeologyActive && Find.IdeoManager.classicMode;
            var nextLife = life + 1;
            var inherited = memory;
            var nextWallet = wallet;
            bool takeSupplies = supplyStart && wallet.supplyStartUnlocked;

            LongEventHandler.QueueLongEvent(() =>
            {
                MemoryUtility.ClearAllMapsAndWorld();
                Current.ProgramState = ProgramState.Entry;
                Game.ClearCaches();
                var next = new Game();
                Current.Game = next;
                next.InitData = new GameInitData
                {
                    startedFromEntry = true,
                    permadeathChosen = true,
                    permadeath = commitment,
                    mapSize = previous.initialMapSize.x
                };
                next.Scenario = DefDatabase<ScenarioDef>.GetNamed("RimRogue").scenario;
                next.Scenario.PreConfigure();
                next.storyteller = new Storyteller(storyteller.def, storyteller.difficultyDef, storyteller.difficulty);
                next.World = WorldGenerator.GenerateWorld(previous.planetCoverage, Guid.NewGuid().ToString("N"),
                    previous.overallRainfall, previous.overallTemperature, previous.overallPopulation,
                    previous.landmarkDensity, factions, previous.pollution);
                next.InitData.ChooseRandomStartingTile();
                if (ModsConfig.IdeologyActive) Find.IdeoManager.classicMode = classicIdeology;
                var faction = Faction.OfPlayer;
                if (faction.ideos != null && faction.ideos.PrimaryIdeo == null)
                {
                    faction.ideos.ChooseOrGenerateIdeo(new IdeoGenerationParms(faction.def, forceNoExpansionIdeo: classicIdeology));
                    faction.ideos.PrimaryIdeo.initialPlayerIdeo = true;
                }
                next.Scenario.PostIdeoChosen();
                var successor = inherited.CreateSuccessor();
                if (takeSupplies)
                {
                    next.InitData.startingPossessions[successor].Add(new ThingDefCount(ThingDefOf.MealSurvivalPack, 3));
                    next.InitData.startingPossessions[successor].Add(new ThingDefCount(ThingDefOf.MedicineIndustrial, 2));
                }
                next.InitData.PrepForMapGen();
                next.Scenario.PreMapGenerate();
                var run = next.GetComponent<RogueRun>();
                run.life = nextLife;
                run.wallet = nextWallet;
                run.ApplyImprints(successor);
            }, "Play", "GeneratingWorld", true, ex =>
            {
                Log.Error("[Rim Rogue] Could not begin the next life. Load " + checkpoint + " to retry.\n" + ex);
                GenScene.GoToMainMenu();
            });
            game.Dispose();
        }

        public override void ExposeData()
        {
            ExposeEconomy();
            Scribe_References.Look(ref hero, "protagonist");
            Scribe_Deep.Look(ref memory, "deathMemory");
            Scribe_Values.Look(ref life, "life", 1);
        }
    }
}





