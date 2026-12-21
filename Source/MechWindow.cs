using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimRogue
{
    internal static partial class RogueUI
    {
        internal static readonly Color Nano = new Color32(110,239,204,255);
        private static readonly Texture2D nanoSymbol=ContentFinder<Texture2D>.Get("RimRogue/NanoMachine");
        internal static void NanoIcon(Rect r)
        {
            if(!Painting)return;
            Glow(r.ExpandedBy(5),Alpha(Nano,.2f));
            GUI.DrawTexture(r,nanoSymbol);
        }

        internal static string NanoPrice(int amount) => amount+" NanoMachine Point"+(amount==1?"":"s");

        internal static void MechLabel(Rect r,StarterMech model)
        {
            var icon=new Rect(r.x+7,r.center.y-18,36,36);
            Frame(icon,Nano,.22f,8);
            Widgets.ThingIcon(icon.ContractedBy(2),model.race);
            var settings=RogueMod.Settings;
            string source=model.race.modContentPack?.Name;
            string detail=model.tier+"  ·  "+model.bandwidth+" bandwidth  ·  "+source;
            float width=r.width-60;
            Label(new Rect(r.x+52,r.y+2,width,24),model.Name.Truncate(width),Color.white);
            Label(new Rect(r.x+52,r.y+25,width,21),detail.Truncate(width),Muted,GameFont.Tiny);
            int level=settings.MechLevel(model.tier);
            string math=model.bandwidth==0 && level==0 ? "Minimum price   " :
                model.bandwidth+" bandwidth × "+settings.MechRate("bandwidth",1)+" + "+
                level+" research × "+settings.MechRate("level",1)+" = ";
            string tip=model.Name+"  ·  "+source+"\n"+model.research+"\n"+math+NanoPrice(settings.FormulaPrice(model))+
                (settings.HasOverride(model)?"\nCustom price   "+NanoPrice(model.Price):"");
            TooltipHandler.TipRegion(r,tip+"\n\n"+model.race.description);
        }
    }

    public sealed partial class RogueRun
    {
        private sealed partial class BoundaryWindow
        {
            private string mechSearch="";
            private List<StarterMech> mechCatalog,mechResults;
            private List<string> unavailableModels;
            private void Mechanitor(Rect r)
            {
                var orders=run.wallet.startingMechs;
                var ink=RogueUI.Nano;
                int remaining=run.NanoAvailable;
                mechCatalog??=StarterMech.Catalog();
                var summary=new Rect(r.x,r.y,r.width,53);
                Widgets.DrawBoxSolid(summary,RogueUI.Panel);
                RogueUI.Frame(summary,ink,.44f,14);
                RogueUI.NanoIcon(new Rect(r.x+9,r.y+7,39,39));
                float split=r.x+r.width*.55f;
                RogueUI.Label(new Rect(r.x+57,r.y+3,split-r.x-58,24),
                    "NanoMachine Points   "+remaining+" / "+run.NanoTotal,ink);
                int used=mechCatalog.Sum(m=>m.bandwidth*orders.Count(o=>o.model==m.Id));
                RogueUI.Label(new Rect(r.x+57,r.y+27,split-r.x-58,21),
                    "Squad bandwidth  "+used+"   ·   Permanent bandwidth  +"+run.BandwidthBonus,RogueUI.Muted,GameFont.Tiny);
                TooltipHandler.TipRegion(summary.LeftPart(.54f),
                    "Each Mechhive victory grants 1 permanent NanoMachine Point and +1 bandwidth. The Void Universe finale counts once. Your squad and points survive prestige.");
                var toggle=new Rect(split,r.y+6,r.xMax-split-13,41);
                Widgets.CheckboxLabeled(toggle,"Start each life with a mechlink",ref run.wallet.startWithMechlink);
                TooltipHandler.TipRegion(toggle,"Deploy the selected squad each life. Turning this off pauses deployment without removing your choices. The permanent bandwidth bonus also applies to a mechlink gained during play.");
                var search=new Rect(r.x,r.y+60,Math.Min(310,r.width*.4f),30);
                string next=Widgets.TextField(search,mechSearch);
                if(next=="")RogueUI.Label(search.ContractedBy(5,0),"Search mechs, tiers or mods…",RogueUI.Muted);
                RogueUI.Label(new Rect(search.xMax+10,search.y,r.xMax-search.xMax-10,30),
                    run.wallet.startWithMechlink ? "Add starting mechs with +. Remove one to refund its original cost." :
                    "Enable the starting mechlink to select and deploy your squad.",
                    run.wallet.startWithMechlink ? RogueUI.Muted : RogueUI.Gold,GameFont.Tiny);

                if(mechResults==null || next!=mechSearch)
                {
                    if(next!=mechSearch) legacyScroll=Vector2.zero;
                    mechSearch=next;
                    string term=next.Trim();
                    mechResults=mechCatalog.Where(m=>m.Matches(term)).ToList();
                    unavailableModels=orders.Select(o=>o.model).Distinct().Where(id=>
                        !mechCatalog.Any(m=>m.Id==id) && id.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0).ToList();
                }
                var list=Below(r,97);
                int total=unavailableModels.Count+mechResults.Count;
                if(total==0)RogueUI.Label(list,"No matching mechanoids.",RogueUI.Muted,GameFont.Small,TextAnchor.UpperLeft);
                bool refresh=false;
                Rows(list,total,54,(i,row)=>{
                    var model=i<unavailableModels.Count ? null : mechResults[i-unavailableModels.Count];
                    string id=model?.Id ?? unavailableModels[i];
                    int count=orders.Count(order=>order.model==id);
                    int refund=orders.LastOrDefault(order=>order.model==id)?.paid ?? 0;
                    float controls=row.xMax-162;
                    float priceWidth=Math.Min(190,row.width*.26f);
                    var info=new Rect(row.x,row.y,controls-priceWidth,row.height);
                    if(model!=null)RogueUI.MechLabel(info,model);
                    else RogueUI.Label(info.ContractedBy(8),("Unavailable   ·   "+id).Truncate(info.width-16),RogueUI.Gold);
                    if(count>0)RogueUI.Frame(row,ink,.38f,12);
                    int cost=model?.Price??0;
                    float y=row.y+8;
                    string price=cost==1?"1 point":cost+" points";
                    if(model!=null)
                    {
                        RogueUI.NanoIcon(new Rect(info.xMax+5,row.center.y-11,22,22));
                        RogueUI.Label(new Rect(info.xMax+34,row.y,priceWidth-35,row.height),price,ink);
                    }
                    if(RogueUI.Button(new Rect(controls,y,39,34),"−",count>0,hint:count>0 ?
                        "Remove one and recover "+RogueUI.NanoPrice(refund)+".":null,accent:ink))
                    {
                        run.RemoveStartingMech(id);
                        if(model==null && count==1)refresh=true;
                    }
                    RogueUI.Label(new Rect(controls+39,y,75,34),"× "+count,count>0?ink:RogueUI.Muted,GameFont.Small,TextAnchor.MiddleCenter);
                    string block=model==null ? "This mech is unavailable. Remove it to recover the points." :
                        !run.wallet.startWithMechlink ? "Enable the starting mechlink first." :
                        cost>remaining ? "Short "+RogueUI.NanoPrice(cost-remaining)+"." : null;
                    if(RogueUI.Button(new Rect(controls+114,y,39,34),"+",block==null,hint:block??
                        "Add one "+model?.Name+" to your starting squad.",accent:ink))
                        run.AddStartingMech(model);
                });
                if(refresh)mechResults=null;
            }
        }
    }
}
