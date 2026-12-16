using System;
using System.Linq;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private const int EmpireLevels=3;

        // Each Expanded reward fills the permanent link first. Temporary levels
        // have no effect on the split, and VPE always receives levels only.
        private (int levels,int casts) BranchReward(bool empire)
        {
            int count=empire ? EmpireLevels : 1;
            int levels=Expanded ? count : Math.Min(count,LevelLimit-LinkLevel);
            return (levels,count-levels);
        }

        internal string BranchPreview(bool empire)
        {
            var (levels,casts)=BranchReward(empire);
            if(casts>0)
                casts=Math.Min(casts,DefDatabase<RimWorld.AbilityDef>.AllDefs.Count(a=>EligibleCast(a,LevelLimit) && !PermanentCast(a)));
            if(levels==0 && casts==0) return "All permanent psycasts earned";
            string link=levels>0 ? "+"+levels+" psylink level"+(levels==1?"":"s") : "";
            string powers=casts>0 ? "+"+casts+" psycast"+(casts==1?"":"s") : "";
            return "Permanent  ·  "+link+(levels>0 && casts>0?" and ":"")+powers;
        }
    }
}
