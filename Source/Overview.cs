using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueTab
    {
        private enum Section { Overview, Items, Events, Xenogenes, Psycasts, Vault, Miracle, Quests, History, Dev }
        private Section page;
        private static readonly Section[] sections = (Section[])Enum.GetValues(typeof(Section));
        private readonly Vector2[] bodyScroll = new Vector2[sections.Length];

        private bool VisibleSection(Section section)
        {
            switch(section)
            {
                case Section.Dev: return Prefs.DevMode;
                case Section.Xenogenes: return ModsConfig.BiotechActive;
                case Section.Psycasts: return ModsConfig.RoyaltyActive && owner.RoyalShop;
                case Section.Vault: return owner.VaultOpen;
                case Section.Miracle: return owner.PrestigeFeaturesUnlocked;
                default: return true;
            }
        }

        private void Select(Section section)
        {
            page = section;
            if(section==Section.Quests) showTrials=true;
            feedback = "";
            offers = null;
        }

        public override void DoWindowContents(Rect rect)
        {
            if (owner == null || owner != Current.Game.GetComponent<RogueRun>()) return;
            if(!VisibleSection(page)) Select(Section.Overview);
            var sky = page switch
            {
                Section.Items => itemView switch
                {
                    ItemView.Favorites => RogueUI.Sky.Favorites,
                    ItemView.Recent => RogueUI.Sky.Recent,
                    _ => RogueUI.Sky.Items
                },
                Section.Psycasts => RogueUI.Sky.Psycasts,
                Section.Xenogenes => RogueUI.GeneSky(owner),
                Section.Events when ModsConfig.AnomalyActive && owner.Here &&
                    eventGroup=="Anomaly" && string.IsNullOrWhiteSpace(eventSearch) => RogueUI.Sky.Anomaly,
                Section.Events => RogueUI.Sky.Events,
                Section.Vault => RogueUI.Sky.Vault,
                Section.Miracle => RogueUI.Sky.Miracle,
                Section.Quests => showTrials ? RogueUI.Sky.Trials : RogueUI.Sky.Stories,
                Section.History => RogueUI.Sky.History,
                Section.Dev => RogueUI.Sky.Dev,
                _ => RogueUI.Sky.Living
            };
            RogueUI.Backdrop(rect);
            RogueUI.Header(new Rect(0, 0, rect.width, 80), owner, "RIM ROGUE  /  ARCHOTECH IMPRINT", sky);
            int count = sections.Count(VisibleSection);
            float cell = rect.width / count;
            int index = 0;
            foreach (var section in sections)
            {
                if (!VisibleSection(section)) continue;
                if (RogueUI.Tab(new Rect(index++ * cell, 88, cell - 3, 34), section.ToString(), selected: page == section)) Select(section);
            }
            var viewport = new Rect(0, 132, rect.width, rect.height - 132);
            bool compact = viewport.height < 340 || viewport.width < 540;
            var area = new Rect(0, 0, Math.Max(540, viewport.width - (compact ? 18 : 0)), Math.Max(340, viewport.height - (viewport.width < 540 ? 18 : 0)));
            if (compact) Widgets.BeginScrollView(viewport, ref bodyScroll[(int)page], area);
            else GUI.BeginGroup(viewport);
            if (owner.TrialShopLocked && (page==Section.Items || page==Section.Events || page==Section.Xenogenes || page==Section.Psycasts))
                RogueUI.Label(area,"Purchases suspended by "+owner.ShopRestriction.title+". See Quests → Rogue Trials.",RogueUI.Gold);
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
                case Section.Miracle: DrawMiracles(area); break;
                case Section.Quests: DrawQuests(area.width, area.height); break;
            }
            if (compact) Widgets.EndScrollView(); else GUI.EndGroup();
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

            var skills=RogueUI.OrderedSkills(hero.skills.skills.Where(s=>!s.TotallyDisabled), s=>s.def);
            RogueUI.Label(new Rect(12,62,r.width-24,34),"Skills",RogueUI.Cyan,GameFont.Medium);
            RogueUI.PeakMarker(r.width-94,79);
            RogueUI.Label(new Rect(r.width-84,62,84,34),"Peak level",RogueUI.Gold);
            int highestLevel=skills.Count==0 ? 0 : skills.Max(s=>s.Level);
            float numberWidth=Math.Max(35f,Text.CalcSize(highestLevel.ToString()).x+6f);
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
                RogueUI.Label(new Rect(x+12,y,column-57-numberWidth,row.height-6),skill.def.LabelCap,Color.white);
                RogueUI.PassionIcon(new Rect(row.xMax-32-numberWidth,row.center.y-13,20,20),skill.passion);
                RogueUI.Label(new Rect(row.xMax-13-numberWidth,y,numberWidth,row.height-6),skill.Level.ToString(),RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
                var bar=new Rect(x+12,row.yMax-7,column-24,3);
                int peak=owner.SkillPeak(skill);
                RogueUI.SkillBar(bar,skill.Level,peak);
                if(Mouse.IsOver(row))
                    TooltipHandler.TipRegion(row,SkillDetails(skill,peak));
            }
            Widgets.EndScrollView();

            var action=new Rect(r.xMax-192,r.yMax-38,192,38);
            RogueUI.Label(new Rect(12,action.y,r.width-216,38),"End this life and choose your next traits and passions.",RogueUI.Muted);
            if(RogueUI.Button(action,"Force reincarnate",owner.CanForceReincarnate))
                ConfirmReincarnation();
        }

        private static string SkillDetails(SkillRecord skill,int peak) =>
            skill.def.LabelCap+"  ·  Current level "+skill.Level+
            "\nBase level "+skill.levelInt+"  ·  Aptitude "+skill.Aptitude.ToString("+0;-0;0")+
            "\nPeak base level "+peak+
            "\nXP  "+skill.xpSinceLastLevel.ToString("N0")+" / "+skill.XpRequiredForLevelUp.ToString("N0");

        private void ConfirmReincarnation()
        {
            var run=owner;
            if(run==null || !run.CanForceReincarnate)return;
            string reminder=run.VaultReminder();
            string prompt="End life "+run.Life+" and open the between-lives menu?\n\n"+
                (reminder==null ? "" : reminder.Colorize(RogueUI.Gold)+"\n\n")+
                "You can change traits, passions and other choices before you begin life "+(run.Life+1)+".\n\n"+
                "Your usual progression carries over. Your colony and items outside the vault stay behind."+
                "\n\n"+run.DepartureSummary()+run.PendingChallengeWarning;
            var dialog=Dialog_MessageBox.CreateConfirmation(prompt,()=>{
                if(!run.CanForceReincarnate)return;
                Find.MainTabsRoot.EscapeCurrentTab(false);
                run.ForceReincarnate();
            },true,"Force reincarnation");
            if(reminder!=null)
            {
                dialog.buttonCText="Review vault";
                dialog.buttonCClose=true;
                dialog.buttonCAction=()=>{ if(owner==run && run.VaultAccessible) Select(Section.Vault); };
            }
            dialog.forcePause=true;
            Find.WindowStack.Add(dialog);
        }
    }
}
