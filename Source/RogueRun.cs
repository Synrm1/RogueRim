using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Profile;

namespace RimRogue
{
    public sealed class RebirthPart : ScenPart
    {
        public override void Notify_PawnGenerated(Pawn pawn, PawnGenerationContext context, bool redressed)
        {
            // This scenario callback runs for every candidate and reroll, before any
            // purchased upgrades or a successor's saved skills and traits are applied.
            if (context != PawnGenerationContext.PlayerStarter || Find.GameInitData == null) return;
            var traits = pawn.story?.traits;
            if (traits != null)
                foreach (var trait in traits.allTraits.ToList()) traits.RemoveTrait(trait);
            if (pawn.skills != null)
                foreach (var skill in pawn.skills.skills) skill.passion = Passion.None;
            pawn.Notify_DisabledWorkTypesChanged();
        }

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
        private BoundaryWindow boundary;
        private bool changingWorld;

        public RogueRun(Game game) { this.game = game; }

        internal void RecordSkillPeak(SkillDef def,int level) => wallet.RecordPeak(def,level);
        internal int SkillPeak(SkillRecord skill) => wallet.SkillPeak(skill);

        // Catch starting levels and mods that edit the raw field outside SkillRecord's methods.
        private void TrackSkillPeaks()
        {
            if(wallet==null || memory!=null || hero?.skills?.skills==null) return;
            foreach(var skill in hero.skills.skills) RecordSkillPeak(skill.def,skill.levelInt);
        }

        public override void StartedNewGame()
        {
            if (wallet == null && !game.Scenario.AllParts.Any(part => part is RebirthPart)) return;
            hero = game.InitData.startingAndOptionalPawns[0];
            InitializeEconomy();
            openingPending = life == 1;
            if (openingPending) RememberInnateTraits(hero.story.traits.allTraits);
            if (!openingPending)
            {
                wallet.rp = MP;
                wallet.RestorePawnSettings(hero);
                FillStartingNeeds();
                startingMechsPending = MechanitorUnlocked && wallet.startWithMechlink && wallet.startingMechs.Count>0;
            }
            // Both voluntary and normal rebirths start a new game. Loading a save does not.
            wallet.miraclePoints=wallet.maximumMiraclePoints;
            EnsureTrials();
            if (biomeNotice!=null) Messages.Message(biomeNotice,MessageTypeDefOf.NeutralEvent,false);
        }

        internal void RememberInnateTraits(IEnumerable<Trait> traits)
        {
            foreach(var trait in traits)
            {
                if(trait.sourceGene!=null || wallet.innateTraits.Any(t=>t.Def==trait.def)) continue;
                if(wallet.UpgradeKeys.Any(k=>k.StartsWith("t/"+trait.def.defName+"/"))) continue;
                wallet.innateTraits.Add(new RememberedTrait(trait));
            }
        }

        private void FillStartingNeeds()
        {
            if (hero.needs == null) return;
            // The scenario, genes and inherited upgrades have already set up this pawn.
            foreach (var need in hero.needs.AllNeeds.ToArray())
            {
                try
                {
                    // Mood has its own bar and opts out of the ordinary list.
                    if (need == hero.needs.mood || need.ShowOnNeedList) need.CurLevelPercentage = 1f;
                }
                catch (Exception ex)
                {
                    // A modded need with a custom setter must not interrupt reincarnation.
                    Log.Warning("[Rim Rogue] Could not fill " + need?.def?.defName + " on arrival. " + ex.Message);
                }
            }
        }

        private void EnterColony()
        {
            if (!openingPending) return;
            ApplyUpgrades(hero,wallet);
            wallet.rp = MP;
            openingPending = false;
        }

        internal bool CanForceReincarnate => Live==this && !openingPending && !hero.Dead && !shipEnding;

        internal void RememberPawnSettings() => wallet.RememberPawnSettings(hero);

        internal void ForceReincarnate()
        {
            if(!CanForceReincarnate)return;
            outcome="Forced reincarnation";
            // Leave the next life pending so GameComponentUpdate opens the normal between-lives menu.
            RecordDeath(hero);
        }

