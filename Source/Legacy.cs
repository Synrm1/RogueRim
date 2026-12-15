using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed class LegacyImplant
    {
        internal readonly RecipeDef recipe;
        internal readonly ThingDef item;
        internal readonly BodyPartRecord part;
        internal readonly string key;
        internal readonly int cost;

        internal LegacyImplant(RecipeDef recipe,ThingDef item,BodyPartRecord part,int side)
        {
            this.recipe=recipe;
            this.item=item;
            this.part=part;
            key="implant/"+recipe.defName+"/"+part.def.defName+"/"+side;
            var price=StatDefOf.MarketValue.Worker.GetValue(StatRequest.For(item,null,QualityCategory.Normal),true);
            cost=(int)Math.Min(int.MaxValue,3m*decimal.Ceiling((decimal)price/10m));
        }

        internal static IEnumerable<LegacyImplant> Catalog(ThingDef race)
        {
            // The old pawn may be dead, missing a limb or already wearing the implant.
            // Offer sites on the new body's anatomy instead of operating on the corpse.
            var body=race.race.body.AllParts;
            foreach (var r in race.AllRecipes.Distinct())
            {
                if (r.addsHediff==null || r.appliedOnFixedBodyParts.NullOrEmpty() ||
                    !r.mutantPrerequisite.NullOrEmpty() || r.mechanitorOnlyRecipe ||
                    !(r.Worker is Recipe_InstallArtificialBodyPart || r.Worker is Recipe_InstallImplant)) continue;
                var item=r.addsHediff.spawnThingOnRemoved ??
                    r.ingredients.FirstOrDefault(i=>i.IsFixedIngredient && i.GetBaseCount()==1 && !i.FixedIngredient.IsMedicine)?.FixedIngredient;
                if (item==null || !r.IsIngredient(item) || item.IsMedicine || item.IsStuff) continue;
                // RimWorld classifies several genuine implants as prosthetics.
                if (!(r.Worker is Recipe_InstallImplant) && item.thingCategories?.Any(c=>
                    c.defName=="BodyPartsBionic" || c.defName=="BodyPartsUltra" || c.defName=="BodyPartsArchotech")!=true) continue;
                foreach(var def in r.appliedOnFixedBodyParts.Distinct())
                {
                    int side=0;
                    foreach(var part in body.Where(p=>p.def==def))
                        yield return new LegacyImplant(r,item,part,side++);
                }
            }
        }

        private static bool Covers(BodyPartRecord parent,BodyPartRecord child)
        {
            for (var p=child;p!=null;p=p.parent) if (p==parent) return true;
            return false;
        }

        internal bool Conflicts(LegacyImplant other)
        {
            return !recipe.CompatibleWithHediff(other.recipe.addsHediff) || !other.recipe.CompatibleWithHediff(recipe.addsHediff) ||
                (recipe.addsHediff==other.recipe.addsHediff && part==other.part) ||
                (recipe.Worker is Recipe_InstallArtificialBodyPart && Covers(part,other.part)) ||
                (other.recipe.Worker is Recipe_InstallArtificialBodyPart && Covers(other.part,part));
        }
    }

    public sealed partial class RogueRun
    {
        private bool Between => memory!=null && wallet!=null && !changingWorld;
        internal bool Transcendence => wallet?.nexus==true;
        private bool HasLegacy => VaultOpen || Transcendence || (RoyalShop && ModsConfig.RoyaltyActive) ||
            (VoidShop && ModsConfig.AnomalyActive);
        private const int LinkCost=1000;
        private const int CastCost=400;
        private int LinkLevel => wallet.upgrades.Keys.Count(k=>k.StartsWith("link/"));
        private IEnumerable<AbilityDef> SavedCasts => wallet.upgrades.Keys.Where(k=>k.StartsWith("cast/"))
            .Select(k=>DefDatabase<AbilityDef>.GetNamedSilentFail(k.Substring(5))).Where(d=>d!=null);
        private bool CanLowerLink => LinkLevel>0 && !SavedCasts.Any(a=>a.level>=LinkLevel);
        private bool PermanentPsychic => Between && RoyalShop && ModsConfig.RoyaltyActive;

        private void SetLink(bool add)
        {
            if (!PermanentPsychic) return;
            int n=LinkLevel;
            if (add && n<LevelLimit && MP>=LinkCost)
            {
                wallet.upgrades["link/"+(n+1)]=LinkCost;
                wallet.rp=Math.Min(RP,MP);
            }
            else if(!add && CanLowerLink) wallet.upgrades.Remove("link/"+n);
        }
        private void SetCast(AbilityDef a)
        {
            if (!PermanentPsychic || Expanded || a==null || !a.IsPsycast || a.level<=0) return;
            string key="cast/"+a.defName;
            if(wallet.upgrades.Remove(key)) return;
            if(a.level>LinkLevel || a.level*CastCost>MP) return;
            wallet.upgrades[key]=a.level*CastCost;
            wallet.rp=Math.Min(RP,MP);
        }

        private List<LegacyImplant> implants;
        private List<LegacyImplant> Implants => implants ?? (implants=LegacyImplant.Catalog(hero?.def ?? ThingDefOf.Human)
            .Where(i=>wallet.upgrades.ContainsKey(i.key) || (i.cost>0 && ShopCart.Listed(i.item)))
            .OrderBy(i=>i.item.label).ThenBy(i=>i.part.Label).ToList());
        private bool Conflicting(LegacyImplant item) => Implants.Any(i=>wallet.upgrades.ContainsKey(i.key) && i.Conflicts(item));
        private void SetImplant(LegacyImplant item)
        {
            if (!Between || !Transcendence || item==null || !Implants.Contains(item)) return;
            if (wallet.upgrades.Remove(item.key)) return;
            if (Conflicting(item) || !ShopCart.Listed(item.item) || item.cost<=0 || item.cost>MP) return;
            wallet.upgrades[item.key]=item.cost;
            wallet.rp=Math.Min(RP,MP);
        }

        private void RestoreLegacy(Pawn pawn)
        {
            if(Transcendence && wallet.upgrades.Keys.Any(k=>k.StartsWith("implant/")))
            {
                var available=LegacyImplant.Catalog(pawn.def).ToList();
                foreach(var key in wallet.upgrades.Keys.Where(k=>k.StartsWith("implant/")).ToList())
                {
                    var item=available.FirstOrDefault(i=>i.key==key);
                    if (item==null || pawn.health.hediffSet.PartIsMissing(item.part))
                    {
                        wallet.upgrades.Remove(key);
                        continue;
                    }
                    var def=item.recipe.addsHediff;
                    if (!pawn.health.hediffSet.HasHediff(def,item.part))
                        pawn.health.AddHediff(def,item.part);
                }
            }
            if (RoyalShop && ModsConfig.RoyaltyActive && LinkLevel>0)
            {
                int missing=Math.Min(LinkLevel,LevelLimit)-pawn.GetPsylinkLevel();
                var prior=pawn.abilities.abilities.Select(a=>a.def).ToList();
                // On a pawn without a link the first call always creates level one.
                for (int i=0;i<missing;i++)
                {
                    int before=pawn.GetPsylinkLevel();
                    pawn.ChangePsylinkLevel(1,false);
                    if(pawn.GetPsylinkLevel()<=before) break;
                }
                if(!Expanded)
                {
                    // Vanilla can roll bonus casts during level changes. Only imprint selected powers.
                    foreach(var a in pawn.abilities.abilities.Select(a=>a.def).Where(d=>d.IsPsycast && !prior.Contains(d)).ToList())
                        pawn.abilities.RemoveAbility(a);
                    foreach(var a in SavedCasts)
                        if(a.IsPsycast && a.level<=pawn.GetPsylinkLevel() && pawn.abilities.GetAbility(a)==null)
                            pawn.abilities.GainAbility(a);
                }
            }
            if (VoidShop && ModsConfig.AnomalyActive)
                foreach (var c in Contract.All.Where(Signed)) ApplyContract(pawn,c);
        }
    }
}
