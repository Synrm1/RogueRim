using System;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed partial class Trial
    {
        // Roll a tier before choosing a trial. A large catalog of specialist orders
        // should not crowd out ordinary tasks or make a colony crisis commonplace.
        internal static float OfferWeight(TrialTier tier,float development)
        {
            float growth=.2f+.8f*development;
            return tier switch {
                TrialTier.Common => 40f,
                TrialTier.Uncommon => 30f,
                TrialTier.Rare => 17f*growth,
                TrialTier.Epic => 8f*growth*(float)Math.Sqrt(growth),
                TrialTier.Legendary => 4f*growth*growth,
                TrialTier.Mythical => growth*growth*growth,
                _ => 0f
            };
        }

        internal static string Impact(TrialTier tier) => tier switch {
            TrialTier.Common => "A side task that fits into daily work.",
            TrialTier.Uncommon => "A small commitment that needs some attention.",
            TrialTier.Rare => "Prepare specialists, equipment or a specific plan.",
            TrialTier.Epic => "A major project or battle that calls for a focused effort.",
            TrialTier.Legendary => "A crisis or undertaking that tests the whole colony.",
            TrialTier.Mythical => "A commitment that can change the course of this life.",
            _ => ""
        };

        // Rate the actual requirement. Producing a Legendary item still counts as
        // a workshop project, even at maximum wealth.
        internal TrialTier TierAt(double scale)
        {
            if(GradedOrder)
            {
                var grade=MinimumQuality(scale);
                if(grade>=QualityCategory.Masterwork ||
                    (requiredTech==TechLevel.Spacer && grade>=QualityCategory.Good) ||
                    (requiredTech==TechLevel.Industrial && grade>=QualityCategory.Excellent))
                    return TrialTier.Epic;
                return grade>=QualityCategory.Excellent ? TrialTier.Rare : startingTier;
            }
            if(id=="feast")
                return MealTier(MinimumQuality(scale)) switch {
                    FoodPreferability.MealSimple => TrialTier.Common,
                    FoodPreferability.MealFine => TrialTier.Uncommon,
                    _ => Target(scale)>=300 ? TrialTier.Epic : TrialTier.Rare
                };
            if(id=="mood")
                return MoodPercent(scale) switch {
                    >=85 => TrialTier.Epic, >=75 => TrialTier.Rare, _ => startingTier
                };
            if(id=="science")
                return Target(scale) switch {
                    >=8000 => TrialTier.Epic, >=4000 => TrialTier.Rare,
                    >=1000 => TrialTier.Uncommon, _ => startingTier
                };
            if(id=="harvest")
                return Target(scale) switch {
                    >=3000 => TrialTier.Rare, >=1000 => TrialTier.Uncommon, _ => startingTier
                };
            return id switch {
                "mine" when Target(scale)>=2000 => TrialTier.Uncommon,
                "build" when Target(scale)>=150 => TrialTier.Uncommon,
                "sales" when Target(scale)>=10000 => TrialTier.Rare,
                "recruits" when Target(scale)>=3 => TrialTier.Rare,
                "master" when Target(scale)>=3 => TrialTier.Epic,
                "heavymech" when Target(scale)>=2 => TrialTier.Epic,
                "bionics" when Target(scale)>=4 => TrialTier.Epic,
                "wararms" when Target(scale)>=5 => TrialTier.Epic,
                _ => startingTier
            };
        }

        // The quality premium and the minimum for a harder tier describe the
        // same work. Take the larger amount once, then apply wealth and prestige.
        internal double RatedMP(double scale,int qualityBonus)
        {
            int minimum=TierAt(scale) switch {
                TrialTier.Common => 5,
                TrialTier.Uncommon => 12,
                TrialTier.Rare => 25,
                TrialTier.Epic => GradedOrder && MinimumQuality(scale)==QualityCategory.Legendary ? 55 : 50,
                TrialTier.Legendary => 100,
                TrialTier.Mythical => 225,
                _ => 0
            };
            return Math.Max(minimum,baseMP*(1+qualityBonus/100d));
        }

        // The wallet applies prestige in tenths of a permanent MP before rounding.
        internal int Earnings(double scale,int qualityBonus) =>
            TrialWealth.Round(RatedMP(scale,qualityBonus)*TrialWealth.Percent(scale)/10d);
    }
}
