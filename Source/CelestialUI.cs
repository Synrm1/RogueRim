using System;
using UnityEngine;
using Verse;

namespace RimRogue
{
    internal static partial class RogueUI
    {
        // Each group is ordered from the top of its texture to the bottom.
        internal enum Sky
        {
            Living, Between, Prestige,
            Royalty, Ideology, Biotech, Anomaly, Odyssey,
            Items, Favorites, Recent, Events, Psycasts, Vault, Miracle, Trials, Stories, History,
            Dev, Guide, Passions, Scenario, Biome, LegacyVault, Contracts, Mechanitor, Challenges, Archogenes
        }

        // Top two rows of Filigree are 32px cells. Keep the currency symbols distinct
        // even at small scales and when accent colours are hard to distinguish.
        internal enum Glyph
        {
            Overview, Items, Events, Xenogenes, Psycasts, Vault, Miracle, Quests,
            History, Dev, Guide, Passions, Traits, Endogenes, Anomaly, Scenario,
            Biome, Legacy, Imperial, Contracts, Mechanitor, Prestige, Challenges, Ship,
            Nexus, Rogue, Max, Shard, Grace, Hex, Favorites, Shield
        }

        internal static readonly Color Shard = new Color32(208, 165, 255, 255);
        internal static readonly Color Grace = new Color32(255, 246, 206, 255);
        internal static readonly Color Amber = new Color32(255, 181, 78, 255);
        internal static readonly Color Crimson = new Color32(255, 121, 137, 255);
        private static readonly Color Steel = new Color32(130, 160, 191, 255);
        private static readonly Color Midnight = new Color32(10, 16, 26, 255);
        private static readonly Texture2D skies = ContentFinder<Texture2D>.Get("RimRogue/Celestial");
        private static readonly Texture2D expansionSkies = ContentFinder<Texture2D>.Get("RimRogue/ExpansionSkies");
        private static readonly Texture2D colonySkies = ContentFinder<Texture2D>.Get("RimRogue/ColonySkies");
        private static readonly Texture2D legacySkies = ContentFinder<Texture2D>.Get("RimRogue/LegacySkies");
        private static readonly Texture2D sheet = ContentFinder<Texture2D>.Get("RimRogue/Filigree");
        private static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        internal static double Seconds => clock.Elapsed.TotalSeconds;
        private static bool Painting => Event.current.type == EventType.Repaint;

        private static Color Alpha(Color tint, float alpha)
        {
            tint.a = alpha;
            return tint;
        }

        private static float Wave(double rate, double phase = 0) =>
            (float)(0.5 + 0.5 * Math.Sin(Seconds * rate + phase));

        // All atlases are 1024 pixels wide. Pixel coordinates start at the top left.
        private static void Paint(Rect r, int x, int y, int w, int h, Color tint, Texture texture = null, float atlasHeight = 512f)
        {
            if (!Painting || r.width <= 0 || r.height <= 0) return;
            Color old = GUI.color;
            GUI.color = tint;
            try
            {
                GUI.DrawTextureWithTexCoords(r, texture ?? sheet,
                    new Rect(x / 1024f, 1f - (y + h) / atlasHeight, w / 1024f, h / atlasHeight));
            }
            finally { GUI.color = old; }
        }

        internal static void Icon(Rect r, Glyph glyph, Color color) =>
            Paint(r, (int)glyph % 16 * 32, (int)glyph / 16 * 32, 32, 32, color);

        private static void Glow(Rect r, Color color) => Paint(r, 100, 64, 64, 64, color);

        internal static void Frame(Rect r, Color tint, float opacity = .38f, float corner = 0f)
        {
            if (!Painting) return;
            var old = GUI.color;
            GUI.color = Alpha(tint, opacity);
            try { Widgets.DrawBox(r); }
            finally { GUI.color = old; }
            if (corner <= 0) return;
            float d = Math.Min(corner, Math.Min(r.width, r.height) / 2);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? r.x : r.xMax - d;
                float y = i < 2 ? r.y : r.yMax - d;
                Paint(new Rect(x, y, d, d), i * 16, 64, 16, 16, Alpha(tint, Math.Min(1, opacity + .42f)));
            }
        }

