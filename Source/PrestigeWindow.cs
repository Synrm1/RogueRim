using System;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private sealed partial class BoundaryWindow
        {
            private void PrestigePanel(Rect area)
            {
                var view=new Rect(0,0,area.width-18,Math.Max(area.height,310));
                Widgets.BeginScrollView(area,ref legacyScroll,view);
                float split=(float)Math.Floor(view.width*.35f);
                RogueUI.Label(new Rect(0,0,split,32),"This cycle  ·  "+run.CycleProgress,RogueUI.Cyan);
                float y=38;
                foreach(var goal in StoryGoal.All.Where(g=>g.Enabled))
                {
                    bool won=run.WonThisCycle(goal);
                    var row=new Rect(0,y,split-10,36);
                    Widgets.DrawBoxSolid(row,won?RogueUI.Surface:RogueUI.Panel);
                    RogueUI.Label(new Rect(9,y,row.width-100,36),goal.name,Color.white);
                    RogueUI.Label(new Rect(row.xMax-96,y,86,36),won?"Complete":"Needed",
                        won?RogueUI.Cyan:RogueUI.Muted,GameFont.Small,TextAnchor.MiddleRight);
                    TooltipHandler.TipRegion(row,goal.objective);
                    y+=40;
                }

                float x=split+10, width=view.width-x;
                Rect Line(float top,float height)=>new Rect(x,top,width,height);
                RogueUI.Label(Line(0,32),"Prestige "+run.PrestigeCount+"  ·  "+run.PrestigeBonus+" RP and MP earnings",RogueUI.Gold);
                Widgets.DrawBoxSolid(Line(38,82),RogueUI.Panel);
                RogueUI.Label(Line(40,38).ContractedBy(10,0),run.wallet.mp.ToString("N0")+" MP after refunds  −  500 kept  =  "+run.Sacrifice.ToString("N0")+" MP sacrificed",Color.white);
                RogueUI.Label(Line(78,38).ContractedBy(10,0),Percent(run.PrestigeCredit)+" this cycle   ·   "+Percent(run.wallet.prestigeMP+run.PrestigeCredit)+" total after prestige",RogueUI.Cyan);
                RogueUI.Label(Line(124,52),"Every full 100 MP adds 0.1% permanently. You keep "+Math.Min(run.RP,500)+" RP. Discarded RP gives no bonus.",RogueUI.Muted);
                RogueUI.Label(Line(178,66),"MP purchases and contracts reset. Story rewards, vault contents, Shard purchases and the protagonist’s own progress stay with you.",RogueUI.Muted);
                RogueUI.Label(new Rect(0,253,view.width-230,50),"Complete each enabled ending again after every prestige.",RogueUI.Muted);
                if(RogueUI.Button(new Rect(view.width-217,256,217,42),run.CanPrestige?"Prestige…":"Prestige locked",run.CanPrestige,run.CanPrestige))
                {
                    string prompt="Prestige and sacrifice "+run.Sacrifice.ToString("N0")+" MP?\n\n"+
                        "Permanent RP and MP bonus   "+run.PrestigeBonus+" → "+Percent(run.wallet.prestigeMP+run.PrestigeCredit)+
                        "\nRemaining balance   "+Math.Min(500,run.RP)+" RP / 500 MP\n\n"+
                        "This refunds all MP upgrades, including drawback traits. Contracts, scenario and biome selections reset. "+
                        "You keep story milestones, vault contents and Shard purchases.\n\n"+
                        "You must complete every enabled ending again to prestige. This cannot be undone.";
                    var dialog=Dialog_MessageBox.CreateConfirmation(prompt,()=>{
                        run.Prestige();
                        options=null;
                        legacyScroll=Vector2.zero;
                    },true);
                    dialog.layer=WindowLayer.Super;
                    Find.WindowStack.Add(dialog);
                }
                Widgets.EndScrollView();
            }
        }
    }
}
