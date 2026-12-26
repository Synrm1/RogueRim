using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    // Keep the order (xenogene prices depend on it) and retain IDs from inactive mods.
    internal sealed class GeneList : IExposable
    {
        internal string name="";
        internal List<string> genes=new List<string>();
        public void ExposeData()
        {
            Scribe_Values.Look(ref name,"name","");
            Scribe_Collections.Look(ref genes,"genes",LookMode.Value);
            if(Scribe.mode==LoadSaveMode.PostLoadInit)
                genes=genes?.Where(id=>!string.IsNullOrEmpty(id)).Distinct().ToList() ?? new List<string>();
        }

        internal GeneList Copy() => new GeneList { name=name.Trim(), genes=genes.Distinct().ToList() };
    }

    internal sealed class GeneOrder
    {
        internal sealed class Line
        {
            internal string id, note;
            internal GeneDef gene;
            internal long price;
            internal bool owned;
        }

        internal readonly List<Line> lines=new List<Line>();
        internal readonly List<GeneDef> additions=new List<GeneDef>();
        internal int before, after, balance;
        internal long total;
        internal string error;
        internal bool Ready => error==null && additions.Count>0;
    }

    public sealed partial class RogueRun
    {
        internal List<GeneList> GeneLists => wallet.geneLists;
        internal readonly GeneList xenoDraft=new GeneList(), endoDraft=new GeneList();

        internal List<string> OwnedGeneIds(bool permanent) => permanent
            ? wallet.upgrades.Keys.Where(k=>k.StartsWith("g/")).Select(k=>k.Substring(2)).ToList()
            : hero?.genes?.Xenogenes.Select(g=>g.def.defName).Distinct().ToList() ?? new List<string>();

        internal GeneOrder ReviewGenes(GeneList draft,bool permanent)
        {
            var order=new GeneOrder { balance=permanent ? MP : RP };
            if(!ModsConfig.BiotechActive || changingWorld || (memory==null && hero?.genes==null) ||
                (permanent ? !openingPending && memory==null : !Here || openingPending || TrialShopLocked || ChallengeActive("genes")))
            {
                order.error="Gene purchases are unavailable right now.";
                return order;
            }
            var endo=permanent ? PermanentGenes().ToList() : hero.genes.Endogenes.Select(g=>g.def).ToList();
            var xeno=memory==null ? hero.genes.Xenogenes.Select(g=>g.def).ToList() : new List<GeneDef>();
            var target=permanent ? endo : xeno;
            order.before=order.after=permanent ? SetupEfficiency(endo) : CurrentEfficiency;
            bool HasPrerequisite(GeneDef parent)
            {
                if(permanent) return endo.Contains(parent);
                if(order.additions.Contains(parent)) return true;
                return hero.genes.HasActiveGene(parent) && !order.additions.Any(g=>g.ConflictsWith(parent));
            }
            var pending=draft.genes.Distinct().Select(id=>new GeneOrder.Line {
                id=id, gene=DefDatabase<GeneDef>.GetNamedSilentFail(id)
            }).ToList();

            // Defer a dependent only when its prerequisite is also on the list.
            // Never add an unrequested gene or silently remove a conflicting purchase.
            while(pending.Count!=0)
            {
                var line=pending.FirstOrDefault(l=>l.gene?.prerequisite==null ||
                    !pending.Any(p=>p.gene==l.gene.prerequisite)) ?? pending[0];
                pending.Remove(line);
                order.lines.Add(line);
                GeneDef gene=line.gene;
                if(gene==null) line.note="Missing mod";
                else if(endo.Contains(gene) || (!permanent && xeno.Contains(gene)))
                {
                    line.owned=true;
                    line.note="Owned";
                    continue;
                }
                else if(!AllowedGene(gene)) line.note=Filters.Blocked(gene) ? "Excluded" : "Locked";
                else if(gene.prerequisite is GeneDef parent && !HasPrerequisite(parent))
                    line.note="Requires "+ShopFilters.GeneName(parent);
                else if(target.FirstOrDefault(g=>g.ConflictsWith(gene)) is GeneDef conflict)
                    line.note="Conflicts with "+ShopFilters.GeneName(conflict);
                else if(order.after<=MetabolicFloor) line.note="At limit";
                else
                {
                    target.Add(gene);
                    int next=Efficiency(endo,xeno);
                    if(next<MetabolicFloor)
                    {
                        target.Remove(gene);
                        line.note="Below −5";
                    }
                    else
                    {
                        line.price=permanent ? EndogeneOption(gene).cost : XenogenePriceAt(gene,genePurchases+order.additions.Count);
                        order.total+=line.price;
                        order.after=next;
                        order.additions.Add(gene);
                    }
                }
                if(line.note!=null) order.error="Resolve the highlighted genes before buying.";
            }
            if(order.error==null && order.total>order.balance)
                order.error="Need "+(order.total-order.balance)+(permanent ? " more MP." : " more RP.");
            return order;
        }

        internal bool BuyGeneList(GeneList draft,bool permanent,GeneOrder reviewed)
        {
            if(reviewed?.Ready!=true) return false;
            var order=ReviewGenes(draft,permanent);
            if(!order.Ready || order.total!=reviewed.total || order.after!=reviewed.after || order.balance!=reviewed.balance ||
                !order.additions.SequenceEqual(reviewed.additions)) return false;

            int oldRP=wallet.rp, oldCount=genePurchases;
            var reservations=new List<string>();
            var attempted=new List<GeneDef>();
            bool complete=false;
            try
            {
                foreach(var gene in order.additions)
                {
                    if(permanent)
                    {
                        var option=EndogeneOption(gene);
                        if(Paid(option)) return false;
                        reservations.Add(option.key);
                        Toggle(option);
                        if(!Paid(option)) return false;
                    }
                    else
                    {
                        attempted.Add(gene);
                        if(!BuyGene(gene) || !hero.genes.HasGene(gene)) return false;
                    }
                }
                complete=true;
                return true;
            }
            catch(Exception ex)
            {
                Log.Warning("[Rim Rogue] Could not apply gene list. "+ex);
                return false;
            }
            finally
            {
                // A mod may reject a gene after an earlier addition succeeded.
                if(!complete)
                {
                    foreach(var key in reservations) wallet.upgrades.Remove(key);
                    wallet.rp=oldRP;
                    genePurchases=oldCount;
                    foreach(var g in attempted.AsEnumerable().Reverse())
                    {
                        var added=hero.genes.Xenogenes.FirstOrDefault(x=>x.def==g);
                        if(added!=null) hero.genes.RemoveGene(added);
                    }
                }
            }
        }
    }
}
