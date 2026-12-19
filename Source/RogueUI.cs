using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    [StaticConstructorOnStartup]
    internal static partial class RogueUI
    {
        internal static readonly Color Panel = new Color32(20, 30, 45, 227);
        internal static readonly Color Surface = new Color32(32, 46, 64, 235);
        internal static readonly Color Cyan = new Color32(100, 224, 255, 255);
        internal static readonly Color Gold = new Color32(250, 214, 148, 255);
        internal static readonly Color Muted = new Color32(187, 202, 222, 255);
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

        internal static void Header(Rect r, RogueRun run, string caption, Sky sky = Sky.Living)
        {
            Banner(r, sky);
            var portrait = new Rect(r.x + 14, r.y + 9, 62, 62);
            Widgets.DrawBoxSolid(portrait, Panel);
            if (run.Hero != null)
                GUI.DrawTexture(portrait, Portrait(run.Hero));
            else GUI.DrawTexture(portrait.ContractedBy(9), mark);
            Frame(portrait, Steel, .6f, 14);

            float left = portrait.xMax + 12;
            string rp = run.RP + " RP", mp = run.MP + " MP";
            // Use the drawing fonts regardless of which tooltip was active last frame.
            var previousFont = Text.Font;
            float walletWidth, rpWidth, mpWidth, nameWidth;
            string name;
            try
            {
                Text.Font = GameFont.Small;
                rpWidth = Mathf.Ceil(Text.CalcSize(rp).x);
                mpWidth = Mathf.Ceil(Text.CalcSize(mp).x);
                walletWidth = Math.Max(206f, rpWidth + mpWidth + 88f);
                nameWidth = Math.Max(1, r.xMax - walletWidth - left - 20);
                Text.Font = GameFont.Medium;
                name = run.ProtagonistName.Truncate(nameWidth);
            }
            finally { Text.Font = previousFont; }
            Label(new Rect(left, r.y + 7, nameWidth, 19), caption, sky == Sky.Prestige ? Amber : sky == Sky.Between ? Shard : Cyan, GameFont.Tiny);
            Label(new Rect(left, r.y + 23, nameWidth, 29), name, Color.white, GameFont.Medium);
            Label(new Rect(left, r.y + 53, nameWidth, 21), "Life " + run.Life, Muted);
            var wallet = new Rect(r.xMax - walletWidth - 14, r.y + 20, walletWidth, 40);
            Widgets.DrawBoxSolid(wallet, Alpha(Midnight, .86f));
            Frame(wallet, Steel, .54f, 12);
            float x = Mathf.Floor(wallet.center.x - (rpWidth + mpWidth + 64) / 2);
            Icon(new Rect(x, wallet.y + 10, 20, 20), Glyph.Rogue, Cyan);
            Label(new Rect(x + 24, wallet.y, rpWidth + 2, 40), rp, Cyan);
            x += rpWidth + 24;
            Label(new Rect(x, wallet.y, 16, 40), "/", Muted, GameFont.Small, TextAnchor.MiddleCenter);
            Icon(new Rect(x + 16, wallet.y + 10, 20, 20), Glyph.Max, Gold);
            Label(new Rect(x + 40, wallet.y, mpWidth + 2, 40), mp, Gold);
            if (Mouse.IsOver(wallet)) TooltipHandler.TipRegion(wallet, run.BalanceTooltip());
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
            Frame(rect, run.Archogenes ? Cyan : Gold, .35f, 9);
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
