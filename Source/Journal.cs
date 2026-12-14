using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal static bool Expanded => ModsConfig.IsActive("VanillaExpanded.VPsycastsE");
        internal int LevelLimit
        {
            get
            {
                if (!Expanded) return 6;
                var mod=AccessTools.TypeByName("VanillaPsycastsExpanded.PsycastsMod");
                var settings=mod?.GetField("Settings")?.GetValue(null);
                var limit=settings?.GetType().GetField("maxLevel")?.GetValue(settings);
                return limit is int cap ? (cap<=0 ? int.MaxValue : cap) : 0;
            }
        }
        internal bool LevelUp()
        {
            if (!Here || !RoyalShop || RP<500 || !ModsConfig.RoyaltyActive) return false;
            int before=hero.GetPsylinkLevel();
            if (before>=LevelLimit) return false;
            hero.ChangePsylinkLevel(1,false);
            if(hero.GetPsylinkLevel()<=before) return false;
            wallet.rp-=500; return true;
        }
        internal bool Learn(AbilityDef def)
        {
            if (!Here || !RoyalShop || Expanded || !ModsConfig.RoyaltyActive || !def.IsPsycast || def.level<=0 ||
                def.level>hero.GetPsylinkLevel() || RP<def.level*200 || hero.abilities.GetAbility(def)!=null) return false;
            hero.abilities.GainAbility(def);
            if(hero.abilities.GetAbility(def)==null) return false;
            wallet.rp-=def.level*200; return true;
        }
        internal void DebugAction(string name)
        {
            if (!Prefs.DevMode || Live!=this) return;
            switch(name)
            {
                case "Fill RP": wallet.rp=MP; break;
                case "+1,000 MP": wallet.mp+=1000; break;
                case "Reset cooldowns": ready.Clear(); killReady=0; killsAtStart=PawnKills; break;
                case "End life": outcome="Dev mode"; RecordDeath(hero); break;
                default: Story(name); break;
            }
        }
    }

    public sealed partial class RogueTab
    {
        private Vector2 journal;
        private void DrawQuests(float width,float height)
        {
            var timed=Find.QuestManager.ActiveQuestsListForReading.Where(RogueRun.Major).ToList();
            float w=width-18;
            var full=new Rect(0,0,w,Math.Max(height,84+Math.Max(1,timed.Count)*38+Goal.All.Length*50));
            Widgets.BeginScrollView(new Rect(0,0,width,height),ref objectiveScroll,full);
            RogueUI.Label(new Rect(0,0,w,36),"Major quests",RogueUI.Cyan,GameFont.Medium);
            float y=38;
            if(timed.Count==0) RogueUI.Label(new Rect(8,y,w-8,36),"No timed quests available.",RogueUI.Muted);
            foreach(var q in timed)
            {
                Rect row=new Rect(0,y,w,36);
                Widgets.DrawBoxSolid(row,RogueUI.Panel);
                RogueUI.Label(new Rect(10,y,w-235,36),(q.name ?? "Quest").Truncate(w-235),Color.white);
                RogueUI.Label(new Rect(w-220,y,110,36),q.EverAccepted?"Active":"Offered",RogueUI.Muted);
                RogueUI.Label(new Rect(w-110,y,110,36),"+"+RogueRun.Reward(q.points)+" RP",RogueUI.Gold);
                TooltipHandler.TipRegion(row,q.points.ToString("0.###")+" threat points · RP is limited by available capacity.");
                y+=38;
            }
            if(timed.Count==0)y+=38;
            RogueUI.Label(new Rect(0,y,w,40),"Minor quests",RogueUI.Cyan,GameFont.Medium);
            y+=40;
            int n=0;
            foreach(var g in Goal.All)
            {
                int rest=owner.Remaining(g.key);
                string progress=rest<0?"Complete":rest>0?"Ready in "+Math.Ceiling(rest/(double)GenDate.TicksPerDay)+"d":
                    g.key=="ally"?owner.Progress(g.key)+" factions":owner.Progress(g.key)+" / "+g.target;
                Rect row=new Rect(0,y,w,47);
                Widgets.DrawBoxSolid(row,n++%2==0?RogueUI.Panel:RogueUI.Surface);
                RogueUI.Label(new Rect(10,y,w-236,23),g.title,Color.white);
                RogueUI.Label(new Rect(10,y+22,w-236,22),g.task,RogueUI.Muted,GameFont.Tiny);
                RogueUI.Label(new Rect(w-220,y,129,46),progress,RogueUI.Muted);
                RogueUI.Label(new Rect(w-90,y,90,46),"+"+g.reward+" RP",RogueUI.Gold);
                TooltipHandler.TipRegion(row,g.days<0?"Once this life":g.days>0?g.days+" day cooldown":g.key=="ally"?"Once per faction":"Repeats each year");
                y+=50;
            }
            Widgets.EndScrollView();
        }
        private void History(Rect r)
        {
            var list=owner.History;
            if(list.Count==0){ RogueUI.Label(r,"Your first life is still in progress.",RogueUI.Muted); return; }
            var inner=new Rect(0,0,r.width-18,Math.Max(r.height,70*list.Count));
            Widgets.BeginScrollView(r,ref journal,inner);
            for(int i=0;i<list.Count;i++)
            {
                var row=new Rect(0,i*70,inner.width,66);
                Widgets.DrawBoxSolid(row,RogueUI.Panel);
                RogueUI.Label(row.ContractedBy(8),list[list.Count-1-i],Color.white);
            }
            Widgets.EndScrollView();
        }
        private void Psychic(Rect r)
        {
            if(!owner.RoyalShop) {RogueUI.Label(r,"Complete Royal ascent to unlock psylinks and psycasts.",RogueUI.Muted);return;}
            int level=owner.Hero.GetPsylinkLevel(), cap=owner.LevelLimit;
            RogueUI.Label(new Rect(0,0,r.width-210,38),"Psylink level "+level+(cap==int.MaxValue?"":" / "+cap),RogueUI.Cyan,GameFont.Medium);
            if(RogueUI.Button(new Rect(r.width-210,0,208,38),"Gain a level · 500 RP",owner.Here && level<cap && owner.RP>=500))
                owner.LevelUp();
            if(RogueRun.Expanded){RogueUI.Label(r,cap==0?"Could not read the VPE level limit.":"Learn powers in Vanilla Psycasts Expanded.",RogueUI.Muted);return;}
            var defs=DefDatabase<AbilityDef>.AllDefs.Where(d=>d.IsPsycast && d.level>0).OrderBy(d=>d.level).ThenBy(d=>d.label).ToList();
            Rect view=new Rect(0,48,r.width,r.height-48);
            Rect full=new Rect(0,0,r.width-18,Math.Max(view.height,defs.Count*43));
            Widgets.BeginScrollView(view,ref journal,full);
            int i=0;
            foreach(var a in defs)
            {
                Rect row=new Rect(0,43*i++,full.width,40);
                Widgets.DrawBoxSolid(row,RogueUI.Panel);
                RogueUI.Label(new Rect(10,row.y,row.width-166,40),"Level "+a.level+"  ·  "+a.LabelCap,Color.white);
                TooltipHandler.TipRegion(row.LeftPart(.7f),a.description ?? a.label);
                bool owned=owner.Hero.abilities.GetAbility(a)!=null;
                if(RogueUI.Button(new Rect(row.xMax-150,row.y+3,146,34),owned?"Known":a.level*200+" RP",
                    !owned && owner.Here && a.level<=level && owner.RP>=a.level*200)) owner.Learn(a);
            }
            Widgets.EndScrollView();
        }
        private void Dev(Rect r)
        {
            if(!Prefs.DevMode)return;
            RogueUI.Label(new Rect(0,0,r.width,42),"Test actions change this save. Story endings award MP and can end this life.",RogueUI.Gold);
            int i=0;
            foreach(var name in new[]{"Fill RP","+1,000 MP","Reset cooldowns","Void awakening","Ship launch","Royal ascent","Archonexus","End life"})
            {
                var rect=new Rect(i%2*r.width/2,54+(i/2)*52,r.width/2-6,44);
                i++;
                if(!RogueUI.Button(rect,name)) continue;
                if(i<=3) owner.DebugAction(name);
                else
                {
                    var run=owner;
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Simulate "+name+" in this save?",()=>run.DebugAction(name)));
                }
            }
        }
    }
}
