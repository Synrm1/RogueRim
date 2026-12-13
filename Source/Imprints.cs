using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal const int PassionCost = 25;
        private Dictionary<SkillDef, Passion> priorPassions = new Dictionary<SkillDef, Passion>();

        private void ApplyImprints(Pawn pawn)
        {
            foreach (var def in wallet.passions)
            {
                var skill = pawn.skills.GetSkill(def);
                if (skill.passion >= Passion.Major) continue;
                priorPassions[def] = skill.passion;
                skill.passion++;
            }
        }

        internal bool ToggleImprint(SkillDef skill)
        {
            if (changingWorld || memory == null || !memory.Skills.Contains(skill)) return false;
            if (wallet.passions.Remove(skill)) return true;
            if (MP < PassionCost || memory.BasePassion(skill) >= Passion.Major) return false;
            wallet.passions.Add(skill);
            wallet.rp = Math.Min(wallet.rp, MP);
            return true;
        }

        private void OpenImprints()
        {
            betweenLives = new Imprints(this);
            Find.WindowStack.Add(betweenLives);
        }

        private sealed class Imprints : Window
        {
            private readonly RogueRun run;
            private readonly List<SkillDef> skills;
            private Vector2 scroll;
            public override Vector2 InitialSize => new Vector2(570, 465);

            public Imprints(RogueRun run)
            {
                this.run = run;
                skills = run.memory.Skills.OrderBy(d => d.label).ToList();
                forcePause = true; doCloseButton = true; layer = WindowLayer.Super;
            }

            public override void DoWindowContents(Rect rect)
            {
                Text.Font = GameFont.Medium;
                Widgets.Label(new Rect(0, 0, rect.width, 35), "Passion imprints");
                Text.Font = GameFont.Small;
                Widgets.Label(new Rect(0, 41, rect.width, 46),
                    run.RP + " RP / " + run.MP + " MP   ·   Reserve 25 MP for one extra passion level.");
                var view = new Rect(0, 87, rect.width, rect.height - 144);
                var inside = new Rect(0, 0, view.width - 18, Math.Max(view.height, skills.Count * 34));
                Widgets.BeginScrollView(view, ref scroll, inside);
                for (int i = 0; i < skills.Count; i++)
                {
                    var skill = skills[i];
                    var passion = run.memory.BasePassion(skill);
                    bool bought = run.wallet.passions.Contains(skill);
                    Widgets.Label(new Rect(0, i * 34 + 2, inside.width - 192, 30), skill.LabelCap + "  ·  " + (bought && passion < Passion.Major ? passion + 1 : passion));
                    if (!bought && (passion >= Passion.Major || run.MP < PassionCost)) continue;
                    if (!Widgets.ButtonText(new Rect(inside.width - 185, i * 34, 182, 29), bought ? "Refund 25 MP" : "Reserve 25 MP")) continue;
                    int after = run.MP - PassionCost;
                    if (!bought && run.RP > after)
                        Find.WindowStack.Add(new Dialog_MessageBox("Your balance will fall to " + after + " RP / " + after +
                            " MP. Refunding restores capacity only.", "Reserve", () => run.ToggleImprint(skill), "Cancel", layer: WindowLayer.Super));
                    else run.ToggleImprint(skill);
                }
                Widgets.EndScrollView();
            }
        }
    }
}

