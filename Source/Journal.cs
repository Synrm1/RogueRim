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
            if (TrialShopLocked || !Here || !RoyalShop || RP<500 || !ModsConfig.RoyaltyActive) return false;
            int before=hero.GetPsylinkLevel();
            if (before>=LevelLimit) return false;
            hero.ChangePsylinkLevel(1,false);
            if(hero.GetPsylinkLevel()<=before) return false;
            if(Running("link") is TrialState trial) trial.linkBaseline+=hero.GetPsylinkLevel()-before;
            wallet.rp-=500; return true;
        }
        internal float NeuralHeat => hero?.psychicEntropy?.EntropyValue ?? 0f;
        internal int HeatCost => (int)Math.Round(NeuralHeat, MidpointRounding.AwayFromZero);
        internal bool CanEraseHeat => !TrialShopLocked && ModsConfig.RoyaltyActive && Here && RoyalShop &&
            NeuralHeat > 0f && HeatCost >= 0 && RP >= HeatCost;

        internal bool EraseHeat()
        {
            if (!CanEraseHeat) return false;
            int cost = HeatCost;
            hero.psychicEntropy.RemoveAllEntropy();
            if (NeuralHeat > 0f) return false;
            wallet.rp -= cost;
            return true;
        }

        internal bool Learn(AbilityDef def)
        {
            if (TrialShopLocked || !Here || !RoyalShop || Expanded || !ModsConfig.RoyaltyActive || !def.IsPsycast || def.level<=0 ||
                PermanentCast(def) || def.level>hero.GetPsylinkLevel() || RP<def.level*200 || hero.abilities.GetAbility(def)!=null) return false;
            hero.abilities.GainAbility(def);
            if(hero.abilities.GetAbility(def)==null) return false;
            boughtPsycasts.Add(def.defName);
            wallet.rp-=def.level*200; return true;
        }
        internal void DebugAction(string name)
        {
            if (!Prefs.DevMode || Live!=this) return;
            switch(name)
            {
                case "Fill RP": wallet.rp=MP; break;
                case "+1,000 MP": wallet.mp+=1000; break;
                case "End life": outcome="Dev mode"; RecordDeath(hero); break;
                case "Empire": Story(ModEndings.Empire); break;
                case "Deserters": Story(ModEndings.Deserters); break;
                default: Story(name); break;
            }
        }
    }

    public sealed partial class RogueTab
    {
        private Vector2 journal;
        private Vector2 storyScroll;
        private bool showTrials;

        private void DrawStories(Rect area)
        {
            var stories=StoryGoal.All.Where(s=>s.Enabled).ToList();
            var contracts=Contract.All.Where(c=>ModsConfig.AnomalyActive && owner.Signed(c)).ToList();
            var optional=owner.OptionalEndings.ToList();
            var expanded=VqeLine.All.Where(line=>line.Enabled).ToList();
            bool empire=ModEndings.HasEmpire, deserters=ModEndings.HasDeserters;
            int extra=deserters ? 24 : 0;
            var full=new Rect(0,0,area.width-18,Math.Max(area.height,stories.Count*82+42+extra+contracts.Count*40+optional.Count*60+expanded.Count*60));
            Widgets.BeginScrollView(area,ref storyScroll,full);
            RogueUI.Label(new Rect(0,0,full.width,36),"Prestige "+owner.PrestigeCount+"   ·   "+owner.PrestigeBonus+" permanent MP earnings   ·   "+owner.CycleProgress+
                (owner.CycleComplete?"   ·   Ready between lives in Legacy":"   ·   Complete each required ending"),RogueUI.Gold);
            void Price(float top,int amount) => RogueUI.Label(new Rect(full.width-200,top,186,24),
                "+"+owner.PreviewMP(amount).ToString("N0")+" permanent MP",RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
            float y=40;
            foreach(var story in stories)
            {
                bool royal=story.name=="Royal ascent" && (empire || deserters);
                var row=new Rect(0,y,full.width,78+(royal ? extra : 0));
                Widgets.DrawBoxSolid(row,RogueUI.Panel);
                RogueUI.Label(new Rect(12,y+4,row.width-218,24),story.name+(owner.WonThisCycle(story) ? "  ·  Complete" : "  ·  Needed")+
                    (owner.HasEnding(story) ? "  ·  Trait and quest slots earned" : "  ·  First win gives +1 trait slot and +1 quest slot"),RogueUI.Cyan);
                if(royal)
                {
                    RogueUI.Label(new Rect(12,y+27,row.width-218,23),empire ?
                        "Empire  ·  Royal Parade  ·  "+owner.BranchPreview(true) : story.Unlock(owner),Color.white);
                    Price(y+27,story.reward);
                    if(deserters)
                    {
                        RogueUI.Label(new Rect(12,y+50,row.width-218,23),"Deserters  ·  Destroy the flagship  ·  "+owner.BranchPreview(false),Color.white);
                        Price(y+50,ModEndings.DeserterReward);
                    }
                    RogueUI.Label(new Rect(12,y+50+extra,row.width-24,23),deserters ?
                        "Either branch begins a new life and counts for prestige. Both share the same slot rewards." :
                        "Begins a new life  ·  Permanent psylink level "+owner.LinkLevel,RogueUI.Muted);
                    y+=82+extra;
                    continue;
                }
                Price(y+4,story.reward);
                RogueUI.Label(new Rect(12,y+27,row.width-24,23),story.objective,Color.white);
                string unlock=story.Unlock(owner);
                string fate=story.endsLife ? "Begins a new life" : "Current life continues";
                RogueUI.Label(new Rect(12,y+50,row.width-24,23),fate+(unlock==""?"":"  ·  "+unlock),RogueUI.Muted);
                y+=82;
            }
            foreach(var entry in optional)
            {
                Widgets.DrawBoxSolid(new Rect(0,y,full.width,56),RogueUI.Panel);
                RogueUI.Label(new Rect(12,y+4,full.width-218,24),entry.Value.Truncate(full.width-230),RogueUI.Cyan);
                Price(y+4,ModEndings.Reward);
                RogueUI.Label(new Rect(12,y+27,full.width-24,23),"Optional  ·  No trait or quest slots  ·  Begins a new life"+
                    (owner.WonOptional(entry.Key) ? "  ·  Completed" : ""),RogueUI.Muted);
                y+=60;
            }
            foreach(var line in expanded)
            {
                var row=new Rect(0,y,full.width,56);
                Widgets.DrawBoxSolid(row,RogueUI.Panel);
                int count=line.stages.Count(owner.CompletedStage);
                int earned=line.stages.Where(owner.CompletedStage).Sum(s=>s.reward);
                string progress=count==line.stages.Length ? "Complete" : count+" / "+line.stages.Length;
                RogueUI.Label(new Rect(12,y+4,full.width-265,24),line.name+"  ·  "+progress,RogueUI.Cyan);
                RogueUI.Label(new Rect(full.width-252,y+4,238,24),earned+" / 250 base permanent MP",RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
                RogueUI.Label(new Rect(12,y+27,full.width-24,23),"Vanilla Quests Expanded  ·  Optional  ·  Hover for stage rewards",RogueUI.Muted);
                string stages=string.Join("\n",line.stages.Select(s=>(owner.CompletedStage(s) ? "Complete  ·  " : "")+
                    s.label+"  +"+s.reward+" permanent MP"));
                TooltipHandler.TipRegion(row,stages+"\n\nBase rewards before prestige. Each stage pays once this life. Side quests grant no MP.");
                y+=60;
            }
            foreach(var c in contracts)
            {
                RogueUI.Label(new Rect(10,y,full.width-20,36),c.name+"  ·  All colonists  ·  "+c.effect+"  ·  "+owner.ContractProgress(c),RogueUI.Gold);
                y+=40;
            }
            Widgets.EndScrollView();
        }

        private void DrawQuests(float width,float height)
        {
            float tab=width/2;
            if(RogueUI.Button(new Rect(0,0,tab-3,35),"Story quests",selected:!showTrials)) showTrials=false;
            if(RogueUI.Button(new Rect(tab,0,tab,35),"Rogue Trials",selected:showTrials)) showTrials=true;
            var area=new Rect(0,45,width,height-45);
            if(showTrials) DrawTrials(area);
            else DrawStories(area);
        }

        private void History(Rect r)
        {
            var list=owner.History;
            var heading=new Rect(0,0,r.width,34);
            RogueUI.Label(heading,"Colony Legacy  ·  Evaluated after 60 days  ·  Hover for rewards",RogueUI.Cyan);
            TooltipHandler.TipRegion(heading,"All Colony Legacy rewards grant permanent MP. Companions must survive 60 days in the colony."+
                "\n\n+10 MP per survivor\n+25 MP per colonist with a level 20 skill\n+25 MP per married couple"+
                "\n+100 MP per colony-born child raised to adulthood\n+20 MP per close friend (mutual opinion +75)"+
                "\n+100 MP for average companion mood above 80%\n\nSolo or together"+
                "\n+100 MP for the last 60 days without a companion death\n+250 MP for surviving five years"+
                "\n\nHover over a past life to see its breakdown.");
            r.yMin+=38;
            if(list.Count==0){ RogueUI.Label(r,"Your first life is still in progress.",RogueUI.Muted); return; }
            var inner=new Rect(0,0,r.width-18,Math.Max(r.height,70*list.Count));
            Widgets.BeginScrollView(r,ref journal,inner);
            for(int i=0;i<list.Count;i++)
            {
                var row=new Rect(0,i*70,inner.width,66);
                Widgets.DrawBoxSolid(row,RogueUI.Panel);
                var entry=list[list.Count-1-i].Split(new[]{'\n'},3);
                RogueUI.Label(row.ContractedBy(8),string.Join("\n",entry.Take(2)),Color.white);
                if(entry.Length>2) TooltipHandler.TipRegion(row,entry[2]);
            }
            Widgets.EndScrollView();
        }
        private void Psychic(Rect r)
        {
            if(!owner.RoyalShop) {RogueUI.Label(r,"Complete Royal ascent to unlock psylinks, psycasts and Erase Heat.",RogueUI.Muted);return;}
            int level=owner.Hero.GetPsylinkLevel(), cap=owner.LevelLimit;
            RogueUI.Label(new Rect(0,0,r.width-210,38),"Psylink level "+level+(cap==int.MaxValue?"":" / "+cap)+"  ·  "+owner.LinkLevel+" permanent",RogueUI.Cyan,GameFont.Medium);
            if(RogueUI.Button(new Rect(r.width-210,0,208,38),"+1 this life · 500 RP",owner.Here && level<cap && owner.RP>=500))
                owner.LevelUp();
            float heat = owner.NeuralHeat;
            int cost = owner.HeatCost;
            string amount = heat > 0f && heat < .01f ? "<0.01" : heat.ToString("0.##");
            string hint = !owner.Here ? "Open the protagonist’s map to erase neural heat." :
                heat <= 0f ? "No neural heat to erase." :
                cost > owner.RP ? "You need " + (cost - owner.RP) + " more RP to erase all neural heat." :
                "Clear all neural heat at 1 RP per heat, rounded to the nearest RP. Half points round up.";
            Widgets.DrawBoxSolid(new Rect(0,46,r.width,42),RogueUI.Panel);
            RogueUI.Label(new Rect(10,46,r.width-226,42),"Neural heat  ·  " + amount,RogueUI.Muted);
            if (RogueUI.Button(new Rect(r.width-210,48,208,38),"Erase Heat · " + cost + " RP",owner.CanEraseHeat,hint:hint))
                owner.EraseHeat();
            Rect view=new Rect(0,98,r.width,r.height-98);
            if(RogueRun.Expanded){RogueUI.Label(view,cap==0?"Could not read the VPE level limit.":"Learn powers in Vanilla Psycasts Expanded.",RogueUI.Muted);return;}
            var defs=DefDatabase<AbilityDef>.AllDefs.Where(d=>d.IsPsycast && d.level>0).OrderBy(d=>d.level).ThenBy(d=>d.label).ToList();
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
                if(RogueUI.Button(new Rect(row.xMax-150,row.y+3,146,34),owner.PermanentCast(a)?"Permanent":owned?"This life":a.level*200+" RP",
                    !owned && !owner.PermanentCast(a) && owner.Here && a.level<=level && owner.RP>=a.level*200,
                    hint:owner.PermanentCast(a)?"Earned through Royal Ascent.":"RP purchases last for this life only.")) owner.Learn(a);
            }
            Widgets.EndScrollView();
        }
        private void Dev(Rect r)
        {
            if(!Prefs.DevMode)return;
            RogueUI.Label(new Rect(0,0,r.width,42),"Test actions change this save. Story endings award permanent MP and can end this life.",RogueUI.Gold);
            int i=0;
            var actions=new[]{"Fill RP","+1,000 MP"}
                .Concat(StoryGoal.All.Where(s=>s.Enabled).Select(s=>s.name=="Royal ascent" && ModEndings.HasEmpire ? "Empire" : s.name));
            if(ModEndings.HasDeserters) actions=actions.Append("Deserters");
            actions=actions.Append("End life");
            foreach(var name in actions)
            {
                var rect=new Rect(i%2*r.width/2,54+(i/2)*52,r.width/2-6,44);
                i++;
                if(!RogueUI.Button(rect,name)) continue;
                if(i<=2) owner.DebugAction(name);
                else
                {
                    var run=owner;
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Simulate "+name+" in this save?",()=>run.DebugAction(name)));
                }
            }
        }
    }
}
