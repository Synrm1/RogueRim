using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace RimRogue
{
    internal static partial class Hooks
    {
        internal static void Install()
        {
            var h = new Harmony("rimrogue.rebirth");
            void Watch(Type type, string method, string after, string before = null)
            {
                try
                {
                    var target = AccessTools.Method(type,method);
                    h.Patch(target, before == null ? null : new HarmonyMethod(typeof(Hooks),before),
                        after == null ? null : new HarmonyMethod(typeof(Hooks),after));
                }
                catch(Exception e) { Log.Error("[Rim Rogue] Cannot observe " + type.Name + "." + method + " — " + e); }
            }
            Watch(typeof(PawnGenerator),"GenerateInitialHediffs",null,nameof(StartingHealth));
            Watch(typeof(MainTabWindow_Quests),"DoDescription",nameof(Preview));
            Watch(typeof(Pawn_RecordsTracker),"AddTo",nameof(Added));
            Watch(typeof(Pawn_RecordsTracker),"Increment",nameof(Recorded));
            Watch(typeof(Pawn_HealthTracker),"MakeUndowned",nameof(Recovered));
            Watch(typeof(Pawn),"Kill",nameof(Killed),nameof(Dying));
            Watch(typeof(GenRecipe),"PostProcessProduct",nameof(Crafted));
            Watch(typeof(QuestManager),"Notify_PlantHarvested",nameof(Harvested));
            Watch(typeof(RecruitUtility),"Recruit",nameof(Recruited));
            Watch(typeof(SettlementDefeatUtility),"CheckDefeated",nameof(SettlementGone),nameof(SettlementBefore));
            Watch(typeof(IncidentWorker_Raid),"TryGenerateRaidInfo",nameof(RaidStarted));
            Watch(typeof(Pawn),"PostApplyDamage",nameof(TrialHurt));
            Watch(typeof(MentalStateHandler),"TryStartMentalState",nameof(MoodBreak));
            Watch(typeof(Thing),"Ingested",null,nameof(Ate));
            if(ModsConfig.RoyaltyActive)
            {
                Watch(typeof(Psycast),"get_CanCast",nameof(CastAllowed));
                Watch(typeof(Psycast),"GizmoDisabled",nameof(DisablePsycast));
            }
            Watch(typeof(ResearchManager),"FinishProject",nameof(Research),nameof(ResearchStart));
            Watch(typeof(Pawn_JobTracker),"EndCurrentJob",null,nameof(Rescued));
            Watch(typeof(Pawn_JobTracker),"StartJob",nameof(WorkStarted));
            Watch(typeof(Verb),"TryCastNextBurstShot",null,nameof(CombatAction));
            Watch(typeof(TradeDeal),"TryExecute",nameof(Traded),nameof(Trading));
            Watch(typeof(QuestManager),"Notify_PawnBorn",nameof(Born));
            Watch(typeof(WorldObject),"set_Tile",nameof(Moved),nameof(Moving));
            Watch(typeof(Quest),"PostAdded",null,nameof(Offered));
            Watch(typeof(QuestPart_Choice),"Choose",null,nameof(Choosing));
            Watch(typeof(Quest),"End",nameof(Finished),nameof(Finishing));
            Watch(typeof(ArchonexusCountdown),"EndGame",nameof(Archonexus));
            Watch(typeof(QuestPart_EndGame),"Notify_QuestSignalReceived",nameof(Finale),nameof(BeforeFinale));
            Watch(typeof(Screen_Credits),"PreOpen",nameof(Credits));
            h.Patch(AccessTools.Method(typeof(ShipCountdown),"InitiateCountdown",new[]{typeof(string)}),
                postfix:new HarmonyMethod(typeof(ModEndings),nameof(ModEndings.DirectVictory)));
            if (ModsConfig.BiotechActive)
            {
                Watch(typeof(StatPart_MetabolismTotal),"CurveXGetter",nameof(MetabolicStat));
                Watch(typeof(GeneUIUtility),"RecacheGenes",nameof(MetabolicDisplay));
            }
        }
        static int ArchonexusBonus(Thing thing)
        {
            if (!(thing is Pawn pawn)) return 0;
            var run=Current.Game?.GetComponent<RogueRun>();
            return run?.Hero==pawn ? run.MetabolicBonus : 0;
        }
        static void MetabolicStat(StatRequest __0,ref float __result) => __result+=ArchonexusBonus(__0.Thing);
        static void MetabolicDisplay(Thing __0,ref int ___met) => ___met+=ArchonexusBonus(__0);
        private static readonly Action<Pawn,ThingDef> InstallRequiredPart =
            AccessTools.MethodDelegate<Action<Pawn,ThingDef>>(AccessTools.Method(typeof(PawnTechHediffsGenerator),"InstallPart"));
        static bool StartingHealth(Pawn __0, PawnGenerationRequest __1)
        {
            if (!LifeMemory.generatingSuccessor || __1.Context != PawnGenerationContext.PlayerStarter) return true;
            // Scenario modifiers run separately. Vanilla bundles the pawn kind's
            // required implants (including the mechlink) with optional random ones.
            if (!__1.AllowedDevelopmentalStages.Newborn() && __0.kindDef.techHediffsRequired!=null)
                foreach (var part in __0.kindDef.techHediffsRequired)
                    InstallRequiredPart(__0,part);
            if (__0.kindDef.missingParts!=null)
                foreach(var missing in __0.kindDef.missingParts)
                {
                    if (missing.Chance.HasValue && !Rand.Chance(missing.Chance.Value)) continue;
                    var part=__0.health.hediffSet.GetNotMissingParts().Where(p=>p.def==missing.BodyPart).RandomElementWithFallback();
                    if (part==null) continue;
                    var hediff=(Hediff_MissingPart)HediffMaker.MakeHediff(HediffDefOf.MissingBodyPart,__0,part);
                    if (missing.Injury!=null) hediff.lastInjury=missing.Injury;
                    __0.health.AddHediff(hediff,part);
                }
            var required = __0.kindDef.startingHediffs;
            if (!required.NullOrEmpty() && !__1.AllowedDevelopmentalStages.Newborn())
                HealthUtility.AddStartingHediffs(__0, required);
            return false;
        }
        static void Preview(UnityEngine.Rect __0, ref float __1, Quest ___selected)
        {
            var run = RogueRun.Live;
            if (run==null || !RogueRun.Major(___selected) || ___selected.EverAccepted || ___selected.Historical) return;
            RogueUI.Label(new UnityEngine.Rect(__0.x,__1+4,__0.width,28),
                "Rim Rogue reward  ·  "+run.MajorLabel(run.RewardFor(___selected)),RogueUI.Gold);
            __1+=34;
        }
        static void Added(RecordDef __0, float __1, Pawn ___pawn)
        {
            if(__0==RecordDefOf.DamageDealt && __1>0) RogueRun.Live?.CheckCombat(___pawn);
            if(__0==RecordDefOf.ResearchPointsResearched && ___pawn.IsFreeColonist)
                RogueRun.Live?.TrialCount("science",__1);
            if (Goal.Index.ContainsKey(__0.defName) && ___pawn.IsFreeColonist) RogueRun.Live?.Advance(__0.defName,(int)__1);
        }
        static void Recorded(RecordDef __0, Pawn ___pawn)
        {
            if(__0==RecordDefOf.TimesTendedOther && RogueRun.Live is RogueRun run && run.Companion(___pawn))
                run.Advance("medic");
            if (Goal.Index.ContainsKey(__0.defName) && ___pawn.IsFreeColonist) RogueRun.Live?.Advance(__0.defName);
        }
        static void Recovered(Pawn ___pawn)
        {
            var r = RogueRun.Live;
            if (r?.Hero == ___pawn && !___pawn.Dead && !___pawn.Downed) r?.Advance("stand");
        }
        static void WorkStarted(Pawn ___pawn)
        {
            if(___pawn.CurJob?.workGiverDef!=null) RogueRun.Live?.CheckWork(___pawn);
        }
        static void CombatAction(Verb __instance)
        {
            if(__instance.verbProps?.violent==true && __instance.CasterPawn!=null)
                RogueRun.Live?.CheckCombat(__instance.CasterPawn);
        }
        static void Dying(Pawn __instance, DamageInfo? __0, Hediff __1,out (bool hostile,bool companion) __state)
        {
            var r = RogueRun.Live;
            __state=(!__instance.Dead && !__instance.IsPrisoner && !__instance.IsSlave && __instance.HostileTo(Faction.OfPlayer),
                !__instance.Dead && r?.Companion(__instance)==true);
            if (r?.Hero == __instance)
            {
                r.RememberFriends();
                r.RememberDeathLocation();
                r.outcome = __1?.LabelCap.ToString() ?? __0?.Def?.label ?? "Death";
            }
        }
        static void Killed(Pawn __instance, DamageInfo? __0,(bool hostile,bool companion) __state)
        {
            var r = RogueRun.Live;
            if (r == null) return;
            if(__state.companion && __instance.Dead) r.CompanionDied(__instance);
            if(__state.hostile && __instance.Dead && __0?.Instigator is Pawn killer && killer.Faction==Faction.OfPlayer)
            {
                if(r.Companion(killer)) r.Advance("watch");
                if(killer==r.Hero){r.TrialCount("blood",1);r.TrialCount("army",1);}
                if(__instance.RaceProps.IsMechanoid) r.TrialCount("scrap",1);
            }
            if (__instance == r.Hero)
            {
                if (__instance.Dead) r.RecordDeath(__instance);
                else r.outcome = null;
            }
            else if (__instance.Dead && __instance.RaceProps.Insect && __0?.Instigator == r.Hero) r.Advance("bugs");
        }
        static void Crafted(Thing __result, Pawn __2)
        {
            if(__2?.IsFreeColonist==true && __result!=null) RogueRun.Live?.TrialProduct(__result);
            if (__2?.IsFreeColonist == true && __result != null && __result.TryGetQuality(out var q) && q >= QualityCategory.Excellent)
            {
                var r=RogueRun.Live;
                r?.Advance(q.ToString());
                if(q>=QualityCategory.Masterwork && r?.Companion(__2)==true) r.Advance("artisan");
            }
        }
        static void ResearchStart(ResearchProjectDef __0, out bool __state) => __state = !__0.IsFinished;
        static void Research(ResearchProjectDef __0, bool __state)
        {
            if (__state && __0.IsFinished) RogueRun.Live?.Advance("research");
        }
        static void Rescued(JobCondition __0, Pawn ___pawn, Job ___curJob)
        {
            if (__0 != JobCondition.Succeeded || ___curJob?.def != JobDefOf.Rescue || !___pawn.IsFreeColonist) return;
            var p = ___curJob.targetA.Pawn;
            if (p != null && !p.Dead && p.RaceProps.Humanlike && p.Faction != Faction.OfPlayer && !p.IsPrisoner)
                RogueRun.Live?.Rescue(p);
        }
        static void Trading(TradeDeal __instance, out float __state)
        {
            __state = RogueRun.Live == null || TradeSession.giftMode ? 0 :
                __instance.AllTradeables.Where(t=> !t.IsCurrency && t.ActionToDo == TradeAction.PlayerSells)
                .Sum(t=>Math.Abs(t.CountToTransfer) * t.GetPriceFor(TradeAction.PlayerSells));
        }
        static void Traded(bool __result, bool __0, float __state)
        {
            if (__result && __0 && __state > 0) RogueRun.Live?.Sold(__state);
        }
        static void Born(Thing __0, Thing __1, Pawn __2, Pawn __3)
        {
            var r = RogueRun.Live;
            if (r != null && __0 is Pawn baby && !baby.Dead && (r.Hero == __1 || r.Hero == __2 || r.Hero == __3)) r.Advance("child");
            if(__0 is Pawn newborn && !newborn.Dead) r?.ColonyBirth(newborn);
        }
        static void Moving(WorldObject __instance, out PlanetTile __state) => __state = __instance.Tile;
        static void Moved(WorldObject __instance, PlanetTile __state)
        {
            if (!(__instance is Caravan c) || !c.Spawned || !__state.Valid || !c.Tile.Valid || c.Tile == __state) return;
            var r = RogueRun.Live;
            if (r == null || !c.PawnsListForReading.Contains(r.Hero)) return;
            r.Advance("travel");
            r.Visit(Find.WorldObjects.SettlementAt(c.Tile));
        }
        static void Offered(Quest __instance)
        {
            if (RogueRun.Major(__instance)) RogueRun.Live?.RewardFor(__instance);
        }
        // Also capture old saves before accepting a choice deletes alternatives.
        static void Choosing(QuestPart_Choice __instance) => Offered(__instance.quest);
        static void Finishing(Quest __instance)
        {
            if (RogueRun.PassiveQuest(__instance)) return;
            Offered(__instance);
            if (RogueRun.Live != null && __instance.PartsListForReading.OfType<QuestPart_SpawnWorldObject>().Any(p=>p.worldObject is Site))
                RogueRun.Live.RememberSite(__instance.id);
        }
        static void Finished(Quest __instance)
        {
            var run = RogueRun.Live;
            if (run == null) return;
            run.Settle(__instance);
            if (__instance.Historical) run.ForgetOffer(__instance.id);
        }
        static void Archonexus() => RogueRun.Live?.Story("Archonexus");
        static void BeforeFinale(QuestPart_EndGame __instance, Signal __0,out bool __state)
            => __state=__instance.inSignal==__0.tag && !ShipCountdown.CountingDown;
        static void Finale(QuestPart_EndGame __instance,bool __state)
        {
            if(__state && ShipCountdown.CountingDown) ModEndings.Signal(RogueRun.Live,__instance.quest?.root);
        }
        static void Credits(Screen_Credits __instance)
        {
            if(!__instance.wonGame) return;
            ModEndings.DirectVictory();
            if(Current.Game?.GetComponent<RogueRun>()?.EndingLife==true) __instance.exitToMainMenu=false;
        }
    }
}
