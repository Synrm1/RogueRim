using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace RimRogue
{
    internal enum Miracle
    {
        DivineIntervention, SecondChance, PerfectRestoration, EternalYouth, RewriteReality, Genesis,
        CollectiveEnlightenment, Awakening, BountifulHarvest, DivineInspiration, GoldenAge,
        AbsoluteLoyalty, Paradise, UniversalPeace, MachineAscension, DivineRevelation, CelestialVoyage
    }

    public sealed partial class RogueRun
    {
        private bool secondChanceArmed;
        private List<Pawn> raidPawns=new List<Pawn>();
        private Map deathMap;
        private IntVec3 deathCell;
        private Caravan deathCaravan;
        private PlanetTile deathTile=PlanetTile.Invalid;

        private void SaveMiracles()
        {
            // These belong to this life, unlike the permanent maximum in the wallet.
            Scribe_Values.Look(ref goldenAgeUntil,"goldenAgeUntil");
            Scribe_Values.Look(ref secondChanceArmed,"secondChanceArmed");
            Scribe_Collections.Look(ref raidPawns,"miracleRaidPawns",LookMode.Reference);
            if(Scribe.mode==LoadSaveMode.PostLoadInit && raidPawns==null)raidPawns=new List<Pawn>();
        }

        internal static int MiracleCost(Miracle power) => power switch
        {
            Miracle.Genesis or Miracle.GoldenAge or Miracle.Paradise or Miracle.UniversalPeace => 3,
            Miracle.CollectiveEnlightenment or Miracle.Awakening or Miracle.DivineInspiration or
            Miracle.AbsoluteLoyalty or Miracle.MachineAscension or Miracle.DivineRevelation => 2,
            _ => 1
        };

        internal static string MissingExpansion(Miracle power) => power switch
        {
            Miracle.Awakening when !ModsConfig.RoyaltyActive => "Royalty",
            Miracle.MachineAscension when !ModsConfig.BiotechActive => "Biotech",
            Miracle.DivineRevelation when !ModsConfig.IdeologyActive => "Ideology",
            Miracle.CelestialVoyage when !ModsConfig.OdysseyActive => "Odyssey",
            _ => null
        };

        private static bool LocalMiracle(Miracle power) => power is Miracle.DivineIntervention or
            Miracle.RewriteReality or Miracle.Genesis or Miracle.Awakening or Miracle.BountifulHarvest or
            Miracle.Paradise or Miracle.MachineAscension or Miracle.CelestialVoyage;

        internal string MiracleBlock(Miracle power)
        {
            if(Live!=this || hero.Dead || openingPending)return "Unavailable";
            if(ChallengeActive("forsaken"))return "Forsaken";
            if(MissingExpansion(power) is string dlc)return "Requires "+dlc;
            if(LocalMiracle(power) && Find.CurrentMap==null)return "Select a map";
            if(power==Miracle.DivineRevelation && (Find.IdeoManager.classicMode || hero.Ideo==null))return "No ideology";
            if(power==Miracle.GoldenAge && Now<goldenAgeUntil)return DaysRemaining(goldenAgeUntil-Now);
            if(power==Miracle.Paradise && Find.CurrentMap.gameConditionManager.GetActiveCondition(MiracleDefs.RimRogue_Paradise) is GameCondition climate)
                return DaysRemaining(climate.TicksLeft);
            if(power==Miracle.SecondChance && secondChanceArmed)return "Armed";
            if(TrialShopLocked)return "Trial restriction";
            return MiraclePoints<MiracleCost(power) ? "Insufficient points" : null;
        }

        internal bool InvokeMiracle(Miracle power,Map map)
        {
            if(MiracleBlock(power)!=null)return false;
            if(LocalMiracle(power) && (map==null || map!=Find.CurrentMap))return false;
            bool changed;
            switch(power)
            {
                case Miracle.DivineIntervention: changed=DismissRaid(map);break;
                case Miracle.SecondChance: secondChanceArmed=true;changed=true;break;
                case Miracle.PerfectRestoration: changed=RestoreColony();break;
                case Miracle.EternalYouth: changed=RejuvenateColony();break;
                case Miracle.RewriteReality: changed=RemoveConditions(map);break;
                case Miracle.Genesis: changed=EnrichSoil(map);break;
                case Miracle.CollectiveEnlightenment: changed=EnlightenCompanions();break;
                case Miracle.Awakening: changed=AwakenCompanions(map);break;
                case Miracle.BountifulHarvest: changed=GrowCrops(map);break;
                case Miracle.DivineInspiration: changed=InspireColony();break;
                case Miracle.GoldenAge: changed=BeginGoldenAge();break;
                case Miracle.AbsoluteLoyalty: changed=InstantMiracle(RecruitPrisoners);break;
                case Miracle.Paradise: changed=StartParadise(map);break;
                case Miracle.UniversalPeace: changed=MakePeace();break;
                case Miracle.MachineAscension: changed=RestoreMechs(map);break;
                case Miracle.DivineRevelation: changed=InstantMiracle(ConvertColony);break;
                case Miracle.CelestialVoyage: changed=ReadyGravship(map);break;
                default:return false;
            }
            if(!changed)
            {
                Messages.Message("No eligible targets. Your Miracle Points are unchanged.",MessageTypeDefOf.RejectInput,false);
                return false;
            }
            wallet.miraclePoints-=MiracleCost(power);
            return true;
        }

        internal void RememberDeathLocation()
        {
            if(!secondChanceArmed || hero.Dead)return;
            deathMap=hero.MapHeld;
            deathCell=hero.PositionHeld;
            deathCaravan=hero.GetCaravan();
            deathTile=deathCaravan?.Tile ?? PlanetTile.Invalid;
        }

        private bool TrySecondChance()
        {
            if(!secondChanceArmed)return false;
            secondChanceArmed=false;
            var map=deathMap;
            var caravan=deathCaravan;
            deathMap=null;
            deathCaravan=null;
            if(hero.Discarded || !ResurrectionUtility.TryResurrect(hero,new ResurrectionParams{
                restoreMissingParts=true,removeDiedThoughts=true,noLord=true,gettingScarsChance=0f
            }))return false;
            // Vanilla respawns at the corpse. Restore a caravan or a map position
            // explicitly if there was no spawned corpse.
            if(!hero.Spawned && hero.GetCaravan()==null)
            {
                if(caravan!=null && caravan.Spawned)caravan.AddPawn(hero,true);
                else if(deathTile.Valid)
                    CaravanMaker.MakeCaravan(new[]{hero},Faction.OfPlayer,deathTile,true);
                else
                {
                    if(map==null || !Find.Maps.Contains(map))map=Find.AnyPlayerHomeMap ?? Find.CurrentMap;
                    if(map!=null)
                    {
                        var cell=deathCell.IsValid && deathCell.InBounds(map) && deathCell.Standable(map)
                            ? deathCell : CellFinder.RandomClosewalkCellNear(map.Center,map,12);
                        GenSpawn.Spawn(hero,cell,map);
                    }
                }
            }
            wallet.RestorePawnSettings(hero);
            outcome=null;
            Messages.Message("Second Chance has brought "+ProtagonistName+" back to life.",hero,MessageTypeDefOf.PositiveEvent,false);
            return true;
        }

        internal void RememberRaid(List<Pawn> pawns)
        {
            if(pawns.NullOrEmpty())return;
            foreach(var p in pawns)
                if(p!=null && !raidPawns.Contains(p))raidPawns.Add(p);
        }

        private void PruneRaidPawns()
        {
            raidPawns.RemoveAll(p=>p==null || p.Dead || p.Destroyed || p.IsPrisoner ||
                p.Faction==Faction.OfPlayer || p.MapHeld==null);
        }

        internal bool ResolvingInstantMiracle { get; private set; }
        private bool InstantMiracle(Func<bool> apply)
        {
            ResolvingInstantMiracle=true;
            try { return apply(); }
            finally { ResolvingInstantMiracle=false; }
        }

        private HashSet<Pawn> DismissibleAttackers(Map map)
        {
            PruneRaidPawns();
            var attackers=new HashSet<Pawn>(raidPawns.Where(p=>p.MapHeld==map));
            // Also pick up existing raids in saves from before the tracking hook.
            foreach(var lord in map.lordManager.lords)
            {
                var job=lord.LordJob;
                if(job is LordJob_AssaultColony || job is LordJob_Siege || job is LordJob_StageThenAttack ||
                    job is LordJob_Kidnap || job is LordJob_Steal)
                    attackers.UnionWith(lord.ownedPawns);
            }
            attackers.RemoveWhere(p=>p.MapHeld!=map || p.Dead || p.Downed || p.IsPrisoner || p.Faction==Faction.OfPlayer ||
                !p.HostileTo(Faction.OfPlayer) || (!p.Spawned && p.holdingOwner==null));
            return attackers;
        }

        internal string MiracleTrialWarning(Miracle power,Map map)
        {
            if(power==Miracle.DivineIntervention && map!=null)
            {
                var attackers=DismissibleAttackers(map);
                var affected=board.active.Where(s=>s.raiders.Any(attackers.Contains)).Select(s=>Trial.Get(s.id).title).ToList();
                if(affected.Count>0)return "Dismissing these attackers fails the following trials and forfeits their permanent MP rewards.\n"+string.Join(", ",affected);
            }
            if(power==Miracle.RewriteReality && HasCalamity)
                return "Ending a required calamity early will fail the affected trials.";
            if(power==Miracle.AbsoluteLoyalty)
            {
                var solo=Running("solo") ?? Running("last");
                return "Miracle recruits do not count toward recruitment trials."+
                    (solo==null ? "" : "\nRecruiting a colonist will fail "+Trial.Get(solo.id).title+".");
            }
            if(power==Miracle.DivineRevelation && Running("convert")!=null)
                return "Miracle conversions do not count toward Holy Dominion.";
            return null;
        }

        private bool DismissRaid(Map map)
        {
            var removed=new HashSet<Pawn>();
            foreach(var p in DismissibleAttackers(map))
            {
                if(!p.Spawned)
                {
                    // Raiders can still be inside an incoming drop pod.
                    if(p.holdingOwner==null || !p.holdingOwner.Remove(p))continue;
                    Find.WorldPawns.PassToWorld(p);
                }
                else
                {
                    if(p.carryTracker?.CarriedThing!=null)
                        p.carryTracker.TryDropCarriedThing(p.Position,ThingPlaceMode.Near,out _);
                    p.ExitMap(false,Rot4.Invalid);
                }
                if(p.MapHeld!=map)removed.Add(p);
            }
            foreach(var trial in board.active.Where(s=>s.raiders.Any(removed.Contains)).ToArray())
                FinishTrial(trial,false,"Divine Intervention dismissed trial attackers");
            PruneRaidPawns();
            return removed.Count>0;
        }

        private bool AwakenCompanions(Map map)
        {
            bool changed=false;
            int limit=LevelLimit;
            foreach(var pawn in Colonists())
            {
                if(pawn==hero || pawn.MapHeld!=map || pawn.health?.hediffSet.GetBrain()==null) continue;
                int before=pawn.GetPsylinkLevel();
                if(before>=limit) continue;
                pawn.ChangePsylinkLevel(1,false);
                if(pawn.GetPsylinkLevel()>before) changed=true;
            }
            return changed;
        }

        private bool EnlightenCompanions()
        {
            bool changed=false;
            foreach(var p in Colonists())
            {
                if(p==hero || p.skills==null) continue;
                foreach(var s in p.skills.skills)
                {
                    if(s.TotallyDisabled || s.Level>=20) continue;
                    // Level includes aptitude on read but writes the underlying skill.
                    int next=Math.Min(20,Math.Min(20,s.Level+2)-s.Aptitude);
                    if(next<=s.GetLevel(false)) continue;
                    s.Level=next;
                    changed=true;
                }
            }
            return changed;
        }

        private static List<Pawn> Colonists() =>
            PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoLodgers.ToList();

        private bool RestoreColony()
        {
            bool changed=false;
            foreach(var p in Colonists())
            {
                var set=p.health.hediffSet;
                foreach(var missing in set.GetMissingPartsCommonAncestors().ToList())
                {
                    if(set.PartOrAnyAncestorHasDirectlyAddedParts(missing.Part))continue;
                    p.health.RestorePart(missing.Part);
                    changed=true;
                }
                foreach(var h in set.hediffs.ToList())
                {
                    // A signed contract is never a cure target, even for a new recruit.
                    if(!h.def.isBad || h is Hediff_MissingPart || h.def.pregnant ||
                        IsContractEffect(h) ||
                        h.def.countsAsAddedPartOrImplant || h is Hediff_AddedPart ||
                        !set.hediffs.Contains(h))continue;
                    p.health.RemoveHediff(h);
                    changed=true;
                }
            }
            return changed;
        }

        private static bool RejuvenateColony()
        {
            bool changed=false;
            const long target=21L*GenDate.TicksPerYear;
            foreach(var p in Colonists())
            {
                if(!p.ageTracker.Adult || p.ageTracker.AgeBiologicalTicks<=target)continue;
                p.ageTracker.AgeBiologicalTicks=target;
                changed=true;
            }
            return changed;
        }

        // Some expansion conditions carry no negative letter even when harmful.
        private static readonly HashSet<string> HarmfulConditions=new HashSet<string>{
            "ToxicFallout","PsychicDrone","VolcanicWinter","Eclipse","SolarFlare","HeatWave","ColdSnap","Flashstorm",
            "DeathPall","GrayPall","HateChantDrone","UnnaturalDarkness","BloodRain","UnnaturalHeat","NoxiousHaze",
            "VolcanicAsh","VolcanicDebris","LavaFlow","DarkenedSkies","DroughtInitial","Drought","HeatVentHeat",
            "DeepFreeze","GillRot","Planetkiller"
        };
        internal static bool HarmfulCondition(GameConditionDef def) =>
            HarmfulConditions.Contains(def.defName) || def.letterDef==LetterDefOf.NegativeEvent ||
            def.letterDef==LetterDefOf.ThreatBig || def.letterDef==LetterDefOf.ThreatSmall;

        private static bool RemoveConditions(Map map)
        {
            var conditions=new List<GameCondition>();
            map.gameConditionManager.GetAllGameConditionsAffectingMap(map,conditions);
            int count=0;
            foreach(var c in conditions.Distinct())
            {
                if(c.Expired || c.gameConditionManager==null || !HarmfulCondition(c.def))continue;
                c.End();
                count++;
            }
            return count>0;
        }

        private static bool EnrichSoil(Map map)
        {
            bool changed=false;
            var grid=map.terrainGrid;
            foreach(var cell in map.AllCells)
            {
                var terrain=grid.TerrainAt(cell);
                if(!terrain.IsSoil || !terrain.natural || terrain.IsWater || terrain==TerrainDefOf.SoilRich ||
                    grid.FoundationAt(cell)!=null || grid.UnderTerrainAt(cell)!=null || grid.TempTerrainAt(cell)!=null)continue;
                grid.SetTerrain(cell,TerrainDefOf.SoilRich);
                changed=true;
            }
            return changed;
        }
    }
}