        internal static void Backdrop(Rect r, Sky sky = Sky.Living)
        {
            if (!Painting) return;
            Widgets.DrawBoxSolid(r, Midnight);
            if (sky != Sky.Living)
                Paint(r, 0, 288, 1024, 224, Color.white, skies);
            Paint(r, 512, 0, 512, 512, Alpha(Steel, .16f));
            Frame(r, Steel, .25f, 14);
        }

        internal static Sky GeneSky(RogueRun run) => run.Archogenes ? Sky.Archogenes : Sky.Biotech;

        private static Color SkyTint(Sky sky) => sky switch
        {
            Sky.Between => Shard,
            Sky.Prestige => Amber,
            Sky.Royalty => new Color32(255, 218, 120, 255),
            Sky.Ideology => new Color32(255, 150, 137, 255),
            Sky.Biotech => new Color32(113, 238, 232, 255),
            Sky.Anomaly => new Color32(204, 227, 146, 255),
            Sky.Odyssey => new Color32(204, 171, 255, 255),
            Sky.Items or Sky.History => new Color32(255, 187, 129, 255),
            Sky.Favorites or Sky.Stories => Gold,
            Sky.Recent or Sky.Psycasts => new Color32(245, 166, 255, 255),
            Sky.Events => new Color32(161, 189, 255, 255),
            Sky.Vault or Sky.Guide => Cyan,
            Sky.Miracle => Grace,
            Sky.Trials or Sky.Contracts => Crimson,
            Sky.Dev or Sky.Mechanitor => Nano,
            Sky.Passions or Sky.Challenges => new Color32(255, 155, 86, 255),
            Sky.Scenario => new Color32(255, 196, 170, 255),
            Sky.Biome or Sky.Archogenes => new Color32(169, 255, 172, 255),
            Sky.LegacyVault => Shard,
            _ => Cyan
        };

        internal static void Banner(Rect r, Sky sky)
        {
            if (!Painting) return;
            Color tint = SkyTint(sky);
            // Keep the original three skies intact. The other sheets pad each strip by 3px.
            if (sky < Sky.Royalty)
                Paint(r, 0, (int)sky * 96, 1024, 96, Color.white, skies);
            else
            {
                Sky first = sky >= Sky.Dev ? Sky.Dev : sky >= Sky.Items ? Sky.Items : Sky.Royalty;
                var texture = first == Sky.Dev ? legacySkies : first == Sky.Items ? colonySkies : expansionSkies;
                Paint(r, 0, 3 + (sky - first) * 102, 1024, 96, Color.white, texture, first == Sky.Royalty ? 512f : 1024f);
            }
            float cx = r.x + .6f * r.width;
            Glow(new Rect(cx - 88, r.y + 1, 176, r.height - 2), Alpha(tint, .05f + .12f * Wave(.86)));
            for (int i = 0; i < 2; i++)
            {
                var cloud = new Rect(r.x + r.width * (.09f + .32f * i + .17f * Wave(.094, i * 2.3)),
                    r.y + r.height * (.22f + i * .18f), .41f * r.width, .55f * r.height);
                Paint(cloud, 0, 128, 512, 80, Alpha(tint, .18f));
            }
            // Pure time-based motion. Opening the menu never advances the game's RNG.
            for (int i = 0; i < 15; i++)
            {
                float x = r.x + r.width * (.28f + (i * 47 % 49) * .009f) + 10 * Wave(.12, i);
                float y = r.y + 8 + (i * 37 % 47);
                float d = i % 4 == 0 ? 13 : 7;
                Paint(new Rect(x - d / 2, y - d / 2, d, d), 164, 64, 64, 64,
                    Alpha(Color.white, .13f + Wave(1.27, i * 4.4) * .78f));
            }
            Frame(r, tint, .41f, 16);
        }

