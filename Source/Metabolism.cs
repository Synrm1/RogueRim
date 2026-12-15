using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal const int MetabolicFloor = -5;
        internal int MetabolicBonus => wallet?.archonexusWins ?? 0;

        // Match RimWorld's calculation, including which genes a xenogene overrides.
        private int Efficiency(IEnumerable<GeneDef> endogenes, IEnumerable<GeneDef> xenogenes)
        {
            var genes = new List<GeneDefWithType>();
            if (xenogenes != null)
                foreach (var gene in xenogenes) genes.Add(new GeneDefWithType(gene,true));
            foreach (var gene in endogenes) genes.Add(new GeneDefWithType(gene,false));
            return MetabolicBonus + GeneUtility.NonOverriddenGenes(genes).Sum(g=>g.biostatMet);
        }

        internal int CurrentEfficiency => MetabolicBonus + (hero?.genes?.GenesListForReading
            .Where(g=>!g.Overridden).Sum(g=>g.def.biostatMet) ?? 0);

        internal string XenogeneLimit(GeneDef gene)
        {
            if (hero?.genes == null) return "Unavailable";
            if (CurrentEfficiency <= MetabolicFloor) return "At limit";
            int after = Efficiency(hero.genes.Endogenes.Select(g=>g.def),
                hero.genes.Xenogenes.Select(g=>g.def).Append(gene));
            return after < MetabolicFloor ? "Below -5" : null;
        }

        // A new life loses all xenogenes. The initial setup may already include some.
        private int SetupEfficiency(IEnumerable<GeneDef> genes) =>
            Efficiency(genes, memory==null ? hero.genes.Xenogenes.Select(g=>g.def) : null);

        private string EndogeneLimit(GeneDef gene,bool refund)
        {
            var current = PermanentGenes().ToList();
            int before = SetupEfficiency(current);
            if (!refund && before<=MetabolicFloor) return "At limit";
            if (refund) current.Remove(gene);
            else current.Add(gene);
            int after = SetupEfficiency(current);
            return after<MetabolicFloor && (!refund || after<before) ? "Below -5" : null;
        }
    }
}
