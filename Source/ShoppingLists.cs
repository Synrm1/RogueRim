using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    // Templates remember the order, never a price or an actual item from a different world.
    internal sealed class ShoppingEntry : IExposable
    {
        internal string item, material;
        internal int quantity;
        internal QualityCategory quality;
        public void ExposeData()
        {
            Scribe_Values.Look(ref item,"item");
            Scribe_Values.Look(ref material,"material");
            Scribe_Values.Look(ref quantity,"quantity");
            Scribe_Values.Look(ref quality,"quality",QualityCategory.Normal);
        }

        internal string Summary
        {
            get
            {
                var def=DefDatabase<ThingDef>.GetNamedSilentFail(item);
                string grade=def?.HasComp(typeof(CompQuality))==true ? " ("+quality.GetLabel()+")" : "";
                string stuff=material==null ? "" : (DefDatabase<ThingDef>.GetNamedSilentFail(material)?.label??material)+" ";
                return quantity+" × "+stuff+(def?.label??item)+grade;
            }
        }
    }

    internal sealed class ShoppingList : IExposable
    {
        internal string name;
        internal List<ShoppingEntry> goods=new List<ShoppingEntry>();
        public void ExposeData()
        {
            Scribe_Values.Look(ref name,"name");
            Scribe_Collections.Look(ref goods,"goods",LookMode.Deep);
        }

        internal static ShoppingList From(string name,ShopCart cart) => new ShoppingList{
            name=name,
            goods=cart.rows.Select(row=>new ShoppingEntry{
                item=row.item.defName,material=row.material?.defName,quality=row.quality,quantity=row.quantity
            }).ToList()
        };
    }

    public sealed partial class Wallet
    {
        internal HashSet<string> eventFavorites=new HashSet<string>();
        internal HashSet<string> favorites=new HashSet<string>();
        internal List<string> recentPurchases=new List<string>();
        internal List<ShoppingList> shoppingLists=new List<ShoppingList>();

        private void SaveShopLists()
        {
            Scribe_Collections.Look(ref eventFavorites,"favoriteEvents",LookMode.Value);
            Scribe_Collections.Look(ref favorites,"favoriteItems",LookMode.Value);
            Scribe_Collections.Look(ref recentPurchases,"recentItems",LookMode.Value);
            Scribe_Collections.Look(ref shoppingLists,"shoppingLists",LookMode.Deep);
            if(Scribe.mode!=LoadSaveMode.PostLoadInit)return;
            eventFavorites??=new HashSet<string>();
            favorites??=new HashSet<string>();
            recentPurchases??=new List<string>();
            shoppingLists??=new List<ShoppingList>();
        }
    }

    public sealed partial class RogueRun
    {
        internal readonly ShopCart Cart=new ShopCart();
        internal HashSet<string> Favorites=>wallet.favorites;
        internal List<string> RecentPurchases=>wallet.recentPurchases;
        internal List<ShoppingList> ShoppingLists=>wallet.shoppingLists;

        private void RememberPurchase(ThingDef item)
        {
            var recent=RecentPurchases;
            recent.Remove(item.defName);
            recent.Insert(0,item.defName);
            if(recent.Count>20)recent.RemoveRange(20,recent.Count-20);
        }

        // Keep the exact unpurchased stacks in this run, including rolled variants and quality.
        private void SaveShopCart()
        {
            Scribe_Collections.Look(ref Cart.rows,"shopCart",LookMode.Deep);
            if(Scribe.mode!=LoadSaveMode.PostLoadInit)return;
            Cart.rows??=new List<CartRow>();
            Cart.rows.RemoveAll(r=>r?.item==null || r.stacks.NullOrEmpty() ||
                r.stacks.Any(t=>t==null || t.Destroyed || t.Spawned || t.stackCount<=0));
            foreach(var row in Cart.rows)row.Reprice();
        }
    }

    internal sealed class ShoppingListWindow : Window
    {
        private readonly RogueRun run;
        private string title="",notice="";
        private Vector2 scroll;
        public override Vector2 InitialSize=>new Vector2(510,420);
        internal ShoppingListWindow(RogueRun run)
        {
            this.run=run;
            forcePause=true;
            absorbInputAroundWindow=true;
            doCloseX=true;
            closeOnClickedOutside=true;
        }

        public override void DoWindowContents(Rect area)
        {
            var lists=run.ShoppingLists;
            var cart=run.Cart;
            RogueUI.Label(new Rect(0,0,area.width-32,30),"Shopping lists",RogueUI.Cyan,GameFont.Medium);
            RogueUI.Label(new Rect(0,35,area.width,46),"Lists carry across lives. Loading adds items at current prices. Review your cart before buying.",RogueUI.Muted);
            var input=new Rect(0,85,area.width-130,30);
            title=Widgets.TextField(input,title,40);
            if(title.Length==0)RogueUI.Label(input.ContractedBy(4),"List name",RogueUI.Muted);
            string name=title.Trim();
            if(RogueUI.Button(new Rect(input.xMax+5,85,125,30),"Save cart",name!="" && cart.Count>0 && cart.Valid))
            {
                var saved=ShoppingList.From(name,cart);
                int index=lists.FindIndex(l=>string.Equals(l.name,name,StringComparison.OrdinalIgnoreCase));
                if(index<0)lists.Add(saved);
                else Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Replace "+lists[index].name+" with your current cart?",()=>lists[index]=saved));
                title=notice="";
            }
            var view=new Rect(0,126,area.width,area.height-173);
            var inner=new Rect(0,0,view.width-18,Math.Max(view.height,lists.Count*52));
            Widgets.BeginScrollView(view,ref scroll,inner);
            if(lists.Count==0)RogueUI.Label(new Rect(0,0,inner.width,42),"Add items to your cart and save a list here.",RogueUI.Muted);
            for(int i=0;i<lists.Count;i++)
            {
                var list=lists[i];
                var row=new Rect(0,i*52,inner.width,48);
                Widgets.DrawBoxSolid(row,i%2==0?RogueUI.Panel:RogueUI.Surface);
                string details=string.Join("\n",list.goods.Select(g=>g.Summary));
                var label=new Rect(8,row.y,row.width-160,48);
                RogueUI.Label(new Rect(label.x,label.y,label.width,24),list.name.Truncate(label.width),RogueUI.Cyan);
                RogueUI.Label(new Rect(label.x,label.y+22,label.width,23),string.Join("  ·  ",list.goods.Select(g=>g.Summary)).Truncate(label.width),RogueUI.Muted);
                TooltipHandler.TipRegion(label,list.name+"\n"+details);
                if(RogueUI.Button(new Rect(row.xMax-150,row.y+7,104,34),"Add to cart"))
                {
                    if(cart.AddList(list,run.RP,out notice))Close();
                }
                if(Widgets.ButtonText(new Rect(row.xMax-41,row.y+7,34,34),"×"))
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Delete saved list "+list.name+"?",()=>lists.Remove(list)));
            }
            Widgets.EndScrollView();
            RogueUI.Label(new Rect(0,area.yMax-42,area.width,42),notice==""?"Hover over a list to review its contents.":notice,notice==""?RogueUI.Muted:RogueUI.Gold);
        }
    }
}
