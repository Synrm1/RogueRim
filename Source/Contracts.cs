using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed class Contract
    {
        internal readonly string id, name, effect;
        internal const int Days = 60;
        internal readonly int reward;
        internal HediffDef Def => DefDatabase<HediffDef>.GetNamed("RimRogue_"+id);
        private Contract(string id,string name,string effect,int reward)
        { this.id=id; this.name=name; this.effect=effect; this.reward=reward; }
        internal static readonly Contract[] All = {
            new Contract("Hollow","Hollow Hunger","Hunger rises 30% faster.",30),
            new Contract("Vigil","The Long Vigil","Rest falls 40% faster.",50),
            new Contract("Echo","Echo of Agony","Pain increases by 20 percentage points.",80),
            new Contract("Ink","Fading Ink","Learn skills 30% more slowly.",40),
            new Contract("Chill","Grave Chill","Gain immunity 25% more slowly.",60),
            new Contract("Shadow","Leaden Shadow","Move 15% more slowly.",70),
            new Contract("Will","Fractured Will","Mental break threshold rises by 10 percentage points.",70),
            new Contract("Hands","Borrowed Hands","Global work speed falls by 25%.",100)
        };
    }

    public sealed partial class RogueRun
    {
        internal bool Signed(Contract c) => wallet.contracts.Contains(c.id);
        internal string ContractProgress(Contract c)
        {
            int left=Math.Max(0,Contract.Days*GenDate.TicksPerDay-(Now-started));
            return Math.Ceiling(left/(double)GenDate.TicksPerDay)+" days left  ·  +"+PreviewMP(c.reward)+" permanent MP";
        }
        private void ToggleContract(Contract c)
        {
            if (!Between || !VoidShop || !ModsConfig.AnomalyActive || !Contract.All.Contains(c)) return;
            if (!wallet.contracts.Remove(c.id)) wallet.contracts.Add(c.id);
        }
        private HashSet<Pawn> contractMembers=new HashSet<Pawn>();

        private void ApplyContracts(IEnumerable<Pawn> members)
        {
            var current=new HashSet<Pawn>(members.Where(p=>p!=null && !p.Dead));
            // Stop penalizing former colonists. A companion traveling in a caravan
            // or transporter is still included in the colony roster.
            foreach(var previous in contractMembers)
            {
                if(!current.Contains(previous)) LiftContracts(previous);
            }
            contractMembers=current;
            foreach(var c in Contract.All)
            {
                if(!Signed(c)) continue;
                var def=c.Def;
                foreach(var pawn in current)
                    if(!pawn.health.hediffSet.HasHediff(def)) pawn.health.AddHediff(def);
            }
        }

        private void LiftContracts(Pawn pawn)
        {
            if(pawn==null || pawn.Destroyed || pawn.health==null) return;
            foreach(var effect in pawn.health.hediffSet.hediffs.Where(IsContractEffect).ToList())
                pawn.health.RemoveHediff(effect);
        }

        private bool IsContractEffect(Hediff effect) => Contract.All.Any(c=>Signed(c) && c.Def==effect.def);

        private void CheckContracts()
        {
            if (!ModsConfig.AnomalyActive || wallet==null || !VoidShop || wallet.contracts.Count==0 ||
                hero==null || memory!=null || started<0) return;
            var members=Colonists();
            if(!members.Contains(hero)) members.Add(hero);
            if(Now-started<Contract.Days*GenDate.TicksPerDay)
            {
                if(!hero.Dead) ApplyContracts(members);
                return;
            }

            // All signed contracts began at arrival. Settle once for the whole colony,
            // including pawns off-map and any who left since the last roster check.
            contractMembers.UnionWith(members);
            foreach(var pawn in contractMembers) LiftContracts(pawn);
            contractMembers.Clear();
            var completed=Contract.All.Where(Signed).ToList();
            wallet.contracts.Clear();
            if(completed.Count==0) return;
            int paid=EarnMP(completed.Sum(c=>c.reward));
            string label=completed.Count==1 ? completed[0].name : completed.Count+" Corruption Contracts";
            Messages.Message(label+" completed  ·  +"+paid+" permanent MP. Colony penalties lifted.",MessageTypeDefOf.PositiveEvent,false);
        }
    }
}
