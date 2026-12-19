using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed class PrestigeCycle : IExposable
    {
        internal int lives, recruits, losses, peak, best=-1;
        internal long ticks, earned;
        internal string colony;
        internal Dictionary<string,int> endings=new Dictionary<string,int>();
        internal void Ending(string name)
        {
            endings.TryGetValue(name,out int wins);
            endings[name]=wins+1;
        }
        public void ExposeData()
        {
            Scribe_Values.Look(ref lives,"lives");
            Scribe_Values.Look(ref ticks,"ticks");
            Scribe_Values.Look(ref earned,"earned");
            Scribe_Values.Look(ref recruits,"recruited");
            Scribe_Values.Look(ref losses,"lost");
            Scribe_Values.Look(ref peak,"population");
            Scribe_Values.Look(ref best,"best",-1);
            Scribe_Values.Look(ref colony,"colony");
            Scribe_Collections.Look(ref endings,"storyWins",LookMode.Value,LookMode.Value);
            if(Scribe.mode==LoadSaveMode.PostLoadInit)endings??=new Dictionary<string,int>();
        }
    }

    public sealed partial class Wallet
    {
        internal PrestigeCycle cycle=new PrestigeCycle();
        internal HashSet<string> nextChallenges=new HashSet<string>();
        private void SaveCycles()
        {
            Scribe_Deep.Look(ref cycle,"prestigeCycleStats");
            Scribe_Collections.Look(ref nextChallenges,"nextChallenges",LookMode.Value);
            if(Scribe.mode!=LoadSaveMode.PostLoadInit)return;
            cycle??=new PrestigeCycle();
            nextChallenges??=new HashSet<string>();
        }
    }

    public sealed partial class RogueRun
    {
        private void RecordCycleLife()
        {
            var c=wallet.cycle;
            c.lives++;
            c.earned+=earnedMP;
            c.ticks+=Math.Max(0,Now-started);
            c.recruits+=RecruitsThisLife;
            c.losses+=LossesThisLife;
            c.peak=Math.Max(c.peak,PeakPopulation);
            if(earnedMP>c.best)
            {
                c.best=earnedMP;
                c.colony="Life "+life+"  ·  "+game.World.info.name;
            }
        }

        private string CycleSummary()
        {
            var c=wallet.cycle;
            string story=string.Join("  ·  ",c.endings.OrderByDescending(e=>e.Value).Select(e=>e.Key+" × "+e.Value));
            return "This cycle   ·   "+c.lives+" "+(c.lives==1?"life":"lives")+"   ·   "+(c.ticks/(double)GenDate.TicksPerYear).ToString("0.##")+" years"+
                "\n"+c.earned.ToString("N0")+" permanent MP earned   ·   Peak population "+c.peak+
                "\nCompanions recruited  "+c.recruits+"   ·   Companions lost  "+c.losses+
                (c.colony==null?"":"\nHighest earnings   ·   "+c.colony+"   ·   "+c.best.ToString("N0")+" permanent MP")+
                (story==""?"":"\n\nStory endings\n"+story);
        }
    }

    internal sealed class ApotheosisWindow : Window
    {
        private readonly string title, gains, summary;
        private Vector2 scroll;
        public override Vector2 InitialSize => new Vector2(Math.Min(636,UI.screenWidth-36),Math.Min(506,UI.screenHeight-32));
        internal ApotheosisWindow(string title,string gains,string summary)
        {
            this.title=title;
            this.gains=gains;
            this.summary=summary;
            layer=WindowLayer.Super;
            forcePause=true;
            absorbInputAroundWindow=true;
        }
        public override void DoWindowContents(Rect r)
        {
            RogueUI.Backdrop(r,RogueUI.Sky.Prestige);
            var banner=new Rect(0,0,r.width,80);
            RogueUI.Banner(banner,RogueUI.Sky.Prestige);
            Widgets.DrawBoxSolid(banner.ContractedBy(1),new Color32(8,10,17,149));
            RogueUI.Label(new Rect(0,9,r.width,38),title,RogueUI.Amber,GameFont.Medium,TextAnchor.MiddleCenter);
            RogueUI.Label(new Rect(0,49,r.width,28),"The universe forgets. You do not.",RogueUI.Muted,GameFont.Small,TextAnchor.MiddleCenter);
            RogueUI.Label(new Rect(0,84,r.width,42),gains,RogueUI.Grace,GameFont.Small,TextAnchor.MiddleCenter);
            var box=new Rect(0,132,r.width,r.height-183);
            Widgets.DrawBoxSolid(box,RogueUI.Panel);
            var area=box.ContractedBy(12);
            var inner=new Rect(0,0,area.width-18,Math.Max(area.height,Text.CalcHeight(summary,area.width-18)+6));
            Widgets.BeginScrollView(area,ref scroll,inner);
            RogueUI.Label(inner,summary,Color.white,GameFont.Small,TextAnchor.UpperLeft);
            Widgets.EndScrollView();
            if(RogueUI.Button(new Rect(r.center.x-112,r.height-41,224,40),"Continue",selected:true,accent:RogueUI.Amber))Close();
        }
    }
}
