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
        private int availabilityTick=-1, previousActive=-1;
        private double previousScale=-1;
        private float previewThreat;
        private Map previewMap;
        private RogueRun availabilityRun;
        private static readonly Color[] tierColors={
            new Color32(184,206,209,255),new Color32(121,226,173,255),new Color32(125,190,255,255),
            new Color32(184,159,255,255),new Color32(249,196,99,255),new Color32(255,145,210,255)
        };
        private void DrawTrials(Rect area)
        {
            var active=owner.ActiveTrials.ToList();
            var choices=owner.TrialOffers.ToList();
            double scale=owner.TrialScale;
            if(previousScale!=scale || previewMap!=Find.CurrentMap || availabilityRun!=owner || previousActive!=active.Count || availabilityTick!=Find.TickManager.TicksGame/60)
            {
                previousScale=scale;
                previewMap=Find.CurrentMap;
                previewThreat=choices.Any(t=>t.Raid) ? owner.TrialThreat() : 0;
                availabilityRun=owner;
                availabilityTick=Find.TickManager.TicksGame/60;
                previousActive=active.Count;
                trialBlocks.Clear();
            }

            var slots=new Rect(0,area.y,area.width*.5f,34);
            RogueUI.Label(slots,"Quest slots   "+active.Count+" / "+owner.QuestSlots,RogueUI.Cyan);
            TooltipHandler.TipRegion(slots,RogueRun.StartingQuestSlots+" starting slots  ·  +"+(owner.QuestSlots-RogueRun.StartingQuestSlots)+" from endings\n"+
                "Up to "+owner.TrialOfferLimit+" offers per refresh. Each extra slot adds one offer.\n"+
                "Each required story ending adds one permanent quest slot on its first win. Royal Ascent branches share a slot.");
            string when=owner.TrialDays+" day"+(owner.TrialDays==1?"":"s");
            RogueUI.Label(new Rect(slots.xMax,area.y,area.width-slots.width,34),"Refresh in "+when,RogueUI.Muted,GameFont.Small,TextAnchor.MiddleRight);

            var body=new Rect(0,area.y+38,area.width,area.height-38);
            float height=body.width<740 ? 166 : 132;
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
            SectionRows("AVAILABLE   ·   Colony wealth   +"+TrialWealth.Bonus(scale)+"% permanent MP",choices);
            if(choices.Count==0)
                RogueUI.Label(new Rect(10,y,view.width-20,44),"No offers left. New trials arrive every 5 days. Active trials continue.",RogueUI.Muted);
            Widgets.EndScrollView();
        }

        private void DrawTrialCard(Rect card,Trial t)
        {
            var state=owner.Running(t.id);
            bool active=state!=null;
            double scale=state?.scale ?? previousScale;
            var tier=t.TierAt(scale);
            var tint=tierColors[(int)tier];
            RogueUI.TrialFrame(card,tint,(int)tier);
            float width=card.width-194;
            var title=new Rect(15,card.y+4,width,25);
            RogueUI.Label(title,t.title+"   ·   "+t.group+"   /   "+tier,tint);
            int target=owner.TrialTarget(t);
            int points=!active && t.Raid && previewThreat>0 ? t.FirstRaidPoints(previewThreat,scale) : 0;
            int days=state?.duration ?? t.Days(scale);
            string objective=t.Objective(target,days,state?.minQuality ?? t.MinimumQuality(scale),
                state?.moodPercent ?? t.MoodPercent(scale));
            RogueUI.Label(new Rect(15,card.y+29,width,card.height-86),objective,Color.white);
            string extra=active ? owner.RemainingObjectives(state) : null;
            string detail;
            if(active)
            {
                int left=owner.TrialTime(state);
                float elapsed=1f-left/(float)(days*GenDate.TicksPerDay);
                float fraction=target>0 ? state.progress/target : elapsed;
                detail=owner.TrialProgress(state)+"  ·  "+RogueRun.TrialClock(left)+" left";
                var bar=new Rect(15,card.yMax-7,width,3);
                Widgets.DrawBoxSolid(bar,RogueUI.Surface);
                bar.width*=Mathf.Clamp01(fraction);
                Widgets.DrawBoxSolid(bar,tint);
            }
            else
            {
                detail=(t.survival?"Survive ":"Time limit   ")+days+" days";
                if(t.id=="breach")detail+="   ·   Immediate containment breach";
                else if(t.Raid)detail+="   ·   "+(t.id=="horsemen" ? "Day 9 raid" : t.Simultaneous ? "Simultaneous raids" : "Immediate raid")+
                    (points>0 && !t.Simultaneous ? "   ·   "+points+" points" : "");
            }
            string block=null;
            if(!active && !trialBlocks.TryGetValue(t,out block))trialBlocks[t]=block=owner.TrialBlock(t);
            if(block!=null)extra=block;
            else if(t.Raid && extra==null && t.target>1 && (active || points>0))
                extra=(t.Simultaneous ? "Army points  ·  " : "Wave points  ·  ")+string.Join(" / ",Enumerable.Range(0,t.target).Select(i=>
                    RogueRun.WavePoints(state?.raidPoints ?? points,i).ToString("N0")))+"  ·  Hover for schedule";
            if(extra!=null)RogueUI.Label(new Rect(15,card.yMax-57,width,23),extra.Truncate(width),block!=null ? RogueUI.Gold : RogueUI.Muted);
            RogueUI.Label(new Rect(15,card.yMax-34,width,24),detail.Truncate(width),RogueUI.Cyan);
            string impact=tier+"   ·   "+Trial.Impact(tier);
            string tip=impact+"\n\n"+objective+"\n"+detail+(extra!=null ? "\n"+extra : "");
            if(t.Raid && (active || points>0))tip+="\n"+RogueRun.WavePlan(t,state?.raidPoints ?? points);
            TooltipHandler.TipRegion(new Rect(10,card.y,width,card.height),tip);
            int mp=owner.TrialReward(t);
            var payout=new Rect(card.xMax-168,active ? card.y+6 : card.center.y-37,156,28);
            RogueUI.Label(payout,"+"+mp+" permanent MP",RogueUI.Gold,GameFont.Small,TextAnchor.MiddleCenter);
            int qualityBonus=state?.qualityBonus ?? t.QualityBonus(scale);
            string wealth=tier+"   ·   "+t.RatedMP(scale,qualityBonus).ToString("0.##")+" base permanent MP"+
                "\nColony wealth   +"+TrialWealth.Bonus(scale)+"% permanent MP";
            if(qualityBonus>0) wealth+="\nBase includes the larger of the tier minimum and the +"+qualityBonus+"% quality adjustment.";
            TooltipHandler.TipRegion(payout,wealth+"\nThe reward includes any prestige bonus.\n"+
                "Difficulty and permanent MP follow the storyteller’s wealth curve.\n"+
                "Accepting locks your terms. The wealth bonus reaches +150% at most.");
            if(active && RogueUI.Button(new Rect(payout.x,payout.yMax+3,156,34),state.pinned ? "Unpin from map" : "Pin to map",selected:state.pinned))
                state.pinned=!state.pinned;
            if(RogueUI.Button(new Rect(payout.x,active ? payout.yMax+42 : card.center.y-4,156,36),active?"Abandon trial":
                block==null ? "Accept trial" : block.Truncate(148),block==null,!active && block==null,block))
            {
                var run=owner;
                string text=active ? "Abandon "+t.title+"? You will lose your progress on this trial and receive no reward." :
                    t.title+"   ·   "+days+" days\n"+impact+"\n\n"+objective+"\n\n"+wealth+"\nReward   +"+mp+" permanent MP. "+
                    "Lowering the threat scale fails this trial. Unfinished trials expire at reincarnation.";
                if(!active && t.Raid)
                {
                    text+="\n\n"+RogueRun.WavePlan(t,points)+"\nAbandoning the trial leaves attackers on the map. Dismissing them with Divine Intervention forfeits this reward.";
                    if(ModsConfig.OdysseyActive)text+="\nLeaving by gravship during an attack forfeits this trial. Future waves follow you between attacks.";
                }
                if(!active && t.id=="breach") text+="\n\nAll eligible captives will be released immediately. Abandoning the trial does not put them back.";
                if(!active && t.id=="pandora") text+="\n\nThe first event triggers immediately. Further events arrive on days 3, 6, 9 and 12.";
                if(!active && t.Calamity && ModsConfig.OdysseyActive)
                    text+="\n\nThis calamity follows your gravship until the trial ends.";
                var offerMap=Find.CurrentMap;
                var confirm=Dialog_MessageBox.CreateConfirmation(text,()=>{
                    if(active) run.AbandonTrial(t);
                    else if(offerMap!=Find.CurrentMap || run.TrialScale!=scale || run.TrialReward(t)!=mp)
                        Messages.Message("Trial terms changed. Review the new offer before accepting.",MessageTypeDefOf.RejectInput,false);
                    else run.AcceptTrial(t,points);
                    trialScroll=Vector2.zero;
                });
                confirm.forcePause=true;
                Find.WindowStack.Add(confirm);
            }
        }
    }
}
