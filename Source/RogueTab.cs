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

    public sealed class RogueTab : MainTabWindow
    {
        private readonly ShopCart cart = new ShopCart();
        private List<ThingDef> catalog, filtered;
        private ThingDef selected, stuff;
        private QualityCategory quality;
        private Vector2 listScroll, cartScroll, objectiveScroll;
        private string search = "", quantityText = "1", feedback = "";
        private int quantity = 1, page;
        private RogueRun owner;
        public override Vector2 RequestedTabSize => new Vector2(Math.Min(900, UI.screenWidth), Math.Min(520, UI.screenHeight - 80));

        public override void PreOpen()
        {
            base.PreOpen();
            owner = Current.Game.GetComponent<RogueRun>();
            catalog = DefDatabase<ThingDef>.AllDefsListForReading.Where(ShopCart.Listed)
                .OrderBy(d => d.label, StringComparer.CurrentCultureIgnoreCase).ToList();
            Filter();
            selected = null;
            feedback = "";
            page = 0;
        }

        public override void PostClose()
        {
            cart.Clear();
            owner = null;
            base.PostClose();
        }

        private void Filter()
        {
            string query = search.Trim();
            filtered = catalog.Where(d => d.label.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                d.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            listScroll = Vector2.zero;
        }

        public override void DoWindowContents(Rect rect)
        {
            if (owner == null || owner != Current.Game.GetComponent<RogueRun>()) return;
            float w = rect.width, h = rect.height;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0, 0, w * .65f, 38), owner.Hero?.LabelShortCap + "  ·  Life " + owner.Life);
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(w * .65f, 6, w * .35f, 30), owner.RP + " RP / " + owner.MP + " MP");
            string[] pages = {"Item shop", "Quests", "Events"};
            for (int i = 0; i < pages.Length; i++)
            {
                var b = new Rect(i * 108, 43, 104, 29);
                if (Widgets.ButtonText(b, pages[i])) { page = i; feedback = ""; }
                if (i == page) Widgets.DrawHighlight(b);
            }
            if (page == 0) DrawShop(w, h);
            if (page == 1) DrawQuests(w, h);
            if (page == 2) DrawEvents(w);
        }

        private void DrawShop(float w, float h)
        {
            float left = (float)Math.Floor(w * .46f), right = left + 16, width = w - right;
            string term = Widgets.TextField(new Rect(0, 84, left, 28), search);
            if (term != search) { search = term; Filter(); }
            if (search == "") Widgets.Label(new Rect(6, 87, left - 12, 25), "Search items…");
            var view = new Rect(0, 120, left, h - 128);
            Rect inside = new Rect(0, 0, left - 18, Math.Max(view.height, filtered.Count * 31));
            Widgets.BeginScrollView(view, ref listScroll, inside);
            int first = Math.Max(0, (int)(listScroll.y / 31));
            int last = Math.Min(filtered.Count, first + (int)(view.height / 31) + 2);
            for (int i = first; i < last; i++)
            {
                var d = filtered[i];
                var row = new Rect(0, i * 31, inside.width, 30);
                if (d == selected) Widgets.DrawHighlightSelected(row);
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.ThingIcon(new Rect(2, row.y + 2, 26, 26), d);
                Widgets.Label(new Rect(34, row.y + 3, row.width - 36, 25), d.LabelCap);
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
            Widgets.Label(new Rect(right, 84, width, 27), selected == null ? "Choose an item" : selected.LabelCap.ToString());
            if (selected != null)
            {
                float half = (width - 5) / 2;
                if (selected.MadeFromStuff && Widgets.ButtonText(new Rect(right, 115, half, 27), stuff?.LabelCap.ToString() ?? "Material"))
                    Find.WindowStack.Add(new FloatMenu(GenStuff.AllowedStuffsFor(selected, TechLevel.Archotech, false)
                        .OrderBy(d => d.label).Select(d => new FloatMenuOption(d.LabelCap, () => stuff = d)).ToList()));
                if (selected.HasComp(typeof(CompQuality)) && Widgets.ButtonText(new Rect(right + half + 5, 115, half, 27), quality.GetLabel().CapitalizeFirst()))
                    Find.WindowStack.Add(new FloatMenu(Enum.GetValues(typeof(QualityCategory)).Cast<QualityCategory>()
                        .Select(q => new FloatMenuOption(q.GetLabel().CapitalizeFirst(), () => quality = q)).ToList()));
                Widgets.Label(new Rect(right, 148, 72, 26), "Quantity");
                Widgets.TextFieldNumeric(new Rect(right + 73, 146, 72, 28), ref quantity, ref quantityText, 1, int.MaxValue);
                if (Widgets.ButtonText(new Rect(right + 151, 146, width - 151, 28), "Add to cart"))
                    cart.Add(selected, stuff, quality, quantity, owner.RP, out feedback);
                decimal estimate = (decimal)StatDefOf.MarketValue.Worker.GetValue(StatRequest.For(selected, stuff, quality), true);
                Widgets.Label(new Rect(right, 178, width, 26), "Est. " + estimate.ToString("0.##") + " silver each · " + decimal.Ceiling(estimate * quantity / 10m).ToString("0") + " RP alone");
            }

            Widgets.DrawLineHorizontal(right, 213, width);
            Widgets.Label(new Rect(right, 219, width, 27), "Cart  ·  1 RP buys 10 silver");
            var area = new Rect(right, 248, width, Math.Max(24, h - 338));
            var content = new Rect(0, 0, width - 18, Math.Max(area.height, cart.Count * 31));
            Widgets.BeginScrollView(area, ref cartScroll, content);
            int remove = -1;
            for (int i = 0; i < cart.Count; i++)
            {
                CartRow r = cart.rows[i];
                Widgets.Label(new Rect(0, i * 31, content.width - 105, 28), r.quantity + " × " + r.label);
                Widgets.Label(new Rect(content.width - 104, i * 31, 70, 28), r.silver.ToString("0.##") + " s");
                if (Widgets.ButtonText(new Rect(content.width - 31, i * 31, 30, 26), "×")) remove = i;
            }
            Widgets.EndScrollView();
            if (remove >= 0) { cart.Remove(remove); feedback = ""; }
            Widgets.Label(new Rect(right, h - 83, width, 25), feedback != "" ? feedback :
                !owner.Here ? "Open the protagonist’s map for delivery." :
                owner.Pending > 0 ? "Waiting for space near the protagonist." : "Delivery near " + owner.Hero.LabelShortCap + ".");
            Widgets.Label(new Rect(right, h - 52, width * .5f, 42), cart.Silver.ToString("0.##") + " silver");
            if (Widgets.ButtonText(new Rect(right + width * .48f, h - 52, width * .52f, 38), "Buy · " + cart.Cost + " RP") && cart.Count > 0)
                feedback = owner.Buy(cart) ? "Order received." : "Check your balance and the protagonist’s map.";
        }

        private void DrawQuests(float width, float height)
        {
            var quests = Find.QuestManager.ActiveQuestsListForReading.Where(q => !q.hidden && q.acceptanceExpireTick > 0).ToList();
            var bounds = new Rect(0, 86, width, height - 94);
            var full = new Rect(0, 0, width - 18, Math.Max(bounds.height, 220 + 32 * quests.Count));
            Widgets.BeginScrollView(bounds, ref objectiveScroll, full);
            Widgets.Label(new Rect(0, 0, full.width, 32), "Survive one year  ·  " + owner.Days + " / 60 days  ·  30 RP");
            Widgets.Label(new Rect(0, 36, full.width, 32), owner.Cooldown > 0 ?
                "Ten humanlike kills  ·  Ready in " + Math.Ceiling(owner.Cooldown / (double)GenDate.TicksPerDay) + " days" :
                "Protagonist’s humanlike kills  ·  " + owner.Kills + " / 10  ·  5 RP");
            Widgets.Label(new Rect(0, 74, full.width, 48), owner.SuppliesUnlocked ? "Provisioned landing unlocked for future lives." :
                "Complete a timed quest or survive one year to unlock a provisioned landing.");
            Widgets.DrawLineHorizontal(0, 129, full.width);
            Widgets.Label(new Rect(0, 139, full.width, 30), "Timed quests  ·  Paid on success");
            if (quests.Count == 0) Widgets.Label(new Rect(0, 174, full.width, 30), "No active timed quests.");
            for (int i = 0; i < quests.Count; i++)
                Widgets.Label(new Rect(0, 174 + i * 32, full.width, 30), quests[i].name + "  ·  " + RogueRun.MajorReward(quests[i]) + " RP");
            Widgets.EndScrollView();
        }

        private void DrawEvents(float width)
        {
            Widgets.Label(new Rect(0, 88, width, 34), "Request an incident on the protagonist’s map.");
            if (Widgets.ButtonText(new Rect(0, 132, 240, 34), "Trader caravan · 25 RP"))
                feedback = owner.BuyEvent(IncidentDefOf.TraderCaravanArrival, 25) ? "Caravan summoned." : "Unavailable here or insufficient RP.";
            if (Widgets.ButtonText(new Rect(0, 177, 240, 34), "Quest offer · 20 RP"))
                feedback = owner.BuyEvent(IncidentDefOf.GiveQuest_Random, 20) ? "Quest offer generated." : "Unavailable here or insufficient RP.";
            if (Widgets.ButtonText(new Rect(0, 222, 240, 34), "Call rain · 8 RP"))
                feedback = owner.BuyRain() ? "Rain is moving in." : "Rain unavailable here or insufficient RP.";
            if (Widgets.ButtonText(new Rect(0, 267, 240, 34), "Psychic soothe · 15 RP"))
                feedback = owner.BuyEvent(DefDatabase<IncidentDef>.GetNamed("PsychicSoothe"), 15) ? "Psychic soothe started." : "Unavailable here or insufficient RP.";
            Widgets.Label(new Rect(0, 318, width, 35), feedback);
        }
    }
}


