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
        private sealed class BoundaryWindow : Window
        {
            private readonly RogueRun run;
            private Vector2 scroll;
            public override Vector2 InitialSize => new Vector2(Math.Min(760, UI.screenWidth - 24), Math.Min(610, UI.screenHeight - 30));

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
                string intro = first ? "Your archotech blessing will carry your skills and traits into the next world."
                    : run.shipEnding ? "Ship launched. Your imprint gained 1,000 MP." : "This life has ended. Your next life begins on a new planet.";
                RogueUI.Label(new Rect(0, 85, r.width, 36), intro, RogueUI.Muted);
                RogueUI.Label(new Rect(0, 126, r.width, 28), "Permanent passions", Color.white, GameFont.Medium);
                RogueUI.Label(new Rect(0, 156, r.width, 35), "Each purchase lowers your RP limit. You can refund it here between lives.", RogueUI.Muted);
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
                if (RogueUI.Button(new Rect(r.width - 220, r.yMax - 39, 220, 38), first ? "Enter colony" : "Begin life " + (run.Life + 1), selected: true))
                {
                    Close(false);
                    if (first) run.openingPending = false;
                    else run.BeginNextLife();
                }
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
