using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimRogue
{
    internal sealed class CartRow : IExposable
    {
        public List<Thing> stacks = new List<Thing>();
        public ThingDef item, material;
        public QualityCategory quality;
        public string label;
        public int quantity;
        public decimal silver;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref item,"item");
            Scribe_Defs.Look(ref material,"material");
            Scribe_Values.Look(ref quality,"quality",QualityCategory.Normal);
            Scribe_Values.Look(ref label,"label");
            Scribe_Collections.Look(ref stacks,"stacks",LookMode.Deep);
        }

        internal void Reprice()
        {
            quantity=stacks.Sum(t=>t.stackCount);
            silver=stacks.Sum(t=>(decimal)t.MarketValue*t.stackCount);
        }
    }

    internal sealed class ShopCart
    {
        public List<CartRow> rows = new List<CartRow>();
        public int Count => rows.Count;
        public bool Valid => rows.All(r=>r.item!=null && !Filters.Blocked(r.item));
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
            => Prepare(def,stuff,quality,quantity,10m*budget,false,out report);

        public bool AddMaximum(ThingDef def, ThingDef stuff, QualityCategory quality, int budget, out string report)
            => Prepare(def,stuff,quality,int.MaxValue,10m*budget,true,out report);

        // Price the actual generated items, since books and similar goods can vary in value.
        private bool Prepare(ThingDef def,ThingDef stuff,QualityCategory quality,int quantity,decimal budgetSilver,bool max,out string report)
        {
            report = "Enter a positive quantity.";
            if (quantity<1) return false;
            if (def==null || !Listed(def))
            {
                report="This item is unavailable.";
                return false;
            }
            var row = new CartRow {item = def, material = stuff, quality = quality};
            decimal remaining = budgetSilver - Silver;
            if(remaining<=0m)
            {
                report="No RP remaining for this order.";
                return false;
            }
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
                    if (max)
                    {
                        int fit = (int)Math.Min(thing.stackCount,decimal.Floor((remaining-row.silver)/unit));
                        if (fit<1)
                        {
                            row.stacks.RemoveAt(row.stacks.Count-1);
                            if (thing.def.destroyable) thing.Destroy();
                            break;
                        }
                        thing.stackCount=fit;
                    }
                    // Check before preparing an arbitrarily large batch of unstackable items.
                    if (unit * thing.stackCount + row.silver > remaining ||
                        (!max && row.stacks.Count == 1 && !VariableValue(def) && unit * quantity > remaining))
                    {
                        report = "The order exceeds your RP balance.";
                        Discard(row);
                        return false;
                    }
                    if (row.label == null) row.label = thing.LabelNoCount;
                    row.silver += unit * thing.stackCount;
                    row.quantity+=thing.stackCount;
                    left -= thing.stackCount;
                    if (max && (row.silver>=remaining || (!VariableValue(def) && remaining-row.silver<unit))) break;
                }
            }
            catch (Exception ex)
            {
                Discard(row);
                Log.Warning("[Rim Rogue] Could not prepare " + def.defName + ": " + ex.Message);
                report = "This item could not be generated.";
                return false;
            }
            if (row.quantity==0)
            {
                report="No units fit your remaining RP.";
                return false;
            }
            Merge(row);
            report=max ? "Added "+row.quantity.ToString("N0")+" to cart." : "";
            return true;
        }

        private void Merge(CartRow row)
        {
            var def=row.item;
            var stuff=row.material;
            var quality=row.quality;
            int quantity=row.quantity;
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
        }

        internal bool Resize(CartRow row,int quantity,int budget,out string report)
        {
            report="";
            if(!rows.Contains(row) || quantity<1)return false;
            if(quantity>row.quantity)
                return Add(row.item,row.material,row.quality,quantity-row.quantity,budget,out report);
            int cut=row.quantity-quantity;
            while(cut>0)
            {
                var stack=row.stacks.Last();
                if(stack.stackCount>cut)
                {
                    stack.stackCount-=cut;
                    break;
                }
                cut-=stack.stackCount;
                row.stacks.RemoveAt(row.stacks.Count-1);
                if(stack.def.destroyable)stack.Destroy();
            }
            row.Reprice();
            return true;
        }

        internal bool AddList(ShoppingList list,int budget,out string report)
        {
            report="";
            var staged=new ShopCart();
            decimal available=10m*budget-Silver;
            foreach(var spec in list.goods)
            {
                var item=DefDatabase<ThingDef>.GetNamedSilentFail(spec.item);
                var material=spec.material==null ? null : DefDatabase<ThingDef>.GetNamedSilentFail(spec.material);
                if(item==null || !Listed(item) || (spec.material!=null && material==null) ||
                    item.MadeFromStuff!=(material!=null) ||
                    (material!=null && !GenStuff.AllowedStuffsFor(item,TechLevel.Archotech,false).Contains(material)))
                {
                    staged.Clear();
                    report="Unavailable item or material · "+spec.item;
                    return false;
                }
                if(!staged.Prepare(item,material,spec.quality,spec.quantity,available,false,out report))
                {
                    staged.Clear();
                    return false;
                }
            }
            foreach(var addition in staged.rows)Merge(addition);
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

        internal bool TryPack(Caravan caravan)
        {
            // Use the game's carrier selection, but keep stacks separate until the entire order fits.
            // GiveThing can destroy an item if a carrier refuses it.
            var packed = new List<Thing>();
            bool complete = false;
            try
            {
                foreach (var item in rows.SelectMany(row => row.stacks))
                {
                    var carrier = CaravanInventoryUtility.FindPawnToMoveInventoryTo(item, caravan.PawnsListForReading, null);
                    if (carrier?.inventory == null || !carrier.inventory.innerContainer.TryAdd(item, false)) return false;
                    packed.Add(item);
                }
                complete = true;
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[Rim Rogue] Could not pack the order. " + ex.Message);
                return false;
            }
            finally
            {
                if (!complete)
                    foreach (var item in packed) item.holdingOwner?.Remove(item);
                caravan.RecacheInventory();
            }
        }

        public void TransferTo(List<Thing> destination)
        {
            foreach (var row in rows) destination.AddRange(row.stacks);
            rows.Clear();
        }
    }
}
