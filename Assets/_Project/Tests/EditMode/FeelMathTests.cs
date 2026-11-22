using Buzzfield.Core;
using NUnit.Framework;

namespace Buzzfield.Tests.EditMode
{
    /// <summary>The counting counters, the prize build-up, the one-pulse rule and the "show me" hint bits.</summary>
    public class FeelMathTests
    {
        [Test]
        public void CountUp_IsShortForASmallShare_AndLongestForAllOfIt()
        {
            Assert.That(FeelMath.CountUpSeconds(0.0, 0.4f, 1.2f), Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(FeelMath.CountUpSeconds(1.0, 0.4f, 1.2f), Is.EqualTo(1.2f).Within(1e-5f));
            Assert.That(FeelMath.CountUpSeconds(5.0, 0.4f, 1.2f), Is.EqualTo(1.2f).Within(1e-5f), "Capped at the longest.");
            Assert.That(FeelMath.CountUpSeconds(double.NaN, 0.4f, 1.2f), Is.EqualTo(0.4f));
            Assert.That(FeelMath.CountUpSeconds(0.1, 0.4f, 1.2f), Is.LessThan(FeelMath.CountUpSeconds(0.5, 0.4f, 1.2f)));
        }

        [Test]
        public void CountUpEase_StartsFast_AndLandsOnTheValue()
        {
            Assert.That(FeelMath.CountUpEase(0f), Is.Zero);
            Assert.That(FeelMath.CountUpEase(1f), Is.EqualTo(1f));
            Assert.That(FeelMath.CountUpEase(2f), Is.EqualTo(1f));
            Assert.That(FeelMath.CountUpEase(0.5f), Is.GreaterThan(0.5f), "Ease-out: past half way at half time.");
            float previous = 0f;
            for (int i = 1; i <= 10; i++)
            {
                float value = FeelMath.CountUpEase(i / 10f);
                Assert.That(value, Is.GreaterThanOrEqualTo(previous));
                previous = value;
            }
        }

        [Test]
        public void Rarity_RunsFromTheSmallestToTheBiggestPrize()
        {
            Assert.That(FeelMath.Rarity(3, 3, 8), Is.Zero);
            Assert.That(FeelMath.Rarity(8, 3, 8), Is.EqualTo(1f));
            Assert.That(FeelMath.Rarity(20, 3, 8), Is.EqualTo(1f));
            Assert.That(FeelMath.Rarity(5, 5, 5), Is.EqualTo(1f), "A fixed prize counts as rare.");
        }

        [Test]
        public void RarerPrizes_BuildUpLonger_AndSparkleMore()
        {
            Assert.That(FeelMath.AnticipationSeconds(0f, 0.3f, 0.8f), Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(FeelMath.AnticipationSeconds(1f, 0.3f, 0.8f), Is.EqualTo(0.8f).Within(1e-5f));
            Assert.That(FeelMath.AnticipationSeconds(0.5f, 0.3f, 0.8f), Is.EqualTo(0.55f).Within(1e-5f));
            Assert.That(FeelMath.SparkleCount(0f, 8, 16), Is.EqualTo(8));
            Assert.That(FeelMath.SparkleCount(1f, 8, 16), Is.EqualTo(16));
            Assert.That(FeelMath.SparkleCount(2f, 8, 16), Is.EqualTo(16));
        }

        [Test]
        public void OnePulse_FollowsThePriority()
        {
            Assert.That(AttentionRules.Pick(true, true, true, true, true, 99, 4), Is.EqualTo(AttentionTarget.None), "Nothing over a panel.");
            Assert.That(AttentionRules.Pick(false, true, true, true, true, 99, 4), Is.EqualTo(AttentionTarget.Tutorial));
            Assert.That(AttentionRules.Pick(false, false, true, true, true, 99, 4), Is.EqualTo(AttentionTarget.SwipeHint));
            Assert.That(AttentionRules.Pick(false, false, false, true, true, 99, 4), Is.EqualTo(AttentionTarget.Goal));
            Assert.That(AttentionRules.Pick(false, false, false, false, true, 99, 4), Is.EqualTo(AttentionTarget.Upgrade));
        }

        [Test]
        public void UpgradeNudge_WaitsForIdleSeconds()
        {
            Assert.That(AttentionRules.Pick(false, false, false, false, true, 3.9, 4), Is.EqualTo(AttentionTarget.None));
            Assert.That(AttentionRules.Pick(false, false, false, false, true, 4, 4), Is.EqualTo(AttentionTarget.Upgrade));
            Assert.That(AttentionRules.Pick(false, false, false, false, false, 99, 4), Is.EqualTo(AttentionTarget.None));
        }

        [Test]
        public void Tutorials_AreOneBitEach()
        {
            int mask = 0;
            Assert.That(Tutorials.IsDone(mask, Tutorial.Hive), Is.False);
            mask = Tutorials.MarkDone(mask, Tutorial.Hive);
            Assert.That(Tutorials.IsDone(mask, Tutorial.Hive));
            Assert.That(Tutorials.IsDone(mask, Tutorial.FirstUpgrade), Is.False);
            Assert.That(Tutorials.MarkDone(mask, Tutorial.Hive), Is.EqualTo(mask), "Marking twice changes nothing.");
        }

        [Test]
        public void Haptics_HaveThreeStrengths_InOrder()
        {
            Assert.That(HapticStrength.Light, Is.LessThan(HapticStrength.Medium));
            Assert.That(HapticStrength.Medium, Is.LessThan(HapticStrength.Heavy));
        }
    }
}
