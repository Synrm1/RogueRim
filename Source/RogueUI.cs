using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    [StaticConstructorOnStartup]
    internal static class RogueUI
    {
        internal static readonly Color Panel = new Color32(27, 39, 45, 255);
        internal static readonly Color Surface = new Color32(37, 54, 60, 255);
        internal static readonly Color Cyan = new Color32(123, 224, 211, 255);
        internal static readonly Color Gold = new Color32(246, 201, 131, 255);
        internal static readonly Color Muted = new Color32(195, 207, 207, 255);
        private static readonly Texture2D horizon = ContentFinder<Texture2D>.Get("RimRogue/Horizon");
        private static readonly Texture2D mark = ContentFinder<Texture2D>.Get("RimRogue/Imprint");

        internal static List<T> OrderedSkills<T>(IEnumerable<T> skills, Func<T,SkillDef> definition) =>
            skills.OrderByDescending(s => definition(s).listOrder).ThenBy(s => definition(s).index).ToList();

        internal static void Label(Rect r, string text, Color color, GameFont size = GameFont.Small,
            TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var previousColor = GUI.color;
            var previousFont = Text.Font;
            var previousAnchor = Text.Anchor;
            GUI.color = color;
            Text.Font = size;
            Text.Anchor = anchor;
            Widgets.Label(r, text);
            Text.Anchor = previousAnchor;
            Text.Font = previousFont;
            GUI.color = previousColor;
        }

        internal static void Header(Rect r, RogueRun run, string caption)
        {
            GUI.DrawTexture(r, horizon, ScaleMode.StretchToFill);
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, 3, r.height), Cyan);
            var portrait = new Rect(r.x + 14, r.y + 9, 62, 62);
            Widgets.DrawBoxSolid(portrait, Panel);
            if (run.Hero != null)
                GUI.DrawTexture(portrait, PortraitsCache.Get(run.Hero, portrait.size, Rot4.South));
            else GUI.DrawTexture(portrait.ContractedBy(9), mark);
            float left = portrait.xMax + 12;
            string balance = run.RP + " RP / " + run.MP + " MP";
            // A tooltip or another control may have left a different font active.
            // Measure with the drawing fonts and keep ordinary balance changes inside a stable badge.
            const GameFont balanceFont = GameFont.Small;
            var previousFont = Text.Font;
            float walletWidth, nameWidth;
            string name;
            try
            {
                Text.Font = balanceFont;
                walletWidth = Math.Max(176f, Mathf.Ceil(Text.CalcSize(balance).x) + 24f);
                nameWidth = r.xMax - walletWidth - left - 16;
                Text.Font = GameFont.Medium;
                name = run.ProtagonistName.Truncate(nameWidth);
            }
            finally { Text.Font = previousFont; }
            Label(new Rect(left, r.y + 7, nameWidth, 19), caption, Cyan, GameFont.Tiny);
            Label(new Rect(left, r.y + 23, nameWidth, 29), name, Color.white, GameFont.Medium);
            Label(new Rect(left, r.y + 53, nameWidth, 21), "Life " + run.Life, Muted);
            var wallet = new Rect(r.xMax - walletWidth - 14, r.y + 20, walletWidth, 40);
            Widgets.DrawBoxSolid(wallet, Panel);
            Label(wallet, balance, Gold, balanceFont, TextAnchor.MiddleCenter);
            if(Mouse.IsOver(wallet)) TooltipHandler.TipRegion(wallet, run.BalanceTooltip());
        }

        internal static bool Button(Rect r, string label, bool active = true, bool selected = false, string hint = null)
        {
            Widgets.DrawBoxSolid(r, selected ? new Color32(45, 83, 83, 255) : active ? Surface : Panel);
            if (selected) Widgets.DrawBoxSolid(new Rect(r.x, r.yMax - 3, r.width, 3), Cyan);
            if (active) Widgets.DrawHighlightIfMouseover(r);
            Label(r.ContractedBy(2), label, selected ? Cyan : active ? Color.white : new Color32(151, 163, 168, 255), GameFont.Small, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(hint)) TooltipHandler.TipRegion(r, hint);
            return active && Widgets.ButtonInvisible(r);
        }

        internal const string EfficiencyRule = "At −5 metabolic efficiency or lower, all gene purchases are locked. A purchase cannot take you below −5. Each Archonexus ending permanently adds +1.";
        internal static void EfficiencyBar(Rect r,RogueRun run,int value)
        {
            bool locked=value<=RogueRun.MetabolicFloor;
            string summary="Metabolic efficiency  "+value.ToString("+0;-0;0")+"  ·  Archonexus +"+run.MetabolicBonus;
            Label(r,summary+(locked ? "  ·  Locked" : "  ·  Min −5"),locked ? Gold : Cyan);
            TooltipHandler.TipRegion(r,EfficiencyRule);
        }
        internal const float ArchogeneWidth = 186f;
        internal static void ArchogeneHint(float right, float y, RogueRun run)
        {
            var rect = new Rect(right - ArchogeneWidth, y, ArchogeneWidth, 30);
            Widgets.DrawBoxSolid(rect, Surface);
            Widgets.DrawHighlightIfMouseover(rect);
            Label(rect, run.Archogenes ? "Archogenes unlocked" : "Archogenes locked  ?",
                run.Archogenes ? Cyan : Gold, GameFont.Small, TextAnchor.MiddleCenter);
            string hint = ModsConfig.IdeologyActive
                ? "Complete the Archonexus ending to unlock archogenes."
                : "Without Ideology, complete the ship ending to unlock archogenes.";
            hint += "\nEach archite adds 250 RP to a xenogene or 500 MP to an endogene.";
            TooltipHandler.TipRegion(rect, run.Archogenes ? "Archogenes are available in both gene shops." : hint);
        }

        internal static void PassionIcon(Rect r, Passion passion)
        {
            if (passion != Passion.None)
                Widgets.DrawTextureFitted(r, passion == Passion.Minor ? SkillUI.PassionMinorIcon : SkillUI.PassionMajorIcon, 1f);
        }
    }
}
