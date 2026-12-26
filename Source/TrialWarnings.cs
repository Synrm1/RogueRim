using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimRogue
{
    internal static partial class Hooks
    {
        private static void ObserveTrialWarnings(Action<Type,string,string,string> watch)
        {
            watch(typeof(Dialog_Trade),"PostOpen",nameof(TradeWarning),null);
            watch(typeof(Pawn_JobTracker),"TryTakeOrderedJob",null,nameof(OrderWarning));
        }

        private static void TradeWarning()
        {
            if(RogueRun.Live?.Running("embargo")!=null)
                Messages.Message("Isolationism  ·  Completing a trade will fail this trial. Gifts are allowed.",MessageTypeDefOf.CautionInput,false);
        }

        private static void OrderWarning(Pawn ___pawn,Job __0)
        {
            var run=RogueRun.Live;
            if(run!=null && run.ActiveCount>0 && ___pawn?.Faction==Faction.OfPlayer && __0?.def!=null)
                run.WarnTrialOrder(___pawn,__0);
        }
    }

    public sealed partial class RogueRun
    {
        // Warn at order time without interrupting vanilla jobs or forcing a
        // decision on an autonomous pawn. Failure still requires the real event.
        internal void WarnAutomaticJob(Pawn pawn,Job job)
        {
            var def=job.def;
            if(def==JobDefOf.TendPatient || def==JobDefOf.Ingest || def==JobDefOf.Flick ||
                def==JobDefOf.AttackMelee || def==JobDefOf.AttackStatic || def==JobDefOf.PrisonerAttemptRecruit)
                WarnTrialOrder(pawn,job,true);
        }

        internal void WarnTrialOrder(Pawn pawn,Job job,bool automatic=false)
        {
            List<string> risks=null;
            void Risk(string key,string reason,bool combat=false)
            {
                var s=Running(key);
                if(s==null || (combat && (s.raiders.Count==0 || pawn.MapHeld!=TrialMap(s))))return;
                if(automatic && s.lastRiskNotice>0 && Now-s.lastRiskNotice<GenDate.TicksPerHour)return;
                s.lastRiskNotice=Now;
                risks??=new List<string>();
                risks.Add(Trial.Get(key).title+"  ·  "+reason);
            }
            var target=job.targetA.Thing;
            if(!automatic && pawn==hero && job.workGiverDef!=null)Risk("delegate","working");
            if(job.def==JobDefOf.Ingest && pawn.IsFreeColonist && target!=null)
            {
                if(Recreational(target.def))Risk("drugs","using recreational drugs");
                foreach(var rule in DietViolations(target))Risk(rule.id,rule.reason);
            }
            if(job.def==JobDefOf.TendPatient)
            {
                if(target==hero && pawn!=hero)Risk("ironman","someone else tending the protagonist");
                if(job.targetB.Thing?.def.IsMedicine==true)Risk("nomeds","using medicine");
            }
            if(job.def==JobDefOf.PrisonerAttemptRecruit)
            {
                Risk("solo","recruiting another colonist");
                Risk("last","recruiting another colonist");
            }
            if(job.def==JobDefOf.AttackStatic || job.def==JobDefOf.AttackMelee)
            {
                if(pawn==hero)Risk("defense","the protagonist fighting",true);
                else Risk("gladiator","another defender fighting",true);
                if(!pawn.IsColonyMechPlayerControlled)Risk("machinesonly","a non-mech fighting",true);
                if(job.def==JobDefOf.AttackStatic)
                {
                    Risk("melee","firing a ranged weapon",true);
                    Risk("mindover","firing a ranged weapon",true);
                }
                if(target is Pawn victim && victim.RaceProps.Humanlike && pawn.IsFreeColonist)
                    Risk("pacifism","killing a humanlike pawn");
            }
            if(job.def==JobDefOf.Flick && target?.TryGetComp<CompFlickable>()?.SwitchIsOn==false &&
                target.TryGetComp<CompPowerTrader>()!=null)Risk("power","using electricity");
            if(risks!=null)
                Messages.Message(pawn.LabelShortCap+" risks trial failure.\n"+string.Join("\n",risks),pawn,MessageTypeDefOf.CautionInput,false);
        }
    }
}
