using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private static bool IsArtwork(ThingDef d) => d.IsArt || d.IsWithinCategory(ThingCategoryDefOf.BuildingsArt);
        private static bool IsMeal(ThingDef d) => d.ingestible!=null && (d.ingestible.foodType&FoodTypeFlags.Meal)!=0;

        // Preview and credit use the finished item's tech level, never the bench's.
        private static bool FitsOrder(Trial t,ThingDef d)
        {
            if(t.requiredTech!=TechLevel.Undefined && d.techLevel!=t.requiredTech) return false;
            if(t.WeaponOrder) return d.IsWeapon;
            if(t.ArmorOrder) return d.IsApparel && (d.IsWithinCategory(ThingCategoryDefOf.ApparelArmor) ||
                d.thingCategories?.Any(c=>c.defName=="ArmorHeadgear")==true);
            return t.id=="art" && IsArtwork(d);
        }

        private string OrderRequirement(Trial t,Map map)
        {
            if(t.requiredTech!=TechLevel.Undefined && !DefDatabase<ResearchProjectDef>.AllDefsListForReading
                .Any(p=>p.techLevel>=t.requiredTech && p.IsFinished))
                return "Requires "+t.requiredTech+" research";

            var grade=t.MinimumQuality(TrialScale);
            var skill=t.id=="art" ? SkillDefOf.Artistic : t.id=="feast" ? SkillDefOf.Cooking : SkillDefOf.Crafting;
            var mealTier=Trial.MealTier(grade);
            int cooking=mealTier==FoodPreferability.MealLavish ? 8 : mealTier==FoodPreferability.MealFine ? 6 : 0;
            bool legendary=t.id=="legend" || (t.GradedOrder && grade==QualityCategory.Legendary);
            var workers=map.mapPawns.FreeColonistsSpawned.Where(p=>p.skills!=null && !p.Downed &&
                p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)).ToList();

            // Inspect the recipes attached to actual benches. This also picks up generated
            // Make_* recipes, modded worktables and recipes with multiple prerequisites.
            bool CanMake(Func<ThingDef,bool> match,SkillDef fallback)
            {
                foreach(var bench in map.listerBuildings.allBuildingsColonist)
                {
                    if(!(bench is IBillGiver giver) || !bench.Spawned || bench.IsForbidden(Faction.OfPlayer) ||
                        !giver.CurrentlyUsableForBills()) continue;
                    foreach(var recipe in bench.def.AllRecipes)
                    {
                        if(recipe.products?.Any(x=>x.count>0 && x.thingDef!=null && match(x.thingDef))!=true ||
                            !recipe.AvailableNow || !recipe.AvailableOnNow(bench,null)) continue;
                        var work=recipe.workSkill ?? fallback;
                        foreach(var p in workers)
                        {
                            if(p.skills.GetSkill(work).TotallyDisabled || !recipe.PawnSatisfiesSkillRequirements(p) ||
                                (recipe.requiredGiverWorkType!=null && p.WorkTypeIsDisabled(recipe.requiredGiverWorkType)) ||
                                (recipe.mechanitorOnlyRecipe && !MechanitorUtility.IsMechanitor(p))) continue;
                            if(t.id=="feast" && p.skills.GetSkill(SkillDefOf.Cooking).Level<cooking) continue;
                            if((legendary || t.id=="master") && !SkilledArtisan(p,legendary,work)) continue;
                            if(p.CanReach(bench,PathEndMode.InteractionCell,Danger.Deadly)) return true;
                        }
                    }
                }
                return false;
            }
            bool Graded(ThingDef d) => d.HasComp<CompQuality>();
            bool available;
            if(t.GradedOrder) available=CanMake(d=>Graded(d) && FitsOrder(t,d),skill);
            else switch(t.id)
            {
                case "feast": available=CanMake(d=>IsMeal(d) && d.ingestible.preferability>=mealTier,skill);break;
                case "components": available=CanMake(d=>d==ThingDefOf.ComponentIndustrial,skill);break;
                case "medicine": available=CanMake(d=>d.defName=="MedicineIndustrial",skill);break;
                case "master": case "legend": available=CanMake(Graded,skill);break;
                case "jack":
                    available=CanWork(SkillDefOf.Construction) && CanMake(d=>d.IsWeapon,skill) &&
                        CanMake(d=>d.IsApparel,skill) && CanMake(IsArtwork,SkillDefOf.Artistic) &&
                        CanMake(IsMeal,SkillDefOf.Cooking);
                    break;
                default: return null;
            }
            if(available) return null;
            if(legendary) return "Requires a usable recipe and a worker with inspired creativity or a quality-boosting role";
            if(t.id=="master") return "Requires a usable recipe and Crafting 12, Artistic 12 or inspired creativity";
            if(t.id=="feast" && cooking>0) return "Requires Cooking "+cooking+" and a usable meal recipe";
            return "Requires an unlocked recipe, a usable bench and a qualified worker here";
        }
    }
}
