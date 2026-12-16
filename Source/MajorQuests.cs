using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    // Choosing a reward removes the alternatives and vanilla saves omit Quest.points.
    // Snapshot the offer per world so the preview and the final payment stay identical.
    internal sealed class MajorReward : IExposable
    {
        private float points, silver;
        private int goodwill, honor, duration;
        public MajorReward() { }
        internal MajorReward(Quest quest)
        {
            points = Math.Max(0,quest.points);
            var ends = quest.PartsListForReading.OfType<QuestPart_QuestEnd>().ToList();
            var choiceParts = new HashSet<QuestPart>();
            foreach (var part in quest.PartsListForReading)
            {
                duration = Math.Max(duration,RequiredTicks(part,ends));
                if (!(part is QuestPart_Choice group) || group.choices == null) continue;
                // Take one complete package per independent choice. Never combine
                // the silver from one alternative with the honor from another.
                float bestSilver = 0;
                int bestGoodwill = 0, bestHonor = 0;
                foreach (var choice in group.choices)
                {
                    if (choice?.questParts != null) choiceParts.UnionWith(choice.questParts);
                    if (choice?.rewards == null) continue;
                    float cash = 0;
                    int relations = 0, favor = 0;
                    foreach (var reward in choice.rewards)
                    {
                        if (reward is Reward_Goodwill g) relations += Math.Max(0,g.amount);
                        else if (reward is Reward_RoyalFavor h) favor += Math.Max(0,h.amount);
                        else if (reward != null)
                        {
                            cash += MarketValue(reward);
                        }
                    }
                    if (Value(cash,relations,favor) <= Value(bestSilver,bestGoodwill,bestHonor)) continue;
                    bestSilver = cash;
                    bestGoodwill = relations;
                    bestHonor = favor;
                }
                silver += bestSilver;
                goodwill += bestGoodwill;
                honor += bestHonor;
            }
            // Some quests give a fixed faction reward on success outside the choice.
            bool OnSuccess(string signal) => !string.IsNullOrEmpty(signal) &&
                ends.Any(e=>e.outcome==QuestEndOutcome.Success && e.inSignal==signal);
            foreach (var part in quest.PartsListForReading)
            {
                if (choiceParts.Contains(part)) continue;
                if (part is QuestPart_FactionGoodwillChange g && OnSuccess(g.inSignal)) goodwill += Math.Max(0,g.change);
                if (part is QuestPart_GiveRoyalFavor h && OnSuccess(h.inSignal)) honor += Math.Max(0,h.amount);
            }
        }

        private static float MarketValue(Reward reward)
        {
            // An old save can have missing item references after a mod is removed.
            if (reward is Reward_Items items && items.items != null && items.items.Contains(null))
                return items.items.Where(t=>t!=null).Sum(t=>t.GetInnerIfMinified().MarketValue*t.stackCount);
            float value = reward.TotalMarketValue;
            if (value <= 0 && reward is Reward_DefinedThingDef item && item.thingDef != null)
                value = item.thingDef.BaseMarketValue;
            return value > 0 && !float.IsInfinity(value) ? value : 0;
        }

        // The same wait can have several timers (e.g. a visit and a departure).
        // Use the longest objective timer, never time spent waiting to accept.
        private static int RequiredTicks(QuestPart part,List<QuestPart_QuestEnd> ends)
        {
            if (part == null || part.signalListenMode == QuestPart.SignalListenMode.NotYetAcceptedOnly ||
                part.signalListenMode == QuestPart.SignalListenMode.HistoricalOnly) return 0;
            switch (part)
            {
                case QuestPart_VisitColony v: return v.durationTicks ?? 0;
                case QuestPart_WaitForDurationThenExit w: return w.durationTicks;
                case QuestPart_SagnuophageMeeting m: return m.meetingDurationTicks;
                case QuestPart_Venerate v: return v.venerateDurationTicks;
                case QuestPart_ReimplantXenogerm r: return r.waitDurationTicks;
                case RimWorld.QuestGen.QuestPart_SurveyScanner s:
                    return (int)(HarmonyLib.AccessTools.Field(s.GetType(),"duration")?.GetValue(s) ?? 0);
                case QuestPart_WorldObjectTimeout _:
                case QuestPart_ShuttleLeaveDelay _: return 0;
                case QuestPart_Delay d:
                    if (ends.Any(e=>e.outcome!=QuestEndOutcome.Success && e.inSignal!=null &&
                        (d.outSignalsCompleted?.Contains(e.inSignal)==true || d.OutSignalCompleted==e.inSignal))) return 0;
                    return d.delayTicks;
                default: return 0;
            }
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref points,"points");
            Scribe_Values.Look(ref silver,"silver");
            Scribe_Values.Look(ref goodwill,"goodwill");
            Scribe_Values.Look(ref honor,"honor");
            Scribe_Values.Look(ref duration,"duration");
        }

        private static decimal Value(float cash,int relations,int favor) => (decimal)cash / 10m + 3m * relations + 10m * favor;
        private int ThreatRP => (int)Math.Round(Math.Round(points,MidpointRounding.AwayFromZero) * .25,MidpointRounding.AwayFromZero);
        private int ValueRP => (int)decimal.Ceiling(Value(silver,goodwill,honor));
        private double Days => (double)duration / GenDate.TicksPerDay;
        private int DurationRP => (int)Math.Round(Days * 2,MidpointRounding.AwayFromZero);
        internal int RP => ThreatRP + (ValueRP > 0 ? ValueRP : DurationRP);
        internal int MP => (int)Math.Round(RP / 10.0,MidpointRounding.AwayFromZero);
        internal string Hint
        {
            get
            {
                string text = points.ToString("0.##") + " threat points  ·  +" + ThreatRP + " RP\n";
                if (ValueRP > 0)
                {
                    text += "Best reward package  ·  +" + ValueRP + " RP\n";
                    if (silver > 0) text += silver.ToString("0.##") + " silver at 10 silver per RP\n";
                    if (goodwill > 0) text += goodwill + " goodwill at 3 RP each\n";
                    if (honor > 0) text += honor + " honor at 10 RP each\n";
                    text += "You can choose any reward.\n";
                }
                else text += Days.ToString("0.##") + " quest days at 2 RP per day  ·  +" + DurationRP + " RP\n";
                return text + "Base MP is 10% of base RP, rounded to the nearest whole MP. Your RP limit still applies.";
            }
        }
    }

    public sealed partial class RogueRun
    {
        private Dictionary<int,MajorReward> majorRewards = new Dictionary<int,MajorReward>();
        internal void ForgetOffer(int id) => majorRewards.Remove(id);

        // Match quest scripts, not generated titles, auto-accept flags or threat points.
        // Individual gravcore missions and the Mechhive ending have separate roots.
        private static readonly HashSet<string> PassiveRoots = new HashSet<string>(StringComparer.Ordinal)
        {
            "MechanoidSignal",       // Receive and inspect the free grav engine.
            "GravEngine",            // Background tracker for gravcore opportunities.
            "MonolithMigration",     // Strange signal ends when the monolith arrives.
            "ReliquaryPilgrims",     // Visitors venerate the relic and leave on their own.
            "WandererJoins",         // Ordinary walk-in, separate from rescues and threats.
            "MechanitorStartingMech",
            "DelayedRewardDropPods",
            "RefugeeDelayedReward"
        };
        internal static bool PassiveQuest(Quest q) => PassiveRoots.Contains(q?.root?.defName);
        internal static bool Major(Quest q) => q != null && !q.hidden && !q.hiddenInUI &&
            !PassiveQuest(q) && !ModEndings.IsFinale(q) && q.root?.defName!="Gravcore_Mechhive" &&
            q.root?.defName.StartsWith("EndGame_",StringComparison.Ordinal) != true;

        internal MajorReward RewardFor(Quest q)
        {
            if (!majorRewards.TryGetValue(q.id,out var value))
                majorRewards[q.id] = value = new MajorReward(q);
            return value;
        }
    }
}
