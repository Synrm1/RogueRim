using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal static partial class Hooks
    {
        private static void TrialBeer(Building_FermentingBarrel __instance,Thing __result)
        {
            if(__instance.Faction==Faction.OfPlayer && __result!=null)
                RogueRun.Live?.TrialCount("brew",__result.stackCount);
        }
    }

    public sealed partial class RogueRun
    {
        private static bool IndustrialGun(ThingDef d)=>d.IsRangedWeapon && d.techLevel>=TechLevel.Industrial;
        private static bool IsBionic(ThingDef d)=>d.thingCategories?.Any(c=>c.defName=="BodyPartsBionic" ||
            c.Parents.Any(p=>p.defName=="BodyPartsBionic"))==true;
        private static bool Alcoholic(ThingDef d)=>d==ThingDefOf.Beer ||
            d.ingestible!=null && d.GetCompProperties<CompProperties_Drug>()?.chemical==ChemicalDefOf.Alcohol;
        private static bool Furniture(ThingDef d)=>d.category==ThingCategory.Building &&
            (d.designationCategory?.defName=="Furniture" || d.thingCategories?.Any(c=>c.defName=="BuildingsFurniture")==true);
        private static bool PoweredArmor(ThingDef d)=>IsArmorPiece(d) && d.techLevel>=TechLevel.Spacer;
        private static bool Helmet(ThingDef d)=>d.IsWithinCategory(ThingCategoryDefOf.ArmorHeadgear) ||
            d.apparel?.bodyPartGroups?.Contains(BodyPartGroupDefOf.FullHead)==true;
        // Marine, recon, cataphract and modded sets commonly share a defName stem.
        private static string SuitKey(ThingDef d)=>d.defName.ToLowerInvariant().Replace("helmet","").Replace("helm","")
            .Replace("headgear","").Replace("suit","").Replace("_","");
        private static string SetPiece(ThingDef d)=>IsArtwork(d) ? "art" : IsArmorPiece(d) ? "armor" :
            d.IsWeapon ? "weapon" : Furniture(d) ? "furniture" : null;
        private static readonly string[] SetPieces={"weapon","armor","art","furniture"};

        private static bool ValuableEnough(ThingDef d,int target)
        {
            if(d.category!=ThingCategory.Item && d.category!=ThingCategory.Building)return false;
            if(!d.HasComp<CompQuality>())return d.BaseMarketValue>=target;
            bool Worth(ThingDef stuff)=>StatDefOf.MarketValue.Worker.GetValue(StatRequest.For(d,stuff,QualityCategory.Excellent),true)>=target;
            return d.MadeFromStuff ? GenStuff.AllowedStuffsFor(d).Any(Worth) : Worth(null);
        }

        private string WorkshopRequirement(Trial t,Map map)
        {
            int goal=t.Target(TrialScale);
            IEnumerable<ThingDef> Makes(Func<ThingDef,bool> match)=>CraftableProducts(map,match,SkillDefOf.Crafting,
                t.id=="golden",t.id=="masterall").Distinct();
            switch(t.id)
            {
                case "wararms":return Makes(IndustrialGun).Take(goal).Count()==goal ? null : "Unlock "+goal+" craftable industrial or better guns";
                case "powersuit":
                    var pieces=Makes(PoweredArmor).ToList();
                    return pieces.GroupBy(SuitKey).Any(g=>g.Any(Helmet) && g.Any(d=>!Helmet(d))) ? null :
                        "Requires a craftable powered armor set with helmet";
                case "bionics":return Makes(IsBionic).Any() ? null : "Requires a craftable bionic part";
                case "brew":
                    if(Makes(Alcoholic).Any())return null;
                    return map.listerBuildings.AllBuildingsColonistOfClass<Building_FermentingBarrel>().Any(b=>!b.IsForbidden(Faction.OfPlayer))
                        && Makes(d=>d==ThingDefOf.Wort).Any() ? null : "Requires an available drink recipe or wort production and a barrel";
                case "treasure":
                    return Makes(d=>d.category==ThingCategory.Item || d.IsBuildingArtificial).Any(d=>ValuableEnough(d,goal)) ? null :
                        "Requires an unlocked recipe capable of reaching the target value";
                case "golden":case "masterall":
                    var types=Makes(d=>d.HasComp<CompQuality>() && SetPiece(d)!=null).Select(SetPiece).ToHashSet();
                    if(!types.Contains("furniture") && WorkshopWorkers(map).Any(p=>!p.skills.GetSkill(SkillDefOf.Construction).TotallyDisabled &&
                        (t.id=="golden" ? p.skills.GetSkill(SkillDefOf.Construction).Level>=12 : SkilledArtisan(p,true,SkillDefOf.Construction))) &&
                        DefDatabase<ThingDef>.AllDefsListForReading.Any(d=>Furniture(d) && d.IsResearchFinished && d.HasComp<CompQuality>() && d.BuildableByPlayer))
                        types.Add("furniture");
                    return SetPieces.All(types.Contains) ? null : "Requires skilled workers and available designs for all four categories";
            }
            return null;
        }

        internal void WorkshopProduct(Thing item)
        {
            if(item==null || ActiveCount==0)return;
            var d=item.def;
            if(Running("wararms")!=null && IndustrialGun(d))MarkTrial("wararms",d.defName);
            if(Running("bionics")!=null && IsBionic(d))TrialCount("bionics",item.stackCount);
            if(Running("brew")!=null && Alcoholic(d))TrialCount("brew",item.stackCount);
            if(Running("treasure") is TrialState best && TrialTime(best)>0)
                best.progress=Math.Max(best.progress,item.MarketValue);
            if(Running("powersuit") is TrialState suit && TrialTime(suit)>0 && PoweredArmor(d))
            {
                string key=SuitKey(d);
                bool head=Helmet(d);
                string record=(head?"head/":"body/")+key;
                if(!suit.milestones.Contains(record))suit.milestones.Add(record);
                suit.progress=Math.Max(suit.progress,suit.milestones.Contains((head?"body/":"head/")+key) ? 2 : 1);
            }
            if(!item.TryGetQuality(out var grade) || grade<QualityCategory.Masterwork)return;
            var piece=SetPiece(d);
            if(piece==null)return;
            MarkTrial("golden",piece);
            if(grade==QualityCategory.Legendary)MarkTrial("masterall",piece);
        }

        private static string WorkshopRemaining(TrialState state)
        {
            switch(state.id)
            {
                case "golden":case "masterall":return "Still needed  ·  "+string.Join(", ",SetPieces.Except(state.milestones));
                case "powersuit":return state.progress==0 ? "Craft a matching suit and helmet" : "Complete a matching pair";
                case "wararms":return "Distinct weapons  ·  "+string.Join(", ",state.milestones.Select(k=>DefDatabase<ThingDef>.GetNamedSilentFail(k)?.label ?? k));
                default:return null;
            }
        }
    }
}
