using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueTab
    {
        private Vector2 trialScroll;
        private readonly System.Collections.Generic.Dictionary<Trial,string> trialBlocks=new System.Collections.Generic.Dictionary<Trial,string>();
        private int availabilityTick=-1;
        private RogueRun availabilityRun;
        private static readonly Color[] tierColors={
            new Color32(184,206,209,255),new Color32(121,226,173,255),new Color32(125,190,255,255),
            new Color32(249,196,99,255),new Color32(230,157,248,255)
        };
        private void DrawTrials(Rect area)
        {
            var active=owner.ActiveTrial;
            // The confirmation rechecks eligibility immediately, even while paused.
            if(availabilityRun!=owner || availabilityTick!=Find.TickManager.TicksGame/60)
            {
                availabilityRun=owner;
                availabilityTick=Find.TickManager.TicksGame/60;
                trialBlocks.Clear();
            }
            var choices=owner.TrialOffers.ToList();
            string when=owner.TrialDays+" day"+(owner.TrialDays==1?"":"s");
            string heading=active!=null ? "Trial in progress" : choices.Count>0 ? "Choose one   ·   Refresh in "+when :
                "Next trials in "+when;
            RogueUI.Label(new Rect(0,area.y,area.width-216,36),heading,RogueUI.Cyan);
            var streak=new Rect(area.width-216,area.y,212,36);
            RogueUI.Label(streak,"Streak "+owner.TrialStreak+"   ·   +"+owner.StreakBonus+"% RP",RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
            TooltipHandler.TipRegion(streak,"Consecutive wins increase the next payout by 5% each up to 20%, then 25% after ten wins. Failure, abandonment or death resets the streak.");
            var body=new Rect(0,area.y+42,area.width,area.height-42);
            if(active==null && choices.Count==0)
            {
                Widgets.DrawBoxSolid(body,RogueUI.Panel);
                RogueUI.Label(body.ContractedBy(20),"Survive 15 days to receive your first three trials. Choose one or wait for the next offer. Skipping a set keeps your streak.\n\nComplete a trial to earn RP and 10% of the RP received as permanent MP. Spending RP before completion can make room for the full reward.",RogueUI.Muted,GameFont.Small,TextAnchor.MiddleCenter);
                return;
            }
            bool stacked=active==null && body.width<780;
            int count=active==null ? choices.Count : 1;
            float height=Math.Max(298,body.height);
            var view=new Rect(0,0,body.width-18,stacked ? count*(height+8) : height);
            Widgets.BeginScrollView(body,ref trialScroll,view);
            float w=stacked ? view.width : (view.width-10*(count-1))/count;
            for(int i=0;i<count;i++)
                DrawTrialCard(new Rect(stacked?0:i*(w+10),stacked?i*(height+8):0,w,height),active??choices[i],active!=null);
            Widgets.EndScrollView();
        }

        private void DrawTrialCard(Rect card,Trial t,bool active)
        {
            var tint=tierColors[(int)t.tier];
            Widgets.DrawBoxSolid(card,RogueUI.Panel);
            Widgets.DrawBoxSolid(new Rect(card.x,card.y,card.width,4),tint);
            var r=card.ContractedBy(14);
            Rect Row(float y,float h)=>new Rect(r.x,r.y+y,r.width,h);
            RogueUI.Label(Row(1,22),t.tier.ToString().ToUpperInvariant()+"   /   "+t.group,tint);
            RogueUI.Label(Row(25,46),t.title,Color.white,r.width<320?GameFont.Small:GameFont.Medium);
            string term=active ? (owner.TrialTime/(float)GenDate.TicksPerDay).ToString("0.0")+" days left" :
                (t.survival?"Survive ":"Time limit   ")+t.days+" days";
            RogueUI.Label(Row(73,22),term,RogueUI.Cyan);
            int target=owner.TrialTarget(t);
            string objective=t.Objective(target);
            RogueUI.Label(Row(98,active?49:r.height-184),objective,RogueUI.Muted);
            if(active)
            {
                float elapsed=1f-owner.TrialTime/(float)(t.days*GenDate.TicksPerDay);
                float fraction=target>0 ? owner.TrialProgress/target : elapsed;
                string progress=target>0 ? owner.TrialProgress.ToString("0.#")+" / "+target.ToString("N0") :
                    (elapsed*100).ToString("0")+"% survived";
                RogueUI.Label(Row(146,24),progress,Color.white);
                var bar=Row(174,6);
                Widgets.DrawBoxSolid(bar,RogueUI.Surface);
                bar.width*=Mathf.Clamp01(fraction);
                Widgets.DrawBoxSolid(bar,tint);
            }
            int rp=owner.TrialReward(t),mp=Trial.Reward(rp,10);
            int room=Math.Max(0,owner.MP-owner.RP);
            var payout=Row(r.height-83,34);
            RogueUI.Label(payout,"+"+rp+" RP  ·  +"+mp+" permanent MP"+(room<rp?" *":""),RogueUI.Gold);
            TooltipHandler.TipRegion(payout,"Includes streak and prestige bonuses. MP is 10% of the RP actually received, rounded to the nearest whole point."+
                (room<rp?"\nAt your current cap you would receive "+room+" RP and "+Trial.Reward(room,10)+" permanent MP.":""));
            string block=null;
            if(!active && !trialBlocks.TryGetValue(t,out block))trialBlocks[t]=block=owner.TrialBlock(t);
            if(RogueUI.Button(Row(r.height-38,38),active?"Abandon trial":block??"Accept trial",block==null,!active && block==null))
            {
                var run=owner;
                string text=active ? "Abandon "+t.title+"? You will lose your streak and receive no reward." :
                    t.title+"   ·   "+t.days+" days\n\n"+objective+"\n\nUp to "+rp+" RP and "+mp+" permanent MP. MP is 10% of the RP received. "+
                    (room<rp?"You currently have room for "+room+" RP. ":"")+
                    "The trial starts immediately. Other offers expire. Lowering threat scale, abandoning the trial or dying resets your streak.";
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text,()=>{
                    if(active) run.AbandonTrial(t);
                    else run.AcceptTrial(t);
                    trialScroll=Vector2.zero;
                }));
            }
        }
    }
}
