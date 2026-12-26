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
        internal readonly int defaultCost;
        internal Def def;
        internal bool IsAnomaly => def is AbilityDef || def is HediffDef ||
            (def is TraitDef && RogueRun.Anomaly(def));
        internal int cost => IsAnomaly ? RogueMod.Settings?.Price(this) ?? defaultCost : defaultCost;
        internal Option(Def d,string prefix,int price,string label=null,string tip=null,string suffix="")
        {
            def=d; key=prefix+"/"+d.defName+suffix;
            name=label ?? d.LabelCap.ToString(); info=tip ?? d.description ?? name; defaultCost=price;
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
                case "UnnaturalHealing": case "PsychicSlaughter": return 2;
                default: return 1;
            }
        }

        private void ReleaseRemovedPowers()
        {
            if (!ModsConfig.AnomalyActive || wallet == null) return;
            var allowed = new HashSet<string>(CreepPowers.Select(d => "a/" + d.defName));
            foreach (string key in wallet.shardUpgrades.Keys.Where(k => k.StartsWith("a/") && !allowed.Contains(k)).ToList())
            {
                wallet.shardUpgrades.Remove(key);
                var def = DefDatabase<AbilityDef>.GetNamedSilentFail(key.Substring(2));
                if (def == null || hero?.abilities == null || memory != null || openingPending) continue;
                if (def.defName == "VoidTerror" && hero.health.hediffSet.hediffs.Any(h => h.def.defName == "VoidTouched")) continue;
                if (hero.abilities.abilities.Any(a => a.def == def)) hero.abilities.RemoveAbility(def);
            }
        }
        internal bool AllowedGene(GeneDef g) => !Filters.Blocked(g) && (g.biostatArc <= 0 || wallet.archo);
        private static Option EndogeneOption(GeneDef g) =>
            new Option(g,"g",Math.Max(0,g.biostatCpx)*200 + Math.Max(0,g.biostatArc)*500,ShopFilters.GeneName(g),g.DescriptionFull);
        internal bool RoyalShop => wallet.royalAscents>0;
        internal bool VoidShop => wallet.awakenings>0;
        internal int Shards => wallet.awakenings-wallet.shardUpgrades.Values.Sum();
        internal bool Archogenes => wallet.archo;
        private static readonly HashSet<string> Negative = new HashSet<string>(
            "Abrasive Greedy Jealous AnnoyingVoice CreepyBreathing Pyromaniac Wimp SlowLearner BodyPurist DislikesMen DislikesWomen Gourmand Disturbing VoidFascination".Split(' '));
        private static readonly HashSet<string> Strong = new HashSet<string>(
            "Tough FastLearner QuickSleeper GreatMemory Nimble Industriousness Nerves NaturalMood BodyMastery PerfectMemory".Split(' '));
        internal static int TraitPrice(TraitDef d,TraitDegreeData data)
        {
            string id=d.defName;
            bool negative = Negative.Contains(id) || (id=="DrugDesire" ? data.degree>0 :
                data.degree<0 && id!="PsychicSensitivity" && id!="ShootingAccuracy");
            if (Anomaly(d) && !negative)
                return id=="BodyMastery" || id=="PerfectMemory" ? 3 : id=="Joyous" ? 2 : 1;
            float frequency = d.GetGenderSpecificCommonality(Gender.Male) * Math.Max(.05f,data.commonality) /
                Math.Max(.05f,d.degreeDatas.Sum(x=>x.commonality));
            int rarity = frequency<.1f ? 3 : frequency<.4f ? 2 : frequency<.8f ? 1 : 0;
            int power = Math.Max(1,Math.Abs(data.degree)) + (Strong.Contains(id) ? 2 : 0);
            return negative ? -25*(power+rarity+1) : 50*(power+rarity+1);
        }
        private int Slots => Math.Max(0, ((IntRange)AccessTools.Field(typeof(PawnGenerator),"TraitsCountRange").GetValue(null)).max)
            + wallet.EndingSlots;
        private static bool UsesSlot(TraitDef t) => !Anomaly(t) && t.defName!="Gay" && t.defName!="Bisexual" && t.defName!="Asexual";
        private string TraitDescription(TraitDegreeData data)
        {
            if (string.IsNullOrEmpty(data.description)) return data.LabelCap;
            // Match RimWorld's Trait.TipString for both {PAWN_...} and [PAWN_...] grammar.
            if (hero != null)
                return data.description.Formatted(hero.Named("PAWN")).AdjustedFor(hero, "PAWN", true).Resolve();
            return memory?.DescribeTrait(data.description) ?? data.LabelCap;
        }

        private static IEnumerable<Option> TraitOptions(bool anomaly,RogueRun run)
        {
            foreach(var d in DefDatabase<TraitDef>.AllDefs.Where(t=>Anomaly(t)==anomaly))
                foreach(var data in d.degreeDatas)
                    yield return new Option(d,"t",TraitPrice(d,data),data.LabelCap,
                        run?.TraitDescription(data) ?? data.LabelCap.ToString(),"/"+data.degree);
        }

        // Both screens use the same definitions, including other mods' creepjoiner powers.
        internal static IEnumerable<Option> AnomalyOptions(RogueRun run=null)
        {
            if (!ModsConfig.AnomalyActive) yield break;
            foreach(var o in TraitOptions(true,run)) yield return o;
            var touch=DefDatabase<HediffDef>.GetNamedSilentFail("VoidTouched");
            if (touch!=null) yield return new Option(touch,"v",5);
            foreach(var d in CreepPowers) yield return new Option(d,"a",PowerPrice(d));
        }

        internal IEnumerable<Option> Catalog(string page)
        {
            if (page=="Endogenes" && ModsConfig.BiotechActive)
            {
                foreach(var g in DefDatabase<GeneDef>.AllDefs)
                    if (!Filters.Astrogene(g) && (AllowedGene(g) || wallet.upgrades.ContainsKey("g/"+g.defName)))
                        yield return EndogeneOption(g);
            }
            if (page!="Traits" && (page!="Anomaly" || !VoidShop)) yield break;
            foreach(var entry in page=="Traits" ? TraitOptions(false,this) : AnomalyOptions(this))
                if (!Filters.Blocked(entry.def) || Paid(entry)) yield return entry;
        }
        private IEnumerable<GeneDef> PermanentGenes()
        {
            var existing = memory!=null ? memory.Genes : hero.genes.Endogenes.Select(g=>g.def);
            return existing.Concat(wallet.upgrades.Keys.Where(k=>k.StartsWith("g/"))
                .Select(k=>DefDatabase<GeneDef>.GetNamedSilentFail(k.Substring(2)))).Where(g=>g!=null);
        }
        private IEnumerable<TraitDef> PermanentTraits()
        {
            var existing = wallet.innateTraits.Select(t=>t.Def);
            return existing.Concat(wallet.UpgradeKeys.Where(k=>k.StartsWith("t/"))
                .Select(k=>DefDatabase<TraitDef>.GetNamedSilentFail(k.Split('/')[1]))).Where(d=>d!=null);
        }
        // Repricing a drawback must not change the currency of an existing reservation.
        internal bool UsesShards(Option o) => o.IsAnomaly && (wallet.shardUpgrades.ContainsKey(o.key) ||
            (!wallet.upgrades.ContainsKey(o.key) && o.cost>0));
        private Dictionary<string,int> Ledger(Option o) => UsesShards(o) ? wallet.shardUpgrades : wallet.upgrades;
        internal bool Paid(Option o) => Ledger(o).ContainsKey(o.key);
        internal int Delta(Option o) => Ledger(o).TryGetValue(o.key,out int n) ? -n : o.cost;
        internal int Balance(Option o) => UsesShards(o) ? Shards : MP;
        internal string Block(Option o)
        {
            if (changingWorld || (!openingPending && memory==null)) return "Unavailable";
            bool paid = Paid(o);
            if (paid)
            {
                if (o.def is GeneDef parent && PermanentGenes().Any(g=>g.prerequisite==parent)) return "Required gene";
                if (o.def is GeneDef removing) return EndogeneLimit(removing,true);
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
                return EndogeneLimit(gene,false);
            }
            if (o.def is TraitDef trait)
            {
                var traits=PermanentTraits().ToList();
                if (traits.Contains(trait)) return "Inherited";
                if (traits.Any(t=>t.ConflictsWith(trait) || trait.ConflictsWith(t))) return "Conflict";
                if (UsesSlot(trait) && traits.Count(UsesSlot)>=Slots) return "No trait slots";
            }
            if (o.def is AbilityDef a && (memory!=null ? memory.HasPower(a) : hero.abilities.GetAbility(a)!=null)) return "Inherited";
            bool touched = memory?.touched ?? hero.health.hediffSet.hediffs.Any(h=>h.def.defName=="VoidTouched");
            if (o.def is HediffDef && touched) return "Inherited";
            if (o.def.defName=="VoidTerror" && (touched || wallet.shardUpgrades.ContainsKey("v/VoidTouched"))) return "Void touched";
            if (o.def is HediffDef && wallet.shardUpgrades.ContainsKey("a/VoidTerror")) return "Refund terror";
            return null;
        }
        internal void Toggle(Option o)
        {
            if (Block(o)!=null || Delta(o)>Balance(o)) return;
            var ledger=Ledger(o);
            if (!ledger.Remove(o.key)) ledger[o.key]=o.cost;
            if (ledger==wallet.upgrades) wallet.rp=Math.Min(wallet.rp,MP);
        }
        private void ApplyUpgrades(Pawn p,Wallet w,bool onlyShards=false)
        {
            foreach(var key in onlyShards ? w.shardUpgrades.Keys : w.UpgradeKeys)
            {
                // Keep drawbacks and reservations intact while the benefits are suspended.
                if(ChallengeActive("mortal") && w.shardUpgrades.ContainsKey(key)) continue;
                var k=key.Split('/');
                switch(k[0])
                {
                    case "g":
                        if(ChallengeActive("genes"))break;
                        var gene=DefDatabase<GeneDef>.GetNamedSilentFail(k[1]);
                        if (gene!=null && !Filters.Astrogene(gene) && p.genes!=null && !p.genes.HasEndogene(gene)) p.genes.AddGene(gene,false);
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
