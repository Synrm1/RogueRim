using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private sealed partial class BoundaryWindow
        {
            private string legacyPage, legacyQuery="";
            private Vector2 legacyScroll;
            private List<AbilityDef> castCatalog;

            private void Legacy(Rect area)
            {
                var tabs=new List<string>();
                if(run.VaultOpen) tabs.Add("Vault");
                if(run.RoyalShop && ModsConfig.RoyaltyActive) tabs.Add("Imperial");
                if(run.Transcendence) tabs.Add("Implants");
                if(run.VoidShop && ModsConfig.AnomalyActive) tabs.Add("Contracts");
                if(tabs.Count==0) return;
                if(!tabs.Contains(legacyPage)) legacyPage=tabs[0];
                float cell=Math.Min(190,area.width/tabs.Count);
                for(int i=0;i<tabs.Count;i++)
                    if(RogueUI.Button(new Rect(area.x+i*cell,area.y,cell-3,32),tabs[i],selected:legacyPage==tabs[i]))
                    { legacyPage=tabs[i]; legacyScroll=Vector2.zero; legacyQuery=""; }
                var body=new Rect(area.x,area.y+40,area.width,area.height-40);
                string title,quote;
                switch (legacyPage)
                {
                    case "Vault": title="Interstellar Inheritance"; quote="You escaped a world. Now carry a piece of it with you."; break;
                    case "Imperial": title="Imperial Legacy"; quote="Even across lifetimes, the Empire remembers your service."; break;
                    case "Implants": title="Transcendence"; quote="The boundaries of your mortal form are now suggestions."; break;
                    default: title="Beyond Humanity"; quote="Something followed you through the darkness. It recognizes you now."; break;
                }
                RogueUI.Label(new Rect(body.x,body.y,body.width,24),title+"    /    "+quote,RogueUI.Cyan);
                var content=new Rect(body.x,body.y+30,body.width,body.height-30);
                switch (legacyPage)
                {
                    case "Vault": VaultLegacy(content); break;
                    case "Imperial": Imperial(content); break;
                    case "Implants": Transcend(content); break;
                    case "Contracts": Contracts(content); break;
                }
            }

            private void Rows(Rect area,int count,float height,Action<int,Rect> draw)
            {
                var full=new Rect(0,0,area.width-18,Math.Max(area.height,count*height));
                Widgets.BeginScrollView(area,ref legacyScroll,full);
                int first=Math.Max(0,(int)(legacyScroll.y/height));
                for(int i=first;i<Math.Min(count,first+area.height/height+2);i++)
                {
                    var row=new Rect(0,i*height,full.width,height-4);
                    Widgets.DrawBoxSolid(row,i%2==0?RogueUI.Panel:RogueUI.Surface);
                    draw(i,row);
                }
                Widgets.EndScrollView();
            }
            private static Rect Below(Rect a,float y) => new Rect(a.x,a.y+y,a.width,a.height-y);
            private void VaultLegacy(Rect r)
            {
                RogueUI.Label(new Rect(0,r.y,r.width-220,36),"Sub Space Vault    "+run.Stored.Count+" / "+run.VaultSlots+" slots",Color.white);
                if(RogueUI.Button(new Rect(r.width-210,r.y,210,36),"Add slot · 500 MP",run.MP>=500))
                    run.ConfirmVaultSlot(WindowLayer.Super);
                RogueUI.Label(new Rect(0,r.y+42,r.width,40),"Store or withdraw items while alive in Rim Rogue → Vault. Only the stacks below travel with you.",RogueUI.Muted);
                if(run.Stored.Count==0) RogueUI.Label(Below(r,88),"The vault is empty.",RogueUI.Muted,GameFont.Small,TextAnchor.UpperLeft);
                Rows(Below(r,88),run.Stored.Count,46,(i,row)=>{
                    Widgets.ThingIcon(new Rect(6,row.y+4,34,34),run.Stored[i]);
                    RogueUI.Label(new Rect(48,row.y,row.width-58,row.height),run.Stored[i].LabelCap,Color.white);
                });
            }

            private void Imperial(Rect r)
            {
                int level=run.LinkLevel;
                RogueUI.Label(new Rect(0,r.y,r.width-375,36),"Permanent psylink  ·  Level "+level,RogueUI.Gold);
                if(RogueUI.Button(new Rect(r.width-365,r.y,205,36),"Add level · 1,000 MP",level<run.LevelLimit && run.MP>=LinkCost))
                    Confirm(LinkCost,()=>run.SetLink(true));
                if(RogueUI.Button(new Rect(r.width-154,r.y,154,36),"Refund level",run.CanLowerLink,
                    hint:"Refund any psycasts that depend on this level first.")) run.SetLink(false);
                RogueUI.Label(new Rect(0,r.y+39,r.width,36),Expanded?"Select your powers in Vanilla Psycasts Expanded.":"Each selected psycast requires its permanent psylink level. Titles and honor reset.",RogueUI.Muted);
                if(Expanded) return;
                if(castCatalog==null) castCatalog=DefDatabase<AbilityDef>.AllDefs.Where(a=>a.IsPsycast && a.level>0 && a.level<=run.LevelLimit)
                    .OrderBy(a=>a.level).ThenBy(a=>a.label).ToList();
                Rows(Below(r,80),castCatalog.Count,45,(i,row)=>{
                    var a=castCatalog[i];
                    int cost=CastCost*a.level;
                    bool owned=run.wallet.upgrades.ContainsKey("cast/"+a.defName);
                    LegacyRow(row,"Level "+a.level+"  ·  "+a.LabelCap,a.description,cost,owned,
                        a.level>level?"Requires level "+a.level:null,()=>run.SetCast(a));
                });
            }

            private void LegacyRow(Rect row,string name,string tip,int price,bool owned,string blocked,Action action)
            {
                RogueUI.Label(new Rect(row.x+10,row.y,row.width-316,row.height),name.Truncate(row.width-316),Color.white);
                if(!string.IsNullOrEmpty(tip)) TooltipHandler.TipRegion(row.LeftPart(.55f),tip);
                RogueUI.Label(new Rect(row.xMax-296,row.y,114,row.height),price.ToString("N0")+" MP",RogueUI.Gold);
                string label=owned?"Refund":blocked ?? (price>run.MP?"Need "+(price-run.MP)+" MP":"Reserve");
                if(RogueUI.Button(new Rect(row.xMax-174,row.y+3,168,34),label,owned || (blocked==null && price<=run.MP),owned))
                    Confirm(owned?-price:price,action);
            }

            private void Transcend(Rect r)
            {
                string term=Widgets.TextField(new Rect(0,r.y,245,32),legacyQuery);
                if(term=="") RogueUI.Label(new Rect(8,r.y,228,32),"Search implants or body parts…",RogueUI.Muted);
                if(term!=legacyQuery) { legacyQuery=term; legacyScroll=Vector2.zero; }
                RogueUI.Label(new Rect(258,r.y,r.width-258,34),"3× normal RP cost in MP  ·  Installed at each rebirth",RogueUI.Muted);
                var items=run.Implants.Where(i=>(i.item.label+" "+i.part.Label).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0).ToList();
                if(items.Count==0) RogueUI.Label(new Rect(0,r.y+50,r.width,30),"No compatible implants found.",RogueUI.Muted);
                Rows(Below(r,44),items.Count,45,(i,row)=>{
                    var entry=items[i];
                    bool owned=run.wallet.upgrades.TryGetValue(entry.key,out int reserved);
                    Widgets.ThingIcon(new Rect(5,row.y+4,33,33),entry.item);
                    row.xMin+=38;
                    LegacyRow(row,entry.item.LabelCap+"  ·  "+entry.part.LabelCap,entry.item.description,owned?reserved:entry.cost,
                        owned,!owned && run.Conflicting(entry)?"Conflicting part":null,()=>run.SetImplant(entry));
                });
            }

            private void Contracts(Rect r)
            {
                RogueUI.Label(new Rect(0,r.y,r.width,50),"Survive the full term in one life to gain MP. Early death restarts the timer. The penalty stays until you return the MP and remove the contract.",RogueUI.Gold);
                Rows(Below(r,56),Contract.All.Length,78,(i,row)=>{
                    var c=Contract.All[i];
                    bool signed=run.Signed(c),paid=run.Vested(c);
                    RogueUI.Label(new Rect(12,row.y+3,row.width-220,24),c.name+"  ·  "+c.days+" days  ·  +"+c.credit+" MP",RogueUI.Cyan);
                    RogueUI.Label(new Rect(12,row.y+25,row.width-220,22),c.effect,Color.white);
                    RogueUI.Label(new Rect(12,row.y+47,row.width-220,22),paid?"Fulfilled  ·  MP active":signed?"Signed  ·  Starts next life":"Available",RogueUI.Muted);
                    TooltipHandler.TipRegion(row.LeftPart(.65f),c.Def.description);
                    string label=!signed?"Sign contract":!paid?"Cancel contract":run.MP<c.credit?"Need "+(c.credit-run.MP)+" MP":"Return "+c.credit+" MP";
                    if(RogueUI.Button(new Rect(row.xMax-195,row.y+17,188,38),label,!paid || run.MP>=c.credit,signed))
                        Confirm(paid?c.credit:0,()=>run.ToggleContract(c));
                });
            }
        }
    }
}
