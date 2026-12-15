using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    internal class Start
    {
        internal ScenarioDef def;
        internal int price, people;
        internal string info;
        static T Read<T>(ScenPart p,string field) => (T)AccessTools.Field(p.GetType(),field).GetValue(p);
        internal static List<Start> Available()
        {
            var result=new List<Start>();
            foreach(var d in DefDatabase<ScenarioDef>.AllDefs)
            {
                if (d.scenario==null || d.defName=="RimRogue" || d.defName=="Tutorial" || Filters.Blocked(d)) continue;
                try
                {
                    var parts=d.scenario.AllParts.ToList();
                    var setup=parts.OfType<ScenPart_ConfigPage_ConfigureStartingPawnsBase>().FirstOrDefault();
                    if (setup==null) continue;
                    int pawns=(int)AccessTools.Property(setup.GetType(),"TotalPawnCount").GetValue(setup);
                    if (pawns<1) continue;
                    double wealth=0;
                    foreach(var p in parts)
                    {
                        if (p is ScenPart_ThingCount && (p is ScenPart_StartingThing_Defined || p is ScenPart_ScatterThings))
                        {
                            var thing=Read<ThingDef>(p,"thingDef");
                            if (thing==null) continue;
                            var material=Read<ThingDef>(p,"stuff") ?? (thing.MadeFromStuff ? GenStuff.DefaultStuffFor(thing) : null);
                            wealth+=Math.Max(0,Read<int>(p,"count"))*StatDefOf.MarketValue.Worker.GetValue(StatRequest.For(thing,material,QualityCategory.Normal),true);
                        }
                        if (p is ScenPart_StartingAnimal) wealth+=(Read<PawnKindDef>(p,"animalKind")?.race.BaseMarketValue ?? 0)*Math.Max(0,Read<int>(p,"count"));
                        if (p is ScenPart_StartingMech) wealth+=Read<PawnKindDef>(p,"mechKind")?.race.BaseMarketValue ?? 0;
                    }
                    int cost=(int)Math.Min(int.MaxValue,Math.Ceiling(Math.Max(0,wealth)/10));
                    result.Add(new Start{def=d,people=pawns,price=cost,info=pawns+" starting colonist"+(pawns==1?"":"s")+
                        "  ·  "+wealth.ToString("N1")+" silver ÷ 10  ·  "+cost+" MP\n\n"+d.scenario.GetFullInformationText()});
                }
                catch(Exception e) { Log.Warning("[Rim Rogue] Cannot preview "+d.defName+" — "+e.Message); }
            }
            return result.OrderBy(s=>s.price).ToList();
        }
    }

    public sealed partial class RogueRun
    {
        internal void Choose(Start choice)
        {
            if (memory==null || changingWorld || (choice!=null && (Filters.Blocked(choice.def) || choice.price>MP+wallet.deposit))) return;
            wallet.scenario=choice?.def.defName;
            wallet.deposit=choice?.price ?? 0;
            wallet.rp=Math.Min(wallet.rp,MP);
        }
        private sealed partial class BoundaryWindow
        {
            private List<Start> starts;
            private Start preview;
            private Vector2 details;
            private string page="Passions", query="";
            private List<Option> options, endogenes;
            private ShopFilters filters;
            private void Confirm(int cost,Action action)
            {
                if (run.RP<=run.MP-cost) { action(); return; }
                var dialog=Dialog_MessageBox.CreateConfirmation("Your balance will fall from "+run.RP+" RP to "+(run.MP-cost)+" RP.",action);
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
            private void ConfirmTraitSlot()
            {
                if (run.MP < TraitSlotPrice) return;
                int cap = run.MP - TraitSlotPrice;
                string text = "Spend " + TraitSlotPrice + " MP to add one permanent trait slot for " + run.ProtagonistName + "?\n\n" +
                    "Trait slots    " + run.Slots + " → " + (run.Slots + 1) + "\n" +
                    "RP limit    " + run.MP + " → " + cap + "\n\n" +
                    "The slot carries across lives. This purchase cannot be refunded.";
                if (run.RP > cap)
                    text += "\n\nYou will lose " + (run.RP - cap) + " RP above the new limit.";
                var dialog = Dialog_MessageBox.CreateConfirmation(text, run.AddTraitSlot);
                dialog.layer = WindowLayer.Super;
                Find.WindowStack.Add(dialog);
            }
            private void Upgrades(Rect area)
            {
                if(page=="Anomaly" && !run.VoidShop) { RogueUI.Label(area,"Each Void Awakening earns 1 Shard. Spend Shards here between lives to unlock Anomaly traits and abilities.",RogueUI.Muted); return; }
                bool genes=page=="Endogenes";
                float available=area.width-(genes ? RogueUI.ArchogeneWidth+12 : 0);
                float searchWidth=genes ? Math.Max(130,available-255) : area.width*.4f;
                if(genes) RogueUI.ArchogeneHint(area.xMax,area.y,run);
                string term=Widgets.TextField(new Rect(0,area.y,searchWidth,30),query);
                if(term=="") RogueUI.Label(new Rect(8,area.y,searchWidth-8,30),"Search "+page.ToLower()+"…",RogueUI.Muted);
                if (page=="Traits")
                {
                    var add = new Rect(area.xMax-210,area.y,210,32);
                    var count = new Rect(searchWidth+12,area.y,add.x-searchWidth-16,32);
                    string used = run.PermanentTraits().Count(UsesSlot) + " / " + run.Slots + " slots";
                    RogueUI.Label(count,used + (count.width>=260 ? "  ·  Drawbacks grant MP" : ""),RogueUI.Cyan);
                    TooltipHandler.TipRegion(count,"Regular traits use one slot each. Anomaly traits use no slots. Drawbacks grant MP while selected.");
                    bool canBuy = run.MP >= TraitSlotPrice;
                    string hint = canBuy ? "Permanently add one slot. The trait itself is purchased separately." :
                        "Requires " + (TraitSlotPrice-run.MP) + " more MP.";
                    if (RogueUI.Button(add,"Add trait slot · "+TraitSlotPrice+" MP",canBuy,hint:hint)) ConfirmTraitSlot();
                }
                else
                {
                    var note=new Rect(searchWidth+12,area.y,available-searchWidth-12,30);
                    if(genes) RogueUI.Label(note,"200 MP / complexity + 500 / arc",RogueUI.Muted);
                    else
                    {
                        RogueUI.Label(note,run.Shards+" / "+run.wallet.awakenings+" Shards available  ·  Traits use no slots",RogueUI.Cyan);
                        TooltipHandler.TipRegion(note,"Every Void Awakening grants 1 Shard. Refund a selection to recover its original cost. Adjust prices in Rim Rogue settings.");
                    }
                }
                if(genes && endogenes==null)
                {
                    endogenes=run.Catalog(page).ToList();
                    filters=new ShopFilters(endogenes.Select(o=>o.def),true);
                }
                bool changed=genes && filters.Draw(new Rect(0,area.y+36,area.width,30),run.MP);
                if (genes) RogueUI.EfficiencyBar(new Rect(0,area.y+68,area.width,30),run,run.SetupEfficiency(run.PermanentGenes()));
                if(changed || options==null || term!=query)
                {
                    query=term; scroll=Vector2.zero;
                    var source=genes ? endogenes.Where(o=>filters.Matches(o.def,run.Paid(o) ? 0 : o.cost)) : run.Catalog(page);
                    options=source.Where(o=>o.name.IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0 ||
                        o.def.defName.IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0)
                        .OrderByDescending(run.Paid).ThenBy(o=>o.name).ToList();
                }
                float offset=genes?102:40;
                Rect view=new Rect(0,area.y+offset,area.width,area.height-offset);
                Rect full=new Rect(0,0,view.width-18,Math.Max(view.height,options.Count*45));
                Widgets.BeginScrollView(view,ref scroll,full);
                int first=Math.Max(0,(int)(scroll.y/45));
                for(int i=first;i<Math.Min(options.Count,first+view.height/45+2);i++)
                {
                    var o=options[i];
                    bool paid=run.Paid(o);
                    int delta=run.Delta(o);
                    string block=run.Block(o);
                    Rect row=new Rect(0,i*45,full.width,42);
                    Widgets.DrawBoxSolid(row,i%2==0?RogueUI.Panel:RogueUI.Surface);
                    if(o.def is GeneDef g) ShopFilters.GeneIcon(new Rect(6,row.y+4,34,34),g);
                    float x=o.def is GeneDef?48:10;
                    RogueUI.Label(new Rect(x,row.y,row.width-x-270,42),o.name.Truncate(row.width-x-270),Color.white);
                    TooltipHandler.TipRegion(row.LeftPart(.6f),o.info);
                    int reserved=paid ? -delta : o.cost;
                    string Unit(int n)=>run.UsesShards(o) ? (n==1 ? " Shard" : " Shards") : " MP";
                    RogueUI.Label(new Rect(row.xMax-259,row.y,102,42),(reserved<0?"+":"")+Math.Abs(reserved)+Unit(reserved),RogueUI.Gold);
                    int need=delta-run.Balance(o);
                    string label=block ?? (paid?(delta>0?"Return bonus":"Refund"):need>0?"Need "+need+Unit(need):"Select");
                    string hint=block=="At limit" || block=="Below -5" ? RogueUI.EfficiencyRule : o.info;
                    if(RogueUI.Button(new Rect(row.xMax-154,row.y+4,149,34),label,block==null && need<=0,paid,hint))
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
