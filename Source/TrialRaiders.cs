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
        private static PawnKindDef SpecialistKind(string id) => DefDatabase<PawnKindDef>.GetNamedSilentFail(
            id=="marksmen" ? "Mercenary_Sniper" : id=="mindstorm" ? "Mercenary_Gunner" : "Mercenary_Elite");

        private static IEnumerable<Faction> SpecialistFactions(IncidentParms parms)
        {
            if(!(IncidentDefOf.RaidEnemy.Worker is IncidentWorker_PawnsArrive worker)) yield break;
            foreach(var faction in Find.FactionManager.AllFactionsVisible)
                if(faction.def.humanlikeFaction && faction.def.techLevel>=TechLevel.Industrial &&
                    faction.HostileTo(Faction.OfPlayer) && faction.def.pawnGroupMakers?.Any(g=>g.kindDef==PawnGroupKindDefOf.Combat)==true &&
                    worker.FactionCanBeGroupSource(faction,parms,false)) yield return faction;
        }

        private static AbilityDef CombatCast(string name) => DefDatabase<AbilityDef>.GetNamedSilentFail(name);
        private static string SpecialistRequirement(Trial t,Map map)
        {
            if(SpecialistKind(t.id)?.RaceProps?.Humanlike!=true) return "Missing mercenary type";
            if(t.id=="mindstorm" && (!ModsConfig.RoyaltyActive || CombatCast("Stun")?.IsPsycast!=true ||
                CombatCast("Burden")?.IsPsycast!=true)) return "Requires Royalty and combat psycasts";
            if(t.id=="marksmen" && DefDatabase<ThingDef>.GetNamedSilentFail("Gun_SniperRifle")==null)
                return "Missing sniper rifle";
            if(t.id=="vanguard" && DefDatabase<HediffDef>.GetNamedSilentFail("GoJuiceHigh")==null)
                return "Missing go-juice effect";
            var parms=new IncidentParms{target=map,forced=true,raidStrategy=RaidStrategyDefOf.ImmediateAttack,
                raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn};
            return SpecialistFactions(parms).Any() ? null : "No hostile industrial faction can reach this map";
        }

        private static int SpecialistCount(Trial t,float points)
        {
            float cost=Math.Max(SpecialistKind(t.id)?.combatPower ?? 0,t.id=="marksmen" ? 110 : t.id=="mindstorm" ? 180 : 220);
            return Math.Max(1,(int)(points/cost));
        }

        // The native immediate-attack worker accepts an explicit kind and count.
        // Keep the normal entry, faction, raid letter, equipment generation and lord.
        private static bool PlanSpecialists(Trial t,IncidentParms parms)
        {
            var kind=SpecialistKind(t.id);
            if(kind==null || !SpecialistFactions(parms).TryRandomElement(out var faction))return false;
            parms.faction=faction;
            parms.pawnKind=kind;
            parms.pawnCount=SpecialistCount(t,parms.points);
            parms.generateFightersOnly=true;
            parms.dontUseSingleUseRocketLaunchers=true;
            return true;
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
