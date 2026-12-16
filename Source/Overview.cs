using System;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueTab
    {
        private enum Section { Overview, Items, Events, Xenogenes, Psycasts, Vault, Miracle, Quests, History, Dev }
        private Section page;
        private Vector2 bodyScroll;
        private static readonly Section[] sections = (Section[])Enum.GetValues(typeof(Section));

        private void Select(Section section)
        {
            page = section;
            journal = Vector2.zero;
            feedback = "";
            offers = null;
            bodyScroll = Vector2.zero;
        }

        public override void DoWindowContents(Rect rect)
        {
            if (owner == null || owner != Current.Game.GetComponent<RogueRun>()) return;
            RogueUI.Header(new Rect(0, 0, rect.width, 80), owner, "RIM ROGUE  /  ARCHOTECH IMPRINT");
            int count = sections.Length - (ModsConfig.BiotechActive ? 0 : 1) - (ModsConfig.RoyaltyActive ? 0 : 1) - (Prefs.DevMode ? 0 : 1);
            if (!owner.VaultOpen) count--;
            float cell = rect.width / count;
            int index = 0;
            foreach (var section in sections)
            {
                if (section == Section.Psycasts && !ModsConfig.RoyaltyActive || section == Section.Dev && !Prefs.DevMode) continue;
                if (section == Section.Xenogenes && !ModsConfig.BiotechActive) continue;
                if (section == Section.Vault && !owner.VaultOpen) continue;
                if (RogueUI.Button(new Rect(index++ * cell, 88, cell - 3, 34), section.ToString(), selected: page == section)) Select(section);
            }
            var viewport = new Rect(0, 132, rect.width, rect.height - 132);
            bool compact = viewport.height < 340 || viewport.width < 540;
            var area = new Rect(0, 0, Math.Max(540, viewport.width - (compact ? 18 : 0)), Math.Max(340, viewport.height - (viewport.width < 540 ? 18 : 0)));
            if (compact) Widgets.BeginScrollView(viewport, ref bodyScroll, area);
            else GUI.BeginGroup(viewport);
            if (owner.TrialShopLocked && (page==Section.Items || page==Section.Events || page==Section.Xenogenes || page==Section.Psycasts))
                RogueUI.Label(area,"Purchases suspended by "+owner.ActiveTrial.title+". See Quests → Rogue Trials.",RogueUI.Gold);
            else switch (page)
            {
                case Section.Overview: DrawOverview(area); break;
                case Section.Items: DrawShop(area.width, area.height); break;
                case Section.Events: DrawEvents(area); break;
                case Section.Xenogenes: DrawGenes(area); break;
                case Section.History: History(area); break;
                case Section.Dev: Dev(area); break;
                case Section.Psycasts: Psychic(area); break;
                case Section.Vault: Vault(area); break;
                case Section.Miracle: DrawMiracle(area); break;
                case Section.Quests: DrawQuests(area.width, area.height); break;
            }
            if (compact) Widgets.EndScrollView(); else GUI.EndGroup();
        }

        private void DrawMiracle(Rect area)
        {
            float half=(area.width-10)/2;
            void Balance(float x,string label,int value,Color tint)
            {
                var box=new Rect(x,0,half,92);
                Widgets.DrawBoxSolid(box,RogueUI.Panel);
                Widgets.DrawBoxSolid(new Rect(x,0,half,3),tint);
                RogueUI.Label(new Rect(x+16,10,half-32,30),label,RogueUI.Muted);
                RogueUI.Label(new Rect(x+16,39,half-32,42),value.ToString("N0"),tint,GameFont.Medium);
            }
            Balance(0,"Available Miracle Points",owner.MiraclePoints,RogueUI.Gold);
            Balance(half+10,"Maximum Miracle Points",owner.MaximumMiraclePoints,RogueUI.Cyan);
            RogueUI.Label(new Rect(12,106,area.width-24,32),"Earning Miracle Points",RogueUI.Cyan,GameFont.Medium);
            RogueUI.Label(new Rect(12,144,area.width-24,65),
                "Each prestige adds 1 Miracle Point to your maximum, plus 1 for every full 10,000 Max Points sacrificed in that prestige. "+
                "Your Miracle Points refill at the start of every life, including forced reincarnation.",RogueUI.Muted,GameFont.Small,TextAnchor.UpperLeft);
            var empty=new Rect(0,224,area.width,area.height-224);
            Widgets.DrawBoxSolid(empty,RogueUI.Panel);
            RogueUI.Label(empty,"No miracles are available to purchase yet.",RogueUI.Muted,GameFont.Small,TextAnchor.MiddleCenter);
        }

        private Vector2 skillScroll;
        private void DrawOverview(Rect r)
        {
            var hero = owner.Hero;
            if (hero == null) return;
            Widgets.DrawBoxSolid(new Rect(0,0,r.width,54),RogueUI.Panel);
            RogueUI.Label(new Rect(14,0,90,54),"Traits",RogueUI.Cyan,GameFont.Medium);
            string traits=string.Join(", ",hero.story.traits.allTraits.Select(t=>t.LabelCap));
            var traitRect=new Rect(106,0,r.width-120,54);
            RogueUI.Label(traitRect,traits.Length==0 ? "No traits" : traits.Truncate(traitRect.width),RogueUI.Muted);
            if (traits.Length>0) TooltipHandler.TipRegion(traitRect,traits);

            RogueUI.Label(new Rect(12,62,r.width-24,34),"Skills",RogueUI.Cyan,GameFont.Medium);
            var skills=hero.skills.skills.Where(s=>!s.TotallyDisabled).OrderByDescending(s=>s.Level).ToList();
            int rows=Math.Max(1,(skills.Count+1)/2);
            var view=new Rect(0,102,r.width,r.height-152);
            float rowHeight=Mathf.Clamp(view.height / rows,40f,58f);
            bool overflow=rows*rowHeight>view.height;
            var inside=new Rect(0,0,r.width-(overflow?18:0),Math.Max(view.height,rows*rowHeight));
            float column=(inside.width-12)/2;
            Widgets.BeginScrollView(view,ref skillScroll,inside);
            for(int i=0;i<skills.Count;i++)
            {
                var skill=skills[i];
                float x=(i/rows)*(column+12), y=i%rows*rowHeight;
                var row=new Rect(x,y,column,rowHeight-4);
                Widgets.DrawBoxSolid(row,RogueUI.Panel);
                RogueUI.Label(new Rect(x+12,y,column-92,row.height-6),skill.def.LabelCap,Color.white);
                RogueUI.PassionIcon(new Rect(row.xMax-67,row.center.y-13,20,20),skill.passion);
                RogueUI.Label(new Rect(row.xMax-48,y,35,row.height-6),skill.Level.ToString(),RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
                var bar=new Rect(x+12,row.yMax-7,column-24,3);
                Widgets.DrawBoxSolid(bar,RogueUI.Surface);
                bar.width*=Mathf.Clamp01(skill.Level/20f);
                Widgets.DrawBoxSolid(bar,RogueUI.Cyan);
            }
            Widgets.EndScrollView();

            var action=new Rect(r.xMax-192,r.yMax-38,192,38);
            RogueUI.Label(new Rect(12,action.y,r.width-216,38),"Skip the between-lives menu and start a new life.",RogueUI.Muted);
            if(RogueUI.Button(action,"Force reincarnate",owner.CanForceReincarnate))
                ConfirmReincarnation();
        }

        private void ConfirmReincarnation()
        {
            var run=owner;
            if(run==null || !run.CanForceReincarnate)return;
            string prompt="End life "+run.Life+" and immediately begin life "+(run.Life+1)+"?\n\n"+
                "You will skip the between-lives menu and start alone at a random location. "+
                "Your usual progression carries over. Your colony and items outside the vault stay behind."+
                (run.ActiveTrial==null ? "" : "\n\nYour active trial will fail without a reward.");
            var dialog=Dialog_MessageBox.CreateConfirmation(prompt,()=>{
                if(!run.CanForceReincarnate)return;
                Find.MainTabsRoot.EscapeCurrentTab(false);
                run.ForceReincarnate();
            },true,"Force reincarnation");
            dialog.forcePause=true;
            Find.WindowStack.Add(dialog);
        }
    }
}
