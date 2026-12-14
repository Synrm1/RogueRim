using System;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueTab
    {
        private enum Section { Overview, Items, Events, Xenogenes, Psycasts, Quests, History, Dev }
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
            float cell = rect.width / count;
            int index = 0;
            foreach (var section in sections)
            {
                if (section == Section.Psycasts && !ModsConfig.RoyaltyActive || section == Section.Dev && !Prefs.DevMode) continue;
                if (section == Section.Xenogenes && !ModsConfig.BiotechActive) continue;
                if (RogueUI.Button(new Rect(index++ * cell, 88, cell - 3, 34), section.ToString(), selected: page == section)) Select(section);
            }
            var viewport = new Rect(0, 132, rect.width, rect.height - 132);
            bool compact = viewport.height < 340 || viewport.width < 540;
            var area = new Rect(0, 0, Math.Max(540, viewport.width - (compact ? 18 : 0)), Math.Max(340, viewport.height - (viewport.width < 540 ? 18 : 0)));
            if (compact) Widgets.BeginScrollView(viewport, ref bodyScroll, area);
            else GUI.BeginGroup(viewport);
            switch (page)
            {
                case Section.Overview: DrawOverview(area); break;
                case Section.Items: DrawShop(area.width, area.height); break;
                case Section.Events: DrawEvents(area); break;
                case Section.Xenogenes: DrawGenes(area); break;
                case Section.History: History(area); break;
                case Section.Dev: Dev(area); break;
                case Section.Psycasts: Psychic(area); break;
                case Section.Quests: DrawQuests(area.width, area.height); break;
            }
            if (compact) Widgets.EndScrollView(); else GUI.EndGroup();
        }

        private void DrawOverview(Rect r)
        {
            float split = r.width * .48f;
            Widgets.DrawBoxSolid(new Rect(0, 0, split - 6, r.height), RogueUI.Panel);
            RogueUI.Label(new Rect(16, 12, split - 40, 27), "Protagonist", RogueUI.Cyan, GameFont.Medium);
            var hero = owner.Hero;
            if (hero != null)
            {
                var traits = string.Join(", ", hero.story.traits.allTraits.Select(t => t.LabelCap));
                var traitRect = new Rect(16, 47, split - 44, 42);
                RogueUI.Label(traitRect, traits.Truncate(traitRect.width), RogueUI.Muted);
                TooltipHandler.TipRegion(traitRect, traits);
                int i = 0;
                foreach (var skill in hero.skills.skills.Where(s => !s.TotallyDisabled).OrderByDescending(s => s.Level).Take((int)((r.height - 106) / 39)))
                {
                    float y = 102 + i++ * 39;
                    RogueUI.Label(new Rect(16, y, split - 85, 26), skill.def.LabelCap, Color.white);
                    RogueUI.Label(new Rect(split - 70, y, 40, 26), skill.Level.ToString(), RogueUI.Gold, GameFont.Small, TextAnchor.MiddleRight);
                    RogueUI.PassionIcon(new Rect(split - 83, y + 3, 20, 20), skill.passion);
                    Widgets.DrawBoxSolid(new Rect(16, y + 28, split - 46, 3), RogueUI.Surface);
                    Widgets.DrawBoxSolid(new Rect(16, y + 28, (split - 46) * skill.Level / 20f, 3), RogueUI.Cyan);
                }
            }
            float x = split + 8, width = r.width - x;
            DrawYear(new Rect(x, 0, width, 66));
            DrawKills(new Rect(x, 74, width, 66));
            if (RogueUI.Button(new Rect(x, 149, width, 35), "View quests")) Select(Section.Quests);
            RogueUI.Label(new Rect(x, 205, width, 32), "Run purchases", RogueUI.Cyan, GameFont.Medium);
            if (RogueUI.Button(new Rect(x, 246, width, 36), "Items   /   10 silver per RP")) Select(Section.Items);
            if (RogueUI.Button(new Rect(x, 289, width, 36), "Events   /   From 50 RP")) Select(Section.Events);
            if (ModsConfig.BiotechActive && r.height >= 370 && RogueUI.Button(new Rect(x, 332, width, 36), "Xenogenes   /   This life only")) Select(Section.Xenogenes);
        }

        private void DrawYear(Rect r) => RogueUI.Objective(r, "Survive one year", owner.Days + " / 60 days", "+30 RP", owner.Days / 60f);

        private void DrawKills(Rect r)
        {
            string progress = owner.Cooldown > 0 ? "Ready in " + Math.Ceiling(owner.Cooldown / (double)RimWorld.GenDate.TicksPerDay) + " days" : owner.Kills + " / 10 pawns";
            RogueUI.Objective(r, "Defeat ten pawns", progress, "+5 RP", owner.Kills / 10f);
        }
    }
}
