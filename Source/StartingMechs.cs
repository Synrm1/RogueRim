using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    internal enum MechTier { Basic=0, Standard=1, High=2, Ultra=3, Custom=4 }

    internal sealed class StarterMech
    {
        internal readonly ThingDef race;
        internal readonly PawnKindDef kind;
        internal readonly MechTier tier;
        internal readonly int bandwidth;
        internal readonly string research;
        internal string Id => race.defName;
        internal string Name => race.LabelCap;
        internal string PriceKey => "mech/"+Id;
        internal int Price => RogueMod.Settings.MechPrice(this);

        private StarterMech(ThingDef race,PawnKindDef kind,MechTier tier,int bandwidth,string research)
        {
            this.race=race;
            this.kind=kind;
            this.tier=tier;
            this.bandwidth=bandwidth;
            this.research=research;
        }

        internal static MechTier TierFor(RecipeDef recipe)
        {
            // Only the recipe's direct gates count. Following the whole research tree
            // would misclassify custom techs that happen to require vanilla mechtech.
            MechTier tier=MechTier.Custom;
            void Include(ResearchProjectDef project)
            {
                MechTier candidate;
                switch(project?.defName)
                {
                    case "BasicMechtech": candidate=MechTier.Basic; break;
                    case "StandardMechtech": candidate=MechTier.Standard; break;
                    case "HighMechtech": candidate=MechTier.High; break;
                    case "UltraMechtech": candidate=MechTier.Ultra; break;
                    default: return;
                }
                if(tier==MechTier.Custom || candidate>tier) tier=candidate;
            }
            Include(recipe.researchPrerequisite);
            if(recipe.researchPrerequisites!=null)
                foreach(var project in recipe.researchPrerequisites) Include(project);
            return tier;
        }

        // Use the game's live mech gestation catalog, including modded recipes.
        // No completed research is required in the world that is being left behind.
        internal static List<StarterMech> Catalog()
        {
            var choices=new Dictionary<string,StarterMech>();
            if(ModsConfig.BiotechActive)
            foreach(var recipe in MechanitorUtility.MechRecipes)
            {
                if(recipe==null || recipe.mechResurrection)continue;
                try
                {
                    var race=recipe.ProducedThingDef;
                    if(race?.race?.IsMechanoid!=true || !race.HasComp<CompOverseerSubject>())continue;
                    var kind=race.race.AnyPawnKind;
                    if(kind==null)continue;
                    var tier=TierFor(recipe);
                    // Several gestators may produce the same model. Prefer the
                    // lowest known vanilla research gate to an unclassified copy.
                    if(choices.TryGetValue(race.defName,out var prior) && prior.tier<=tier)continue;
                    float cost=race.GetStatValueAbstract(StatDefOf.BandwidthCost);
                    if(!float.IsFinite(cost) || cost<0)continue;
                    string gate=recipe.researchPrerequisite?.LabelCap.ToString() ??
                        recipe.researchPrerequisites?.FirstOrDefault()?.LabelCap.ToString() ?? "No research gate";
                    choices[race.defName]=new StarterMech(race,kind,tier,Mathf.CeilToInt(cost),gate);
                }
                catch(Exception ex)
                {
                    Log.WarningOnce("[Rim Rogue] Skipping mech recipe "+recipe.defName+": "+ex.Message,recipe.shortHash+891740);
                }
            }
            return choices.Values.OrderBy(m=>m.tier).ThenBy(m=>m.bandwidth).ThenBy(m=>m.Name).ToList();
        }

        internal bool Matches(string term) => (Name+" "+Id+" "+tier+" "+research+" "+race.modContentPack?.Name)
            .IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
    }

    // Each copy records its purchase price. A settings change cannot turn a
    // refund into a profit or make a previously selected squad unaffordable.
    public sealed class MechOrder : IExposable
    {
        internal string model;
        internal int paid;
        public void ExposeData()
        {
            Scribe_Values.Look(ref model,"model");
            Scribe_Values.Look(ref paid,"paid");
        }
    }

    public sealed partial class Wallet
    {
        internal List<MechOrder> startingMechs=new List<MechOrder>();

        private void SaveStartingMechs()
        {
            Scribe_Collections.Look(ref startingMechs,"startingMechs",LookMode.Deep);
            if(Scribe.mode!=LoadSaveMode.PostLoadInit)return;
            startingMechs??=new List<MechOrder>();
            startingMechs.RemoveAll(order=>order==null || order.model.NullOrEmpty() || order.paid<1);
        }
    }

    public sealed partial class RogueRun
    {
        // Both Mechhive paths already settle once per victory. This also credits
        // victories from saves made before NanoMachine Points existed.
        internal int NanoTotal => wallet?.mechhiveWins ?? 0;
        internal int NanoAvailable => Math.Max(0,NanoTotal-wallet.startingMechs.Sum(order=>order.paid));
        private bool startingMechsPending;

        internal bool AddStartingMech(StarterMech model)
        {
            if(!Between || !MechanitorUnlocked || !wallet.startWithMechlink || model==null)return false;
            int cost=model.Price;
            if(cost<1 || cost>NanoAvailable)return false;
            wallet.startingMechs.Add(new MechOrder{model=model.Id,paid=cost});
            return true;
        }

        internal void RemoveStartingMech(string id)
        {
            if(!Between || !MechanitorUnlocked)return;
            int index=wallet.startingMechs.FindLastIndex(o=>o.model==id);
            if(index>=0)wallet.startingMechs.RemoveAt(index);
        }

        private void DeployStartingMechs()
        {
            // Start after arrival so pods, custom maps and scenario-owned mechs
            // have settled. Never queue another deployment when loading a save.
            startingMechsPending=false;
            if(!MechanitorUnlocked || !wallet.startWithMechlink)return;
            var catalog=StarterMech.Catalog().ToDictionary(model=>model.Id);
            int failed=0;
            foreach(var order in wallet.startingMechs)
            {
                if(!catalog.TryGetValue(order.model,out var model) || !TryDeployMech(model))failed++;
            }
            if(failed>0)
                Messages.Message(failed+" starting mech(s) could not deploy. Check available bandwidth, the mechlink and installed mods. Points remain reserved and can be reclaimed between lives.",
                    MessageTypeDefOf.CautionInput,false);
        }

        private bool TryDeployMech(StarterMech model)
        {
            if(hero.mechanitor==null || hero.mechanitor.TotalBandwidth-hero.mechanitor.UsedBandwidth<model.bandwidth)
                return false;
            Pawn mech=null;
            bool linked=false;
            try
            {
                mech=PawnGenerator.GeneratePawn(new PawnGenerationRequest(model.kind,Faction.OfPlayer,
                    PawnGenerationContext.NonPlayer,forceGenerateNewPawn:true));
                if(mech==null || !MechanitorUtility.CanControlMech(hero,mech).Accepted)return false;
                if(!GenPlace.TryPlaceThing(mech,hero.Position,hero.Map,ThingPlaceMode.Near))return false;
                hero.relations.AddDirectRelation(PawnRelationDefOf.Overseer,mech);
                linked=MechanitorUtility.GetOverseer(mech)==hero;
                return linked;
            }
            catch(Exception ex)
            {
                Log.Warning("[Rim Rogue] Could not deploy "+model.Id+". "+ex);
                return false;
            }
            finally
            {
                if(!linked && mech!=null && !mech.Destroyed)mech.Destroy(DestroyMode.Vanish);
            }
        }
    }
}
