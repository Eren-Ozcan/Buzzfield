using System;

namespace Buzzfield.Core
{
    /// <summary>
    /// The "show me" hints that teach a feature the first time it can be used, one bit each in
    /// <see cref="SaveData.tutorialsDone"/>. New members take the next free bit.
    /// </summary>
    [Flags]
    public enum Tutorial
    {
        None = 0,
        /// <summary>The first upgrade the player can pay for.</summary>
        FirstUpgrade = 1 << 0,
        /// <summary>Three bees of one kind can merge.</summary>
        FirstEvolve = 1 << 1,
        /// <summary>The hive with the rare bees opened after the first Queen move.</summary>
        Hive = 1 << 2,
        /// <summary>The garden has bloomed enough for the first Queen move.</summary>
        QueenMove = 1 << 3,
    }

    public static class Tutorials
    {
        public static bool IsDone(int mask, Tutorial tutorial) => (mask & (int)tutorial) != 0;

        public static int MarkDone(int mask, Tutorial tutorial) => mask | (int)tutorial;
    }

    /// <summary>What may pulse on screen right now; only one thing at a time does.</summary>
    public enum AttentionTarget
    {
        None = 0,
        /// <summary>A "show me" hint points at a new feature.</summary>
        Tutorial = 1,
        /// <summary>The "swipe across the flowers" hint.</summary>
        SwipeHint = 2,
        /// <summary>The goal pill, with a reward to collect.</summary>
        Goal = 3,
        /// <summary>An upgrade the player can pay for, after a few idle seconds.</summary>
        Upgrade = 4,
    }

    /// <summary>
    /// The one-pulse rule: at most one element breathes at a time, picked by priority. Nothing
    /// pulses while a panel or banner is up; the upgrade nudge waits for a few idle seconds.
    /// </summary>
    public static class AttentionRules
    {
        public static AttentionTarget Pick(bool screenBusy, bool tutorialShown, bool swipeHintShown, bool goalClaimable,
            bool upgradeAffordable, double idleSeconds, double idleThreshold)
        {
            if (screenBusy)
                return AttentionTarget.None;
            if (tutorialShown)
                return AttentionTarget.Tutorial;
            if (swipeHintShown)
                return AttentionTarget.SwipeHint;
            if (goalClaimable)
                return AttentionTarget.Goal;
            if (upgradeAffordable && idleSeconds >= idleThreshold)
                return AttentionTarget.Upgrade;
            return AttentionTarget.None;
        }
    }
}
