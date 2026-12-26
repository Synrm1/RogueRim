using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal void Choose(Start choice)
        {
            if (memory==null || changingWorld || (choice!=null &&
                (!Start.Selectable(choice.def) || Filters.Blocked(choice.def) || choice.price>MP+wallet.deposit))) return;
            wallet.scenario=choice?.def.defName;
            wallet.deposit=choice?.price ?? 0;
            wallet.rp=Math.Min(wallet.rp,MP);
        }
        private sealed partial class BoundaryWindow
        {
            private List<Start> starts;
            private Start preview;
            private Vector2 details;
            private List<Option> options, endogenes;
            private ShopFilters filters;
            private void Confirm(int cost,Action action)
            {
                if (run.RP<=run.MP-cost) { action(); return; }
                var dialog=Dialog_MessageBox.CreateConfirmation("Your starting balance will fall from "+run.RP+" RP to "+(run.MP-cost)+" RP.",action);
                dialog.layer=WindowLayer.Super;
                Find.WindowStack.Add(dialog);
            }
            private void Scenarios(Rect area)
            {
                if(starts==null)
                {
                    starts=Start.Available();
                    preview=starts.FirstOrDefault(s=>s.def.defName==run.wallet.scenario) ?? starts.FirstOrDefault();
                }
                float split=area.width*.4f;
                Rect left=new Rect(0,area.y,split,area.height-44);
                Rect content=new Rect(0,0,left.width-18,Math.Max(left.height,starts.Count*44));
                Widgets.BeginScrollView(left,ref scroll,content);
                int i=0;
                foreach(var s in starts)
                {
                    if(RogueUI.Button(new Rect(0,44*i++,content.width,41),s.def.LabelCap+" · "+s.price+" MP",true,preview==s))
                    { preview=s; details=Vector2.zero; }
                }
                Widgets.EndScrollView();
                if(RogueUI.Button(new Rect(0,area.yMax-36,split-6,36),"Solo start · 0 MP",true,run.wallet.scenario==null)) run.Choose(null);
                if(preview==null) return;
                var right=new Rect(split+10,area.y,area.width-split-10,area.height-44);
                var text=new Rect(0,0,right.width-18,Math.Max(right.height,Text.CalcHeight(preview.info,right.width-18)+16));
                Widgets.BeginScrollView(right,ref details,text);
                Widgets.Label(text,preview.info);
                Widgets.EndScrollView();
                int delta=preview.price-run.wallet.deposit;
                bool selected=run.wallet.scenario==preview.def.defName;
                if(RogueUI.Button(new Rect(right.x,area.yMax-36,right.width,36),selected?"Selected · refunded at life’s end":"Reserve "+preview.price+" MP for this life",!selected && delta<=run.MP,selected))
                    Confirm(delta,()=>run.Choose(preview));
            }
            private void Upgrades(Rect area)
            {
                bool genes=page=="Endogenes";
                float available=area.width-(genes ? RogueUI.ArchogeneWidth+12+RogueUI.GeneListsWidth : 0);
                float searchWidth=genes ? Math.Max(130,available-255) : area.width*.4f;
                if(genes)
                {
                    RogueUI.ArchogeneHint(area.xMax,area.y,run);
                    RogueUI.GeneListsButton(available+6,area.y,run,true,()=>options=null);
                }
                string term=Widgets.TextField(new Rect(0,area.y,searchWidth,30),query);
                if(term=="") RogueUI.Label(new Rect(8,area.y,searchWidth-8,30),"Search "+page.ToLower()+"…",RogueUI.Muted);
                if (page=="Traits")
                {
                    var count=new Rect(searchWidth+12,area.y,area.width-searchWidth-12,32);
                    string used=run.PermanentTraits().Count(UsesSlot)+" / "+run.Slots+" slots";
                    RogueUI.Label(count,used+"  ·  +"+run.wallet.EndingSlots+" from endings",RogueUI.Cyan);
                    TooltipHandler.TipRegion(count,"Each required story ending adds one permanent slot on its first completion. Royal Ascent branches share one slot. Anomaly traits use no slots. Selected drawbacks grant temporary MP. Event traits last one life, grant no MP and use no permanent slots.");
                }
                else
                {
                    var note=new Rect(searchWidth+12,area.y,available-searchWidth-12,30);
                    if(genes) RogueUI.Label(note,"200 MP / complexity + 500 / arc".Truncate(note.width),RogueUI.Muted);
                    else
                    {
                        RogueUI.Icon(new Rect(note.x,note.y+4,22,22),RogueUI.Glyph.Shard,RogueUI.Shard);
                        note.xMin+=26;
                        RogueUI.Label(note,run.Shards+" / "+run.wallet.awakenings+" Shards available  ·  Traits use no slots",RogueUI.Shard);
                        TooltipHandler.TipRegion(note,"Every Void Awakening grants 1 Shard. Refund a selection to recover its original cost. Adjust prices in Rim Rogue settings.");
                    }
                }
                if(genes && endogenes==null)
                {
                    endogenes=run.Catalog(page).ToList();
                    filters=new ShopFilters(endogenes.Select(o=>o.def),true);
                }
                bool edited=false;
                bool changed=genes && filters.Draw(new Rect(0,area.y+36,area.width,30),run.MP,out edited);
                if (genes) RogueUI.EfficiencyBar(new Rect(0,area.y+68,area.width,30),run,run.SetupEfficiency(run.PermanentGenes()));
                if(changed || options==null || term!=query)
                {
                    if(edited || term!=query) scroll=Vector2.zero;
                    query=term;
                    var source=genes ? endogenes.Where(o=>filters.Matches(o.def,run.Paid(o) ? 0 : o.cost)) : run.Catalog(page);
                    options=source.Where(o=>o.name.IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0 ||
                        o.def.defName.IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0)
                        .OrderByDescending(run.Paid).ThenBy(o=>o.name).ToList();
                }
                float offset=genes?102:40;
                Rect view=new Rect(0,area.y+offset,area.width,area.height-offset);
                Rect full=new Rect(0,0,view.width-18,Math.Max(view.height,options.Count*45));
                scroll.y=Mathf.Clamp(scroll.y,0,full.height-view.height);
                Widgets.BeginScrollView(view,ref scroll,full);
                int first=Math.Max(0,(int)(scroll.y/45));
                for(int i=first;i<Math.Min(options.Count,first+view.height/45+2);i++)
                {
                    var o=options[i];
                    bool paid=run.Paid(o);
                    int delta=run.Delta(o);
                    string block=run.Block(o);
                    Rect row=new Rect(0,i*45,full.width,42);
                    if(genes) RogueUI.GeneRow(row,i);
                    else if(page=="Anomaly") RogueUI.VoidRow(row,i);
                    else Widgets.DrawBoxSolid(row,i%2==0?RogueUI.Panel:RogueUI.Surface);
                    if(o.def is GeneDef g)
                    {
                        ShopFilters.GeneIcon(new Rect(6,row.y+4,34,34),g);
                        TooltipHandler.TipRegion(new Rect(0,row.y,43,42),o.info);
                        RogueUI.GeneListToggle(row,run.endoDraft,g);
                    }
                    float x=o.def is GeneDef?84:10;
                    RogueUI.Label(new Rect(x,row.y,row.width-x-270,42),o.name.Truncate(row.width-x-270),Color.white);
                    TooltipHandler.TipRegion(genes ? new Rect(x,row.y,row.width-x-270,42) : row.LeftPart(.6f),o.info);
                    int reserved=paid ? -delta : o.cost;
                    string Unit(int n)=>run.UsesShards(o) ? (n==1 ? " Shard" : " Shards") : " MP";
                    string price=reserved<0 ? "+"+Math.Abs(reserved)+" MP\nTemporary" : reserved+Unit(reserved);
                    RogueUI.Label(new Rect(row.xMax-259,row.y,102,42),price,run.UsesShards(o) ? RogueUI.Shard : RogueUI.Gold);
                    int need=delta-run.Balance(o);
                    string label=block ?? (paid?(delta>0?"Return bonus":"Refund"):need>0?"Need "+need+Unit(need):"Select");
                    string hint=block=="At limit" || block=="Below -5" ? RogueUI.EfficiencyRule : o.info;
                    if(RogueUI.Button(new Rect(row.xMax-154,row.y+4,149,34),label,block==null && need<=0,paid,hint,run.UsesShards(o) ? RogueUI.Shard : RogueUI.Gold))
                    {
                        if(run.UsesShards(o)) run.Toggle(o);
                        else Confirm(delta,()=>run.Toggle(o));
                    }
                }
                if(options.Count==0) RogueUI.Label(new Rect(8,0,full.width-8,36),"No matching entries.",RogueUI.Muted);
                Widgets.EndScrollView();
            }
        }
    }
}
