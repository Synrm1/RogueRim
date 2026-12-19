using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class Wallet
    {
        // Index into the append-only history, including any intervening prestige records.
        // Only luminance and opacity are saved. Never retain dead pawns or their world.
        internal Dictionary<int,string> engravings = new Dictionary<int,string>();
    }

    public sealed partial class RogueRun
    {
        private sealed partial class BoundaryWindow
        {
            private int portraitFrames;

            private void CaptureEngraving()
            {
                if (Event.current.type != EventType.Repaint || run.Hero == null || portraitFrames >= 4) return;
                // Give the portrait renderer time to populate its cache before reading it once.
                if (++portraitFrames < 4) return;
                int key = run.wallet.history.FindLastIndex(s => s.StartsWith("Life ", StringComparison.Ordinal));
                if (key < 0 || run.wallet.engravings.ContainsKey(key)) return;
                try
                {
                    string image = RogueUI.Engrave(run.Hero);
                    if (image != null) run.wallet.engravings[key] = image;
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[Rim Rogue] Portrait unavailable. Using the archive insignia. " + ex.Message, 7310694);
                }
            }
        }
    }

    internal static partial class RogueUI
    {
        private const int Side = 40;

        // Ask the renderer for an upright likeness even if the pawn died lying down.
        // This has no effect on the pawn's actual health or posture.
        internal static RenderTexture Portrait(Pawn pawn) =>
            PortraitsCache.Get(pawn, new Vector2(62, 62), Rot4.South,
                healthStateOverride: pawn.Dead ? PawnHealthState.Mobile : (PawnHealthState?)null);

        internal static string Engrave(Pawn pawn)
        {
            var portrait = Portrait(pawn);
            if (portrait == null || portrait.width < 1 || portrait.height < 1) return null;
            int w = portrait.width, h = portrait.height;
            var previous = RenderTexture.active;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels;
            try
            {
                RenderTexture.active = portrait;
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                pixels = copy.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(copy);
            }
            var data = new byte[Side * Side];
            int visible = 0;
            for (int y = 0; y < Side; y++)
                for (int x = 0; x < Side; x++)
                {
                    Color32 c = pixels[((2 * y + 1) * h / (2 * Side)) * w + (2 * x + 1) * w / (2 * Side)];
                    int tone = (3 * c.r + 6 * c.g + c.b) / 160;
                    data[y * Side + x] = (byte)((c.a & 240) | tone);
                    if (c.a > 128 && tone > 0) visible++;
                }
            return visible < 20 ? null : Convert.ToBase64String(data);
        }

        internal static Texture2D RestoreEngraving(string image)
        {
            if (string.IsNullOrEmpty(image)) return null;
            byte[] data;
            try { data = Convert.FromBase64String(image); }
            catch (FormatException) { return null; }
            if (data.Length != Side * Side) return null;
            var pixels = new Color32[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                int tone = (data[i] & 15) * 14 + 36;
                pixels[i] = new Color32((byte)tone, (byte)(tone * .95f), (byte)(tone * .86f), (byte)((data[i] >> 4) * 14));
            }
            var texture = new Texture2D(Side, Side, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        internal static void ArchiveFrame(Rect row, Texture2D portrait, bool prestige)
        {
            if (!Painting) return;
            var ink = prestige ? Amber : Gold;
            Frame(row, ink, .29f, 13);
            float side = Math.Min(Side, row.height - 8);
            var face = new Rect(row.x + 10, row.center.y - side / 2, side, side);
            Widgets.DrawBoxSolid(face, Midnight);
            if (portrait != null) GUI.DrawTexture(face, portrait);
            else Icon(face.ContractedBy(4), prestige ? Glyph.Prestige : Glyph.Overview, Alpha(ink, .65f));
            Frame(face, ink, .5f, 9);
            Paint(new Rect(row.xMax - 152, row.center.y - 18, 128, 36), 0, 350, 128, 36, Alpha(ink, .19f));
        }
    }

    public sealed partial class RogueTab
    {
        private readonly Dictionary<int,Texture2D> portraits = new Dictionary<int,Texture2D>();

        private void DrawRecord(Rect row, int index)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!portraits.TryGetValue(index, out var portrait))
            {
                if (owner.Engravings.TryGetValue(index, out string data))
                    portrait = RogueUI.RestoreEngraving(data);
                portraits[index] = portrait;
            }
            RogueUI.ArchiveFrame(row, portrait, owner.History[index].StartsWith("Prestige", StringComparison.Ordinal));
        }

        private void ClearRecords()
        {
            foreach (var face in portraits.Values)
                if (face != null) UnityEngine.Object.Destroy(face);
            portraits.Clear();
        }
    }
}
