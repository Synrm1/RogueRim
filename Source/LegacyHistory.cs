using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal string DepartureSummary()
        {
            var report=ProjectLegacy();
            string note="Colony Legacy now   +"+report.projected+" permanent MP";
            if(report.nextName!=null)
                note+="\n"+report.nextName+" qualifies in "+LegacyReport.DaysLeft(report.nextTicks)+".";
            int remaining=60*Day-(Now-started);
            if(remaining>0 && report.nextName==null)
                note+="\nColony Legacy opens in "+LegacyReport.DaysLeft(remaining)+".";
            if(ActiveCount>0)
                note+="\n"+ActiveCount+" unfinished trial"+(ActiveCount==1 ? "" : "s")+" will expire without rewards.";
            if(remaining>0 && wallet.contracts.Count>0)
                note+="\nUnfinished contracts pay nothing. "+LegacyReport.DaysLeft(remaining)+" left.";
            if(VaultOpen) note+="\nVault slots filled   "+Stored.Count+" / "+VaultSlots;
            return note;
        }
    }

    public sealed partial class RogueTab
    {
        private int expandedLife=-1, legacyPreviewTick=-1;
        private RogueRun legacyPreviewOwner;
        private RogueRun.LegacyReport legacyPreview;
        private bool showLegacyMembers=true;

        private const string LegacyRules=
            "Companions must survive at least 60 days in the colony. Each milestone counts once per companion this life."+
            "\n\nBase permanent MP"+
            "\n+15 survivor   ·   +30 after three years"+
            "\n+25 level 20 specialist   ·   +30 close friend (mutual opinion of 75 or more)"+
            "\n+25 per married pair of eligible companions"+
            "\n+50 raise a biological child to adulthood   ·   +100 colony-born child raised to adulthood"+
            "\n+25 mechanitor   ·   +50 psylink level 6"+
            "\n+15 rescue the downed protagonist   ·   +25 for 50 hostile kills"+
            "\n+100 when eligible companions average above 80% mood over ten days"+
            "\n\nSolo or together"+
            "\n+100 after 60 days without a companion death   ·   +250 after five years";

        private void DrawColonyHistory(Rect r)
        {
            int tick=Find.TickManager.TicksGame;
            if(legacyPreviewOwner!=owner || legacyPreview==null || legacyPreviewTick!=tick/60)
            {
                if(legacyPreviewOwner!=owner) { expandedLife=-1; showLegacyMembers=true; }
                legacyPreview=owner.ProjectLegacy();
                legacyPreviewOwner=owner;
                legacyPreviewTick=tick/60;
            }
            var report=legacyPreview;
            var header=new Rect(r.x,r.y,r.width,34);
            RogueUI.Label(header,"Colony Legacy  ·  Hover for rewards",RogueUI.Cyan);
            RogueUI.Label(header,"End now  +"+report.projected+" permanent MP",RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
            TooltipHandler.TipRegion(header,LegacyRules);
            r.yMin+=38;
            float width=r.width-18;
            var list=owner.History;
            // Lay out expanded details in the same scroll view so large memorials remain readable.
            var rows=new List<(Rect box,string text,int key,bool heading,Color color)>();
            float y=0;
            void Row(string text,Color color,bool heading=false,int key=-1)
            {
                float height=Math.Max(key>=0 ? 50 : 34,Text.CalcHeight(text,width-(key>=0 ? 74 : 24))+14);
                rows.Add((new Rect(0,y,width,height),text,key,heading,color));
                y+=height+4;
            }
            string current=(showLegacyMembers ? "−  " : "+  ")+"This life  ·  "+report.eligible+" eligible  ·  Peak population "+owner.PeakPopulation;
            if(report.nextName!=null)
                current+="\n"+report.nextName+" qualifies in "+RogueRun.LegacyReport.DaysLeft(report.nextTicks)+".";
            if(report.mood!=null)current+="\n"+report.mood;
            Row(current,RogueUI.Cyan,true);
            if(showLegacyMembers)
            {
                if(report.rewards.Count>0)
                    Row("Base permanent MP  ·  "+string.Join("  ·  ",report.rewards),RogueUI.Gold);
                else Row("Companions qualify after 60 days in the colony. Solo runs can earn survival rewards.",RogueUI.Muted);
                if(report.projected>report.total)Row("Earnings bonuses  +"+(report.projected-report.total)+" permanent MP",RogueUI.Gold);
                foreach(string member in report.people)Row(member,Color.white);
            }
            y+=6;
            for(int i=list.Count-1;i>=0;i--)
            {
                string entry=list[i];
                int first=entry.IndexOf('\n');
                int details=first<0 ? -1 : entry.IndexOf('\n',first+1);
                if(details<0) { Row(entry,RogueUI.Muted,false,i);continue; }
                bool open=expandedLife==i;
                Row((open ? "−  " : "+  ")+entry.Substring(0,details),RogueUI.Muted,true,i);
                if(open)Row(entry.Substring(details+1),Color.white);
            }
            Widgets.BeginScrollView(r,ref journal,new Rect(0,0,width,Math.Max(r.height,y)));
            foreach(var row in rows)
            {
                if(row.box.yMax<journal.y || row.box.y>journal.y+r.height)continue;
                Widgets.DrawBoxSolid(row.box,row.heading ? RogueUI.Surface : RogueUI.Panel);
                var caption=row.box.ContractedBy(10,5);
                if(row.key>=0)
                {
                    DrawRecord(row.box,row.key);
                    caption.xMin+=50;
                }
                RogueUI.Label(caption,row.text,row.color);
                if(!row.heading)continue;
                Widgets.DrawHighlightIfMouseover(row.box);
                if(!Widgets.ButtonInvisible(row.box))continue;
                if(row.key<0) showLegacyMembers=!showLegacyMembers;
                else expandedLife=expandedLife==row.key ? -1 : row.key;
            }
            Widgets.EndScrollView();
        }
    }
}
