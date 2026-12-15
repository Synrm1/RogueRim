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
        internal bool ship, nexus;
        internal int vaultExtras;
        internal ThingOwner<Thing> vault;
        internal HashSet<string> contracts = new HashSet<string>();
        public Wallet() { vault = new ThingOwner<Thing>(this); }
        public IThingHolder ParentHolder => null;
        public ThingOwner GetDirectlyHeldThings() => vault;
        public void GetChildHolders(List<IThingHolder> children) => ThingOwnerUtility.AppendThingHoldersFromThings(children,vault);

        private void SaveLegacy()
        {
            Scribe_Values.Look(ref ship,"shipMilestone");
            Scribe_Values.Look(ref nexus,"nexusMilestone");
            Scribe_Values.Look(ref vaultExtras,"vaultExtras");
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
        internal bool VaultOpen => wallet?.ship == true;
        internal int VaultSlots => VaultOpen ? 1 + wallet.vaultExtras : 0;
        internal ThingOwner<Thing> Stored => wallet.vault;
        internal bool VaultAccessible => VaultOpen && hero != null && !hero.Dead && memory == null && !changingWorld;
        internal const int VaultPrice = 500;

        internal void BuyVaultSlot()
        {
            if (!VaultOpen || changingWorld || MP < VaultPrice || (memory==null && !VaultAccessible)) return;
            wallet.mp -= VaultPrice;
            wallet.vaultExtras++;
            wallet.rp = Math.Min(MP,RP);
        }

        internal IEnumerable<Thing> Carried()
        {
            if (!VaultAccessible) yield break;
            foreach (var t in hero.equipment.AllEquipmentListForReading) yield return t;
            foreach (var t in hero.apparel.WornApparel) yield return t;
            foreach (var t in hero.inventory.innerContainer) yield return t;
        }

        internal bool TransferVault(Thing t,bool deposit)
        {
            if (!VaultAccessible || t==null || t.Destroyed || t.Spawned) return false;
            if (!deposit)
                return Stored.Contains(t) && Stored.TryTransferToContainer(t,hero.inventory.innerContainer,true);
            if (Stored.Count>=VaultSlots || !Carried().Contains(t) || t is Pawn) return false;
            return Stored.TryAddOrTransfer(t,false);
        }

        internal void ConfirmVaultSlot(WindowLayer layer)
        {
            int cap=MP-VaultPrice;
            string loss=RP>cap ? "\nYou will lose "+(RP-cap)+" RP above the new limit." : "";
            var dialog=Dialog_MessageBox.CreateConfirmation("Permanently add one vault slot for 500 MP?\n\nSlots    "+VaultSlots+
                " → "+(VaultSlots+1)+"\nRP limit    "+MP+" → "+cap+loss,BuyVaultSlot);
            dialog.layer=layer;
            Find.WindowStack.Add(dialog);
        }
    }

    public sealed partial class RogueTab
    {
        private Vector2 packScroll,vaultScroll;
        private void Vault(Rect area)
        {
            RogueUI.Label(new Rect(0,0,area.width-218,36),"Sub Space Vault  ·  "+owner.Stored.Count+" / "+owner.VaultSlots,RogueUI.Cyan,GameFont.Medium);
            if(RogueUI.Button(new Rect(area.width-210,0,210,36),"Add slot · 500 MP",owner.MP>=500))
                owner.ConfirmVaultSlot(WindowLayer.Dialog);
            RogueUI.Label(new Rect(0,40,area.width,42),"Only stored items survive death. One stack uses one slot. Withdrawals go to your inventory.",RogueUI.Muted);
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
            var full=new Rect(0,0,view.width-18,Math.Max(view.height,items.Count*48));
            Widgets.BeginScrollView(view,ref pos,full);
            if(items.Count==0) RogueUI.Label(new Rect(10,0,full.width-10,50),deposit?"Nothing carried.":"Vault empty.",RogueUI.Muted);
            for(int i=0;i<items.Count;i++)
            {
                Thing item=items[i];
                float y=i*48;
                Widgets.DrawBoxSolid(new Rect(0,y,full.width,45),RogueUI.Panel);
                Widgets.ThingIcon(new Rect(5,y+5,34,34),item);
                var label=new Rect(45,y,full.width-145,45);
                string name=item.LabelCap;
                RogueUI.Label(label,name.Truncate(label.width),Color.white);
                TooltipHandler.TipRegion(label,name);
                bool space=!deposit || owner.Stored.Count<owner.VaultSlots;
                if(RogueUI.Button(new Rect(full.width-96,y+5,91,35),deposit?(space?"Store":"Full"):"Withdraw",space && owner.VaultAccessible))
                    feedback=owner.TransferVault(item,deposit) ? name+(deposit?" stored.":" returned to inventory.") : "Transfer unavailable.";
            }
            Widgets.EndScrollView();
        }
    }
}
