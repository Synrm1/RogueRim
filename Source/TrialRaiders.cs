using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private static string Squad(string id,int wave) => id switch {
            "gauntlet"=>wave switch {0=>"marksmen",1=>"shieldwall",2=>"demolition",3=>"mindstorm",_=>"vanguard"},
            "ragnarok"=>wave==0 ? "scrap" : wave==1 ? "industrial" : "immortals",
            "bastion" or "blackout"=>"industrial", "horsemen" or "heavenswrath"=>"vanguard", _=>id
        };

        private static PawnKindDef SpecialistKind(string id) => DefDatabase<PawnKindDef>.GetNamedSilentFail(id switch {
            "marksmen"=>"Mercenary_Sniper", "swarm"=>"Tribal_Warrior", "bloodlust" or "shieldwall"=>"Mercenary_Slasher",
            "demolition" or "firestorm"=>"Grenadier_Destructive",
            "mindstorm" or "industrial" or "droppods" or "civilwar"=>"Mercenary_Gunner", _=>"Mercenary_Elite"
        });

        private static IEnumerable<Faction> SpecialistFactions(IncidentParms parms,string id)
        {
            if(!(IncidentDefOf.RaidEnemy.Worker is IncidentWorker_PawnsArrive worker))yield break;
            foreach(var faction in Find.FactionManager.AllFactionsVisible)
            {
                if(!faction.def.humanlikeFaction || faction.defeated || !faction.HostileTo(Faction.OfPlayer) ||
                    (id=="swarm" ? faction.def.techLevel!=TechLevel.Neolithic : faction.def.techLevel<TechLevel.Industrial) ||
                    faction.def.pawnGroupMakers?.Any(g=>g.kindDef==PawnGroupKindDefOf.Combat)!=true ||
                    !worker.FactionCanBeGroupSource(faction,parms,false))continue;
                if(id=="siegebattery" && !faction.def.canSiege)continue;
                yield return faction;
            }
        }

        private static AbilityDef CombatCast(string name) => DefDatabase<AbilityDef>.GetNamedSilentFail(name);
        private static string SpecialistRequirement(Trial t,Map map)
        {
            if(t.id=="hunt")return Predators(map).Any() ? null : "No suitable predators in this biome";
            for(int i=0;i<t.target;i++)
            {
                string id=Squad(t.id,i);
                if(id=="scrap")
                {
                    if(FinderMechFaction()==null)return "No hostile mechanoid faction";
                    continue;
                }
                if(SpecialistKind(id)?.RaceProps?.Humanlike!=true)return "Missing raider type";
                if((id is "mindstorm" or "perfectsoldier") && (!ModsConfig.RoyaltyActive || CombatCast("Stun")?.IsPsycast!=true ||
                    CombatCast("Burden")?.IsPsycast!=true))return "Requires Royalty and combat psycasts";
                if(id=="ghosts" && (!ModsConfig.RoyaltyActive || !HasEffect("PsychicInvisibility")))return "Requires Royalty";
                if(id=="vanguard" && !HasEffect("GoJuiceHigh"))return "Missing go-juice effect";
                if(id=="bloodlust" && !HasEffect("RimRogue_Bloodlust") ||
                    id=="juggernauts" && !HasEffect("RimRogue_Juggernaut"))return "Missing combat enhancement";
                if(id is "immortals" or "perfectsoldier")
                    if(!ModsConfig.BiotechActive || AssaultGenes.Any(k=>DefDatabase<GeneDef>.GetNamedSilentFail(k)==null))
                        return "Requires Biotech combat genes";
                if(CombatGear(id).Any(k=>DefDatabase<ThingDef>.GetNamedSilentFail(k)==null))return "Missing required equipment";
                if(id=="civilwar" && !MirrorRoster(map).Any())return "Requires a colonist here";
                var parms=new IncidentParms{target=map,forced=true,points=1000,raidStrategy=RaidStrategyDefOf.ImmediateAttack,
                    raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn};
                if(!SetArrival(parms,id))return "No suitable approach to this map";
                if(!SpecialistFactions(parms,id).Any())return id=="swarm" ? "No hostile tribal faction" : "No suitable hostile industrial faction";
            }
            return null;
        }

        private static Faction FinderMechFaction()
        {
            var faction=Find.FactionManager.OfMechanoids;
            return faction?.HostileTo(Faction.OfPlayer)==true ? faction : null;
        }

        private static bool SetArrival(IncidentParms parms,string id)
        {
            if(id=="siegebattery")
            {
                parms.raidStrategy=DefDatabase<RaidStrategyDef>.GetNamedSilentFail("Siege");
                return parms.raidStrategy!=null && ((Map)parms.target).Tile.Layer==Find.WorldGrid.Surface;
            }
            if(id=="droppods")
            {
                parms.raidArrivalMode=PawnsArrivalModeDefOf.CenterDrop;
                return parms.raidArrivalMode!=null && parms.raidArrivalMode.Worker.CanUseOnMap((Map)parms.target);
            }
            return true;
        }

        private static int SpecialistCount(Trial t,float points,int wave=0)
        {
            var id=Squad(t.id,wave);
            int budget=id switch {
                "marksmen"=>110,"mindstorm"=>180,"juggernauts"=>300,"perfectsoldier"=>375,"shieldwall"=>210,
                "bloodlust" or "civilwar" or "firestorm" or "demolition"=>150,"industrial" or "droppods"=>120,
                "swarm"=>35,_=>220
            };
            return Math.Max(1,(int)(points/Math.Max(SpecialistKind(id)?.combatPower ?? 0,budget)));
        }

        // Use the incident worker for faction selection, arrival, letters and combat AI.
        private static bool PlanSpecialists(Trial t,IncidentParms parms,int wave)
        {
            string id=Squad(t.id,wave);
            if(id=="scrap")
            {
                parms.faction=FinderMechFaction();
                return parms.faction!=null;
            }
            if(!SetArrival(parms,id) || !SpecialistFactions(parms,id).TryRandomElement(out var faction))return false;
            parms.faction=faction;
            if(id=="siegebattery")return parms.raidStrategy.Worker.CanUseWith(parms,PawnGroupKindDefOf.Combat);
            parms.pawnKind=SpecialistKind(id);
            parms.pawnCount=SpecialistCount(t,parms.points,wave);
            parms.generateFightersOnly=true;
            parms.dontUseSingleUseRocketLaunchers=true;
            return parms.pawnKind!=null;
        }

        private static void Train(Pawn p,SkillDef skill,int level)
        {
            var record=p.skills?.GetSkill(skill);
            if(record!=null && !record.TotallyDisabled && record.Level<level) record.Level=level;
        }
        private static void EquipSpecialist(string id,Pawn pawn)
        {
            if(pawn?.Dead!=false || !pawn.RaceProps.Humanlike) return;
            if(id=="marksmen" && pawn.equipment!=null)
            {
                var old=pawn.equipment.Primary;
                if(old?.def.weaponTags?.Contains("SniperRifle")!=true && old?.def.defName!="Gun_SniperRifle")
                {
                    var rifle=(ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("Gun_SniperRifle"));
                    if(old!=null)pawn.equipment.DestroyEquipment(old);
                    pawn.equipment.AddEquipment(rifle);
                }
                var shot=pawn.equipment.PrimaryEq?.PrimaryVerb;
                if(shot!=null && pawn.apparel!=null)
                    foreach(var item in pawn.apparel.WornApparel.Where(a=>!a.AllowVerbCast(shot)).ToList())
                        item.Destroy();
                Train(pawn,SkillDefOf.Shooting,12);
            }
            else if(id=="vanguard")
            {
                Train(pawn,SkillDefOf.Shooting,16);
                Train(pawn,SkillDefOf.Melee,16);
                var boost=DefDatabase<HediffDef>.GetNamed("GoJuiceHigh");
                var high=pawn.health.hediffSet.GetFirstHediffOfDef(boost) ?? pawn.health.AddHediff(boost);
                high.Severity=1f;
            }
            else if(id=="mindstorm" && pawn.abilities!=null)
            {
                if(pawn.GetPsylinkLevel()<1) pawn.ChangePsylinkLevel(1,false);
                pawn.psychicEntropy?.OffsetPsyfocusDirectly(1f);
                foreach(string name in new[]{"Burden","Stun"})
                {
                    var def=CombatCast(name);
                    if(def!=null && pawn.abilities.GetAbility(def)==null) pawn.abilities.GainAbility(def);
                }
            }
        }

        // Vanilla offensive psycasts lack automatic enemy AI. Only direct the
        // attackers belonging to this active trial, without changing global defs.
        private void CastInBattle(Map map,TrialState state)
        {
            int turn=Now/250;
            foreach(var p in state.raiders)
            {
                if(p==null || p.Map!=map || p.Dead || p.Downed || p.InMentalState || p.stances.stunner.Stunned ||
                    !p.HostileTo(Faction.OfPlayer) || p.CurJobDef==JobDefOf.Flee || p.CurJob?.ability!=null ||
                    (turn+p.thingIDNumber)%4!=0 || p.abilities==null) continue;
                var target=p.mindState.enemyTarget as Pawn;
                if(target==null || target.Map!=map || target.Downed || target.Dead || !p.HostileTo(target))continue;
                var burden=DefDatabase<HediffDef>.GetNamedSilentFail("PsychicBurden");
                var name=burden!=null && target.health.hediffSet.HasHediff(burden) ? "Stun" : "Burden";
                var def=CombatCast(name);
                if(def==null || !(p.abilities.GetAbility(def) is Psycast cast) || !cast.CanCast ||
                    !cast.CanApplyPsycastTo(target) || !cast.CanApplyOn(new LocalTargetInfo(target)) || !cast.verb.CanHitTarget(target) ||
                    !cast.verb.ValidateTarget(target,false)) continue;
                var job=cast.GetJob(target,LocalTargetInfo.Invalid);
                if(job!=null)p.jobs.StartJob(job,JobCondition.InterruptForced);
            }
        }
    }
}
