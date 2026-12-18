using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    // Only main-story roots qualify. Match definitions rather than translated
    // quest titles, which can also change each time a quest is generated.
    internal sealed class VqeLine
    {
        internal sealed class Stage
        {
            internal readonly string root, label;
            internal readonly int reward, occurrence;
            internal Stage(string root,string label,int reward,int occurrence=1)
            {
                this.root=root;
                this.label=label;
                this.reward=reward;
                this.occurrence=occurrence;
            }
        }

        internal readonly string name;
        internal readonly Stage[] stages;
        private readonly string package;
        private VqeLine(string mod,string name,params Stage[] stages)
        {
            package="vanillaquestsexpanded."+mod;
            this.name=name;
            this.stages=stages;
        }
        internal bool Enabled => ModsConfig.IsActive(package);
        internal static readonly VqeLine[] All={
            new VqeLine("generator","The Generator",
                new Stage("VQE_PrototypeARC","ARC prototype",25),
                new Stage("VQE_AbandonedARC","Abandoned ARC",50),
                new Stage("VQE_AncientARC","Ancient ARC",75),
                new Stage("VQE_InventorShelter","Inventor’s shelter",100)),
            new VqeLine("cryptoforge","Cryptoforge",
                new Stage("VQE_Cryptoforge_Chapter1","Scanning for the Cryptoforge",25),
                new Stage("VQE_Cryptoforge_Chapter2","Cryptoforge stern",50),
                new Stage("VQE_Cryptoforge_Chapter3","Cryptoforge bow",50),
                new Stage("VQE_Cryptoforge_Chapter4","Legendary cryptoforge",125)),
            new VqeLine("deadlife","Operation Deadlife",
                new Stage("VQE_Deadlife_AncientSilo","First ancient silo",25),
                new Stage("VQE_Deadlife_AncientSilo","Second ancient silo",50,2),
                new Stage("VQE_Deadlife_AncientSilo","Third ancient silo",75,3),
                new Stage("VQE_Deadlife_AncientICBMLaunchSite","Ancient ICBM launch site",100)),
            new VqeLine("ancients","Ancients",
                new Stage("VQE_AncientLabComplex","Supersoldier lab",15),
                new Stage("VQE_ArchiteControlVault","Intercepted supersoldier vault",30),
                new Stage("VQE_SpliceframeBlacksite","Infested supersoldier lab",45),
                new Stage("VQE_InhibitorResearchLab","Reconnaissance request",60),
                new Stage("VQE_ArchiteArraySite","Final assignment",100)),
            new VqeLine("dronefactory","Drone Factory",
                new Stage("VQE_DroneScrapyard","Drone scrapyard",50),
                new Stage("VQE_DroneStockpile","Drone emergence",75),
                new Stage("VQE_DroneFactory","The drone factory",125))
        };

        private static readonly Dictionary<string,VqeLine> ByRoot=All
            .SelectMany(line=>line.stages.Select(s=>s.root).Distinct().Select(root=>(root,line)))
            .ToDictionary(pair=>pair.root,pair=>pair.line);

        internal static VqeLine For(Quest q)
        {
            var root=q.root;
            if(root==null || !ByRoot.TryGetValue(root.defName,out var line))return null;
            return string.Equals(root.modContentPack?.PackageIdPlayerFacing,line.package,StringComparison.OrdinalIgnoreCase)
                ? line : null;
        }
    }

    public sealed partial class RogueRun
    {
        // This belongs to the current world. The wallet carries only earned MP to the next life.
        private Dictionary<string,int> expandedQuestWins=new Dictionary<string,int>();
        internal bool CompletedStage(VqeLine.Stage stage) =>
            expandedQuestWins.TryGetValue(stage.root,out int wins) && wins>=stage.occurrence;

        private void CompleteExpandedQuest(Quest quest,VqeLine line)
        {
            // The quest hook and the periodic scan can see the same successful quest.
            // A repeated root is a new milestone only for the three required silos.
            if(!settled.Add(quest.id))return;
            var stage=line.stages.FirstOrDefault(s=>s.root==quest.root.defName && !CompletedStage(s));
            if(stage==null)return;
            expandedQuestWins[stage.root]=stage.occurrence;
            int amount=EarnMP(stage.reward);
            Messages.Message(line.name+"  ·  "+stage.label+"  ·  +"+amount+" permanent MP",
                MessageTypeDefOf.PositiveEvent,false);
        }
    }
}
