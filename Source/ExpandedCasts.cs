using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace RimRogue
{
    public sealed partial class Wallet
    {
        internal List<string> expandedCasts=new List<string>();
    }

    public sealed partial class RogueRun
    {
        // VPE stores powers in VEF's ability component. Keep the dependency optional
        // and save stable def names so removing VPE doesn't corrupt the wallet.
        private static class Vpe
        {
            private static readonly Type ability=AccessTools.TypeByName("VEF.Abilities.AbilityDef");
            private static readonly Type comp=AccessTools.TypeByName("VEF.Abilities.CompAbilities");
            private static readonly Type ext=AccessTools.TypeByName("VanillaPsycastsExpanded.AbilityExtension_Psycast");
            private static readonly MethodInfo give=ability==null ? null : comp?.GetMethod("GiveAbility",new[]{ability});
            private static readonly MethodInfo has=ability==null ? null : comp?.GetMethod("HasAbility",new[]{ability});
            internal static IEnumerable<Def> Defs => ability==null ? Enumerable.Empty<Def>() : GenDefDatabase.GetAllDefsInDatabaseForDef(ability);

            internal static int Tier(Def d,List<string> known)
            {
                var e=d.modExtensions?.FirstOrDefault(x=>ext?.IsInstanceOfType(x)==true);
                if(e==null || !(ext.GetField("path")?.GetValue(e) is Def path) ||
                    !string.IsNullOrEmpty(path.GetType().GetField("lockedReason")?.GetValue(path) as string)) return 0;
                if(ext.GetField("prerequisites")?.GetValue(e) is IEnumerable<Def> needs &&
                    needs.Any(n=>!known.Contains(n.defName))) return 0;
                return ext.GetField("level")?.GetValue(e) as int? ?? 0;
            }
            internal static void Restore(Pawn pawn,IEnumerable<Def> powers)
            {
                var tracker=pawn.AllComps.FirstOrDefault(c=>comp?.IsInstanceOfType(c)==true);
                if(tracker==null || give==null || has==null) return;
                foreach(var d in powers)
                    if(!(bool)has.Invoke(tracker,new object[]{d})) give.Invoke(tracker,new object[]{d});
            }
        }

        internal IEnumerable<Def> ExpandedRewards => Vpe.Defs.Where(d=>wallet.expandedCasts.Contains(d.defName));

        private Def RollExpandedCast(int level)
        {
            var choices=Vpe.Defs.Where(d=>!wallet.expandedCasts.Contains(d.defName))
                .Select(d=>(power:d,tier:Vpe.Tier(d,wallet.expandedCasts))).Where(x=>x.tier>0 && x.tier<=level).ToList();
            if(choices.Count==0) return null;
            int best=choices.Max(x=>x.tier);
            var reward=choices.Where(x=>x.tier==best).RandomElement().power;
            wallet.expandedCasts.Add(reward.defName);
            return reward;
        }

        private void RestoreExpandedCasts(Pawn pawn)
        {
            if(wallet.expandedCasts.Count>0) Vpe.Restore(pawn,ExpandedRewards);
        }
    }
}
