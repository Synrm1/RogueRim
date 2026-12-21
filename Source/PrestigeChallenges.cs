using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed class Challenge
    {
        internal readonly string id,name,description;
        internal readonly int bonus;
        private Challenge(string id,string name,int bonus,string description)
        { this.id=id; this.name=name; this.bonus=bonus; this.description=description; }

        internal static readonly Challenge[] All={
            new Challenge("skills","Mortal Beginnings",25,"Start at zero base skill levels. Keep passions. Your best skill levels return after this life."),
            new Challenge("sealed","Sealed Vault",10,"You cannot store, repair or withdraw items. Everything inside stays safe."),
            new Challenge("forsaken","Forsaken",15,"You cannot use miracles. Miracle Points refill as usual in the next life."),
            new Challenge("genes","Genetic Purity",15,"Suspend purchased endogenes and disable xenogene purchases. MP stays reserved."),
            new Challenge("road","The Long Road",25,"Start with full RP. Recover half your normal daily RP, including prestige bonuses."),
            new Challenge("mortal","A True Mortal",30,"Suspend inherited psylinks, psycasts, Anomaly powers, beneficial Anomaly traits and Void touched.")
        };
        internal bool Available => id=="genes" ? ModsConfig.BiotechActive :
            id!="mortal" || ModsConfig.RoyaltyActive || ModsConfig.AnomalyActive;
    }

    public sealed partial class RogueRun
    {
        private const int ChallengeCap=50, ChallengeDelay=30*Day;
        private HashSet<string> challenges=new HashSet<string>();
        private int challengeRate, challengeRemainder, challengeBank;
        private bool challengeMature;
        private LifeMemory protectedMemory;
        internal bool ChallengeActive(string id) => challenges.Contains(id);

        private void SaveChallenges()
        {
            Scribe_Collections.Look(ref challenges,"activeChallenges",LookMode.Value);
            Scribe_Values.Look(ref challengeRate,"challengeRate");
            Scribe_Values.Look(ref challengeRemainder,"challengeHundredths");
            Scribe_Values.Look(ref challengeBank,"pendingChallengeMP");
            Scribe_Values.Look(ref challengeMature,"challengeMature");
            Scribe_Deep.Look(ref protectedMemory,"suppressedInheritance");
            if(Scribe.mode==LoadSaveMode.PostLoadInit)challenges??=new HashSet<string>();
        }

        private int SelectedRate => Challenge.All.Where(c=>c.Available && wallet.nextChallenges.Contains(c.id)).Sum(c=>c.bonus);
        private void StartChallenges(LifeMemory inherited)
        {
            if(PrestigeFeaturesUnlocked)
                foreach(var c in Challenge.All)
                    if(c.Available && wallet.nextChallenges.Contains(c.id)) challenges.Add(c.id);
            challengeRate=Math.Min(ChallengeCap,Challenge.All.Where(c=>ChallengeActive(c.id)).Sum(c=>c.bonus));
            wallet.nextChallenges.Clear();
            if(ChallengeActive("skills") || ChallengeActive("mortal")) protectedMemory=inherited;
        }

        private bool ChallengeDue => challengeRate>0 && started>=0 && Now-started>=ChallengeDelay;
        internal string PendingChallengeWarning => challengeRate>0 && !challengeMature && !ChallengeDue ?
            "\n\nLeaving before day 30 forfeits the Prestige Challenge bonus. Earned base MP stays with you." : "";
        internal string ChallengeProgress => challengeRate==0 ? null :
            "Prestige Challenges  ·  +"+challengeRate+"% permanent MP  ·  "+
            (challengeMature ? "Active for this life" : challengeBank+" pending  ·  "+Math.Max(0,(ChallengeDelay-(Now-started))/(float)Day).ToString("0.0")+" days to payout");
        internal string ChallengeTooltip => string.Join("\n",Challenge.All.Where(c=>ChallengeActive(c.id)).Select(c=>c.name+"  ·  "+c.description))+
            "\n\nThe extra permanent MP unlocks after 30 days. Restrictions last for this life.";
        internal int PreviewWithChallenges(int gain) => challengeMature || ChallengeDue ?
            gain+(int)(((long)gain*challengeRate+challengeRemainder)/100) : gain;

        // Contracts mature in the next life, after its 30-day challenge gate.
        private int NextContractReward(int amount)
        {
            int gain=Scaled(amount,wallet.mpFraction,out _);
            int rate=PrestigeFeaturesUnlocked ? Math.Min(ChallengeCap,SelectedRate) : 0;
            return gain+(int)((long)gain*rate/100);
        }

        // Every normal payout passes through here once, after wealth and prestige.
        // Delay only the bonus. Maintain fractional credit for small rewards.
        private int CreditMP(int gain)
        {
            if(challengeRate>0)
            {
                MatureChallenges();
                long hundredths=(long)gain*challengeRate+challengeRemainder;
                challengeRemainder=(int)(hundredths%100);
                int extra=(int)(hundredths/100);
                if(challengeMature) gain+=extra;
                else challengeBank+=extra;
            }
            wallet.mp+=gain;
            earnedMP+=gain;
            return gain;
        }

        private void MatureChallenges()
        {
            if(challengeMature || !ChallengeDue)return;
            challengeMature=true;
            int payout=challengeBank;
            challengeBank=0;
            wallet.mp+=payout;
            earnedMP+=payout;
            Messages.Message("Prestige Challenges  ·  Day 30  ·  +"+payout+" permanent MP. Future rewards include the "+challengeRate+"% bonus.",
                MessageTypeDefOf.PositiveEvent,false);
        }

        private sealed partial class BoundaryWindow
        {
            private void ChallengePanel(Rect area)
            {
                int selected=run.SelectedRate;
                string bonus="Next life   +"+Math.Min(selected,ChallengeCap)+"% permanent MP   ·   Maximum +50%";
                RogueUI.Label(new Rect(area.x,area.y,area.width,26),bonus,RogueUI.Gold);
                RogueUI.Label(new Rect(area.x,area.y+27,area.width,48),
                    "Survive 30 days to receive the bonus on all earnings since arrival. Later rewards include it immediately. Restrictions last until the life ends.",RogueUI.Muted);
                var choices=Challenge.All.Where(c=>c.Available).ToArray();
                Rows(Below(area,79),choices.Length,84,(i,row)=>{
                    var c=choices[i];
                    bool on=run.wallet.nextChallenges.Contains(c.id);
                    bool can=on || selected<ChallengeCap;
                    int extra=Math.Min(c.bonus,Math.Max(0,ChallengeCap-selected));
                    RogueUI.Label(new Rect(12,row.y+4,row.width-168,24),c.name+"  ·  +"+c.bonus+"% permanent MP",RogueUI.Cyan);
                    RogueUI.Label(new Rect(12,row.y+28,row.width-168,48),c.description,Color.white);
                    if(RogueUI.Button(new Rect(row.xMax-142,row.y+20,130,38),on?"Remove":can?"Add +"+extra+"%":"At cap",
                        can,on,"Optional for the next life only. Combined bonuses stop at 50%."))
                    {
                        if(on)run.wallet.nextChallenges.Remove(c.id);
                        else run.wallet.nextChallenges.Add(c.id);
                    }
                });
            }
        }
    }
}
