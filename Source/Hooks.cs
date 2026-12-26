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
            Watch(typeof(MapTemperature),"get_OutdoorTemp",nameof(ParadiseTemperature));
            ObserveTrials(Watch);
            Watch(typeof(PawnGenerator),"GenerateInitialHediffs",null,nameof(StartingHealth));
            Watch(typeof(Pawn_RecordsTracker),"AddTo",nameof(Added));
            Watch(typeof(SkillRecord),"Learn",nameof(SkillChanged),nameof(BeforeSkillChange));
            Watch(typeof(SkillRecord),"set_Level",nameof(SkillChanged),nameof(BeforeSkillChange));
            Watch(typeof(SkillRecord),"EnsureMinLevelWithMargin",nameof(SkillChanged),nameof(BeforeSkillChange));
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
            Watch(typeof(Pawn_JobTracker),"EndCurrentJob",null,nameof(Rescued));
            Watch(typeof(Pawn_JobTracker),"StartJob",nameof(WorkStarted));
            Watch(typeof(Verb),"TryCastNextBurstShot",null,nameof(CombatAction));
            Watch(typeof(QuestManager),"Notify_PawnBorn",nameof(Born));
            Watch(typeof(Quest),"End",nameof(Finished));
            if(RogueRun.VoidUniverseActive)
            {
                Watch(typeof(GameComponent_Anomaly),"TriggerVoidAwakening",nameof(CombinedStart));
                Watch(typeof(RimWorld.Utility.VoidAwakeningUtility),"EmbraceTheVoid",nameof(CombinedFinish));
                Watch(typeof(RimWorld.Utility.VoidAwakeningUtility),"DisruptTheLink",nameof(CombinedFinish));
            }
            Watch(typeof(ArchonexusCountdown),"EndGame",nameof(Archonexus));
            Watch(typeof(QuestPart_EndGame),"Notify_QuestSignalReceived",nameof(Finale),nameof(BeforeFinale));
            Watch(typeof(Screen_Credits),"PreOpen",nameof(Credits));
            Watch(typeof(ShipCountdown),"CancelCountdown",nameof(CancelModCountdown));
            h.Patch(AccessTools.Method(typeof(ShipCountdown),"InitiateCountdown",new[]{typeof(string)}),
                postfix:new HarmonyMethod(typeof(Hooks),nameof(ModCountdown)));
            if (ModsConfig.BiotechActive)
            {
                Watch(typeof(ChoiceLetter_GrowthMoment),"MakeChoices",nameof(AfterGrowth),nameof(BeforeGrowth));
                Watch(typeof(Pawn_AgeTracker),"BirthdayBiological",nameof(AfterGrowth),nameof(BeforeBirthday));
                Watch(typeof(StatPart_MetabolismTotal),"CurveXGetter",nameof(MetabolicStat));
                Watch(typeof(GeneUIUtility),"RecacheGenes",nameof(MetabolicDisplay));
            }
        }
        // Learning and decay write the raw field directly, bypassing the Level setter.
        static void BeforeSkillChange(SkillRecord __instance,out int __state) => __state=__instance.levelInt;
        static void SkillChanged(SkillRecord __instance,int __state)
        {
            if(__instance.levelInt==__state || RogueRun.Live is not RogueRun run || __instance.Pawn!=run.Hero) return;
            run.RecordSkillPeak(__instance.def,Math.Max(__state,__instance.levelInt));
        }
        // Track only traits added by a growth moment. Existing event traits on the
        // same pawn must not become permanent when the player chooses a growth trait.
        static void BeforeBirthday(Pawn ___pawn,int __0,out Trait[] __state)
        {
            __state=null;
            if(GrowthUtility.IsGrowthBirthday(__0)) BeforeGrowth(___pawn,out __state);
        }
        static void BeforeGrowth(Pawn ___pawn,out Trait[] __state)
        {
            __state=___pawn!=null && RogueRun.Live?.Hero==___pawn ? ___pawn.story.traits.allTraits.ToArray() : null;
        }
        static void AfterGrowth(Pawn ___pawn,Trait[] __state)
        {
            if(__state!=null && RogueRun.Live is RogueRun run && run.Hero==___pawn)
                run.RememberInnateTraits(___pawn.story.traits.allTraits.Except(__state));
        }
        static int ArchonexusBonus(Thing thing)
        {
            if (!(thing is Pawn pawn)) return 0;
            var run=Current.Game?.GetComponent<RogueRun>();
            return run?.Hero==pawn ? run.MetabolicBonus : 0;
        }
        static void MetabolicStat(StatRequest __0,ref float __result) => __result+=ArchonexusBonus(__0.Thing);
        static void MetabolicDisplay(Thing __0,ref int ___met) => ___met+=ArchonexusBonus(__0);
        internal static readonly Action<Pawn,ThingDef> InstallRequiredPart =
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
        static void Added(RecordDef __0, float __1, Pawn ___pawn)
        {
            if(__0==RecordDefOf.DamageDealt && __1>0) RogueRun.Live?.CheckCombat(___pawn);
            if(__0==RecordDefOf.ResearchPointsResearched && ___pawn.IsFreeColonist)
                RogueRun.Live?.TrialCount("science",__1);
        }
        static void WorkStarted(Pawn ___pawn)
        {
            if(___pawn.CurJob!=null && !___pawn.CurJob.playerForced && ___pawn.Faction==Faction.OfPlayer &&
                RogueRun.Live is RogueRun run && run.ActiveCount>0)
                run.WarnAutomaticJob(___pawn,___pawn.CurJob);
            if(___pawn.CurJob?.workGiverDef!=null) RogueRun.Live?.CheckWork(___pawn);
        }
        static void CombatAction(Verb __instance)
        {
            if(__instance.verbProps?.violent!=true)return;
            var run=RogueRun.Live;
            if(__instance.CasterPawn!=null)run?.CheckCombat(__instance.CasterPawn);
            run?.CheckAttack(__instance.Caster,!__instance.IsMeleeAttack && (__instance.EquipmentSource?.def.IsRangedWeapon==true ||
                __instance.Caster is Building_Turret || __instance.verbProps.defaultProjectile!=null),
                __instance is Verb_CastAbility ability && ability.Ability?.def.IsPsycast==true);
        }
        static void Dying(Pawn __instance, DamageInfo? __0, Hediff __1,out (bool alive,bool companion,bool loss) __state)
        {
            var r = RogueRun.Live;
            if(r==null){__state=default;return;}
            __state=(!__instance.Dead,r.Companion(__instance),
                __instance.IsFreeColonist || __instance.IsPrisonerOfColony);
            if (r?.Hero == __instance)
            {
                // RimWorld clears workSettings before it sends the death notification.
                if(!__instance.Dead) r.RememberPawnSettings();
                r.RememberFriends();
                r.RememberDeathLocation();
                r.outcome = __1?.LabelCap.ToString() ?? __0?.Def?.label ?? "Death";
            }
        }
        static void Killed(Pawn __instance, DamageInfo? __0,(bool alive,bool companion,bool loss) __state)
        {
            var r = RogueRun.Live;
            if (r == null) return;
            if(__state.alive && __instance.Dead)
            {
                r.LegacyKill(__instance,__0);
                if(__state.companion)r.CompanionDied(__instance);
                r.DeathDuringTrial(__instance,__0,__state.loss);
            }
            if (__instance == r.Hero)
            {
                if (__instance.Dead) r.RecordDeath(__instance);
                else r.outcome = null;
            }
        }
        static void Crafted(Thing __result, RecipeDef __1, Pawn __2)
        {
            if(__2?.Faction==Faction.OfPlayer && __result!=null && RogueRun.Live is RogueRun run)
            {
                run.TrialProduct(__result,__1);
                run.LegacyCraft(__2,__result);
            }
        }
        static void Rescued(JobCondition __0, Pawn ___pawn, Job ___curJob)
        {
            if (__0 != JobCondition.Succeeded || ___curJob?.def != JobDefOf.Rescue || !___pawn.IsFreeColonist) return;
            var p = ___curJob.targetA.Pawn;
            RogueRun.Live?.LegacyRescue(___pawn,p);
            if (p != null && !p.Dead && p.RaceProps.Humanlike && p.Faction != Faction.OfPlayer && !p.IsPrisoner)
                RogueRun.Live?.CommunityRescue(p);
        }
        static void Born(Thing __0)
        {
            if(__0 is Pawn newborn && !newborn.Dead) RogueRun.Live?.ColonyBirth(newborn);
        }
        static void Finished(Quest __instance) => RogueRun.Live?.Settle(__instance);
        static void Archonexus() => RogueRun.Live?.Story("Archonexus");
        static void BeforeFinale(QuestPart_EndGame __instance, Signal __0,out bool __state)
            => __state=__instance.inSignal==__0.tag && !ShipCountdown.CountingDown;
        static void Finale(QuestPart_EndGame __instance,bool __state)
        {
            if(__state && ShipCountdown.CountingDown) ModEndings.Signal(RogueRun.Live,__instance.quest);
        }
        static void ModCountdown() => ModEndings.DirectVictory(null);
        static void CancelModCountdown() => RogueRun.Live?.ClearModCountdown();
        static void Credits(Screen_Credits __instance)
        {
            if(!__instance.wonGame) return;
            ModEndings.DirectVictory(__instance);
            if(Current.Game?.GetComponent<RogueRun>()?.EndingLife==true) __instance.exitToMainMenu=false;
        }
    }
}
