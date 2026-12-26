using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal string BalanceTooltip()
        {
            int trait=wallet.upgrades.Where(k=>k.Value>0 && k.Key.StartsWith("t/")).Sum(k=>k.Value);
            int genes=wallet.upgrades.Where(k=>k.Value>0 && k.Key.StartsWith("g/")).Sum(k=>k.Value);
            int other=wallet.upgrades.Values.Where(v=>v>0).Sum()-trait-genes;
            int temporary=-wallet.upgrades.Values.Where(v=>v<0).Sum();
            int passions=wallet.passions.Count*LegacyPassionCost+wallet.purchased.Values.Sum(PassionPrice);
            string text="Permanent MP   "+wallet.mp.ToString("N0")+"\nTemporary drawback MP   +"+temporary.ToString("N0")+
                "\nReserved for traits   −"+trait.ToString("N0")+"\nReserved for passions   −"+passions.ToString("N0")+
                "\nReserved for genes   −"+genes.ToString("N0")+(other>0?"\nOther reservations   −"+other:"")+
                "\nScenario deposit   −"+wallet.deposit.ToString("N0")+"\nAvailable MP / RP limit   "+MP.ToString("N0");
            bool planning=memory!=null || openingPending;
            int cap=MP;
            if(!planning && Running("pricepower")!=null)return text+"\n\nThe Price of Power   ·   Daily RP recovery suspended";
            decimal daily=DailyRP(cap);
            text+="\n\nDaily recovery   "+daily.ToString("0.#####")+" RP  ("+RecoveryPercent(wallet.prestigeMP,LongRoad)+")";
            if(LongRoad) text+="\nThe Long Road   ·   Half recovery rate";
            if(planning)return text+"\nStarting RP   "+cap.ToString("N0");
            if(cap<=0)return text+"\nEarn permanent MP to unlock RP recovery.";
            if(RP>=cap)return text+"\nRP is full.";
            // A new recovery tick occurs on the next anniversary of the landing hour.
            int until=Day-Math.Max(0,Now-started)%Day;
            string WaitFor(int amount)
            {
                int days=(int)Math.Ceiling((amount-PartialRP)/daily);
                double left=days-1+until/(double)Day;
                return left<1 ? Math.Ceiling(left*24)+"h" : (Math.Ceiling(left*10)/10).ToString("0.#")+"d";
            }
            return text+"\nNext RP in "+WaitFor(1)+"   ·   Full in "+WaitFor(cap-RP);
        }
    }
}