        internal static bool Tab(Rect r, string label, bool selected)
        {
            Glyph glyph;
            if (label == "Rogue Trials") glyph = Glyph.Challenges;
            else if (label == "Story quests") glyph = Glyph.Guide;
            else if (label == "All") glyph = Glyph.Items;
            else if (label == "Recent") glyph = Glyph.History;
            else if (!Enum.TryParse(label, out glyph)) glyph = Glyph.Shield;
            Color tint = glyph == Glyph.Miracle ? Grace : glyph == Glyph.Contracts ? Crimson :
                glyph == Glyph.Prestige || label == "Challenges" ? Amber : glyph == Glyph.Anomaly ? Shard : Cyan;
            return Button(r, label, selected: selected, accent: tint, icon: glyph);
        }

        internal static bool Button(Rect r, string label, bool active = true, bool selected = false,
            string hint = null, Color? accent = null, Glyph? icon = null)
        {
            label = label ?? "";
            bool hover = active && Mouse.IsOver(r);
            bool maxPoints = label.EndsWith(" MP", StringComparison.Ordinal);
            Color tint = accent ?? (maxPoints ? Gold : Cyan);
            bool price = maxPoints || label.EndsWith(" RP", StringComparison.Ordinal);
            if (Painting)
            {
                var fill = selected ? Color.Lerp(Midnight, tint, .205f) : active ? Surface : Panel;
                Widgets.DrawBoxSolid(r, fill);
                Paint(r, 68, 64, 24, 32, Alpha(Color.white, active ? .50f : .16f));
                if (hover) Glow(r, Alpha(tint, .23f));
                Frame(r, hover || selected ? tint : Steel, hover ? .97f : selected ? .7f : active ? .35f : .14f,
                    icon.HasValue || selected || hover ? 10 : active ? 6 : 0);
                if (selected) Widgets.DrawBoxSolid(new Rect(r.x + 2, r.yMax - 2, r.width - 4, 2), tint);
            }
            Color ink = !active ? new Color32(147, 159, 178, 255) :
                selected || price || hover ? tint : Color.white;
            Rect caption = r.ContractedBy(2);
            var font = GameFont.Small;
            if (icon.HasValue)
            {
                var old = Text.Font;
                float width;
                try
                {
                    Text.Font = font;
                    width = Mathf.Ceil(Text.CalcSize(label).x);
                    if (width + 12 > caption.width)
                    {
                        Text.Font = font = GameFont.Tiny;
                        width = Mathf.Ceil(Text.CalcSize(label).x);
                    }
                }
                finally { Text.Font = old; }
                float gap = width + 22 > caption.width ? 2 : 4;
                float size = Math.Min(18, Mathf.Floor(caption.width - width - gap));
                if (size >= 10)
                {
                    float x = Mathf.Floor(r.center.x - (width + size + gap) * .5f);
                    Icon(new Rect(x, r.center.y - size / 2, size, size), icon.Value, selected || hover ? tint : Muted);
                    caption.xMin = x + size + gap - 1;
                    caption.width = width + 2;
                }
            }
            Label(caption, label, ink, font, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(hint)) TooltipHandler.TipRegion(r, hint);
            return active && Widgets.ButtonInvisible(r);
        }

        internal static void PeakMarker(float x,float y)
        {
            if(!Painting) return;
            var tick=new Rect(Mathf.Round(x)-1,Mathf.Round(y)-5,2,10);
            Widgets.DrawBoxSolid(tick.ExpandedBy(1),Midnight);
            Widgets.DrawBoxSolid(tick,Gold);
            Widgets.DrawBoxSolid(new Rect(tick.x-1,tick.y,4,2),Gold);
        }

