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
        private const int LegacyPassionCost = 25;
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
                skills = run.wallet.passions.OrderBy(d => d.label).ToList();
                forcePause = true; doCloseButton = true; layer = WindowLayer.Super;
            }

            public override void DoWindowContents(Rect rect)
            {
                Text.Font = GameFont.Medium;
                Widgets.Label(new Rect(0, 0, rect.width, 35), "Passion refunds");
                Text.Font = GameFont.Small;
                Widgets.Label(new Rect(0, 41, rect.width, 46),
                    run.RP + " RP / " + run.MP + " MP   ·   Refund a previously purchased upgrade.");
                var view = new Rect(0, 87, rect.width, rect.height - 144);
                var inside = new Rect(0, 0, view.width - 18, Math.Max(view.height, skills.Count * 34));
                Widgets.BeginScrollView(view, ref scroll, inside);
                for (int i = 0; i < skills.Count; i++)
                {
                    var skill = skills[i];
                    Widgets.Label(new Rect(0, i * 34 + 2, inside.width - 192, 30), skill.LabelCap);
                    if (Widgets.ButtonText(new Rect(inside.width - 185, i * 34, 182, 29), "Refund " + LegacyPassionCost + " MP"))
                    {
                        run.wallet.passions.Remove(skill);
                        skills.RemoveAt(i);
                        break;
                    }
                }
                Widgets.EndScrollView();
            }
        }
    }
}

