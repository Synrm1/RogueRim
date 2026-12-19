using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal static partial class Hooks
    {
        static void CombinedStart() => RogueRun.Live?.TrackVoidUniverse();

        // The cult leader can resolve the Void directly without the usual node signal.
        static void CombinedFinish(bool __runOriginal)
        {
            if(__runOriginal) RogueRun.Live?.CompleteVoidUniverse();
        }
    }

    public sealed partial class RogueRun
    {
        internal static bool VoidUniverseActive => ModsConfig.AnomalyActive && ModsConfig.OdysseyActive &&
            ModsConfig.IsActive("hailuan.voiduniverse");

        // These IDs belong to this world only. The alliance may leave the core intact,
        // or the core can fall before the Void is resolved.
        private int combinedAwakening=-1, combinedHive=-1;

        internal void TrackVoidUniverse()
        {
            var map=Find.Anomaly?.monolith?.Map;
            var quests=Find.QuestManager.ActiveQuestsListForReading;
            var awakening=quests.LastOrDefault(q=>q.root==QuestScriptDefOf.EndGame_VoidAwakening && q.State==QuestState.Ongoing);
            if(awakening==null || settled.Contains(awakening.id)) return;
            combinedAwakening=combinedHive=-1;
            if(map==null || !map.listerThings.AnyThingWithDef(ThingDefOf.CerebrexCore)) return;
            combinedAwakening=awakening.id;
            // Match the actual hive site, never a different orbital quest.
            combinedHive=quests.FirstOrDefault(q=>q.root==QuestScriptDefOf.Gravcore_Mechhive &&
                q.PartsListForReading.OfType<QuestPart_SpawnWorldObject>().Any(p=>p.worldObject==map.Parent))?.id ?? -1;
        }

        internal void CompleteVoidUniverse()
        {
            if(combinedAwakening<0 || settled.Contains(combinedAwakening)) return;
            var quest=Find.QuestManager.QuestsListForReading.FirstOrDefault(q=>q.id==combinedAwakening);
            if(quest==null || (quest.State!=QuestState.Ongoing && quest.State!=QuestState.EndedSuccess)) return;
            settled.Add(combinedAwakening);
            Story("Void awakening");
            if(combinedHive<0 || settled.Add(combinedHive)) Story("Mechhive");
        }
    }
}
