using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class Wallet : IThingHolder
    {
        internal ThingOwner<Thing> vault;
        internal HashSet<string> contracts = new HashSet<string>();
        public Wallet() { vault = new ThingOwner<Thing>(this); }
        public IThingHolder ParentHolder => null;
        public ThingOwner GetDirectlyHeldThings() => vault;
        public void GetChildHolders(List<IThingHolder> children) => ThingOwnerUtility.AppendThingHoldersFromThings(children,vault);

        private void SaveLegacy()
        {
            Scribe_Deep.Look(ref vault,"subSpaceVault",this);
            Scribe_Collections.Look(ref contracts,"contracts",LookMode.Value);
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            if (vault == null) vault = new ThingOwner<Thing>(this);
            if (contracts == null) contracts = new HashSet<string>();
        }

        internal void ReassignVaultIds()
        {
            // A new Game has its own ID sequence, even when the objects survive.
            foreach (var item in ThingOwnerUtility.GetAllThingsRecursively(this,false))
                if (item.def.HasThingIDNumber) item.thingIDNumber = Find.UniqueIDsManager.GetNextThingID();
        }
    }

    public sealed partial class RogueRun
    {
        internal bool VaultOpen => VaultSlots>0;
        internal int VaultSlots => wallet?.shipLaunches ?? 0;
        internal ThingOwner<Thing> Stored => wallet.vault;
        internal bool VaultAccessible => VaultOpen && !ChallengeActive("sealed") && hero != null && !hero.Dead && memory == null && !changingWorld;
        internal const int VaultRepairCost = 100;

        internal string VaultRepairBlock(Thing item)
        {
            if (!VaultAccessible || openingPending || item==null || item.Destroyed || item.Spawned || !Stored.Contains(item))
                return "Item unavailable.";
            if (!item.def.useHitPoints || item.HitPoints<=0) return "This item cannot be repaired.";
            if (item.HitPoints>=item.MaxHitPoints) return "Already at full durability.";
            if (TrialShopLocked) return "Purchases suspended by "+ShopRestriction.title+".";
            if (wallet.rp<VaultRepairCost) return "You need "+(VaultRepairCost-wallet.rp)+" more RP.";
            return null;
        }

        internal bool RepairVaultItem(Thing item)
        {
            if (VaultRepairBlock(item)!=null) return false;
            int maximum=item.MaxHitPoints;
            item.HitPoints=maximum;
            if (item.HitPoints!=maximum) return false;
            wallet.rp-=VaultRepairCost;
            return true;
        }

        internal IEnumerable<Thing> Carried()
        {
            if (!VaultAccessible) yield break;
            foreach (var t in hero.equipment.AllEquipmentListForReading) yield return t;
            foreach (var t in hero.apparel.WornApparel) yield return t;
            foreach (var t in hero.inventory.innerContainer) yield return t;
        }

        internal string VaultReminder()
        {
            if(!VaultAccessible || Stored.Count>=VaultSlots) return null;
            int free=VaultSlots-Stored.Count;
            var valuable=Carried().Where(t=>t!=null && !t.Destroyed && !t.Spawned && !(t is Pawn))
                .Select(t=>new { item=t, value=t.MarketValue*t.stackCount })
                .Where(x=>x.value>=500 || x.item.def.HasComp<CompUniqueWeapon>() ||
                    (x.item.TryGetQuality(out var quality) && quality>=QualityCategory.Masterwork))
                .OrderByDescending(x=>x.value).ToList();
            if(valuable.Count==0) return null;
            string names=string.Join(", ",valuable.Take(2).Select(x=>x.item.LabelCap));
            if(valuable.Count>2) names+=" and "+(valuable.Count-2)+" more";
            return (free==1 ? "1 vault slot is free." : free+" vault slots are free.")+
                " You’ll lose "+names+" unless you store "+(valuable.Count==1 ? "it." : "them.");
        }

        internal bool TransferVault(Thing t,bool deposit)
        {
            if (!VaultAccessible || t==null || t.Destroyed || t.Spawned) return false;
            if (!deposit)
                return Stored.Contains(t) && Stored.TryTransferToContainer(t,hero.inventory.innerContainer,true);
            if (Stored.Count>=VaultSlots || !Carried().Contains(t) || t is Pawn) return false;
            return Stored.TryAddOrTransfer(t,false);
        }

    }

    public sealed partial class RogueTab
    {
        private Vector2 packScroll,vaultScroll;
        private void Vault(Rect area)
        {
            if(owner.ChallengeActive("sealed"))
            {
                RogueUI.Label(area,"Sealed Vault  ·  Storage, repairs and withdrawals are disabled for this life. Your items are safe.",RogueUI.Gold);
                return;
            }
            RogueUI.Label(new Rect(0,0,area.width-218,36),"Sub Space Vault  ·  "+owner.Stored.Count+" / "+owner.VaultSlots,RogueUI.Cyan,GameFont.Medium);
            RogueUI.Label(new Rect(area.width-215,0,215,36),"+1 slot per Ship Launch",RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
            RogueUI.Label(new Rect(0,40,area.width,42),"Only stored items survive death. Repair a full stack for "+RogueRun.VaultRepairCost+" RP. Withdrawals go to your inventory.",RogueUI.Muted);
            float half=(area.width-12)/2;
            var carried=owner.Carried().ToList();
            var stored=owner.Stored.ToList();
            VaultColumn(new Rect(0,88,half,area.height-125),carried,true,ref packScroll);
            VaultColumn(new Rect(half+12,88,half,area.height-125),stored,false,ref vaultScroll);
            RogueUI.Label(new Rect(0,area.height-34,area.width,32),feedback,RogueUI.Gold);
        }
        private void VaultColumn(Rect area,List<Thing> items,bool deposit,ref Vector2 pos)
        {
            Widgets.DrawBoxSolid(new Rect(area.x,area.y,area.width,32),RogueUI.Surface);
            RogueUI.Label(new Rect(area.x+10,area.y,area.width-16,32),deposit?"Equipped and carried":"Stored across lives",RogueUI.Cyan);
            var view=new Rect(area.x,area.y+36,area.width,area.height-36);
            bool compact=!deposit && view.width-18<380;
            float stride=compact ? 86 : 48;
            var full=new Rect(0,0,view.width-18,Math.Max(view.height,items.Count*stride));
            pos.y=Mathf.Clamp(pos.y,0,full.height-view.height);
            Widgets.BeginScrollView(view,ref pos,full);
            if(items.Count==0) RogueUI.Label(new Rect(10,0,full.width-10,50),deposit?"Nothing carried.":"Vault empty.",RogueUI.Muted);
            for(int i=0;i<items.Count;i++)
            {
                Thing item=items[i];
                float y=i*stride;
                Widgets.DrawBoxSolid(new Rect(0,y,full.width,stride-3),RogueUI.Panel);
                Widgets.ThingIcon(new Rect(5,y+5,34,34),item);
                bool durable=!deposit && item.def.useHitPoints;
                float buttonsY=y+(compact ? 44 : 5);
                var transfer=new Rect(full.width-96,buttonsY,91,35);
                var repair=new Rect(transfer.x-142,buttonsY,137,35);
                float right=compact ? full.width : durable ? repair.x : transfer.x;
                var label=new Rect(45,y,right-50,45);
                string name=item.LabelCap;
                var title=new Rect(label.x,y,label.width,durable ? 24 : 45);
                RogueUI.Label(title,name.Truncate(title.width),Color.white);
                TooltipHandler.TipRegion(label,name);
                if(durable)
                {
                    int max=item.MaxHitPoints;
                    RogueUI.Label(new Rect(label.x,y+23,label.width,20),item.HitPoints+" / "+max+" HP",
                        item.HitPoints<max ? RogueUI.Gold : RogueUI.Muted,GameFont.Tiny);
                    string blocked=owner.VaultRepairBlock(item);
                    if(RogueUI.Button(repair,"Repair · "+RogueRun.VaultRepairCost+" RP",blocked==null,
                        hint:blocked ?? "Restore this entire slot to full durability. The item stays in the vault."))
                        feedback=owner.RepairVaultItem(item) ? item.LabelCap+" repaired for "+RogueRun.VaultRepairCost+" RP." : "Repair unavailable.";
                }
                bool space=!deposit || owner.Stored.Count<owner.VaultSlots;
                if(RogueUI.Button(transfer,deposit?(space?"Store":"Full"):"Withdraw",space && owner.VaultAccessible))
                    feedback=owner.TransferVault(item,deposit) ? name+(deposit?" stored.":" returned to inventory.") : "Transfer unavailable.";
            }
            Widgets.EndScrollView();
        }
    }
}