        public void RecordDeath(Pawn dead)
        {
            if (dead == null || dead != hero || memory != null) return;
            // The scenario and the Kill hook can both notify us while death is still
            // being processed. Let the corpse finish spawning before resurrection.
            if(secondChanceArmed && dead.Dead)return;
            // Forced reincarnation and departing story endings bypass Pawn.Kill.
            if(!dead.Dead) RememberPawnSettings();
            MatureChallenges();
            if(started>=0 && Now-started>=Contract.Days*GenDate.TicksPerDay) CheckContracts();
            // End trial effects before taking the life snapshot. Unfinished trials pay nothing.
            var previousBoard=board;
            bool restorePowers=SuspendsPowers && !dead.Dead;
            board=new TrialBoard();
            goldenAgeUntil=0;
            formerRaiders.Clear();
            boughtPsycasts.Clear();
            foreach(var active in previousBoard.active) EndConditions(active);
            if(restorePowers) ApplyUpgrades(dead,wallet,true);
            if (ModsConfig.IdeologyActive) departingIdeo = dead.Ideo;
            memory = new LifeMemory(dead);
            memory.Prepare(wallet);
            memory.RestoreSuppressed(protectedMemory,ChallengeActive("skills"),ChallengeActive("mortal"));
            memory.RestorePeakLevels(wallet);
            protectedMemory=null;
            Archive();
            foreach (var kv in priorPassions) memory.RemoveImprint(kv.Key, kv.Value, AppliedPassion(kv.Key, kv.Value));
        }

        public override void GameComponentOnGUI()
        {
            if(Live==this && !openingPending && !hero.Dead) DrawPinnedTrials();
        }

        public override void GameComponentUpdate()
        {
            if (Current.ProgramState != ProgramState.Playing || changingWorld || AwaitShipCredits()) return;
            if (memory==null && hero!=null && wallet!=null && board.next==0) EnsureTrials();
            // Also catches deaths that produce no corpse, including off-map deaths.
            if (memory == null && hero != null && hero.Dead && !TrySecondChance()) RecordDeath(hero);
            if ((!openingPending && memory == null) || (boundary != null && Find.WindowStack.IsOpen(boundary))) return;
            boundary = new BoundaryWindow(this);
            Find.WindowStack.Add(boundary);
        }

        private const string StampTag = "rimRogueCheckpointStamp";
        private string checkpointStamp;

        // SaveGame catches write failures. A file left by the previous life is not
        // evidence that this save succeeded, even when retrying the very same life.
        private static bool HasStamp(FileInfo file, string stamp)
        {
            using var input = file.OpenRead();
            using var xml = XmlReader.Create(input, new XmlReaderSettings { XmlResolver = null });
            return xml.ReadToFollowing(StampTag) && xml.ReadElementContentAsString() == stamp;
        }

