using System.Collections;
using System.Reflection;
using Buzzfield.Core;
using Buzzfield.Game;
using Buzzfield.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Buzzfield.Tests.PlayMode
{
    /// <summary>
    /// The feel layer against the real Main scene: the reason over a refused tap, counting counters,
    /// the one-pulse rule, the idle nudge, the "show me" hint, the epic banner, the feel table and
    /// the reduce motion setting.
    /// </summary>
    public class JuiceFlowTests
    {
        GameManager game;
        UiFeedbackSettings feedback;
        UiEffectsView effects;

        [UnitySetUp]
        public IEnumerator LoadMain()
        {
            TestSave.Clear();
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            Assert.That(game, Is.Not.Null);
            feedback = Hidden<UiFeedbackSettings>(game, "feedbackSettings");
            effects = Hidden<UiEffectsView>(game, "uiEffects");
        }

        [Test]
        public void FeelTable_HasEveryMoment_AndBigMomentsUseTwoChannels()
        {
            FeelSettings table = Hidden<FeelSettings>(game, "feelSettings");
            foreach (FeelEvent feelEvent in System.Enum.GetValues(typeof(FeelEvent)))
            {
                Assert.That(table.Has(feelEvent), feelEvent.ToString());
                EventFeel row = table.Event(feelEvent);
                TierFeel tier = table.Tier(row.tier);
                Assert.That(row.hasSound || tier.haptic != HapticStrength.None, $"{feelEvent} has a sound or a vibration.");
                if (row.tier >= FeelTier.Big)
                    Assert.That(tier.haptic, Is.GreaterThanOrEqualTo(HapticStrength.Medium), $"{feelEvent} vibrates firmly.");
            }
            Assert.That(table.Tier(FeelTier.Epic).haptic, Is.EqualTo(HapticStrength.Heavy));
            Assert.That(table.Tier(FeelTier.Micro).haptic, Is.LessThanOrEqualTo(table.Tier(FeelTier.Small).haptic));
            Assert.That(table.Tier(FeelTier.Small).haptic, Is.LessThanOrEqualTo(table.Tier(FeelTier.Big).haptic));
        }

        [UnityTest]
        public IEnumerator TapOnUnaffordable_SaysWhatIsMissing()
        {
            Button button = AddBeeButton();
            yield return null;
            Assert.That(button.interactable, Is.False);

            PressAndRelease(button);
            Assert.That(effects.IsNoteShown, "The reason shows over the button.");
            Assert.That(effects.LastNote, Does.Contain("more honey"));
            Assert.That(game.FeelCount(FeelEvent.Refused), Is.EqualTo(1));

            yield return new WaitForSecondsRealtime(feedback.ReasonSeconds + 0.1f);
            Assert.That(effects.IsNoteShown, Is.False, "It fades by itself.");
        }

        [UnityTest]
        public IEnumerator HoneyLump_CountsUp_ThenSettles()
        {
            yield return new WaitForSecondsRealtime(0.3f);
            var hud = Hidden<HudView>(game, "hud");
            game.DebugGrantHoney(BigNumber.Create(5, 6));
            yield return null;
            Assert.That(hud.IsCountingHoney, "A lump counts up instead of jumping.");
            yield return new WaitForSecondsRealtime(feedback.CountUpMaxSeconds + 0.3f);
            Assert.That(hud.IsCountingHoney, Is.False);
        }

        [UnityTest]
        public IEnumerator OnlyOneThing_PulsesAtATime()
        {
            var hint = Hidden<SwipeHintView>(game, "swipeHint");
            var goal = Hidden<GoalView>(game, "goalView");
            var glow = Hidden<AttentionGlowView>(game, "attentionGlow");
            var guide = Hidden<GuideView>(game, "guide");
            Assert.That(hint.IsVisible);
            yield return null;
            Assert.That(game.Attention, Is.EqualTo(AttentionTarget.SwipeHint));

            // Shake, earn, claim and idle: at no frame do two things ask for attention.
            float end = Time.realtimeSinceStartup + feedback.IdleHintSeconds + 2f;
            while (Time.realtimeSinceStartup < end)
            {
                if (hint.IsVisible)
                {
                    game.DebugRefillPollen();
                    game.ShakeAllFlowers();
                }
                int pulsing = (hint.IsPulsing ? 1 : 0) + (goal.IsPulsing ? 1 : 0) + (glow.IsShowing ? 1 : 0) + (guide.IsShowing ? 1 : 0);
                Assert.That(pulsing, Is.LessThanOrEqualTo(1), $"Attention: {game.Attention}");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ShowMe_PointsAtTheFirstUpgrade_UntilItIsBought()
        {
            yield return HideSwipeHint();
            game.DebugGrantHoney(game.Upgrades.AddBeeCost * BigNumber.FromDouble(4));
            yield return null;
            yield return null;
            var guide = Hidden<GuideView>(game, "guide");
            Assert.That(game.ShownTutorial, Is.EqualTo(Tutorial.FirstUpgrade));
            Assert.That(guide.IsShowing);
            Assert.That(guide.Text, Is.EqualTo(Strings.TutorialUpgrade));
            Assert.That(TestUi.Reachable(AddBeeButton()), "The hint takes no touch: the card stays tappable.");

            Assert.That(game.Upgrades.TryAddBee());
            yield return null;
            Assert.That(Tutorials.IsDone(game.TutorialsDone, Tutorial.FirstUpgrade));
            Assert.That(game.ShownTutorial, Is.Not.EqualTo(Tutorial.FirstUpgrade));
        }

        [UnityTest]
        public IEnumerator IdlePlayer_IsNudgedTowardAnAffordableUpgrade()
        {
            yield return HideSwipeHint();
            game.DebugGrantHoney(game.Upgrades.AddBeeCost * BigNumber.FromDouble(2));
            Assert.That(game.Upgrades.TryAddBee(), "Buying once marks the first-upgrade hint seen.");
            if (game.TryClaimGoal())
                yield return null;
            game.DebugGrantHoney(game.Upgrades.AddBeeCost * BigNumber.FromDouble(4));
            var glow = Hidden<AttentionGlowView>(game, "attentionGlow");
            yield return null;
            Assert.That(glow.IsShowing, Is.False, "No nudge while the player is busy.");

            ((IUiCues)game).Tap();
            float end = Time.realtimeSinceStartup + feedback.IdleHintSeconds + 1.5f;
            while (!glow.IsShowing && Time.realtimeSinceStartup < end)
                yield return null;
            if (game.Attention == AttentionTarget.Goal)
                Assert.Ignore("A goal became claimable and has the pulse; the nudge correctly waits.");
            Assert.That(glow.IsShowing, "After a few idle seconds an affordable upgrade glows.");
            Assert.That(game.IdleSeconds, Is.GreaterThanOrEqualTo(feedback.IdleHintSeconds - 0.05f));

            ((IUiCues)game).Tap();
            Assert.That(glow.IsShowing, Is.False, "A touch stops the nudge.");
        }

        [UnityTest]
        public IEnumerator QueenMove_IsCelebrated_WithBannerSoundAndHeavyVibration()
        {
            game.Settings.vibration = VibrationMode.All;
            game.DebugCompleteGarden();
            game.DebugGrantHoney(game.Prestige.MoveCost * BigNumber.FromDouble(2));
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(game.TryMoveQueen());
            var banner = Hidden<CelebrationView>(game, "celebration");
            Assert.That(banner.IsShowing);
            Assert.That(banner.Title, Is.EqualTo(Strings.QueenMovedTitle));
            Assert.That(game.FeelCount(FeelEvent.QueenMoved), Is.EqualTo(1));
            Assert.That(game.LastPulse, Is.EqualTo(HapticStrength.Heavy));
            yield return new WaitForSecondsRealtime(banner.TotalSeconds + 0.2f);
            Assert.That(banner.IsShowing, Is.False, "The banner goes by itself.");
        }

        [UnityTest]
        public IEnumerator ReduceMotion_CalmsTheInterface()
        {
            TestUi.Press("SettingsButton");
            yield return null;
            TestUi.Press("Motion");
            Assert.That(game.Settings.reduceMotion);
            TestUi.Press("CloseButton");
            yield return null;

            var hint = Hidden<SwipeHintView>(game, "swipeHint");
            Assert.That(hint.IsPulsing, Is.False, "Nothing breathes.");

            // The refused wiggle is much smaller.
            Button button = AddBeeButton();
            PressAndRelease(button);
            float biggest = 0f;
            float end = Time.realtimeSinceStartup + feedback.ShakeDuration;
            while (Time.realtimeSinceStartup < end)
            {
                biggest = Mathf.Max(biggest, Quaternion.Angle(button.transform.localRotation, Quaternion.identity));
                yield return null;
            }
            Assert.That(biggest, Is.LessThanOrEqualTo(feedback.ShakeDegrees * feedback.ReducedMotionScale + 0.01f));

            // No sparkles on a purchase.
            int sparkles = effects.SparklesThrown;
            game.DebugGrantHoney(game.Upgrades.AddBeeCost);
            Assert.That(game.Upgrades.TryAddBee());
            Assert.That(effects.SparklesThrown, Is.EqualTo(sparkles));
        }

        IEnumerator HideSwipeHint()
        {
            var hint = Hidden<SwipeHintView>(game, "swipeHint");
            float end = Time.realtimeSinceStartup + 10f;
            while (hint.IsVisible && Time.realtimeSinceStartup < end)
            {
                game.DebugRefillPollen();
                game.ShakeAllFlowers();
                yield return null;
            }
            Assert.That(hint.IsVisible, Is.False);
        }

        static void PressAndRelease(Button button)
        {
            var pointer = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        Button AddBeeButton() =>
            Hidden<Button>(Hidden<UpgradeButtonView>(Hidden<BottomBarView>(game, "bottomBar"), "addBeeButton"), "button");

        static T Hidden<T>(object owner, string name)
        {
            FieldInfo field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            return (T)field.GetValue(owner);
        }
    }
}