        internal static void SkillBar(Rect r, int level, int peak)
        {
            if (!Painting) return;
            float marker=r.x+r.width*Mathf.Clamp01(peak/20f);
            bool over = level > 20;
            if (over) Glow(new Rect(r.x, r.y - 6, r.width, 15), Alpha(Gold, .55f));
            Widgets.DrawBoxSolid(r, Midnight);
            Frame(r.ExpandedBy(1), over ? Amber : Steel, over ? .8f : .56f);
            r.width *= Mathf.Clamp01(level / 20f);
            if (r.width > 0)
            {
                Widgets.DrawBoxSolid(r, over ? Gold : Cyan);
                Widgets.DrawBoxSolid(new Rect(r.x, r.yMax - 1, r.width, 1), Alpha(Midnight, .38f));
            }
            PeakMarker(marker,r.center.y);
        }

        internal static void TrialFrame(Rect r, Color color, int tier)
        {
            if (!Painting) return;
            Widgets.DrawBoxSolid(r, Panel);
            Frame(r, color, .29f + .12f * tier, 8 + 3 * tier);
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, 3, r.height), color);
            if (tier >= 2)
            {
                Frame(r.ContractedBy(3), color, .13f + .045f * tier);
                for (int i = 1; i < tier; i++)
                    Icon(new Rect(r.xMax - 16 - i * 12, r.y, 12, 12), Glyph.Max, color);
            }
            if (tier == (int)TrialTier.Mythical)
            {
                float center = r.x + 90 + (r.width - 180) * Wave(.69);
                Glow(new Rect(center - 85, r.y, 170, 19), Alpha(color, .32f));
                Widgets.DrawBoxSolid(new Rect(center - 27, r.y, 54, 1), Alpha(Grace, .55f));
            }
        }

        internal static void GeneRow(Rect r, int index)
        {
            Widgets.DrawBoxSolid(r, index % 2 == 0 ? Panel : Surface);
            Paint(new Rect(r.x + r.width * .22f, r.y + 1, r.width * .48f, r.height - 2),
                0, 212, 512, 64, Alpha(Cyan, .17f));
        }

        internal static void VoidRow(Rect r, int index)
        {
            Widgets.DrawBoxSolid(r, index % 2 == 0 ? new Color32(31, 23, 49, 241) : new Color32(43, 30, 62, 241));
            Paint(new Rect(r.x + r.width * .12f, r.y, r.width * .64f, r.height),
                0, 276, 512, 64, Alpha(Shard, .13f + .16f * Wave(1.5, index)));
            Frame(r, Shard, .18f, 10);
        }

        internal static void Insignia(Rect r, string story, bool completed)
        {
            if (!Painting) return;
            Glyph icon;
            switch (story)
            {
                case "Ship launch": icon = Glyph.Ship; break;
                case "Royal ascent": icon = Glyph.Imperial; break;
                case "Archonexus": icon = Glyph.Nexus; break;
                case "Void awakening": icon = Glyph.Anomaly; break;
                case "Mechhive": icon = Glyph.Mechanitor; break;
                default: icon = Glyph.Shield; break;
            }
            if (completed) Glow(r.ExpandedBy(7), Alpha(Gold, .38f));
            Icon(r, icon, completed ? Gold : Alpha(Steel, .74f));
        }

        internal static void Illuminate(Rect r, float elapsed)
        {
            float light = Mathf.SmoothStep(0, 1, (elapsed - .36f) * 2.1f);
            Widgets.DrawBoxSolid(r, Alpha(Color.black, Mathf.SmoothStep(0, 1, elapsed * 2.35f)));
            if (light <= 0) return;
            var face = new Rect(r.center.x - 50, r.center.y - 50, 100, 100);
            Glow(face.ExpandedBy(100), Alpha(Cyan, light * .47f));
            var old = GUI.color;
            GUI.color = Alpha(Color.white, light);
            try { GUI.DrawTexture(face, mark); }
            finally { GUI.color = old; }
        }
    }
}
