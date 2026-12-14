using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal string ProtagonistName => hero?.Name?.ToStringShort ?? memory?.name?.ToStringShort ?? "Protagonist";
        private sealed partial class BoundaryWindow : Window
        {
            private readonly RogueRun run;
            private Vector2 scroll;
            public override Vector2 InitialSize => new Vector2(Math.Min(860, UI.screenWidth - 24), Math.Min(670, UI.screenHeight - 30));

            internal BoundaryWindow(RogueRun run)
            {
                this.run = run;
                forcePause = true;
                absorbInputAroundWindow = true;
                closeOnAccept = false;
                closeOnCancel = false;
                layer = WindowLayer.Super;
            }

            public override void DoWindowContents(Rect r)
            {
                bool first = run.memory == null;
                RogueUI.Header(new Rect(0, 0, r.width, 80), run, first ? "RIM ROGUE  /  ARCHOTECH IMPRINT" : "RIM ROGUE  /  BETWEEN LIVES");
                string intro = first ? "Choose what your soul will carry. Reserved MP lowers your RP limit." :
                    (run.outcome ?? "Life ended")+"  ·  "+(run.wallet.scenario==null?"Solo start":DefDatabase<ScenarioDef>.GetNamedSilentFail(run.wallet.scenario)?.label)+"  ·  Scenario MP returns after this life.";
                RogueUI.Label(new Rect(0,84,r.width,32),intro,RogueUI.Muted);
                var pages = new[]{"Passions","Traits","Endogenes","Anomaly","Scenario"}
                    .Where(p=>(p!="Scenario" || !first) && (p!="Anomaly" || ModsConfig.AnomalyActive) && (p!="Endogenes" || ModsConfig.BiotechActive)).ToList();
                float cell=r.width/pages.Count;
                for(int j=0;j<pages.Count;j++)
                    if(RogueUI.Button(new Rect(j*cell,121,cell-3,34),pages[j],true,page==pages[j]))
                    { page=pages[j]; options=null; query=""; scroll=Vector2.zero; }
                var area=new Rect(0,166,r.width,r.height-220);
                if(page=="Scenario") Scenarios(area);
                else if(page!="Passions") Upgrades(area);
                else Passions(r,first);
                if(RogueUI.Button(new Rect(r.width-220,r.yMax-39,220,38), first ? "Enter colony" : "Begin life "+(run.Life+1), selected:true))
                {
                    Close(false);
                    if(first) { ApplyUpgrades(run.hero,run.wallet); run.openingPending=false; }
                    else run.BeginNextLife();
                }
            }
            private void Passions(Rect r,bool first)
            {
                RogueUI.Label(new Rect(0,158,r.width,32),"Reserve MP for a passion. Refund it here between lives.",RogueUI.Muted);
                var skills = first ? run.hero.skills.skills.Where(s => !s.TotallyDisabled).Select(s => s.def) : run.memory.Skills;
                var sorted = skills.OrderBy(s => s.label).ToList();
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
                    RogueUI.Label(new Rect(8, row.y, sx - 40, 40), skill.LabelCap, Color.white);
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
                    var confirm = Dialog_MessageBox.CreateConfirmation("This reservation will reduce your balance from " + run.RP + " RP to " + cap + " RP.", () => run.SetPassion(skill, tier));
                    confirm.layer = WindowLayer.Super;
                    Find.WindowStack.Add(confirm);
                }
                else run.SetPassion(skill, tier);
            }
        }
    }
}
