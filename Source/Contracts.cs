using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed class Contract
    {
        internal readonly string id, name, effect;
        internal const int Days = 60;
        internal readonly int credit;
        internal string Key => "contract/"+id;
        internal HediffDef Def => DefDatabase<HediffDef>.GetNamed("RimRogue_"+id);
        private Contract(string id,string name,string effect,int credit)
        { this.id=id; this.name=name; this.effect=effect; this.credit=credit; }
        internal static readonly Contract[] All = {
            new Contract("Hollow","Hollow Hunger","Hunger rises 30% faster.",150),
            new Contract("Vigil","The Long Vigil","Rest falls 40% faster.",250),
            new Contract("Echo","Echo of Agony","Pain increases by 20 percentage points.",400),
            new Contract("Ink","Fading Ink","Learn skills 30% more slowly.",200),
            new Contract("Chill","Grave Chill","Gain immunity 25% more slowly.",250),
            new Contract("Shadow","Leaden Shadow","Move 15% more slowly.",300),
            new Contract("Will","Fractured Will","Mental break threshold rises by 10 percentage points.",350),
            new Contract("Hands","Borrowed Hands","Global work speed falls by 25%.",400)
        };
    }

    public sealed partial class RogueRun
    {
        internal bool Signed(Contract c) => wallet.contracts.Contains(c.id);
        internal bool Vested(Contract c) => wallet.upgrades.ContainsKey(c.Key);
        internal string ContractProgress(Contract c)
        {
            if (Vested(c)) return "+"+c.credit+" MP active";
            int left=Math.Max(0,Contract.Days*GenDate.TicksPerDay-(Now-started));
            return Math.Ceiling(left/(double)GenDate.TicksPerDay)+" days remaining";
        }
        private void ToggleContract(Contract c)
        {
            if (!Between || !VoidShop || !ModsConfig.AnomalyActive || !Contract.All.Contains(c)) return;
            if (Signed(c))
            {
                if (Vested(c) && MP<c.credit) return;
                wallet.upgrades.Remove(c.Key);
                wallet.contracts.Remove(c.id);
                wallet.rp=Math.Min(MP,RP);
            }
            else wallet.contracts.Add(c.id);
        }
        private static void ApplyContract(Pawn pawn,Contract c)
        {
            if (!pawn.health.hediffSet.HasHediff(c.Def)) pawn.health.AddHediff(c.Def);
        }
        private void CheckContracts()
        {
            if (!ModsConfig.AnomalyActive || !VoidShop || wallet.contracts.Count==0 ||
                hero==null || hero.Dead || memory!=null || started<0) return;
            foreach(var c in Contract.All)
            {
                if(!Signed(c)) continue;
                ApplyContract(hero,c);
                if(Vested(c) || Now-started<Contract.Days*GenDate.TicksPerDay) continue;
                wallet.upgrades[c.Key]=-c.credit;
                Messages.Message(c.name+" fulfilled. +"+c.credit+" MP while the contract remains active.",MessageTypeDefOf.PositiveEvent,false);
            }
        }
    }
}
