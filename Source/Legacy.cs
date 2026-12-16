using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private bool Between => memory!=null && wallet!=null && !changingWorld;
        internal int BandwidthBonus => wallet?.mechhiveWins ?? 0;
        private bool MechanitorUnlocked => ModsConfig.BiotechActive && BandwidthBonus>0;
        private bool HasLegacy => MechanitorUnlocked || VaultOpen || (RoyalShop && ModsConfig.RoyaltyActive) ||
            (VoidShop && ModsConfig.AnomalyActive);
        internal int LinkLevel => Expanded ? wallet.ImperialLevels : Math.Min(wallet.ImperialLevels,LevelLimit);
        internal bool PermanentCast(AbilityDef a) => wallet.permanentCasts.Contains(a);
        private static bool EligibleCast(AbilityDef a,int level) => a.IsPsycast && a.level>0 && a.level<=level;
        internal bool AllCastsEarned => !Expanded && LinkLevel>=LevelLimit &&
            !DefDatabase<AbilityDef>.AllDefs.Any(a=>EligibleCast(a,LevelLimit) && !PermanentCast(a));

        private string GrantRoyalAscent(bool empire,bool deserters)
        {
            wallet.royalAscents++;
            if(deserters) wallet.deserterWins++;
            if(Expanded && !empire && !deserters) return "";
            var rewards=new System.Collections.Generic.List<string>();
            int level=Math.Max(1,LinkLevel);
            for(int i=0;i<(empire ? 3 : 1);i++)
            {
                Def reward=Expanded ? RollExpandedCast(level) : RollCast(level);
                if(reward==null) break;
                rewards.Add(reward.LabelCap);
            }
            return string.Join(", ",rewards);
        }

        private AbilityDef RollCast(int level)
        {
            var candidates=DefDatabase<AbilityDef>.AllDefs
                .Where(a=>EligibleCast(a,level) && !PermanentCast(a)).ToList();
            if (candidates.Count==0) return null;
            var tier=wallet.ImperialLevels<=LevelLimit ? candidates.Where(a=>a.level==level).ToList() : null;
            var reward=(tier!=null && tier.Count>0 ? tier : candidates).RandomElement();
            wallet.permanentCasts.Add(reward);
            return reward;
        }

        // A Deserters-first win banks a level-one power until any psylink becomes available.
        private int lastLink=-1;
        private void RestoreCasts(Pawn pawn)
        {
            lastLink=pawn.GetPsylinkLevel();
            if(lastLink<=0) return;
            if(Expanded) { RestoreExpandedCasts(pawn); return; }
            foreach(var a in wallet.permanentCasts)
                if(a.IsPsycast && a.level<=lastLink && pawn.abilities.GetAbility(a)==null)
                    pawn.abilities.GainAbility(a);
        }

        private void RestoreLegacy(Pawn pawn)
        {
            if (MechanitorUnlocked && wallet.startWithMechlink)
            {
                var health=pawn.health.hediffSet;
                var brain=health.GetBrain();
                if (brain!=null && !health.HasHediff(HediffDefOf.MechlinkImplant))
                    pawn.health.AddHediff(HediffDefOf.MechlinkImplant,brain);
            }
            if (RoyalShop && ModsConfig.RoyaltyActive)
            {
                int missing=LinkLevel-pawn.GetPsylinkLevel();
                var prior=pawn.abilities.abilities.Select(a=>a.def).ToList();
                // On a pawn without a link the first call always creates level one.
                for (int i=0;i<missing;i++)
                {
                    int before=pawn.GetPsylinkLevel();
                    pawn.ChangePsylinkLevel(1,false);
                    if(pawn.GetPsylinkLevel()<=before) break;
                }
                if(!Expanded)
                {
                    // Discard the temporary random powers from vanilla level changes.
                    foreach(var a in pawn.abilities.abilities.Select(a=>a.def).Where(d=>d.IsPsycast && !prior.Contains(d)).ToList())
                        pawn.abilities.RemoveAbility(a);
                }
                RestoreCasts(pawn);
            }
            if (VoidShop && ModsConfig.AnomalyActive && wallet.contracts.Count>0)
            {
                var start=Find.GameInitData;
                ApplyContracts(start.startingAndOptionalPawns.Take(start.startingPawnCount).Append(pawn));
            }
        }
    }
}
