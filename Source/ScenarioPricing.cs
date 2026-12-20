using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    internal sealed class Start
    {
        internal ScenarioDef def;
        internal int price, people;
        internal string info;

        internal static bool Selectable(ScenarioDef d) => d?.scenario!=null &&
            d.defName!="RimRogue" && d.defName!="Tutorial" && d.defName!="NakedBrutality";

        static T Read<T>(ScenPart p,string field) => (T)AccessTools.Field(p.GetType(),field).GetValue(p);
        static FactionDef Faction(List<ScenPart> parts)
        {
            var player=parts.OfType<ScenPart_PlayerFaction>().FirstOrDefault();
            return (player==null ? null : Read<FactionDef>(player,"factionDef")) ?? FactionDefOf.PlayerColony;
        }

        // Mirror starting research, independent of technology learned in the previous world.
        static double Research(List<ScenPart> parts,FactionDef faction)
        {
            var granted=new HashSet<ResearchProjectDef>();
            void Grant(ResearchProjectDef project)
            {
                if(project==null || !granted.Add(project) || project.prerequisites==null) return;
                foreach(var prerequisite in project.prerequisites) Grant(prerequisite);
            }
            if(faction.startingResearchTags!=null)
                foreach(var project in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
                    if(faction.startingResearchTags.Any(project.HasTag)) Grant(project);
            foreach(var part in parts.OfType<ScenPart_StartingResearch>()) Grant(Read<ResearchProjectDef>(part,"project"));
            return granted.Sum(p=>(double)Math.Max(0,p.Cost));
        }

        internal static List<Start> Available()
        {
            var solo=DefDatabase<ScenarioDef>.GetNamed("RimRogue").scenario.AllParts.ToList();
            var baseline=Faction(solo);
            double research=Research(solo,baseline);
            var result=new List<Start>();
            foreach(var d in DefDatabase<ScenarioDef>.AllDefs)
            {
                if(!Selectable(d) || Filters.Blocked(d)) continue;
                try
                {
                    var parts=d.scenario.AllParts.ToList();
                    var setup=parts.OfType<ScenPart_ConfigPage_ConfigureStartingPawnsBase>().FirstOrDefault();
                    if(setup==null) continue;
                    int pawns=(int)AccessTools.Property(setup.GetType(),"TotalPawnCount").GetValue(setup);
                    if(pawns<1) continue;
                    var choice=new Start{def=d,people=pawns};
                    choice.Estimate(parts,baseline.techLevel,research);
                    result.Add(choice);
                }
                catch(Exception e) { Log.Warning("[Rim Rogue] Cannot preview "+d.defName+" — "+e.Message); }
            }
            return result.OrderBy(s=>s.price).ToList();
        }

        static string Signed(double n) => n.ToString("+#,0;-#,0;0")+" MP";
        static string Line(string label,double n) => label+"   ·   "+Signed(n).Colorize(RogueUI.Cyan)+"\n";

        void Estimate(List<ScenPart> parts,TechLevel soloTech,double soloResearch)
        {
            var faction=Faction(parts);
            double cash=0, goods=0, modifiers=0;
            var notes=new List<string>();
            void Adjust(string label,double amount)
            {
                double adjustment=Math.Round(amount,MidpointRounding.AwayFromZero);
                if(adjustment==0 || !double.IsFinite(adjustment)) return;
                modifiers+=adjustment;
                notes.Add(label+" "+Signed(adjustment));
            }
            foreach(var p in parts)
            {
                if(p is ScenPart_StartingThing_Defined || p is ScenPart_ScatterThings)
                {
                    var thing=Read<ThingDef>(p,"thingDef");
                    if(thing==null) continue;
                    int count=Math.Max(0,Read<int>(p,"count"));
                    if(thing==ThingDefOf.Silver) { cash+=count; continue; }
                    var material=Read<ThingDef>(p,"stuff") ?? (thing.MadeFromStuff ? GenStuff.DefaultStuffFor(thing) : null);
                    var quality=Read<QualityCategory?>(p,"quality") ?? QualityCategory.Normal;
                    goods+=count*(double)StatDefOf.MarketValue.Worker.GetValue(StatRequest.For(thing,material,quality),true);
                }
                else if(p is ScenPart_StartingAnimal)
                    goods+=(double)(Read<PawnKindDef>(p,"animalKind")?.race?.BaseMarketValue ?? 0)*Math.Max(0,Read<int>(p,"count"));
                else if(p is ScenPart_StartingMech)
                    goods+=Read<PawnKindDef>(p,"mechKind")?.race?.BaseMarketValue ?? 0;
                else Modifier(p,Adjust);
            }

            double companions=100d*(people-1);
            double wealth=Math.Ceiling((cash+Math.Max(0,goods))/10);
            double tech=faction.techLevel==TechLevel.Undefined ? 0 : 50*((int)faction.techLevel-(int)soloTech);
            double points=Research(parts,faction);
            double research=Math.Round((points-soloResearch)/25,MidpointRounding.AwayFromZero);
            double total=companions+wealth+tech+research+modifiers;
            price=(int)Math.Clamp(total,0,int.MaxValue);
            info=($"Temporary reservation   ·   {price:N0} MP").Colorize(RogueUI.Gold)+"\n"+
                Line($"{people} starting pawn{(people==1?"":"s")}  ·  {people-1} extra",companions)+
                Line($"{cash:N0} silver + {goods:N1} in supplies",wealth)+
                Line("Technology  ·  "+faction.techLevel,tech)+
                Line($"Research  ·  {points:N0} vs. {soloResearch:N0} solo",research)+
                Line("Scenario modifiers",modifiers);
            if(notes.Count>0) info+=string.Join("  ·  ",notes).Colorize(RogueUI.Muted)+"\n";
            if(total<0) info+="Discounts stop at 0 MP.\n";
            info+="\n"+def.scenario.GetFullInformationText();
        }

        void Modifier(ScenPart p,Action<string,double> adjust)
        {
            if(p is ScenPart_ConfigPage_ConfigureStartingPawns_KindDefs kinds && kinds.kindCounts!=null)
            {
                foreach(var entry in kinds.kindCounts)
                    if(entry.kindDef?.techHediffsRequired!=null)
                        foreach(var implant in entry.kindDef.techHediffsRequired)
                            if(implant!=null) adjust(implant.label,entry.count*implant.BaseMarketValue/10d);
            }
            else if(p is ScenPart_PlayerPawnsArriveMethod && Read<PlayerPawnsArriveMethod>(p,"method")==PlayerPawnsArriveMethod.Gravship)
                adjust("Gravship",250);
            else if(p is ScenPart_PursuingMechanoids) adjust("Mechanoid pursuit",-150);
            else if(p is ScenPart_AutoActivateMonolith) adjust("Forced monolith activation",-75);
            else if(p is ScenPart_DisallowBuilding) adjust("Banned building",-25);
            else if(p is ScenPart_PawnModifier)
            {
                if(Read<PawnGenerationContext>(p,"context")==PawnGenerationContext.NonPlayer) return;
                double chance=Mathf.Clamp01(Read<float>(p,"chance"));
                // Rebirth restores the protagonist's own traits and refills their needs.
                double companions=(people-1)*chance;
                if(p is ScenPart_ForcedHediff && Read<HediffDef>(p,"hediff") is HediffDef h)
                {
                    int value=h.defName=="CryptosleepSickness" ? -6 : h.defName=="Malnutrition" ? -10 : h.isBad ? -25 : 50;
                    adjust(h.label,people*chance*value);
                }
                else if(p is ScenPart_ForcedTrait && Read<TraitDef>(p,"trait") is TraitDef trait)
                {
                    int degree=Read<int>(p,"degree");
                    var data=trait.degreeDatas?.FirstOrDefault(d=>d.degree==degree);
                    if(data!=null) adjust(data.label,companions*25*Math.Sign(RogueRun.TraitPrice(trait,data)));
                }
                else if(p is ScenPart_SetNeedLevel && Read<NeedDef>(p,"need") is NeedDef need)
                    adjust(need.label,companions*20*(Read<FloatRange>(p,"levelRange").Average-.5));
                else if(p is ScenPart_Naked) adjust("Naked start",-10*people*chance);
            }
            else if(p is ScenPart_StatFactor && Read<StatDef>(p,"stat") is StatDef stat)
            {
                double delta=Math.Clamp(Read<float>(p,"factor")-1d,-1,2);
                if(HigherBetter.Contains(stat.defName)) adjust(stat.label,100*delta);
                if(LowerBetter.Contains(stat.defName)) adjust(stat.label,-100*delta);
            }
            else if(p is ScenPart_IncidentBase incident && incident.Incident is IncidentDef d)
            {
                int sign=EventOffer.MatchesEvent(d,true) ? 1 : EventOffer.MatchesEvent(d,false) ? -1 : 0;
                bool disabled=p is ScenPart_DisableIncident;
                adjust((disabled ? "Disabled " : "")+d.label,sign*(disabled ? -50 : 50));
            }
            else if(p is ScenPart_PermaGameCondition || p is ScenPart_GameCondition)
            {
                bool permanent=p is ScenPart_PermaGameCondition;
                var condition=permanent ? Read<GameConditionDef>(p,"gameCondition") : p.def?.gameCondition;
                if(condition==null) return;
                int sign=RogueRun.HarmfulCondition(condition) ? -1 : condition.letterDef==LetterDefOf.PositiveEvent ? 1 : 0;
                adjust(condition.label,sign*(permanent ? 150 : Math.Clamp(Read<float>(p,"durationDays")*5,0,150)));
            }
        }

        // RimWorld has no universal direction of benefit for stats (e.g. body size).
        static readonly HashSet<string> HigherBetter=new HashSet<string>{
            "WorkSpeedGlobal","MoveSpeed","ResearchSpeed","ConstructionSpeed","MiningSpeed","MiningYield",
            "PlantHarvestYield","PlantWorkSpeed","GlobalLearningFactor","ImmunityGainSpeed","InjuryHealingFactor",
            "RestRateMultiplier","CarryingCapacity","MedicalTendQuality","MedicalOperationSuccessChance",
            "ShootingAccuracyPawn","MeleeHitChance","MeleeDodgeChance","TradePriceImprovement","RecruitPrisonerChance"
        };
        static readonly HashSet<string> LowerBetter=new HashSet<string>{
            "HungerRateMultiplier","RestFallRateFactor","MentalBreakThreshold","IncomingDamageFactor",
            "Flammability","ToxicSensitivity","FoodPoisonChance","AimingDelayFactor","MeleeCooldownFactor"
        };
    }
}
