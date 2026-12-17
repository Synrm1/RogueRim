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
        private int availabilityTick=-1, previousActive=-1, previousStep=-1;
        private RogueRun availabilityRun;
        private static readonly Color[] tierColors={
            new Color32(184,206,209,255),new Color32(121,226,173,255),new Color32(125,190,255,255),
            new Color32(249,196,99,255),new Color32(230,157,248,255)
        };
        private void DrawTrials(Rect area)
        {
            var active=owner.ActiveTrials.ToList();
            var choices=owner.TrialOffers.ToList();
            int step=owner.TrialStep;
            if(previousStep!=step || availabilityRun!=owner || previousActive!=active.Count || availabilityTick!=Find.TickManager.TicksGame/60)
            {
                previousStep=step;
                availabilityRun=owner;
                availabilityTick=Find.TickManager.TicksGame/60;
                previousActive=active.Count;
                trialBlocks.Clear();
            }

            var slots=new Rect(0,area.y,area.width*.34f,34);
            RogueUI.Label(slots,"Quest slots   "+active.Count+" / "+owner.QuestSlots,RogueUI.Cyan);
            TooltipHandler.TipRegion(slots,"3 starting slots  ·  +"+(owner.QuestSlots-3)+" from endings\nEach required story ending adds one permanent quest slot on its first win. Royal Ascent branches share a slot.");
            string when=owner.TrialDays+" day"+(owner.TrialDays==1?"":"s");
            RogueUI.Label(new Rect(slots.xMax,area.y,area.width*.32f,34),"Refresh in "+when,RogueUI.Muted,GameFont.Small,TextAnchor.MiddleCenter);
            var streak=new Rect(area.width*.66f,area.y,area.width*.34f,34);
            RogueUI.Label(streak,"Streak "+owner.TrialStreak+"   ·   +"+owner.StreakBonus+"% MP",RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
            TooltipHandler.TipRegion(streak,"Consecutive wins increase the next trial's permanent MP by 5% each up to 20%, then 25% after ten wins. The bonus locks in on acceptance. Failure, abandonment or death resets the streak.");

            var body=new Rect(0,area.y+38,area.width,area.height-38);
            float height=body.width<740 ? 124 : 99;
            float total=(active.Count+choices.Count)*height+(active.Count>0?30:0)+30+(choices.Count==0?48:0);
            var view=new Rect(0,0,body.width-18,Math.Max(body.height,total));
            Widgets.BeginScrollView(body,ref trialScroll,view);
            float y=0;
            void SectionRows(string label,System.Collections.Generic.List<Trial> rows)
            {
                RogueUI.Label(new Rect(0,y,view.width,26),label,RogueUI.Muted);
                y+=30;
                foreach(var trial in rows)
                {
                    DrawTrialCard(new Rect(0,y,view.width,height-6),trial);
                    y+=height;
                }
            }
            if(active.Count>0) SectionRows("IN PROGRESS",active);
            SectionRows("AVAILABLE   ·   Colony wealth   +"+(TrialWealth.Percent(step)-100)+"% permanent MP",choices);
            if(choices.Count==0)
                RogueUI.Label(new Rect(10,y,view.width-20,44),"No offers left. New trials arrive every 5 days. Active trials continue.",RogueUI.Muted);
            Widgets.EndScrollView();
        }

        private void DrawTrialCard(Rect card,Trial t)
        {
            var state=owner.Running(t.id);
            bool active=state!=null;
            var tint=tierColors[(int)t.tier];
            Widgets.DrawBoxSolid(card,RogueUI.Panel);
            Widgets.DrawBoxSolid(new Rect(0,card.y,4,card.height),tint);
            float width=card.width-194;
            var title=new Rect(15,card.y+4,width,25);
            RogueUI.Label(title,t.title+"   ·   "+t.group+"   /   "+t.tier,tint);
            int target=owner.TrialTarget(t);
            int step=state?.step ?? owner.TrialStep;
            int days=state?.duration ?? t.Days(step);
            string objective=t.Objective(target,days);
            RogueUI.Label(new Rect(15,card.y+29,width,card.height-63),objective,Color.white);
            string detail;
            if(active)
            {
                int left=owner.TrialTime(state);
                float elapsed=1f-left/(float)(days*GenDate.TicksPerDay);
                float fraction=target>0 ? state.progress/target : elapsed;
                string progress=target>0 ? state.progress.ToString("0.#")+" / "+target.ToString("N0") : (elapsed*100).ToString("0")+"% survived";
                detail=progress+"   ·   "+(left/(float)GenDate.TicksPerDay).ToString("0.0")+" days left";
                var bar=new Rect(15,card.yMax-7,width,3);
                Widgets.DrawBoxSolid(bar,RogueUI.Surface);
                bar.width*=Mathf.Clamp01(fraction);
                Widgets.DrawBoxSolid(bar,tint);
            }
            else
            {
                detail=(t.survival?"Survive ":"Time limit   ")+days+" days";
                if(t.Raid) detail+="   ·   Immediate raid"+(t.target==1 ? "   ·   "+t.FirstRaidPoints(0,step)+" points" : "   ·   "+TrialWealth.Wave(step)+"% threat");
            }
            RogueUI.Label(new Rect(15,card.yMax-34,width,24),detail,RogueUI.Cyan);
            TooltipHandler.TipRegion(new Rect(10,card.y,width,card.height),objective+"\n"+detail);
            int mp=owner.TrialReward(t);
            var payout=new Rect(card.xMax-168,card.center.y-37,156,28);
            RogueUI.Label(payout,"+"+mp+" permanent MP",RogueUI.Gold,GameFont.Small,TextAnchor.MiddleCenter);
            string wealth="Colony wealth   +"+(TrialWealth.Percent(step)-100)+"% permanent MP";
            TooltipHandler.TipRegion(payout,wealth+"\nIncludes streak and prestige bonuses.\n"+
                "Total home wealth sets difficulty and permanent MP. Both lock in at acceptance.\n"+
                "Each step from 50,000 to 1,600,000 silver adds 25% at each doubling.");
            string block=null;
            if(!active && !trialBlocks.TryGetValue(t,out block))trialBlocks[t]=block=owner.TrialBlock(t);
            if(RogueUI.Button(new Rect(payout.x,card.center.y-4,156,36),active?"Abandon trial":block??"Accept trial",block==null,!active && block==null))
            {
                var run=owner;
                string text=active ? "Abandon "+t.title+"? You will lose your streak and receive no reward." :
                    t.title+"   ·   "+days+" days\n\n"+objective+"\n\n"+wealth+"\nReward   +"+mp+" permanent MP. "+
                    "Lowering threat scale, abandoning the trial or dying resets your streak.";
                if(!active && t.Raid)
                {
                    int points=t.FirstRaidPoints(StorytellerUtility.DefaultThreatPointsNow(run.Hero.Map),step);
                    text+="\n\nA "+points+"-point raid starts immediately."+(t.target>1 ? " Each wave adds 20% of the initial points." : "")+
                        " Abandoning the trial will not remove attackers.";
                }
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text,()=>{
                    if(active) run.AbandonTrial(t);
                    else if(run.TrialStep!=step || run.TrialReward(t)!=mp)
                        Messages.Message("Trial terms changed. Review the new offer before accepting.",MessageTypeDefOf.RejectInput,false);
                    else run.AcceptTrial(t);
                    trialScroll=Vector2.zero;
                }));
            }
        }
    }
}
