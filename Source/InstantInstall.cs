using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    internal sealed class InstallTarget
    {
        internal readonly RecipeDef recipe;
        internal readonly BodyPartRecord part;
        internal InstallTarget(RecipeDef recipe, BodyPartRecord part)
        {
            this.recipe = recipe;
            this.part = part;
        }

        internal string Label(Pawn pawn)
        {
            var old = pawn.health.hediffSet.GetDirectlyAddedPartFor(part);
            return part.LabelCap + (old == null ? "" : " · " + old.LabelCap);
        }

        internal static decimal Price(decimal silver) => decimal.Ceiling(decimal.Ceiling(silver / 10m) * 1.20m);

        internal static List<RecipeDef> Recipes(Pawn pawn, ThingDef item)
        {
            // Raw materials such as wood also occur in surgery recipes for improvised parts.
            if (item == null || item.IsMedicine || item.IsStuff || pawn == null) return new List<RecipeDef>();
            return pawn.def.AllRecipes.Where(r => r.addsHediff != null &&
                (typeof(Recipe_InstallArtificialBodyPart).IsAssignableFrom(r.workerClass) ||
                 typeof(Recipe_InstallImplant).IsAssignableFrom(r.workerClass)) &&
                r.IsIngredient(item) && (r.addsHediff.spawnThingOnRemoved == item ||
                    r.ingredients.Any(i => i.IsFixedIngredient && i.FixedIngredient == item && i.GetBaseCount() == 1f) ||
                    item.IsWithinCategory(ThingCategoryDefOf.BodyParts)))
                .Distinct().ToList();
        }

        internal static IEnumerable<InstallTarget> Choices(Pawn pawn, IEnumerable<RecipeDef> recipes)
        {
            foreach (var r in recipes)
            {
                if (!r.AvailableNow) continue;
                foreach (var part in r.Worker.GetPartsToApplyOn(pawn, r).Distinct())
                    if (part != null && r.AvailableOnNow(pawn,part) && !pawn.health.hediffSet.HasHediff(r.addsHediff,part))
                        yield return new InstallTarget(r,part);
            }
        }
    }

    public sealed partial class RogueRun
    {
        internal bool BuyInstalled(ThingDef item, ThingDef material, QualityCategory quality, InstallTarget target, decimal quote)
        {
            if(TrialShopLocked) return false;
            if (!Here || target == null || item == null || !ShopCart.Listed(item) || quote <= 0 || quote > RP) return false;
            // Validate again after the location menu and confirmation, including any
            // changes to anatomy, balance or settings while the menu was open.
            if (!InstallTarget.Choices(hero,InstallTarget.Recipes(hero,item))
                .Any(c => c.recipe == target.recipe && c.part == target.part)) return false;
            Thing unit = null;
            try
            {
                unit = ShopCart.Make(item,material,quality);
                if (InstallTarget.Price((decimal)unit.MarketValue) != quote) return false;
                // RimWorld's no-surgeon path handles missing parts and displaced implants.
                target.recipe.Worker.ApplyOnPawn(hero,target.part,null,new List<Thing> { unit },null);
            }
            catch (Exception ex)
            {
                Log.Warning("[Rim Rogue] Could not install " + item.defName + " — " + ex);
            }
            finally
            {
                if (unit != null && !unit.Destroyed && !unit.Spawned && unit.ParentHolder == null && unit.def.destroyable)
                    unit.Destroy();
            }
            if (!hero.health.hediffSet.HasHediff(target.recipe.addsHediff,target.part)) return false;
            wallet.rp -= (int)quote;
            RememberPurchase(item);
            return true;
        }
    }

    public sealed partial class RogueTab
    {
        private ThingDef installItem;
        private List<RecipeDef> installRecipes;

        private void DrawInstall(Rect r, decimal estimate)
        {
            var run = owner;
            var item = selected;
            var material = stuff;
            var grade = quality;
            decimal price = InstallTarget.Price(estimate);
            var options = run.Here ? InstallTarget.Choices(run.Hero,installRecipes).ToList() : new List<InstallTarget>();
            bool valid = options.Count > 0 && price > 0 && price <= run.RP;
            string hint = !run.Here ? "Open the protagonist’s map." :
                options.Count == 0 ? "No compatible installation site on this pawn." :
                price > run.RP ? "You need " + (price - run.RP) + " more RP." :
                "Buy one for immediate installation on " + run.ProtagonistName + ". The cart stays unchanged.";
            string label = run.Here && options.Count == 0 ? "No compatible installation site" :
                "Buy & install one · " + price + " RP (+20%)";
            if (!RogueUI.Button(r,label,valid,hint:hint)) return;

            void Confirm(InstallTarget choice)
            {
                string prompt = "Buy and install one " + item.label + " on " + run.ProtagonistName +
                    " for " + price + " RP, including the 20% installation fee?\n\n" + choice.Label(run.Hero);
                if (choice.recipe.Worker is Recipe_InstallArtificialBodyPart)
                    prompt += "\nThis replaces the selected body part and any attached parts.";
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(prompt, () =>
                {
                    feedback = run.BuyInstalled(item,material,grade,choice,price) ?
                        item.LabelCap + " installed · " + price + " RP spent." : "Installation unavailable. No RP spent.";
                }));
            }

            if (options.Count == 1) Confirm(options[0]);
            else Find.WindowStack.Add(new FloatMenu(options.Select(c => new FloatMenuOption(
                c.Label(run.Hero) + (installRecipes.Count > 1 ? " · " + c.recipe.LabelCap : ""), () => Confirm(c))).ToList()));
        }
    }
}
