using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    internal static partial class RogueUI
    {
        internal const float GeneListsWidth=134;
        internal static void GeneListsButton(float x,float y,RogueRun run,bool permanent,Action refresh)
        {
            int count=(permanent ? run.endoDraft : run.xenoDraft).genes.Count;
            if(Button(new Rect(x,y,GeneListsWidth-6,30),count==0 ? "Gene lists" : "Gene lists · "+count,
                selected:count>0,hint:"Use + beside a gene to build a list. Save, load or buy the selection here."))
                Find.WindowStack.Add(new GeneListWindow(run,permanent,refresh));
        }

        internal static void GeneListToggle(Rect row,GeneList draft,GeneDef gene)
        {
            bool added=draft.genes.Contains(gene.defName);
            if(Button(new Rect(45,row.y+6,30,30),added ? "−" : "+",selected:added,
                hint:added ? "Remove from the current gene list." : "Add to the current gene list without buying."))
            {
                if(added) draft.genes.Remove(gene.defName);
                else draft.genes.Add(gene.defName);
            }
        }
    }

    internal sealed class GeneListWindow : Window
    {
        private readonly RogueRun run;
        private readonly bool permanent;
        private readonly Action refresh;
        private readonly GeneList draft;
        private List<string> owned;
        private readonly string unit;
        private GeneOrder order;
        private string notice;
        private Vector2 savedScroll,selectionScroll;
        public override Vector2 InitialSize=>new Vector2(Math.Min(810,UI.screenWidth-24),Math.Min(536,UI.screenHeight-30));

        internal GeneListWindow(RogueRun run,bool permanent,Action refresh)
        {
            this.run=run;
            this.permanent=permanent;
            this.refresh=refresh;
            draft=permanent ? run.endoDraft : run.xenoDraft;
            unit=permanent ? " MP" : " RP";
            forcePause=true;
            absorbInputAroundWindow=true;
            doCloseX=true;
            closeOnAccept=false;
            if(permanent) layer=WindowLayer.Super;
        }

        private void Confirm(string prompt,string action,Action apply)
        {
            var dialog=Dialog_MessageBox.CreateConfirmation(prompt,apply);
            dialog.buttonAText=action;
            dialog.layer=layer;
            Find.WindowStack.Add(dialog);
        }

        private void Load(GeneList list)
        {
            UI.UnfocusCurrentTextField();
            draft.name=list.name;
            draft.genes=list.genes.Distinct().ToList();
            selectionScroll=Vector2.zero;
            order=null;
            notice=null;
        }

        private void Save(GeneList existing)
        {
            var saved=draft.Copy();
            void Store()
            {
                if(existing==null) run.GeneLists.Add(saved);
                else run.GeneLists[run.GeneLists.IndexOf(existing)]=saved;
                notice="Saved “"+saved.name+"”.";
            }
            if(existing==null) Store();
            else Confirm("Replace “"+existing.name+"” with the current selection?","Overwrite",Store);
        }

        private void Saved(Rect area)
        {
            var lists=run.GeneLists;
            var input=new Rect(0,area.y,area.width-100,32);
            draft.name=Widgets.TextField(input,draft.name,40);
            if(draft.name=="") RogueUI.Label(input.ContractedBy(5),"List name",RogueUI.Muted);
            string name=draft.name.Trim();
            var match=lists.FirstOrDefault(l=>string.Equals(l.name,name,StringComparison.OrdinalIgnoreCase));
            if(RogueUI.Button(new Rect(input.xMax+5,area.y,95,32),match==null?"Save":"Overwrite",
                name!="" && draft.genes.Count>0)) Save(match);

            var view=new Rect(0,area.y+42,area.width,area.height-42);
            var inner=new Rect(0,0,view.width-18,Math.Max(view.height,lists.Count*42));
            savedScroll.y=Mathf.Clamp(savedScroll.y,0,inner.height-view.height);
            Widgets.BeginScrollView(view,ref savedScroll,inner);
            if(lists.Count==0) RogueUI.Label(new Rect(4,0,inner.width-8,70),"Name your selection and save it for future lives.",RogueUI.Muted);
            for(int i=0;i<lists.Count;i++)
            {
                var list=lists[i];
                var rect=new Rect(0,i*42,inner.width-37,37);
                string caption=list.name.Truncate(rect.width-58)+" · "+list.genes.Count;
                if(RogueUI.Button(rect,caption,selected:list==match,hint:"Load “"+list.name+"” into the selection. No points are spent.")) Load(list);
                if(RogueUI.Button(new Rect(rect.xMax+5,rect.y+2,32,32),"×",hint:"Delete saved list"))
                    Confirm("Delete saved gene list “"+list.name+"”?","Delete",()=>lists.Remove(list));
            }
            Widgets.EndScrollView();
        }

        private void Selection(Rect area)
        {
            owned??=run.OwnedGeneIds(permanent);
            if(RogueUI.Button(new Rect(area.xMax-192,area.y,114,32),"Use owned",owned.Count>0,
                hint:permanent ? "Select your reserved endogenes." : "Select your current xenogenes."))
                Load(new GeneList { genes=owned });
            if(RogueUI.Button(new Rect(area.xMax-72,area.y,72,32),"Clear",draft.genes.Count>0 || draft.name!=""))
                Load(new GeneList());
            RogueUI.Label(new Rect(area.x,area.y,area.width-198,32),"Selection · "+draft.genes.Count,RogueUI.Cyan);
            order??=run.ReviewGenes(draft,permanent);
            var view=new Rect(area.x,area.y+42,area.width,area.height-42);
            var inner=new Rect(0,0,view.width-18,Math.Max(view.height,order.lines.Count*42));
            selectionScroll.y=Mathf.Clamp(selectionScroll.y,0,inner.height-view.height);
            Widgets.BeginScrollView(view,ref selectionScroll,inner);
            if(draft.genes.Count==0)
                RogueUI.Label(new Rect(6,0,inner.width-12,70),"Click + beside a gene in the shop, load a saved list or choose Use owned.",RogueUI.Muted);
            string remove=null;
            int first=Math.Max(0,(int)(selectionScroll.y/42));
            for(int i=first;i<Math.Min(order.lines.Count,first+view.height/42+2);i++)
            {
                var line=order.lines[i];
                var row=new Rect(0,i*42,inner.width,39);
                RogueUI.GeneRow(row,i);
                if(line.gene!=null) ShopFilters.GeneIcon(new Rect(4,row.y+3,32,32),line.gene);
                string name=line.gene==null ? line.id : ShopFilters.GeneName(line.gene);
                string cost=line.note ?? line.price+unit;
                float split=row.width*.57f;
                RogueUI.Label(new Rect(41,row.y,split-44,39),name.Truncate(split-44),Color.white);
                var status=new Rect(split,row.y,row.width-split-44,39);
                RogueUI.Label(status,cost.Truncate(status.width),line.owned ? RogueUI.Muted :
                    line.note!=null ? ColorLibrary.RedReadable : permanent ? RogueUI.Gold : RogueUI.Cyan,GameFont.Small,TextAnchor.MiddleRight);
                TooltipHandler.TipRegion(new Rect(0,row.y,row.width-40,39),()=>name+"  ·  "+cost+"\n"+line.gene?.DescriptionFull,line.id.GetHashCode());
                if(RogueUI.Button(new Rect(row.xMax-35,row.y+4,30,31),"×",hint:"Remove from selection")) remove=line.id;
            }
            Widgets.EndScrollView();
            if(remove!=null)
            {
                draft.genes.Remove(remove);
                order=run.ReviewGenes(draft,permanent);
                notice=null;
            }
        }

        private void Checkout()
        {
            var reviewed=order;
            string action=permanent ? "Reserve" : "Buy";
            string prompt=permanent
                ? "Reserve "+reviewed.total+" MP for "+reviewed.additions.Count+" endogenes? Your starting balance will be "+(reviewed.balance-reviewed.total)+" RP."
                : "Spend "+reviewed.total+" RP on "+reviewed.additions.Count+" xenogenes for this life?";
            Confirm(prompt,action,()=>
            {
                bool success=run.BuyGeneList(draft,permanent,reviewed);
                notice=success ? (permanent ? "Reserved " : "Spent ")+reviewed.total+unit+"." : "Selection changed or unavailable. Review the list.";
                order=null;
                owned=null;
                refresh();
            });
        }

        public override void DoWindowContents(Rect area)
        {
            RogueUI.Label(new Rect(0,0,area.width-32,32),"Gene lists  /  "+(permanent ? "Endogenes" : "Xenogenes"),RogueUI.Cyan,GameFont.Medium);
            RogueUI.Label(new Rect(0,34,area.width,30),"Saved lists work in both shops. Click a list to load it. Owned genes are skipped.",RogueUI.Muted);
            float split=area.width*.38f;
            Saved(new Rect(0,76,split-12,area.height-162));
            Selection(new Rect(split,76,area.width-split,area.height-162));
            string summary=order.error ?? notice ?? (permanent ? "MP reservations reduce next life’s starting RP." : "Each new xenogene increases the next price by 20%.");
            RogueUI.Label(new Rect(0,area.yMax-80,area.width,32),summary.Truncate(area.width),order.error==null ? RogueUI.Muted : RogueUI.Gold);
            var info=new Rect(0,area.yMax-40,area.width-265,40);
            string balance=order.balance+unit+" available  ·  Metabolism "+order.before+" → "+order.after;
            RogueUI.Label(info,balance.Truncate(info.width),RogueUI.Muted);
            string label=order.additions.Count==0 ? "No new genes" : (permanent ? "Reserve " : "Buy ")+order.additions.Count+" · "+order.total+unit;
            if(RogueUI.Button(new Rect(area.xMax-255,info.y,255,40),label,order.Ready)) Checkout();
        }
    }
}
