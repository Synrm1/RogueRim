using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private static readonly string[] AssaultGenes={"Robust","WoundHealing_SuperFast","Pain_Reduced"};
        private static bool HasEffect(string name)=>DefDatabase<HediffDef>.GetNamedSilentFail(name)!=null;
        private static IEnumerable<string> CombatGear(string id)
        {
            switch(id)
            {
                case "shieldwall":yield return "Apparel_ShieldBelt";yield return "MeleeWeapon_LongSword";break;
                case "bloodlust":yield return "MeleeWeapon_LongSword";break;
                case "demolition":yield return "Weapon_GrenadeFrag";break;
                case "firestorm":yield return "Gun_IncendiaryLauncher";yield return "Weapon_GrenadeMolotov";break;
                case "juggernauts":yield return "Gun_Minigun";break;
                case "perfectsoldier":yield return "BionicArm";yield return "BionicEye";break;
                case "marksmen":yield return "Gun_SniperRifle";break;
            }
            if(id is "shieldwall" or "juggernauts" or "perfectsoldier")
            {
                yield return "Apparel_PowerArmor";
                yield return "Apparel_PowerArmorHelmet";
            }
        }
        private static IEnumerable<Pawn> MirrorRoster(Map map) =>
            map.mapPawns.FreeColonistsSpawned.Where(p=>p.skills!=null).OrderBy(p=>p.thingIDNumber);
        private static bool UsesCombatCasts(TrialState state)=>state.id is "mindstorm" or "perfectsoldier" ||
            state.id=="gauntlet" && state.wave==4;

        private static void Gear(Pawn pawn,string name)
        {
            var def=DefDatabase<ThingDef>.GetNamed(name);
            var item=ThingMaker.MakeThing(def,def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            if(item is Apparel apparel)
            {
                if(pawn.apparel==null)return;
                foreach(var piece in pawn.apparel.WornApparel.Where(a=>!ApparelUtility.CanWearTogether(a.def,def,pawn.RaceProps.body)).ToList())
                    piece.Destroy();
                pawn.apparel.Wear(apparel,false);
            }
            else if(item is ThingWithComps weapon && pawn.equipment!=null)
            {
                if(pawn.equipment.Primary!=null)pawn.equipment.DestroyEquipment(pawn.equipment.Primary);
                pawn.equipment.AddEquipment(weapon);
                var shot=pawn.equipment.PrimaryEq?.PrimaryVerb;
                if(!def.IsRangedWeapon || shot==null || pawn.apparel==null)return;
                foreach(var piece in pawn.apparel.WornApparel.Where(a=>!a.AllowVerbCast(shot)).ToList())
                    piece.Destroy();
            }
        }

        private static void CopyCombatProfile(Pawn pawn,Pawn colonist)
        {
            foreach(var skill in new[]{SkillDefOf.Shooting,SkillDefOf.Melee})
                if(!pawn.skills.GetSkill(skill).TotallyDisabled)
                    pawn.skills.GetSkill(skill).Level=colonist.skills.GetSkill(skill).Level;
            var source=colonist.equipment?.Primary;
            if(source!=null && source.TryGetQuality(out var weaponGrade))
                pawn.equipment?.Primary?.TryGetComp<CompQuality>()?.SetQuality(weaponGrade,ArtGenerationContext.Outsider);
            var clothes=colonist.apparel?.WornApparel;
            if(clothes==null || pawn.apparel==null)return;
            foreach(var item in pawn.apparel.WornApparel)
            {
                var matching=clothes.FirstOrDefault(a=>a.def.apparel.LastLayer==item.def.apparel.LastLayer);
                if(matching!=null && matching.TryGetQuality(out var grade))
                    item.TryGetComp<CompQuality>()?.SetQuality(grade,ArtGenerationContext.Outsider);
            }
        }

        private static void EquipSpecialists(TrialState state,List<Pawn> pawns)
        {
            string id=Squad(state.id,state.wave);
            var mirror=id=="civilwar" ? MirrorRoster(TrialMap(state)).ToList() : null;
            int index=0;
            foreach(var pawn in pawns)
            {
                if(pawn?.Dead!=false || !pawn.RaceProps.Humanlike)continue;
                if(id is "shieldwall" or "juggernauts" or "perfectsoldier")
                {
                    Gear(pawn,"Apparel_PowerArmor");
                    Gear(pawn,"Apparel_PowerArmorHelmet");
                }
                if(id is "immortals" or "perfectsoldier")
                    foreach(string key in AssaultGenes)
                    {
                        var gene=DefDatabase<GeneDef>.GetNamed(key);
                        if(pawn.genes!=null && !pawn.genes.HasActiveGene(gene))pawn.genes.AddGene(gene,true);
                    }
                switch(id)
                {
                    case "shieldwall":
                        Gear(pawn,"MeleeWeapon_LongSword");
                        Gear(pawn,"Apparel_ShieldBelt");
                        Train(pawn,SkillDefOf.Melee,12);
                        break;
                    case "bloodlust":
                        Gear(pawn,"MeleeWeapon_LongSword");
                        pawn.health.AddHediff(DefDatabase<HediffDef>.GetNamed("RimRogue_Bloodlust"));
                        break;
                    case "juggernauts":
                        Gear(pawn,"Gun_Minigun");
                        pawn.health.AddHediff(DefDatabase<HediffDef>.GetNamed("RimRogue_Juggernaut"));
                        Train(pawn,SkillDefOf.Shooting,14);
                        break;
                    case "ghosts":
                        var cloak=pawn.health.AddHediff(DefDatabase<HediffDef>.GetNamed("PsychicInvisibility"));
                        var timer=cloak.TryGetComp<HediffComp_Disappears>();
                        if(timer!=null)timer.ticksToDisappear=GenDate.TicksPerHour*2;
                        cloak.TryGetComp<HediffComp_Invisibility>()?.BecomeInvisible(true);
                        break;
                    case "demolition":Gear(pawn,"Weapon_GrenadeFrag");break;
                    case "firestorm":Gear(pawn,index%2==0 ? "Gun_IncendiaryLauncher" : "Weapon_GrenadeMolotov");break;
                    case "civilwar":
                        if(mirror.Count>0)CopyCombatProfile(pawn,mirror[index%mirror.Count]);
                        break;
                    case "perfectsoldier":
                        Hooks.InstallRequiredPart(pawn,DefDatabase<ThingDef>.GetNamed("BionicArm"));
                        Hooks.InstallRequiredPart(pawn,DefDatabase<ThingDef>.GetNamed("BionicEye"));
                        EquipSpecialist("vanguard",pawn);
                        EquipSpecialist("mindstorm",pawn);
                        break;
                    default:EquipSpecialist(id,pawn);break;
                }
                index++;
            }
        }

        private static IEnumerable<PawnKindDef> Predators(Map map) => map.Biome.AllWildAnimals.Where(k=>
            k.RaceProps.Animal && k.RaceProps.predator && k.combatPower>=30 && k.RaceProps.IsFlesh &&
            !k.RaceProps.IsAnomalyEntity);

        private static bool LaunchPredators(Map map,TrialState state,float points)
        {
            if(!Predators(map).TryRandomElement(out var kind) ||
                !RCellFinder.TryFindRandomPawnEntryCell(out var center,map,0))return false;
            int count=Math.Max(3,(int)(points/kind.combatPower));
            for(int i=0;i<count;i++)
            {
                var pawn=PawnGenerator.GeneratePawn(kind);
                GenSpawn.Spawn(pawn,CellFinder.RandomClosewalkCellNear(center,map,9),map);
                if(pawn.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.ManhunterPermanent,forced:true,forceWake:true))
                    state.raiders.Add(pawn);
                else pawn.Destroy();
            }
            if(state.raiders.Count==0)return false;
            Find.LetterStack.ReceiveLetter("The Hunt","A pack of "+state.raiders.Count+" manhunting predators has arrived.",
                LetterDefOf.ThreatBig,state.raiders);
            return true;
        }
    }
}