        private bool SaveCheckpoint(out string checkpoint)
        {
            bool overwrite = RogueMod.Settings?.overwriteReincarnationSave == true;
            string name = overwrite
                ? "Rim Rogue - Reincarnation - " + wallet.checkpointId.Substring(0, 16)
                : "Rim Rogue - Life " + life + " - " + Guid.NewGuid().ToString("N").Substring(0, 10);
            checkpoint = name;
            try
            {
                if (overwrite) checkpointStamp = Guid.NewGuid().ToString("N");
                // RimWorld stages replacements and handles rollback and commitment backups.
                GameDataSaveLoader.SaveGame(name);
                // RimSaves prefixes the physical filename with the active virtual folder.
                foreach (var file in GenFilePaths.AllSavedGameFiles)
                {
                    string actual = Path.GetFileNameWithoutExtension(file.Name);
                    if (!actual.EndsWith(name, StringComparison.Ordinal) || !file.Exists || file.Length == 0) continue;
                    if (overwrite && !HasStamp(file, checkpointStamp)) continue;
                    checkpoint = actual;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log.Error("[Rim Rogue] Could not save or verify checkpoint " + name + ".\n" + ex);
            }
            finally { checkpointStamp = null; }
            return false;
        }

        private void BeginNextLife()
        {
            if (changingWorld || !IdeologyFileReady()) return;
            changingWorld = true;
            // Store the completed life before dismantling its world. A loaded
            // checkpoint presents the same choice even if the corpse was destroyed.
            if (!SaveCheckpoint(out string checkpoint))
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
            if (!PrepareIdeology(out var ideology))
            {
                changingWorld = false;
                return;
            }
            var nextLife = life + 1;
            var inherited = memory;
            var nextWallet = wallet;
            var scenario = DefDatabase<ScenarioDef>.GetNamedSilentFail(wallet.scenario ?? "RimRogue");
            if (scenario == null) { scenario = DefDatabase<ScenarioDef>.GetNamed("RimRogue"); wallet.deposit = 0; }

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
                next.Scenario = scenario.scenario;
                next.Scenario.PreConfigure();
                next.storyteller = new Storyteller(storyteller.def, storyteller.difficultyDef, storyteller.difficulty);
                next.World = WorldGenerator.GenerateWorld(previous.planetCoverage, Guid.NewGuid().ToString("N"),
                    previous.overallRainfall, previous.overallTemperature, previous.overallPopulation,
                    previous.landmarkDensity, factions, previous.pollution);
                string landingNotice = ChooseLanding(next.InitData,nextWallet);
                if (ModsConfig.IdeologyActive) Find.IdeoManager.classicMode = classicIdeology;
                var faction = Faction.OfPlayer;
                var chosenIdeo = ideology?.Load();
                if (ideology!=null && chosenIdeo==null)
                    landingNotice = "The saved ideology could not be loaded. Using the default ideology. " + landingNotice;
                if (faction.ideos != null && faction.ideos.PrimaryIdeo == null)
                {
                    faction.ideos.ChooseOrGenerateIdeo(new IdeoGenerationParms(faction.def, forceNoExpansionIdeo: classicIdeology));
                    faction.ideos.PrimaryIdeo.initialPlayerIdeo = true;
                }
                next.Scenario.PostIdeoChosen();
                PrepareStartingStructures(next.Scenario);
                nextWallet.RestoreWorkMode();
                var run = next.GetComponent<RogueRun>();
                run.wallet = nextWallet;
                run.StartChallenges(inherited);
                var successor = inherited.CreateSuccessor(wallet.scenario == null, chosenIdeo,
                    run.ChallengeActive("skills"),run.ChallengeActive("mortal"));
                run.ApplyUpgrades(successor, nextWallet);
                nextWallet.ReassignVaultIds();
                next.InitData.PrepForMapGen();
                next.Scenario.PreMapGenerate();
                run.life = nextLife;
                run.biomeNotice = landingNotice;
                run.RestoreLegacy(successor);
                run.ApplyImprints(successor);
            }, "Play", "GeneratingWorld", true, ex =>
            {
                ideology?.Cleanup();
                Log.Error("[Rim Rogue] Could not begin the next life. Load " + checkpoint + " to retry.\n" + ex);
                GenScene.GoToMainMenu();
            });
            game.Dispose();
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving) TrackSkillPeaks();
            if (Scribe.mode == LoadSaveMode.Saving && checkpointStamp != null)
                Scribe_Values.Look(ref checkpointStamp, StampTag);
            ExposeEconomy();
            SaveMiracles();
            Scribe_References.Look(ref hero, "protagonist");
            Scribe_Deep.Look(ref memory, "deathMemory");
            Scribe_References.Look(ref departingIdeo, "departingIdeo");
            Scribe_Values.Look(ref nextIdeoFile, "nextIdeoFile");
            Scribe_Values.Look(ref nextIdeoName, "nextIdeoName");
            Scribe_Values.Look(ref life, "life", 1);
            Scribe_Values.Look(ref startingMechsPending, "startingMechsPending");
        }
    }
}
