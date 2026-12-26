using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal long GenePrice(GeneDef def) => XenogenePriceAt(def,genePurchases);

        private static long XenogenePriceAt(GeneDef def,int purchased)
        {
            decimal cost = Math.Max(100m, def.biostatCpx * 200m);
            for (int i = 0; i < purchased && cost <= int.MaxValue; i++) cost *= 1.2m;
            return (long)decimal.Ceiling(cost) + 250L * Math.Max(0,def.biostatArc);
        }

        internal bool BuyGene(GeneDef def)
        {
            if (ChallengeActive("genes") || TrialShopLocked || !Here || !ModsConfig.BiotechActive || def == null || !AllowedGene(def) || hero.genes == null || hero.genes.HasGene(def) ||
                (def.prerequisite != null && !hero.genes.HasActiveGene(def.prerequisite)) || XenogeneLimit(def)!=null) return false;
            long price = GenePrice(def);
            if (price > RP || hero.genes.AddGene(def, true) == null) return false;
            wallet.rp -= (int)price;
            genePurchases++;
            return true;
        }
    }
}
