using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Sky = RimRogue.RogueUI.Sky;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal string ProtagonistName => hero?.Name?.ToStringShort ?? memory?.name?.ToStringShort ?? "Protagonist";
        private sealed partial class BoundaryWindow : Window
        {
            private readonly RogueRun run;
            private readonly Dictionary<string,(string query,Vector2 scroll)> pageViews = new();
            private string page="Passions", query="";
            private Vector2 scroll;
            public override Vector2 InitialSize => new Vector2(Math.Min(860, UI.screenWidth - 24), Math.Min(670, UI.screenHeight - 30));

            internal BoundaryWindow(RogueRun run)
            {
                this.run = run;
                if (run.memory == null) page = "Guide";
                else if (run.wallet.scenario=="NakedBrutality") run.Choose(null);
                forcePause = true;
                absorbInputAroundWindow = true;
                closeOnAccept = false;
                closeOnCancel = false;
                // Vanilla loaders and their mismatch warnings stack on the dialog layer.
                layer = run.memory==null ? WindowLayer.Super : WindowLayer.Dialog;
            }

            private void SelectPage(string next)
            {
                if (page==next) return;
                UI.UnfocusCurrentTextField();
                pageViews[page]=(query,scroll);
                page=next;
                pageViews.TryGetValue(page,out var view);
                query=view.query ?? "";
                scroll=view.scroll;
                // Rebuild the list against current purchases and available MP on return.
                options=null;
            }

            private Sky HeaderSky(bool first, Rect ideologyRow)
            {
                // Ideology uses the footer and RimWorld's own picker, without a separate tab.
                if (!first && ModsConfig.IdeologyActive &&
                    (Mouse.IsOver(ideologyRow) || Find.WindowStack.IsOpen<Dialog_IdeoList_Load>()))
                    return Sky.Ideology;
                if (page == "Guide") return Sky.Guide;
                if (page == "Passions") return Sky.Passions;
                if (page == "Traits") return Sky.Between;
                if (page == "Endogenes" && ModsConfig.BiotechActive) return RogueUI.GeneSky(run);
                if (page == "Anomaly" && ModsConfig.AnomalyActive) return Sky.Anomaly;
                if (page == "Biome") return Sky.Biome;
                if (page == "Scenario")
                {
                    var source = preview?.def.modContentPack?.PackageId;
                    if (source == ModContentPack.BiotechModPackageId) return Sky.Biotech;
                    if (source == ModContentPack.AnomalyModPackageId) return Sky.Anomaly;
                    if (source == ModContentPack.OdysseyModPackageId) return Sky.Odyssey;
                    if (source == ModContentPack.RoyaltyModPackageId) return Sky.Royalty;
                    if (source == ModContentPack.IdeologyModPackageId) return Sky.Ideology;
                    return Sky.Scenario;
                }
                if (page != "Legacy") return Sky.Between;
                return legacyPage switch
                {
                    "Imperial" when ModsConfig.RoyaltyActive => Sky.Royalty,
                    "Contracts" => Sky.Contracts,
                    "Mechanitor" => Sky.Mechanitor,
                    "Prestige" => Sky.Prestige,
                    "Challenges" => Sky.Challenges,
                    _ => Sky.LegacyVault
                };
            }

            private List<string> VisiblePages(bool first)
            {
                var pages=new List<string>();
                if(first) pages.Add("Guide");
                pages.Add("Passions");
                pages.Add("Traits");
                if(ModsConfig.BiotechActive) pages.Add("Endogenes");
                if(ModsConfig.AnomalyActive && run.VoidShop) pages.Add("Anomaly");
                if(!first)
                {
                    pages.Add("Scenario");
                    if(run.BiomesUnlocked) pages.Add("Biome");
                    if(run.HasLegacy) pages.Add("Legacy");
                }
                return pages;
            }

            public override void DoWindowContents(Rect r)
            {
                bool first = run.memory == null;
                var pages=VisiblePages(first);
                if (!pages.Contains(page)) SelectPage(pages[0]);
                var legacyTabs = page == "Legacy" ? LegacyTabs() : null;
                var ideologyRow = new Rect(0,r.yMax-39,r.width-232,38);
                var sky = HeaderSky(first, ideologyRow);
                RogueUI.Backdrop(r, first ? Sky.Living : Sky.Between);
                RogueUI.Header(new Rect(0, 0, r.width, 80), run, first ? "RIM ROGUE  /  ARCHOTECH IMPRINT" : "RIM ROGUE  /  BETWEEN LIVES", sky);
                if (!first) CaptureEngraving();
                string intro = page=="Guide" ? "A note in your own handwriting, dated three hundred years from now." :
                    first ? "Choose what your soul will carry. Reserved MP lowers your RP limit." :
                    (run.outcome ?? "Life ended")+"  ·  "+(run.wallet.scenario==null?"Solo start":DefDatabase<ScenarioDef>.GetNamedSilentFail(run.wallet.scenario)?.label)+
                    (run.BiomesUnlocked ? "  ·  "+run.LandingSummary : "  ·  Scenario MP returns after this life.");
                RogueUI.Label(new Rect(0,84,r.width,32),intro,RogueUI.Muted);
                float cell=r.width/pages.Count;
                for(int j=0;j<pages.Count;j++)
                    if(RogueUI.Tab(new Rect(j*cell,121,cell-3,34),pages[j],page==pages[j]))
                        SelectPage(pages[j]);
                var area=new Rect(0,166,r.width,r.height-220);
                if(page=="Guide") Guide(area);
                else if(page=="Legacy") Legacy(area, legacyTabs);
                else if(page=="Scenario") Scenarios(area);
                else if(page=="Biome") Biomes(area);
                else if(page!="Passions") Upgrades(area);
                else Passions(r,first);
                if (!first && ModsConfig.IdeologyActive)
                    IdeologyChoice(ideologyRow);
                if (page=="Guide")
                {
                    RogueUI.Label(new Rect(0,r.yMax-39,r.width-230,38),"Choose upgrades before you enter the colony.",RogueUI.Muted);
                    if (RogueUI.Button(new Rect(r.width-220,r.yMax-39,220,38),"Choose upgrades",selected:true))
                        SelectPage("Passions");
                }
                else if(RogueUI.Button(new Rect(r.width-220,r.yMax-39,220,38), first ? "Enter colony" : "Begin life "+(run.Life+1), selected:true))
                {
                    if(first)
                    {
                        Close(false);
                        run.EnterColony();
                    }
                    else StartRebirth();
                }
            }
            private void StartRebirth()
            {
                if (run.IdeologyFileReady() && !Find.WindowStack.IsOpen<RebirthVeil>())
                    Find.WindowStack.Add(new RebirthVeil(this, run));
            }

            private void Guide(Rect area)
            {
                var entries = new[]
                {
                    ("First light", "If you can read this, the transfer worked. You wake alone, naked and empty-handed. Find food and shelter. Open Rim Rogue on the bottom bar to see your quests."),
                    ("RP  /  Rogue Points", "Each life begins with full RP. Spend it on supplies, events and upgrades. Daily recovery starts at 1% of available MP and rises with prestige."),
                    ("MP  /  Max Points", "Your first life starts with 0 MP. Earn permanent MP from Rogue Trials and story quests. Each prestige leaves you with 500 MP."),
                    ("Before you spend", "Each available MP gives you 1 starting RP. Upgrades reserve MP. Drawbacks grant temporary MP only while selected."),
                    ("When you die", "Your skills, passions and chosen traits survive. Event traits fade and grant no MP. Leave your gear and companions behind, choose a new start and wake under another sky.")
                };
                float width=area.width-18;
                float left=Math.Min(180,width*.28f);
                float body=width-left-16;
                var heights=entries.Select(e=>Math.Max(62f,Text.CalcHeight(e.Item2,body)+18)).ToArray();
                Widgets.BeginScrollView(area,ref scroll,new Rect(0,0,width,Math.Max(area.height,heights.Sum()+6*(entries.Length-1))));
                float y=0;
                for (int i=0;i<entries.Length;i++)
                {
                    bool warning=i==3;
                    var row=new Rect(0,y,width,heights[i]);
                    Color ink=warning || i==2 ? RogueUI.Gold : RogueUI.Cyan;
                    Widgets.DrawBoxSolid(row,warning ? new Color32(58,47,35,255) : RogueUI.Panel);
                    Widgets.DrawBoxSolid(new Rect(0,y,3,row.height),ink);
                    bool currency=i==1 || i==2;
                    if(currency) RogueUI.Icon(new Rect(10,row.center.y-10,20,20),
                        i==1 ? RogueUI.Glyph.Rogue : RogueUI.Glyph.Max,ink);
                    float inset=currency ? 33 : 15;
                    RogueUI.Label(new Rect(inset,y,left-inset-4,row.height),entries[i].Item1,ink);
                    RogueUI.Label(new Rect(left,y,body,row.height),entries[i].Item2,Color.white);
                    y+=row.height+6;
                }
                Widgets.EndScrollView();
            }
            private void Passions(Rect r,bool first)
            {
                RogueUI.Label(new Rect(0,158,r.width,32),"Reserve MP for a passion. Refund it here between lives.",RogueUI.Muted);
                var skills = first ? run.hero.skills.skills.Where(s => !s.TotallyDisabled).Select(s => s.def) : run.memory.Skills;
                var sorted = RogueUI.OrderedSkills(skills, s => s);
                var view = new Rect(0, 196, r.width, r.height - 250);
                var content = new Rect(0, 0, view.width - 18, Math.Max(view.height, sorted.Count * 43));
                Widgets.BeginScrollView(view, ref scroll, content);
                for (int i = 0; i < sorted.Count; i++)
                {
                    var skill = sorted[i];
                    var row = new Rect(0, i * 43, content.width, 40);
                    if (i % 2 == 0) Widgets.DrawBoxSolid(row, RogueUI.Panel);
                    float bw = Mathf.Min(138, row.width * .22f);
                    float sx = row.xMax - bw * 3;
                    string level = first ? "" : run.memory.SkillLevel(skill).ToString();
                    float levelWidth = first ? 0 : Math.Max(32f, Text.CalcSize(level).x + 8);
                    float nameWidth = sx - 40 - levelWidth;
                    RogueUI.Label(new Rect(8, row.y, nameWidth, 40), skill.LabelCap.ToString().Truncate(nameWidth), Color.white);
                    if (!first)
                        RogueUI.Label(new Rect(sx - 36 - levelWidth, row.y, levelWidth, 40), level, RogueUI.Gold, GameFont.Small, TextAnchor.MiddleRight);
                    RogueUI.PassionIcon(new Rect(sx - 30, row.y + 9, 22, 22), run.AppliedPassion(skill, run.Natural(skill)));
                    DrawChoice(new Rect(sx, row.y + 3, bw - 4, 34), skill, Passion.Minor);
                    DrawChoice(new Rect(sx + bw, row.y + 3, bw - 4, 34), skill, Passion.Major);
                    int paid = run.Reserved(skill);
                    if (paid > 0 && RogueUI.Button(new Rect(sx + bw * 2, row.y + 3, bw - 4, 34), "Refund " + paid + " MP"))
                        run.SetPassion(skill, Passion.None);
                }
                Widgets.EndScrollView();
            }

            private void DrawChoice(Rect r, SkillDef skill, Passion tier)
            {
                Passion current = run.AppliedPassion(skill, run.Natural(skill));
                int delta = PassionPrice(tier) - run.Reserved(skill);
                bool available = tier > current && delta <= run.MP;
                if (tier < current) return;
                string label = tier == current ? tier + " passion" : tier + " · " + delta + " MP";
                string hint = tier == current ? (run.Reserved(skill) == 0 ? "Natural passion" : "Purchased passion") :
                    available ? "Reserve " + delta + " MP" : "Requires " + (delta - run.MP) + " more MP";
                if (!RogueUI.Button(r, label, available, current == tier, hint)) return;
                int cap = run.MP - delta;
                if (run.RP > cap)
                {
                    var confirm = Dialog_MessageBox.CreateConfirmation("This reservation will reduce your starting balance from " + run.RP + " RP to " + cap + " RP.", () => run.SetPassion(skill, tier));
                    confirm.layer = WindowLayer.Super;
                    Find.WindowStack.Add(confirm);
                }
                else run.SetPassion(skill, tier);
            }
        }
    }
}
