using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueTab
    {
        private Vector2 miracleScroll;
        private void DrawMiracles(Rect area)
        {
            float half=(area.width-8)/2;
            void Balance(float x,string label,int value,Color tint)
            {
                var box=new Rect(x,0,half,48);
                Widgets.DrawBoxSolid(box,RogueUI.Panel);
                Widgets.DrawBoxSolid(new Rect(x,0,3,48),tint);
                RogueUI.Icon(new Rect(x+10,10,28,28),RogueUI.Glyph.Grace,tint);
                RogueUI.Label(new Rect(x+44,0,half-120,48),label,RogueUI.Muted);
                RogueUI.Label(new Rect(x+half-74,0,62,48),value.ToString("N0"),tint,GameFont.Medium,TextAnchor.MiddleRight);
                TooltipHandler.TipRegion(box,"Earn 1 Miracle Point per prestige and 1 more for every full 10,000 Max Points sacrificed. Miracle Points refill with each new life.");
            }
            Balance(0,"Available Miracle Points",owner.MiraclePoints,RogueUI.Grace);
            Balance(half+8,"Maximum Miracle Points",owner.MaximumMiraclePoints,RogueUI.Grace);

            var areaList=new Rect(0,58,area.width,area.height-58);
            float step=area.width<720 ? 91 : 68;
            float contentHeight=step*Enum.GetValues(typeof(Miracle)).Cast<Miracle>().Count(m=>RogueRun.MissingExpansion(m)==null);
            bool scroll=areaList.height<contentHeight;
            var view=new Rect(0,0,area.width-(scroll?18:0),Math.Max(areaList.height,contentHeight));
            Widgets.BeginScrollView(areaList,ref miracleScroll,view);
            int index=0;
            void Row(Miracle power,string name,string detail)
            {
                if(RogueRun.MissingExpansion(power)!=null)return;
                var row=new Rect(0,index*step,view.width,step-4);
                Widgets.DrawBoxSolid(row,index++%2==0 ? RogueUI.Panel : RogueUI.Surface);
                int cost=RogueRun.MiracleCost(power);
                string price=cost==1 ? "1 Miracle Point" : cost+" Miracle Points";
                string block=owner.MiracleBlock(power);
                RogueUI.Label(new Rect(12,row.y+4,row.width-180,25),name,RogueUI.Grace);
                RogueUI.Label(new Rect(12,row.y+30,row.width-180,row.height-30),detail,RogueUI.Muted,GameFont.Small,TextAnchor.UpperLeft);
                var button=new Rect(row.xMax-158,row.center.y-19,148,38);
                string label=block=="Insufficient points" ? price : block??price;
                string hint=price+"\n"+detail+(block==null ? "" : "\n"+block);
                if(RogueUI.Button(button,label,block==null,block==null,hint,RogueUI.Grace))
                {
                    var run=owner;
                    var map=Find.CurrentMap;
                    var prompt="Spend "+price+" on "+name+"?\n\n"+detail;
                    if(run.MiracleTrialWarning(power,map) is string warning)prompt+="\n\n"+warning;
                    var dialog=Dialog_MessageBox.CreateConfirmation(prompt,()=>{
                        if(run.InvokeMiracle(power,map))
                            Messages.Message(name+"  ·  "+price+" spent.",MessageTypeDefOf.PositiveEvent,false);
                    },true,name);
                    dialog.forcePause=true;
                    Find.WindowStack.Add(dialog);
                }
            }
            Row(Miracle.DivineIntervention,"Divine Intervention","Dismiss active raiders on this map immediately.");
            Row(Miracle.SecondChance,"Second Chance","Resurrect the protagonist at their next death in this life.");
            Row(Miracle.PerfectRestoration,"Perfect Restoration","Heal all colonists and regrow missing body parts. Installed parts stay in place.");
            Row(Miracle.EternalYouth,"Eternal Youth","Return adult colonists older than 21 to biological age 21.");
            Row(Miracle.RewriteReality,"Rewrite Reality","End negative conditions affecting this map. Active sources can cause them again.");
            Row(Miracle.CollectiveEnlightenment,"Collective Enlightenment","All colonists except the protagonist gain 2 levels in each enabled skill, up to 20.");
            Row(Miracle.Awakening,"Awakening","Every companion on this map gains 1 psylink level, up to their cap. The protagonist is excluded.");
            Row(Miracle.Genesis,"Genesis","Turn all exposed natural soil on this map into rich soil.");
            Row(Miracle.BountifulHarvest,"Bountiful Harvest","Fully grow all planted crops on this map.");
            Row(Miracle.DivineInspiration,"Divine Inspiration","Give each eligible colonist a random inspiration suited to their skills.");
            Row(Miracle.GoldenAge,"Golden Age","All colonists gain +50% global work speed and +20 mood for 15 days.");
            Row(Miracle.AbsoluteLoyalty,"Absolute Loyalty","Recruit all eligible prisoners across the colony.");
            Row(Miracle.Paradise,"Paradise","Keep the outdoor temperature on this map at 21°C for 60 days.");
            Row(Miracle.UniversalPeace,"Universal Peace","Restore relations to at least neutral with every faction open to peace.");
            Row(Miracle.MachineAscension,"Machine Ascension","Repair, recharge and resurrect colony mechs on this map. Dead mechs need a corpse.");
            Row(Miracle.DivineRevelation,"Divine Revelation","Convert every colonist to the protagonist’s ideology.");
            Row(Miracle.CelestialVoyage,"Celestial Voyage","Refuel the gravship on this map and reset its launch cooldown.");
            Widgets.EndScrollView();
        }
    }
}
