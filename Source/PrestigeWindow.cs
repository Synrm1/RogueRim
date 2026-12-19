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
                RogueUI.Label(new Rect(0,0,split,32),"This cycle  ·  "+run.CycleProgress,RogueUI.Amber);
                float y=38;
                foreach(var goal in StoryGoal.All.Where(g=>g.Enabled))
                {
                    bool won=run.WonThisCycle(goal);
                    var row=new Rect(0,y,split-10,36);
                    Widgets.DrawBoxSolid(row,won?RogueUI.Surface:RogueUI.Panel);
                    RogueUI.Insignia(new Rect(6,y+7,22,22),goal.name,won);
                    RogueUI.Label(new Rect(34,y,row.width-130,36),goal.name,Color.white);
                    RogueUI.Label(new Rect(row.xMax-96,y,86,36),won?"Complete":"Needed",
                        won?RogueUI.Amber:RogueUI.Muted,GameFont.Small,TextAnchor.MiddleRight);
                    TooltipHandler.TipRegion(row,goal.name=="Royal ascent" && ModEndings.HasDeserters ? "Either Empire or Deserters completes Royal Ascent." : goal.objective);
                    y+=40;
                }

                float x=split+10, width=view.width-x;
                Rect Line(float top,float height)=>new Rect(x,top,width,height);
                RogueUI.Label(Line(0,32),"Prestige "+run.PrestigeCount+"  ·  "+run.PrestigeBonus+" MP earnings",RogueUI.Amber);
                Widgets.DrawBoxSolid(Line(38,102),RogueUI.Panel);
                long after=run.wallet.prestigeMP+run.PrestigeCredit;
                string recovery="Daily RP recovery   "+RecoveryPercent(run.wallet.prestigeMP)+" → "+RecoveryPercent(after);
                RogueUI.Label(Line(40,24).ContractedBy(10,0),run.wallet.mp.ToString("N0")+" after refunds  −  500 kept  =  "+run.Sacrifice.ToString("N0")+" Max Points sacrificed",Color.white);
                RogueUI.Label(Line(65,24).ContractedBy(10,0),Percent(run.PrestigeCredit)+" MP earnings this cycle   ·   "+Percent(after)+" total after prestige",RogueUI.Amber);
                RogueUI.Label(Line(90,24).ContractedBy(10,0),recovery,RogueUI.Amber);
                var grant=Line(115,24).ContractedBy(10,0);
                RogueUI.Label(grant,"+"+MiracleReward(run.MiracleGrant)+"   ·   New maximum  "+(run.MaximumMiraclePoints+run.MiracleGrant).ToString("N0"),RogueUI.Grace);
                TooltipHandler.TipRegion(grant,"Earn 1 Miracle Point per prestige and 1 more for every full 10,000 Max Points sacrificed this time.");
                RogueUI.Label(Line(144,48),"Every full 100 MP sacrificed adds 0.1% to permanent MP earnings and 0.01 percentage points to daily RP recovery.",RogueUI.Muted);
                RogueUI.Label(Line(194,54),"MP purchases and contracts reset. Story rewards, vault contents, Shard purchases and the protagonist’s own progress stay with you.",RogueUI.Muted);
                RogueUI.Label(new Rect(0,253,view.width-230,50),"Complete each required ending again after every prestige.",RogueUI.Muted);
                if(RogueUI.Button(new Rect(view.width-217,256,217,42),run.CanPrestige?"Prestige…":"Prestige locked",run.CanPrestige,run.CanPrestige,accent:RogueUI.Amber))
                {
                    string prompt="Prestige and sacrifice "+run.Sacrifice.ToString("N0")+" Max Points?\n\n"+
                        "Permanent MP bonus   "+run.PrestigeBonus+" → "+Percent(after)+"\n"+recovery+
                        "\nMaximum Miracle Points   "+run.MaximumMiraclePoints+" → "+(run.MaximumMiraclePoints+run.MiracleGrant)+
                        "\nNext life before reservations   500 RP / 500 MP\n\n"+
                        "This refunds all MP upgrades, including drawback traits. Contracts, scenario and biome selections reset. "+
                        "You keep story milestones, vault contents and Shard purchases.\n\n"+
                        "You must complete every required ending again to prestige. This cannot be undone.";
                    var dialog=Dialog_MessageBox.CreateConfirmation(prompt,()=>{
                        run.Prestige();
                        options=null;
                        legacyScroll=Vector2.zero;
                    },true);
                    dialog.layer=WindowLayer.Super;
                    Find.WindowStack.Add(dialog);
                }
                TooltipHandler.TipRegion(new Rect(0,0,split-10,34),run.CycleSummary());
                Widgets.EndScrollView();
            }
        }
    }
}
