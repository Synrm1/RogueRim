using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed class Option
    {
        internal string key, name, info;
        internal int cost;
        internal Def def;
        internal Option(Def d,string prefix,int price,string label=null,string tip=null,string suffix="")
        {
            def=d; key=prefix+"/"+d.defName+suffix;
            name=label ?? d.LabelCap.ToString(); info=tip ?? d.description ?? name; cost=price;
        }
    }

    public sealed partial class RogueRun
    {
        internal static bool Anomaly(Def d) => d?.modContentPack?.PackageId == ModContentPack.AnomalyModPackageId;
        // Use the live benefit definitions, including additions and patches from other mods.
        internal static IEnumerable<AbilityDef> CreepPowers => DefDatabase<CreepJoinerBenefitDef>.AllDefs
            .Where(b => b.abilities != null).SelectMany(b => b.abilities).Where(a => a != null).Distinct();
        private static int PowerPrice(AbilityDef d)
        {
            switch (d.defName)
            {
                case "UnnaturalHealing": case "PsychicSlaughter": return 800;
                case "ReleaseDeadlifeDust": return 600;
                default: return 400;
            }
        }

        private void ReleaseRemovedPowers()
        {
            if (!ModsConfig.AnomalyActive || wallet == null) return;
            var allowed = new HashSet<string>(CreepPowers.Select(d => "a/" + d.defName));
            foreach (string key in wallet.upgrades.Keys.Where(k => k.StartsWith("a/") && !allowed.Contains(k)).ToList())
            {
                // Releasing a reservation restores exactly its saved MP value.
                wallet.upgrades.Remove(key);
                var def = DefDatabase<AbilityDef>.GetNamedSilentFail(key.Substring(2));
                if (def == null || hero?.abilities == null || memory != null || openingPending) continue;
                if (def.defName == "VoidTerror" && hero.health.hediffSet.hediffs.Any(h => h.def.defName == "VoidTouched")) continue;
                if (hero.abilities.abilities.Any(a => a.def == def)) hero.abilities.RemoveAbility(def);
            }
        }
        internal bool AllowedGene(GeneDef g) => !Filters.Blocked(g) && (g.biostatArc <= 0 || wallet.archo);
        internal bool RoyalShop => wallet.royalAscents>0;
        internal bool VoidShop => wallet.anomaly;
        internal bool Archogenes => wallet.archo;
        private static readonly HashSet<string> Negative = new HashSet<string>(
            "Abrasive Greedy Jealous AnnoyingVoice CreepyBreathing Pyromaniac Wimp SlowLearner BodyPurist DislikesMen DislikesWomen Gourmand Disturbing VoidFascination".Split(' '));
        private static readonly HashSet<string> Strong = new HashSet<string>(
            "Tough FastLearner QuickSleeper GreatMemory Nimble Industriousness Nerves NaturalMood BodyMastery PerfectMemory".Split(' '));
        internal static int TraitPrice(TraitDef d,TraitDegreeData data)
        {
            string id=d.defName;
            if (id=="PerfectMemory") return 1200;
            if (id=="BodyMastery") return 1400;
            bool negative = Negative.Contains(id) || (id=="DrugDesire" ? data.degree>0 :
                data.degree<0 && id!="PsychicSensitivity" && id!="ShootingAccuracy");
            float frequency = d.GetGenderSpecificCommonality(Gender.Male) * Math.Max(.05f,data.commonality) /
                Math.Max(.05f,d.degreeDatas.Sum(x=>x.commonality));
            int rarity = frequency<.1f ? 3 : frequency<.4f ? 2 : frequency<.8f ? 1 : 0;
            int power = Math.Max(1,Math.Abs(data.degree)) + (Strong.Contains(id) ? 2 : 0);
            return negative ? -25*(power+rarity+1) : (Anomaly(d) ? 100 : 50)*(power+rarity+1);
        }
        private const int TraitSlotPrice = 250;
        private int Slots => Math.Max(0, ((IntRange)AccessTools.Field(typeof(PawnGenerator),"TraitsCountRange").GetValue(null)).max)
            + wallet.extraTraitSlots;
        private static bool UsesSlot(TraitDef t) => t.defName!="Gay" && t.defName!="Bisexual" && t.defName!="Asexual";
        private void AddTraitSlot()
        {
            if (changingWorld || (!openingPending && memory == null) || MP < TraitSlotPrice) return;
            wallet.mp -= TraitSlotPrice;
            wallet.extraTraitSlots++;
            wallet.rp = Math.Min(wallet.rp, MP);
        }
        private string TraitDescription(TraitDegreeData data)
        {
            if (string.IsNullOrEmpty(data.description)) return data.LabelCap;
            // Match RimWorld's Trait.TipString for both {PAWN_...} and [PAWN_...] grammar.
            if (hero != null)
                return data.description.Formatted(hero.Named("PAWN")).AdjustedFor(hero, "PAWN", true).Resolve();
            return memory?.DescribeTrait(data.description) ?? data.LabelCap;
        }

        internal IEnumerable<Option> Catalog(string page)
        {
            if (page=="Endogenes" && ModsConfig.BiotechActive)
            {
                foreach(var g in DefDatabase<GeneDef>.AllDefs)
                    if (AllowedGene(g) || wallet.upgrades.ContainsKey("g/"+g.defName))
                        yield return new Option(g,"g",Math.Max(0,g.biostatCpx)*200 + Math.Max(0,g.biostatArc)*500,ShopFilters.GeneName(g),g.DescriptionFull);
            }
            if (page=="Anomaly" && (!ModsConfig.AnomalyActive || !VoidShop)) yield break;
            if (page=="Traits" || page=="Anomaly")
            {
                foreach(var d in DefDatabase<TraitDef>.AllDefs.Where(t=>Anomaly(t)==(page=="Anomaly")))
                    foreach(var data in d.degreeDatas)
                    {
                        var entry=new Option(d,"t",TraitPrice(d,data),data.LabelCap,TraitDescription(data),"/"+data.degree);
                        if (!Filters.Blocked(d) || wallet.upgrades.ContainsKey(entry.key)) yield return entry;
                    }
            }
            if (page!="Anomaly") yield break;
            var touch=DefDatabase<HediffDef>.GetNamedSilentFail("VoidTouched");
            if (touch!=null) yield return new Option(touch,"v",1800);
            foreach(var d in CreepPowers) yield return new Option(d,"a",PowerPrice(d));
        }
        private IEnumerable<GeneDef> PermanentGenes()
        {
            var existing = memory!=null ? memory.Genes : hero.genes.Endogenes.Select(g=>g.def);
            return existing.Concat(wallet.upgrades.Keys.Where(k=>k.StartsWith("g/"))
                .Select(k=>DefDatabase<GeneDef>.GetNamedSilentFail(k.Substring(2)))).Where(g=>g!=null);
        }
        private IEnumerable<TraitDef> PermanentTraits()
        {
            var existing = memory!=null ? memory.Traits : hero.story.traits.allTraits.Where(t=>t.sourceGene==null).Select(t=>t.def);
            return existing.Concat(wallet.upgrades.Keys.Where(k=>k.StartsWith("t/"))
                .Select(k=>DefDatabase<TraitDef>.GetNamedSilentFail(k.Split('/')[1]))).Where(d=>d!=null);
        }
        internal bool Paid(Option o) => wallet.upgrades.ContainsKey(o.key);
        internal int Delta(Option o) => wallet.upgrades.TryGetValue(o.key,out int n) ? -n : o.cost;
        internal string Block(Option o)
        {
            if (changingWorld || (!openingPending && memory==null)) return "Unavailable";
            bool paid = Paid(o);
            if (paid)
            {
                if (o.def is GeneDef parent && PermanentGenes().Any(g=>g.prerequisite==parent)) return "Required gene";
                return Delta(o)>MP ? "Release MP first" : null;
            }
            if (Filters.Blocked(o.def)) return "Excluded";
            if (o.def is GeneDef gene)
            {
                if (!AllowedGene(gene)) return "Locked";
                var current=PermanentGenes().ToList();
                if (current.Contains(gene)) return "Inherited";
                if (gene.prerequisite!=null && !current.Contains(gene.prerequisite)) return "Prerequisite";
                if (current.Any(g=>g.ConflictsWith(gene))) return "Conflict";
            }
            if (o.def is TraitDef trait)
            {
                var traits=PermanentTraits().ToList();
                if (traits.Contains(trait)) return "Inherited";
                if (traits.Any(t=>t.ConflictsWith(trait) || trait.ConflictsWith(t))) return "Conflict";
                if (traits.Count(UsesSlot)>=Slots) return "No trait slots";
            }
            if (o.def is AbilityDef a && (memory!=null ? memory.HasPower(a) : hero.abilities.GetAbility(a)!=null)) return "Inherited";
            bool touched = memory?.touched ?? hero.health.hediffSet.hediffs.Any(h=>h.def.defName=="VoidTouched");
            if (o.def is HediffDef && touched) return "Inherited";
            if (o.def.defName=="VoidTerror" && (touched || wallet.upgrades.ContainsKey("v/VoidTouched"))) return "Void touched";
            if (o.def is HediffDef && wallet.upgrades.ContainsKey("a/VoidTerror")) return "Refund terror";
            return null;
        }
        internal void Toggle(Option o)
        {
            if (Block(o)!=null || Delta(o)>MP) return;
            if (!wallet.upgrades.Remove(o.key)) wallet.upgrades[o.key]=o.cost;
            wallet.rp=Math.Min(wallet.rp,MP);
        }
        private static void ApplyUpgrades(Pawn p,Wallet w)
        {
            foreach(var key in w.upgrades.Keys)
            {
                var k=key.Split('/');
                switch(k[0])
                {
                    case "g":
                        var gene=DefDatabase<GeneDef>.GetNamedSilentFail(k[1]);
                        if (gene!=null && p.genes!=null && !p.genes.HasEndogene(gene)) p.genes.AddGene(gene,false);
                        break;
                    case "t":
                        var trait=DefDatabase<TraitDef>.GetNamedSilentFail(k[1]);
                        if (trait!=null && !p.story.traits.HasTrait(trait)) p.story.traits.GainTrait(new Trait(trait,int.Parse(k[2])),true);
                        break;
                    case "a":
                        var ability=DefDatabase<AbilityDef>.GetNamedSilentFail(k[1]);
                        if (ability!=null && p.abilities.GetAbility(ability)==null) p.abilities.GainAbility(ability);
                        break;
                    case "v":
                        var touch=DefDatabase<HediffDef>.GetNamedSilentFail(k[1]);
                        if (touch!=null && !p.health.hediffSet.HasHediff(touch)) p.health.AddHediff(touch);
                        break;
                }
            }
            p.Notify_DisabledWorkTypesChanged();
        }
    }
}
