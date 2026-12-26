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
        private ShopCart cart;
        private enum ItemView { All, Favorites, Recent }
        private enum ItemSort { Default, Cheapest, Costliest }
        private System.WeakReference<RogueRun> browsingRun;
        private readonly Dictionary<ItemView,(string search, ItemSort sort, Vector2 scroll, ShopFilters.Selection filters)> itemViews = new();
        private ItemView itemView;
        private ItemSort itemSort;
        private string[] previousRecent;
        private List<ThingDef> catalog, filtered;
        private ShopFilters itemFilters, geneFilters;
        private ThingDef selected, stuff;
        private QualityCategory quality = QualityCategory.Normal;
        private Vector2 listScroll, cartScroll;
        private string search = "", quantityText = "1", feedback = "";
        private int quantity = 1;
        private RogueRun owner;
        public override Vector2 RequestedTabSize => new Vector2(Math.Min(978, UI.screenWidth), Math.Min(640, UI.screenHeight - 48));

        public override void PreOpen()
        {
            base.PreOpen();
            geneCatalog = foundGenes = null;
            owner = Current.Game.GetComponent<RogueRun>();
            if (browsingRun==null || !browsingRun.TryGetTarget(out var prior) || prior!=owner)
            {
                browsingRun = new System.WeakReference<RogueRun>(owner);
                itemViews.Clear();
                itemView = ItemView.All;
                savedGeneFilters = default;
                geneQuery = eventSearch = "";
                eventGroup = AllEvents;
                eventStars = eventBudget = eventReady = false;
                eventSelections.Clear();
                Array.Clear(bodyScroll,0,bodyScroll.Length);
                cartScroll = geneScroll = offerScroll = skillScroll = Vector2.zero;
                trialScroll = storyScroll = journal = psycastScroll = Vector2.zero;
                packScroll = vaultScroll = miracleScroll = Vector2.zero;
            }
            cart = owner.Cart;
            catalog = DefDatabase<ThingDef>.AllDefsListForReading.Where(ShopCart.Listed)
                .OrderBy(d => d.label, StringComparer.CurrentCultureIgnoreCase).ToList();
            itemFilters = new ShopFilters(catalog, false);
            geneFilters = null;
            RestoreItemView(itemView);
            selected = null;
            installItem = null;
            installRecipes = null;
            feedback = "";
            Select(Section.Overview);
        }

        public override void PostClose()
        {
            if (itemFilters!=null) SaveItemView();
            if (geneFilters!=null) savedGeneFilters = geneFilters.Capture();
            ClearRecords();
            cart = null;
            offers = null;
            offerMap = null;
            eventRows = null;
            reasons.Clear();
            owner = null;
            base.PostClose();
        }

        private void SaveItemView() => itemViews[itemView] = (search,itemSort,listScroll,itemFilters.Capture());

        private void RestoreItemView(ItemView view)
        {
            itemView = view;
            itemViews.TryGetValue(view,out var saved);
            search = saved.search ?? "";
            itemSort = saved.sort;
            listScroll = saved.scroll;
            itemFilters.Restore(saved.filters,owner.RP*10m-cart.Silver);
            Filter();
        }

        private void SwitchItemView(ItemView view)
        {
            if(itemView==view) return;
            SaveItemView();
            RestoreItemView(view);
        }

        private void Filter()
        {
            string query = search.Trim();
            var items = catalog.Where(d => itemFilters.Matches(d,(decimal)d.BaseMarketValue) &&
                (d.label.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0 ||
                d.defName.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0));
            if (itemView == ItemView.Favorites) items = items.Where(d=>owner.Favorites.Contains(d.defName));
            if (itemView == ItemView.Recent)
                items = items.Where(d=>owner.RecentPurchases.Contains(d.defName)).OrderBy(d=>owner.RecentPurchases.IndexOf(d.defName));
            if (itemSort == ItemSort.Cheapest) items = items.OrderBy(d=>d.BaseMarketValue);
            if (itemSort == ItemSort.Costliest) items = items.OrderByDescending(d=>d.BaseMarketValue);
            previousRecent=owner.RecentPurchases.ToArray();
            filtered=items.ToList();
        }

        private void ShopViews(float width)
        {
            float sort=Math.Min(120,width*.31f);
            float all=Math.Min(60,width*.14f);
            float recent=(width-sort-all)*.43f;
            if(itemView==ItemView.Recent && !owner.RecentPurchases.SequenceEqual(previousRecent)) Filter();
            void Choose(float x,float w,ItemView view)
            {
                if(RogueUI.Tab(new Rect(x,71,w-3,27),view.ToString(),itemView==view))
                    SwitchItemView(view);
            }
            Choose(0,all,ItemView.All);
            Choose(all,width-sort-all-recent,ItemView.Favorites);
            Choose(width-sort-recent,recent,ItemView.Recent);
            string label=itemSort==ItemSort.Cheapest ? "RP low" : itemSort==ItemSort.Costliest ? "RP high" :
                itemView==ItemView.Recent ? "Latest" : "A–Z";
            if(RogueUI.Button(new Rect(width-sort,71,sort,27),label+"  ▾",hint:"Sort by base RP price before material and quality."))
            {
                void Sort(ItemSort mode)
                {
                    if(itemSort==mode) return;
                    itemSort=mode;
                    listScroll=Vector2.zero;
                    Filter();
                }
                Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>{
                    new FloatMenuOption(itemView==ItemView.Recent ? "Newest first" : "Name (A–Z)",()=>Sort(ItemSort.Default)),
                    new FloatMenuOption("RP · Lowest first",()=>Sort(ItemSort.Cheapest)),
                    new FloatMenuOption("RP · Highest first",()=>Sort(ItemSort.Costliest))
                }));
            }
        }

        private bool FavoriteButton(Rect area,ThingDef item) => StarButton(area,owner.Favorites,item.defName);

        private static bool StarButton(Rect area,System.Collections.Generic.HashSet<string> favorites,string key)
        {
            bool favorite=favorites.Contains(key);
            Widgets.DrawHighlightIfMouseover(area);
            var center=area.center;
            var from=center+new Vector2(0,-9);
            for(int n=1;n<=10;n++)
            {
                float theta=n*Mathf.PI/5;
                var to=center+new Vector2(Mathf.Sin(theta),-Mathf.Cos(theta))*(n%2==0?9:4.4f);
                Widgets.DrawLine(from,to,favorite?RogueUI.Gold:RogueUI.Muted,favorite?2:1);
                from=to;
            }
            TooltipHandler.TipRegion(area,favorite?"Remove from favorites":"Add to favorites");
            if(!Widgets.ButtonInvisible(area))return false;
            if(favorite)favorites.Remove(key);
            else favorites.Add(key);
            return true;
        }

        private void ViewItemInformation()
        {
            // Inspect the definition without generating a random item or touching the cart.
            Find.WindowStack.Add(new Dialog_InfoCard(selected, stuff));
        }

        private void DrawShop(float w, float h)
        {
            // Read RimWorld's increment keys before a button consumes the click.
            int step = GenUI.CurrentAdjustmentMultiplier();
            const string shortcuts = "Default shortcuts\nCtrl + click   ·   Add 10\nShift + click   ·   Add 100\nCtrl + Shift + click   ·   Add 1,000";
            float left = (float)Math.Floor(w * .46f), right = left + 16, width = w - right;
            string term = Widgets.TextField(new Rect(0, 0, left, 30), search);
            bool changed = itemFilters.Draw(new Rect(0, 36, left, 30), owner.RP * 10m - cart.Silver, out bool edited);
            if (edited || term != search) listScroll = Vector2.zero;
            if (changed || term != search) { search = term; Filter(); }
            if (search == "") Widgets.Label(new Rect(7, 3, left - 14, 25), "Search items…");
            ShopViews(left);
            var view = new Rect(0, 103, left, h - 106);
            bool refilter=false;
            Rect inside = new Rect(0, 0, left - 18, Math.Max(view.height, filtered.Count * 31));
            listScroll.y = Mathf.Clamp(listScroll.y,0,inside.height-view.height);
            Widgets.BeginScrollView(view, ref listScroll, inside);
            int first = Math.Max(0, (int)(listScroll.y / 31));
            int last = Math.Min(filtered.Count, first + (int)(view.height / 31) + 2);
            for (int i = first; i < last; i++)
            {
                var d = filtered[i];
                var row = new Rect(0, i * 31, inside.width, 30);
                if (i % 2 == 0) Widgets.DrawBoxSolid(row, RogueUI.Panel);
                if (d == selected) Widgets.DrawBoxSolid(row, RogueUI.Surface);
                if(FavoriteButton(new Rect(row.xMax-26,row.y,26,30),d) && itemView==ItemView.Favorites)refilter=true;
                row.width-=27;
                Widgets.DrawHighlightIfMouseover(row);
                Widgets.ThingIcon(new Rect(2, row.y + 2, 26, 26), d);
                string price = decimal.Ceiling((decimal)d.BaseMarketValue / 10m).ToString("0") + " RP";
                float priceWidth=Math.Max(52,Text.CalcSize(price).x+8);
                var labelRect=new Rect(32,row.y+3,Math.Max(24,row.width-priceWidth-36),25);
                Widgets.Label(labelRect,d.LabelCap.ToString().Truncate(labelRect.width));
                RogueUI.Label(new Rect(row.xMax-priceWidth,row.y,priceWidth-3,30),price,RogueUI.Cyan,GameFont.Small,TextAnchor.MiddleRight);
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
            if (refilter) Filter();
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
                if (selected.MadeFromStuff && RogueUI.Button(new Rect(right, 34, half, 27), stuff?.LabelCap.ToString() ?? "Material"))
                    Find.WindowStack.Add(new FloatMenu(GenStuff.AllowedStuffsFor(selected, TechLevel.Archotech, false)
                        .OrderBy(d => d.label).Select(d => new FloatMenuOption(d.LabelCap, () => stuff = d)).ToList()));
                if (selected.HasComp(typeof(CompQuality)) && RogueUI.Button(new Rect(right + half + 5, 34, half, 27), quality.GetLabel().CapitalizeFirst()))
                    Find.WindowStack.Add(new FloatMenu(Enum.GetValues(typeof(QualityCategory)).Cast<QualityCategory>()
                        .Select(q => new FloatMenuOption(q.GetLabel().CapitalizeFirst(), () => quality = q)).ToList()));
                float caption=width<335?35:70, field=Math.Min(78,width*.19f);
                Widgets.Label(new Rect(right,68,caption,26),width<335?"Qty":"Quantity");
                Widgets.TextFieldNumeric(new Rect(right+caption,66,field,28),ref quantity,ref quantityText,1,int.MaxValue);
                int addCount = step == 1 ? quantity : step;
                if(RogueUI.Button(new Rect(right+caption+field+5,66,width-caption-field-90,28),
                    step == 1 ? "Add to cart" : "Add " + step.ToString("N0"),
                    hint:"Click to add the entered quantity.\n"+shortcuts))
                    cart.Add(selected,stuff,quality,addCount,owner.RP,out feedback);
                if(RogueUI.Button(new Rect(right+width-80,66,80,28),"Add max",cart.Silver<owner.RP*10m,
                    hint:"Add as many as your remaining RP can buy. You still review the cart before purchase."))
                    cart.AddMaximum(selected,stuff,quality,owner.RP,out feedback);
                decimal estimate = (decimal)StatDefOf.MarketValue.Worker.GetValue(StatRequest.For(selected, stuff, quality), true);
                Widgets.Label(new Rect(right, 99, width, 26), "Est. " + estimate.ToString("0.##") + " silver each · " + decimal.Ceiling(estimate * addCount / 10m).ToString("0") + " RP alone");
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
            var header=new Rect(right,137+extra,width-180,27);
            RogueUI.Label(header,width<365?"Cart":"Cart  ·  1 RP buys 10 silver",RogueUI.Cyan);
            if(RogueUI.Button(new Rect(right+width-177,header.y,112,27),"Shopping lists"))
            {
                feedback="";
                Find.WindowStack.Add(new ShoppingListWindow(owner));
            }
            if(RogueUI.Button(new Rect(right+width-60,header.y,60,27),"Clear",cart.Count>0))
            {
                var current=cart;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Remove every item from your cart?",()=>current.Clear()));
            }
            var area = new Rect(right, 168 + extra, width, Math.Max(24, h - 254 - extra));
            var content = new Rect(0, 0, width - 18, Math.Max(area.height, cart.Count * 31));
            cartScroll.y = Mathf.Clamp(cartScroll.y,0,content.height-area.height);
            Widgets.BeginScrollView(area, ref cartScroll, content);
            int remove = -1;
            for (int i = 0; i < cart.Count; i++)
            {
                CartRow r = cart.rows[i];
                string description = r.quantity + " × " + r.label;
                float x=content.width-89, top=i*31;
                string price=r.silver.ToString("0.##")+" s";
                var descriptionRect=new Rect(0,top,x-Math.Max(60,Text.CalcSize(price).x+9),28);
                Widgets.Label(descriptionRect,description.Truncate(descriptionRect.width));
                TooltipHandler.TipRegion(descriptionRect,description);
                RogueUI.Label(new Rect(descriptionRect.xMax,top,x-descriptionRect.xMax-5,28),price,RogueUI.Muted,GameFont.Small,TextAnchor.MiddleRight);
                if(RogueUI.Button(new Rect(x,top,26,26),"−",r.quantity>1,hint:"Remove one"))
                    cart.Resize(r,r.quantity-1,owner.RP,out feedback);
                if(RogueUI.Button(new Rect(x+29,top,26,26),"+",r.quantity<=int.MaxValue-step,hint:"Click to add one.\n"+shortcuts))
                    cart.Resize(r,r.quantity+step,owner.RP,out feedback);
                if(RogueUI.Button(new Rect(x+60,top,28,26),"×"))remove=i;
            }
            Widgets.EndScrollView();
            if (remove >= 0) { cart.Remove(remove); feedback = ""; }
            bool valid=cart.Valid;
            var caravan=owner.DeliveryCaravan;
            bool canDeliver=caravan!=null || owner.MapDelivery;
            Widgets.Label(new Rect(right, h - 83, width, 25), !valid ? "Remove excluded items from the cart." : feedback != "" ? feedback :
                caravan!=null ? "Delivery to "+caravan.Label+" inventory." :
                !canDeliver ? "Open the protagonist’s map or caravan on the world map." :
                owner.Pending > 0 ? "Waiting for space near the protagonist." : "Delivery near " + owner.Hero.LabelShortCap + ".");
            Widgets.Label(new Rect(right, h - 52, width * .5f, 42), cart.Silver.ToString("0.##") + " silver");
            if (RogueUI.Button(new Rect(right + width * .48f, h - 52, width * .52f, 38), "Buy · " + cart.Cost + " RP", cart.Count > 0 && valid && canDeliver && cart.Cost <= owner.RP, selected: cart.Count > 0))
                feedback = owner.Buy(cart) ? (caravan!=null ? "Delivered to "+caravan.Label+"." : "Order received.") :
                    "Delivery failed. Your cart and RP are unchanged.";
        }

    }
}
