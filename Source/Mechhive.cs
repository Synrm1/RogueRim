using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimRogue
{
    // Use the game's bandwidth stat so both the mechanitor tracker and its explanation agree.
    [StaticConstructorOnStartup]
    public sealed class StatPart_Mechhive : StatPart
    {
        static StatPart_Mechhive()
        {
            if (!ModsConfig.BiotechActive || !ModsConfig.OdysseyActive) return;
            var stat=StatDefOf.MechBandwidth;
            if (stat.parts==null) stat.parts=new List<StatPart>();
            if (stat.GetStatPart<StatPart_Mechhive>()==null)
                stat.parts.Add(new StatPart_Mechhive { parentStat=stat });
        }

        private static int Bonus(StatRequest request)
        {
            if (!(request.Thing is Pawn pawn) || pawn.mechanitor==null) return 0;
            var run=Current.Game?.GetComponent<RogueRun>();
            return run?.Hero==pawn ? run.BandwidthBonus : 0;
        }

        public override void TransformValue(StatRequest req, ref float val) => val+=Bonus(req);
        public override string ExplanationPart(StatRequest req)
        {
            int amount=Bonus(req);
            return amount>0 ? "Mechhive victories  +"+amount : null;
        }
    }
}
