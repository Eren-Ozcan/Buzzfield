using System;

namespace Buzzfield.Core
{
    /// <summary>
    /// How big a moment is. The more often something happens, the lower its tier: a tap is
    /// micro, a purchase small, a claimed goal big, a Queen move epic. Each tier has one set of
    /// channels (vibration, sparkles, banner) in the feel table.
    /// </summary>
    public enum FeelTier
    {
        Micro = 0,
        Small = 1,
        Big = 2,
        Epic = 3,
    }

    /// <summary>
    /// Every player-facing moment that gets feedback. The feel table maps each to a tier and a
    /// sound. New members go at the end: assets store them by value.
    /// </summary>
    public enum FeelEvent
    {
        Refused = 0,
        Shake = 1,
        UpgradeBought = 2,
        BeeAdded = 3,
        EvolvePaid = 4,
        BeeEvolved = 5,
        AbilityBought = 6,
        GoalClaimed = 7,
        GardenCompleted = 8,
        QueenMoved = 9,
        RareBeeJoined = 10,
        RareBeeLevelled = 11,
        ButterflyCaught = 12,
        PouchCaught = 13,
        PouchOpened = 14,
        AdReward = 15,
        StorePurchase = 16,
        DewTimeSkip = 17,
        DewBoost = 18,
        DailyClaimed = 19,
        WelcomeBackCollected = 20,
    }

    /// <summary>Timing of the counting counters and the reveal before a prize opens.</summary>
    public static class FeelMath
    {
        /// <summary>Number of <see cref="FeelEvent"/> members, for tables indexed by event.</summary>
        public static readonly int EventCount = Enum.GetValues(typeof(FeelEvent)).Length;

        /// <summary>
        /// Seconds a counter takes to count up a gain: short for a small part of the new
        /// balance, long when the gain is most of it. <paramref name="share"/> is gain / new balance.
        /// </summary>
        public static float CountUpSeconds(double share, float min, float max)
        {
            if (double.IsNaN(share) || share <= 0)
                return min;
            double t = Math.Sqrt(Math.Min(1.0, share));
            return (float)(min + (max - min) * t);
        }

        /// <summary>Ease-out for counters: fast at first, settling on the new value.</summary>
        public static float CountUpEase(float t)
        {
            if (t <= 0f)
                return 0f;
            if (t >= 1f)
                return 1f;
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        /// <summary>
        /// How rare a roll was, 0 for the smallest prize and 1 for the biggest; a range with
        /// one value counts as rare.
        /// </summary>
        public static float Rarity(double value, double min, double max)
        {
            if (max <= min)
                return 1f;
            double t = (value - min) / (max - min);
            return (float)Math.Max(0.0, Math.Min(1.0, t));
        }

        /// <summary>Seconds of build-up before a prize opens: longer for a rarer one.</summary>
        public static float AnticipationSeconds(float rarity, float min, float max)
        {
            float t = rarity < 0f ? 0f : rarity > 1f ? 1f : rarity;
            return min + (max - min) * t;
        }

        /// <summary>Sparkles thrown out when a prize opens: more for a rarer one.</summary>
        public static int SparkleCount(float rarity, int min, int max)
        {
            float t = rarity < 0f ? 0f : rarity > 1f ? 1f : rarity;
            return min + (int)Math.Round((max - min) * t);
        }
    }
}
