using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed class RogueButton : MainButtonWorker_ToggleTab
    {
        public override bool Visible => Current.Game?.GetComponent<RogueRun>()?.Active == true;
    }

    public sealed partial class RogueTab : MainTabWindow
    {
        private readonly ShopCart cart = new ShopCart();
        private List<ThingDef> catalog, filtered;
        private ShopFilters itemFilters, geneFilters;
        private ThingDef selected, stuff;
        private QualityCategory quality = QualityCategory.Normal;
        private Vector2 listScroll, cartScroll, objectiveScroll;
        private string search = "", quantityText = "1", feedback = "";
        private int quantity = 1;
        private RogueRun owner;
        public override Vector2 RequestedTabSize => new Vector2(Math.Min(978, UI.screenWidth), Math.Min(640, UI.screenHeight - 48));

        public override void PreOpen()
        {
            base.PreOpen();
            geneCatalog = foundGenes = null;
            owner = Current.Game.GetComponent<RogueRun>();
            catalog = DefDatabase<ThingDef>.AllDefsListForReading.Where(ShopCart.Listed)
                .OrderBy(d => d.label, StringComparer.CurrentCultureIgnoreCase).ToList();
            itemFilters = new ShopFilters(catalog, false);
            geneFilters = null;
            Filter();
            selected = null;
            installItem = null;
            installRecipes = null;
            feedback = "";
            Select(Section.Overview);
        }

        public override void PostClose()
        {
            cart.Clear();
            offers = null;
            offerMap = null;
            owner = null;
            base.PostClose();
        }

        private void Filter()
        {
            string query = search.Trim();
            filtered = catalog.Where(d => itemFilters.Matches(d,(decimal)d.BaseMarketValue) && (d.label.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                d.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            listScroll = Vector2.zero;
        }

        private void ViewItemInformation()
        {
            // Inspect the definition without generating a random item or touching the cart.
            Find.WindowStack.Add(new Dialog_InfoCard(selected, stuff));
        }

        private void DrawShop(float w, float h)
        {
            float left = (float)Math.Floor(w * .46f), right = left + 16, width = w - right;
            string term = Widgets.TextField(new Rect(0, 0, left, 30), search);
            bool changed = itemFilters.Draw(new Rect(0, 36, left, 30), owner.RP * 10m - cart.Silver);
            if (changed || term != search) { search = term; Filter(); }
            if (search == "") Widgets.Label(new Rect(7, 3, left - 14, 25), "Search items…");
            var view = new Rect(0, 73, left, h - 76);
            Rect inside = new Rect(0, 0, left - 18, Math.Max(view.height, filtered.Count * 31));
            Widgets.BeginScrollView(view, ref listScroll, inside);
            int first = Math.Max(0, (int)(listScroll.y / 31));
            int last = Math.Min(filtered.Count, first + (int)(view.height / 31) + 2);
            for (int i = first; i < last; i++)
            {
                var d = filtered[i];
                var row = new Rect(0, i * 31, inside.width, 30);
                if (i % 2 == 0) Widgets.DrawBoxSolid(row, RogueUI.Panel);
                if (d == selected) Widgets.DrawBoxSolid(row, RogueUI.Surface);
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.ThingIcon(new Rect(2, row.y + 2, 26, 26), d);
                string price = decimal.Ceiling((decimal)d.BaseMarketValue / 10m).ToString("0") + " RP";
                Widgets.Label(new Rect(34, row.y + 3, row.width - 146, 25), d.LabelCap.ToString().Truncate(row.width - 146));
                RogueUI.Label(new Rect(row.xMax - 108, row.y, 102, 30), price, RogueUI.Muted, GameFont.Small, TextAnchor.MiddleRight);
                TooltipHandler.TipRegion(row, d.LabelCap + " · Base price before material and quality");
                if (Widgets.ButtonInvisible(row))
                {
                    selected = d;
                    stuff = d.MadeFromStuff ? GenStuff.DefaultStuffFor(d) : null;
                    quality = QualityCategory.Normal;
                    quantity = 1; quantityText = "1"; feedback = "";
                }
            }
            if (filtered.Count == 0) Widgets.Label(new Rect(2, 0, inside.width, 30), "No matching items.");
            Widgets.EndScrollView();
            if (selected == null)
                RogueUI.Label(new Rect(right, 0, width, 28), "Choose an item", RogueUI.Cyan, GameFont.Medium);
            float extra = 0;
            if (selected != null)
            {
                const float infoWidth = 140;
                var title = new Rect(right, 0, width - infoWidth - 8, 28);
                string name = selected.LabelCap.ToString();
                var previousFont = Text.Font;
                try
                {
                    Text.Font = GameFont.Medium;
                    RogueUI.Label(title, name.Truncate(title.width), RogueUI.Cyan, GameFont.Medium);
                }
                finally { Text.Font = previousFont; }
                TooltipHandler.TipRegion(title, name);
                var info = new Rect(right + width - infoWidth, 0, infoWidth, 28);
                if (RogueUI.Button(info, "View information", hint: "Open RimWorld’s info card for " + name + ". Shows base stats for the selected material."))
                    ViewItemInformation();

                float half = (width - 5) / 2;
                if (selected.MadeFromStuff && Widgets.ButtonText(new Rect(right, 34, half, 27), stuff?.LabelCap.ToString() ?? "Material"))
                    Find.WindowStack.Add(new FloatMenu(GenStuff.AllowedStuffsFor(selected, TechLevel.Archotech, false)
                        .OrderBy(d => d.label).Select(d => new FloatMenuOption(d.LabelCap, () => stuff = d)).ToList()));
                if (selected.HasComp(typeof(CompQuality)) && Widgets.ButtonText(new Rect(right + half + 5, 34, half, 27), quality.GetLabel().CapitalizeFirst()))
                    Find.WindowStack.Add(new FloatMenu(Enum.GetValues(typeof(QualityCategory)).Cast<QualityCategory>()
                        .Select(q => new FloatMenuOption(q.GetLabel().CapitalizeFirst(), () => quality = q)).ToList()));
                Widgets.Label(new Rect(right, 68, 72, 26), "Quantity");
                Widgets.TextFieldNumeric(new Rect(right + 73, 66, 72, 28), ref quantity, ref quantityText, 1, int.MaxValue);
                if (Widgets.ButtonText(new Rect(right + 151, 66, width - 151, 28), "Add to cart"))
                    cart.Add(selected, stuff, quality, quantity, owner.RP, out feedback);
                decimal estimate = (decimal)StatDefOf.MarketValue.Worker.GetValue(StatRequest.For(selected, stuff, quality), true);
                Widgets.Label(new Rect(right, 99, width, 26), "Est. " + estimate.ToString("0.##") + " silver each · " + decimal.Ceiling(estimate * quantity / 10m).ToString("0") + " RP alone");
                if (installItem != selected)
                {
                    installItem = selected;
                    installRecipes = InstallTarget.Recipes(owner.Hero, selected);
                }
                if (installRecipes.Count > 0)
                {
                    DrawInstall(new Rect(right, 128, width, 33), estimate);
                    extra = 40;
                }
            }

            Widgets.DrawLineHorizontal(right, 133 + extra, width);
            RogueUI.Label(new Rect(right, 137 + extra, width, 27), "Cart  ·  1 RP buys 10 silver", RogueUI.Gold);
            var area = new Rect(right, 168 + extra, width, Math.Max(24, h - 254 - extra));
            var content = new Rect(0, 0, width - 18, Math.Max(area.height, cart.Count * 31));
            Widgets.BeginScrollView(area, ref cartScroll, content);
            int remove = -1;
            for (int i = 0; i < cart.Count; i++)
            {
                CartRow r = cart.rows[i];
                string description = r.quantity + " × " + r.label;
                var descriptionRect = new Rect(0, i * 31, content.width - 105, 28);
                Widgets.Label(descriptionRect, description.Truncate(descriptionRect.width));
                TooltipHandler.TipRegion(descriptionRect, description);
                Widgets.Label(new Rect(content.width - 104, i * 31, 70, 28), r.silver.ToString("0.##") + " s");
                if (Widgets.ButtonText(new Rect(content.width - 31, i * 31, 30, 26), "×")) remove = i;
            }
            Widgets.EndScrollView();
            if (remove >= 0) { cart.Remove(remove); feedback = ""; }
            Widgets.Label(new Rect(right, h - 83, width, 25), feedback != "" ? feedback :
                !owner.Here ? "Open the protagonist’s map for delivery." :
                owner.Pending > 0 ? "Waiting for space near the protagonist." : "Delivery near " + owner.Hero.LabelShortCap + ".");
            Widgets.Label(new Rect(right, h - 52, width * .5f, 42), cart.Silver.ToString("0.##") + " silver");
            if (RogueUI.Button(new Rect(right + width * .48f, h - 52, width * .52f, 38), "Buy · " + cart.Cost + " RP", cart.Count > 0 && owner.Here && cart.Cost <= owner.RP, selected: cart.Count > 0))
                feedback = owner.Buy(cart) ? "Order received." : "Check your balance and the protagonist’s map.";
        }

    }
}
