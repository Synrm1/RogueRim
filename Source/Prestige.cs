using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace RimRogue
{
    public sealed partial class Wallet
    {
        internal int prestiges;
        internal int miraclePoints, maximumMiraclePoints;
        internal long prestigeMP;
        internal int rpFraction, mpFraction;
        // A win counts only if it happened after the previous prestige. Lifetime
        // counts still drive milestones, even for temporarily disabled expansions.
        internal Dictionary<string,int> prestigeBaseline=new Dictionary<string,int>();
        private void SavePrestige()
        {
            Scribe_Values.Look(ref prestiges,"prestigeCount");
            Scribe_Values.Look(ref miraclePoints,"miraclePoints");
            Scribe_Values.Look(ref maximumMiraclePoints,"maximumMiraclePoints");
            Scribe_Values.Look(ref prestigeMP,"prestigeMP");
            Scribe_Values.Look(ref rpFraction,"prestigeRPFraction");
            Scribe_Values.Look(ref mpFraction,"prestigeMPFraction");
            Scribe_Collections.Look(ref prestigeBaseline,"prestigeBaseline",LookMode.Value,LookMode.Value);
            if(Scribe.mode==LoadSaveMode.PostLoadInit && prestigeBaseline==null)
                prestigeBaseline=new Dictionary<string,int>();
        }
    }

    public sealed partial class RogueRun
    {
        internal bool WonThisCycle(StoryGoal goal) =>
            goal.Wins(wallet)>(wallet.prestigeBaseline.TryGetValue(goal.name,out int wins) ? wins : 0);
        internal bool CycleComplete => StoryGoal.All.Where(s=>s.Enabled).All(WonThisCycle);
        internal string CycleProgress
        {
            get
            {
                int required=StoryGoal.All.Count(s=>s.Enabled);
                int wins=StoryGoal.All.Count(s=>s.Enabled && WonThisCycle(s));
                return wins+" / "+required+" endings";
            }
        }
        internal static string Percent(long mp) => "+"+(mp/1000m).ToString("0.#")+"%";
        internal string PrestigeBonus => Percent(wallet.prestigeMP);
        internal int PrestigeCount => wallet.prestiges;
        internal int MiraclePoints => wallet.miraclePoints;
        internal int MaximumMiraclePoints => wallet.maximumMiraclePoints;

        // Both reservations and drawback credits affect available MP but leave wallet.mp intact.
        private int Sacrifice => Math.Max(0,wallet.mp-500);
        private int MiracleGrant => 1+Sacrifice/10000;
        private static string MiracleReward(int count) => count.ToString("N0")+(count==1 ? " Miracle Point" : " Miracle Points");
        private int PrestigeCredit => Sacrifice/100*100;
        private bool CanPrestige => Between && CycleComplete && wallet.mp>=500;
        private void Prestige()
        {
            if(!CanPrestige)return;
            int amount=Sacrifice;
            int credit=PrestigeCredit;
            int miracles=MiracleGrant;
            wallet.prestigeBaseline=StoryGoal.All.ToDictionary(s=>s.name,s=>s.Wins(wallet));
            wallet.prestiges++;
            wallet.prestigeMP+=credit;
            wallet.maximumMiraclePoints+=miracles;
            wallet.miraclePoints+=miracles;

            // Life memory already excludes purchased traits, genes and passions.
            // Shard purchases and lifetime story rewards are stored separately.
            wallet.purchased.Clear();
            wallet.passions.Clear();
            wallet.upgrades.Clear();
            wallet.contracts.Clear();
            wallet.deposit=0;
            wallet.scenario=wallet.biome=null;
            wallet.mp=500;
            wallet.rp=Math.Min(wallet.rp,500);
            wallet.history.Add("Prestige "+PrestigeCount+"  ·  "+amount.ToString("N0")+" Max Points sacrificed  ·  +"+MiracleReward(miracles)+"\n"+
                Percent(credit)+" earned  ·  "+PrestigeBonus+" total RP and MP bonus");
        }

        // Carry sub-point earnings so even small recurring rewards benefit from prestige.
        // A preview reads the same fractions but never advances them.
        private int Scaled(int amount,int fraction,out int remainder)
        {
            long extra=(long)amount*wallet.prestigeMP+fraction;
            remainder=(int)(extra%100000);
            return (int)Math.Min(int.MaxValue,amount+extra/100000);
        }
        internal int PreviewRP(int amount) => Scaled(amount,wallet.rpFraction,out _);
        internal int PreviewMP(int amount) => Scaled(amount,wallet.mpFraction,out _);
        private int EarnMP(int amount)
        {
            int gain=Scaled(amount,wallet.mpFraction,out wallet.mpFraction);
            wallet.mp+=gain;
            earnedMP+=gain;
            return gain;
        }

        internal string MajorLabel(MajorReward reward) =>
            "+"+PreviewRP(reward.RP)+" RP  ·  +"+PreviewMP(reward.MP)+" permanent MP";
        internal string MajorHint(MajorReward reward) => reward.Hint+
            (wallet.prestigeMP==0 ? "" : "\nPrestige adds "+PrestigeBonus+" to both base rewards. Fractional points carry forward.");
    }
}
