using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed class CartRow
    {
        public readonly List<Thing> stacks = new List<Thing>();
        public ThingDef item, material;
        public QualityCategory quality;
        public string label;
        public int quantity;
        public decimal silver;
    }

    internal sealed class ShopCart
    {
        public readonly List<CartRow> rows = new List<CartRow>();
        public int Count => rows.Count;
        public decimal Silver => rows.Sum(r => r.silver);
        public int Cost => (int)decimal.Ceiling(Silver / 10m);

        internal static bool Listed(ThingDef d) => !Filters.Blocked(d) && Eligible(d);
        internal static bool Eligible(ThingDef d) => ThingSetMakerUtility.CanGenerate(d)
            && d.BaseMarketValue > 0f && !float.IsInfinity(d.BaseMarketValue);

        internal static Thing Make(ThingDef def, ThingDef stuff, QualityCategory quality)
        {
            var item = ThingMaker.MakeThing(def, stuff);
            item.TryGetComp<CompQuality>()?.SetQuality(quality, ArtGenerationContext.Outsider);
            if (item is Xenogerm germ)
            {
                var pack = (Genepack)ThingMaker.MakeThing(ThingDefOf.Genepack);
                germ.Initialize(new List<Genepack> {pack}, pack.LabelNoCount, XenotypeIconDefOf.Basic);
                pack.Destroy();
            }
            return item.TryMakeMinified();
        }

        public bool Add(ThingDef def, ThingDef stuff, QualityCategory quality, int quantity, int budget, out string report)
        {
            report = "Enter a positive quantity.";
            if (def == null || quantity < 1 || !Listed(def)) return false;
            var row = new CartRow {item = def, material = stuff, quality = quality, quantity = quantity};
            decimal remaining = 10m * budget - Silver;
            try
            {
                int left = quantity;
                while (left > 0)
                {
                    var thing = Make(def, stuff, quality);
                    row.stacks.Add(thing);
                    thing.stackCount = Math.Min(Math.Max(1, thing.def.stackLimit), left);
                    var unit = (decimal)thing.MarketValue;
                    if (unit <= 0m)
                    {
                        report = "This item has no positive market value.";
                        Discard(row);
                        return false;
                    }
                    // Check before preparing an arbitrarily large batch of unstackable items.
                    if (unit * thing.stackCount + row.silver > remaining ||
                        (row.stacks.Count == 1 && !VariableValue(def) && unit * quantity > remaining))
                    {
                        report = "The order exceeds your RP balance.";
                        Discard(row);
                        return false;
                    }
                    if (row.label == null) row.label = thing.LabelNoCount;
                    row.silver += unit * thing.stackCount;
                    left -= thing.stackCount;
                }
            }
            catch (Exception ex)
            {
                Discard(row);
                Log.Warning("[Rim Rogue] Could not prepare " + def.defName + ": " + ex.Message);
                report = "This item could not be generated.";
                return false;
            }
            // Keep the generated items intact and combine only matching variants for display.
            var existing = rows.FirstOrDefault(r => r.item == def && r.material == stuff && r.quality == quality
                && r.label == row.label && r.quantity <= int.MaxValue - quantity);
            if (existing == null) rows.Add(row);
            else
            {
                existing.quantity += row.quantity;
                existing.silver += row.silver;
                existing.stacks.AddRange(row.stacks);
            }
            report = "";
            return true;
        }

        private static bool VariableValue(ThingDef def) =>
            typeof(GeneSetHolderBase).IsAssignableFrom(def.thingClass) || typeof(Book).IsAssignableFrom(def.thingClass);

        private static void Discard(CartRow row)
        {
            foreach (var thing in row.stacks)
                if (!thing.Destroyed && thing.def.destroyable) thing.Destroy();
        }

        public void Remove(int index)
        {
            Discard(rows[index]);
            rows.RemoveAt(index);
        }

        public void Clear()
        {
            foreach (var row in rows) Discard(row);
            rows.Clear();
        }

        public void TransferTo(List<Thing> destination)
        {
            foreach (var row in rows) destination.AddRange(row.stacks);
            rows.Clear();
        }
    }
}
