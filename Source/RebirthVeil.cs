using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        // Leave the setup window on the stack until the fade finishes. This keeps
        // GameComponentUpdate from reopening it and leaves all save logic in BeginNextLife.
        private sealed class RebirthVeil : Window
        {
            private readonly BoundaryWindow source;
            private readonly RogueRun run;
            private double start = -1;
            private bool finished;

            internal RebirthVeil(BoundaryWindow source, RogueRun run)
            {
                this.source = source;
                this.run = run;
                layer = WindowLayer.Super;
                forcePause = absorbInputAroundWindow = true;
                closeOnAccept = closeOnCancel = doWindowBackground = drawShadow = false;
            }

            protected override float Margin => 0;
            protected override void SetInitialSizeAndPosition() =>
                windowRect = new Rect(0, 0, UI.screenWidth, UI.screenHeight);

            public override void DoWindowContents(Rect rect)
            {
                if (Event.current.type != EventType.Repaint) return;
                if (start < 0) start = RogueUI.Seconds;
                RogueUI.Illuminate(rect, (float)(RogueUI.Seconds - start));
            }

            public override void WindowUpdate()
            {
                base.WindowUpdate();
                if (finished || start < 0 || RogueUI.Seconds - start < 1.12) return;
                finished = true;
                Close(false);
                if (Current.Game?.GetComponent<RogueRun>() != run || !Find.WindowStack.IsOpen(source)) return;
                source.Close(false);
                run.BeginNextLife();
            }
        }
    }
}
