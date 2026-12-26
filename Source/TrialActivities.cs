using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        // IDs remain valid when a raider is captured and leaves the active attack list.
        private HashSet<int> formerRaiders=new HashSet<int>();
        private HashSet<string> boughtPsycasts=new HashSet<string>();
        private void SaveTrialHistory()
        {
            Scribe_Collections.Look(ref formerRaiders,"formerRaiders",LookMode.Value);
            Scribe_Collections.Look(ref boughtPsycasts,"boughtPsycasts",LookMode.Value);
            if(Scribe.mode==LoadSaveMode.PostLoadInit)
            {
                formerRaiders??=new HashSet<int>();
                boughtPsycasts??=new HashSet<string>();
            }
        }

        internal bool CastRestricted(AbilityDef def) => TrialPsyLocked ||
            (Running("rebellion")!=null && boughtPsycasts.Contains(def.defName));

        private static bool CanWork(SkillDef skill) =>
            People.Any(p=>p.skills?.GetSkill(skill).TotallyDisabled==false);

        private static IEnumerable<Pawn> Captives() => Find.Maps
            .SelectMany(m=>m.listerBuildings.AllBuildingsColonistOfClass<Building_HoldingPlatform>())
            .Select(platform=>platform.HeldPawn).Where(p=>p!=null && !p.Dead);

        internal void MarkTrial(string id,string key)
        {
            var state=Running(id);
            if(state==null || key==null || state.milestones.Contains(key) || TrialTime(state)==0)return;
            state.milestones.Add(key);
            state.progress=state.milestones.Count;
        }

        private void StartActivity(Trial t,TrialState state)
        {
            if(t.id=="link") state.linkBaseline=hero.GetPsylinkLevel();
            if(t.id=="contain") state.recruits=Captives().Select(p=>p.thingIDNumber).ToList();
        }

        private bool CheckActivity(TrialState state)
        {
            switch(state.id)
            {
                case "link": state.progress=Math.Max(0,hero.GetPsylinkLevel()-state.linkBaseline);break;
                case "deathless":
                    if(Colonists().Count<10)
                    {
                        FinishTrial(state,false,"fewer than 10 colonists remain");
                        return false;
                    }
                    break;
                case "contain":
                    foreach(var p in Captives())
                        if(!state.recruits.Contains(p.thingIDNumber)) MarkTrial("contain",p.kindDef.defName);
                    break;
            }
            return true;
        }

        internal void Built(ThingDef def)
        {
            if(def?.category!=ThingCategory.Building)return;
            TrialCount("build",1);
            if(def.designationCategory?.defName=="Furniture" || def.thingCategories?.Any(c=>c.defName=="BuildingsFurniture")==true)
                MarkTrial("jack","furniture");
        }

        private void Made(Thing item,RecipeDef recipe)
        {
            if(item is Pawn mech)
            {
                if(mech.RaceProps.IsMechanoid && recipe?.gestationCycles>0 && !recipe.mechResurrection)
                    MarkTrial("machines",mech.thingIDNumber.ToString());
                return;
            }
            if(item is MinifiedThing minified) item=minified.InnerThing;
            if(item==null)return;
            WorkshopProduct(item);
            var def=item.def;
            if(def.IsWeapon) MarkTrial("jack","weapon");
            if(def.IsApparel) MarkTrial("jack","apparel");
            if(item.TryGetQuality(out var quality))
                foreach(var state in board.active)
                {
                    var order=Trial.Get(state.id);
                    if(order?.GradedOrder==true && quality>=state.minQuality && FitsOrder(order,def))
                        TrialCount(state.id,item.stackCount);
                }
            if(IsMeal(def))
            {
                MarkTrial("jack","meal");
                if(Running("feast") is TrialState feast && def.ingestible.preferability>=Trial.MealTier(feast.minQuality))
                {
                    // Pemmican is marked MealSimple but a single cook produces 16 pieces.
                    TrialCount("feast",def==ThingDefOf.Pemmican ? item.stackCount/16f : item.stackCount);
                }
            }
            if(IsArtwork(def)) MarkTrial("jack","art");
            if(def.designationCategory?.defName=="Furniture")MarkTrial("jack","furniture");
        }

        internal void CheckDiet(Thing food)
        {
            if(Running("vegetarian")==null && Running("carnivore")==null)return;
            foreach(var rule in DietViolations(food))TrialViolation(rule.id,rule.reason);
        }

        private static IEnumerable<(string id,string reason)> DietViolations(Thing food)
        {
            if(!food.def.IsNutritionGivingIngestible && !(food is Corpse))yield break;
            FoodTypeFlags flags=food.def.ingestible?.foodType??FoodTypeFlags.None;
            var ingredients=food.TryGetComp<CompIngredients>()?.ingredients;
            if(ingredients!=null)
                foreach(var ingredient in ingredients)
                    flags|=ingredient.ingestible?.foodType??FoodTypeFlags.None;
            if((flags&(FoodTypeFlags.Meat|FoodTypeFlags.Corpse))!=0 || food is Corpse)
                yield return ("vegetarian","eating meat");
            if((flags&(FoodTypeFlags.VegetableOrFruit|FoodTypeFlags.Seed|FoodTypeFlags.Plant))!=0)
                yield return ("carnivore","eating plant food");
        }

        internal void CheckTreatment(Pawn doctor,Pawn patient,bool medicine)
        {
            if(doctor?.Faction!=Faction.OfPlayer && patient?.Faction!=Faction.OfPlayer && patient?.IsPrisonerOfColony!=true)return;
            if(medicine) TrialViolation("nomeds","medicine was used");
            if(patient==hero && doctor!=null && doctor!=hero) TrialViolation("ironman","the protagonist received treatment from someone else");
        }

        internal void DeathDuringTrial(Pawn victim,DamageInfo? damage,bool colonyLoss)
        {
            if(colonyLoss)TrialViolation("deathless","a colonist or prisoner died");
            if(!(damage?.Instigator is Pawn killer) || !killer.IsFreeColonist)return;
            if(victim.RaceProps.Humanlike) TrialViolation("pacifism","a colonist killed a humanlike pawn");
            if(victim.RaceProps.Animal && victim.RaceProps.predator && victim.Faction==null)
                MarkTrial("predator",victim.thingIDNumber.ToString());
        }

        internal void CheckAttack(Thing attacker,bool ranged,bool psycast=false)
        {
            if(attacker==null || attacker.Faction!=Faction.OfPlayer)return;
            bool InRaid(string id) => Running(id) is TrialState state && state.raiders.Count>0 &&
                attacker.MapHeld==TrialMap(state);
            if(ranged && InRaid("melee")) TrialViolation("melee","a ranged weapon was used");
            if(InRaid("machinesonly"))
            {
                if(attacker is Pawn mech && mech.IsColonyMechPlayerControlled) Running("machinesonly").fought=true;
                else TrialViolation("machinesonly","a non-mech defender fought");
            }
            if(ranged && !psycast && InRaid("mindover")) TrialViolation("mindover","a ranged weapon was used");
            if(InRaid("gladiator"))
            {
                if(attacker==hero) Running("gladiator").fought=true;
                else TrialViolation("gladiator","another defender fought");
            }
        }
    }
}
