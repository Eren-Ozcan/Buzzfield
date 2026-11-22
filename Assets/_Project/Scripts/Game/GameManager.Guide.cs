using Buzzfield.Core;
using Buzzfield.Platform;
using Buzzfield.UI;
using Buzzfield.Upgrades;
using UnityEngine;

namespace Buzzfield.Game
{
    /// <summary>
    /// Guiding the eye: the one-pulse rule (only one thing breathes at a time, picked by
    /// <see cref="AttentionRules"/>), the glow on an affordable upgrade after a few idle seconds,
    /// and the "show me" hints that point at a feature the first time it can be used and are
    /// marked seen when the player uses it (<see cref="Tutorial"/>, saved in
    /// <see cref="SaveData.tutorialsDone"/>).
    /// </summary>
    public sealed partial class GameManager
    {
        [Header("Guide")]
        [SerializeField] private GuideView guide;
        [SerializeField] private AttentionGlowView attentionGlow;

        private int tutorialsDone;
        private double lastInputTime;
        private Tutorial shownTutorial;
        private int tutorialsLogged;
        private float guideShownSeconds;

        /// <summary>What has the one pulse right now.</summary>
        public AttentionTarget Attention { get; private set; }

        /// <summary>The "show me" hint on screen, or <see cref="Tutorial.None"/>.</summary>
        public Tutorial ShownTutorial => shownTutorial;

        /// <summary>The "show me" hints already seen, one bit each.</summary>
        public int TutorialsDone => tutorialsDone;

        /// <summary>Needs the swipe catcher, the goal view and the bottom bar.</summary>
        private void InitGuide()
        {
            guide.Hide();
            attentionGlow.Init(feedbackSettings);
            swipeHint.Feedback = feedbackSettings;
            swipeCatcher.OnPress += HandleAnyPress;
            lastInputTime = Time.unscaledTimeAsDouble;
        }

        private void DisposeGuide()
        {
            if (swipeCatcher != null)
                swipeCatcher.OnPress -= HandleAnyPress;
        }

        private void ApplyGuideMotion(bool reduce)
        {
            guide.ReducedMotion = reduce;
            attentionGlow.ReducedMotion = reduce;
        }

        private void HandleAnyPress(Vector2 _) => MarkInput();

        /// <summary>A touch anywhere: the idle nudge waits again.</summary>
        private void MarkInput()
        {
            lastInputTime = Time.unscaledTimeAsDouble;
            if (attentionGlow.IsShowing)
                attentionGlow.Hide();
        }

        /// <summary>Seconds since the last touch.</summary>
        public double IdleSeconds => Time.unscaledTimeAsDouble - lastInputTime;

        private bool IsScreenBusy() =>
            IsModalOpen() || gardenComplete.IsShowing || celebration.IsShowing || ads.IsShowing || store.IsPurchasing;

        private void TickGuide(float unscaledDeltaTime)
        {
            bool busy = IsScreenBusy();
            TickTutorials(busy, unscaledDeltaTime);
            RectTransform card = bottomBar.AffordableCard();
            Attention = AttentionRules.Pick(busy, guide.IsShowing, swipeHint.IsVisible, goalView.IsClaimable,
                card != null, IdleSeconds, feedbackSettings.IdleHintSeconds);
            bool motion = !playerSettings.reduceMotion;
            swipeHint.PulseAllowed = motion && Attention == AttentionTarget.SwipeHint;
            goalView.PulseAllowed = motion && Attention == AttentionTarget.Goal;
            if (Attention == AttentionTarget.Upgrade)
            {
                if (attentionGlow.Target != card)
                    attentionGlow.Show(card);
            }
            else if (attentionGlow.IsShowing)
            {
                attentionGlow.Hide();
            }
        }

        private void TickTutorials(bool busy, float dt)
        {
            // Seeing the panel the hint points at is using it.
            if (queenPanel.IsOpen && prestige.CanMove(bloom.Fraction, economy.Honey))
                MarkTutorialDone(Tutorial.QueenMove);
            if (hivePanel.IsOpen)
                MarkTutorialDone(Tutorial.Hive);

            Tutorial next = Tutorial.None;
            RectTransform target = null;
            string text = null;
            // A hint the player keeps playing past steps aside, and comes back once they pause.
            if (guide.IsShowing)
                guideShownSeconds += dt;
            bool snoozed = guideShownSeconds > feedbackSettings.GuideSeconds && IdleSeconds < feedbackSettings.IdleHintSeconds;
            if (!snoozed && guideShownSeconds > feedbackSettings.GuideSeconds)
                guideShownSeconds = 0f;
            // The swipe lesson comes first, and only one hand is ever on screen.
            if (!busy && !snoozed && !swipeHint.IsVisible)
                next = NextTutorial(out target, out text);
            if (next == Tutorial.None)
            {
                if (guide.IsShowing)
                    guide.Hide();
                shownTutorial = Tutorial.None;
                return;
            }
            if (!Tutorials.IsDone(tutorialsLogged, next))
            {
                tutorialsLogged = Tutorials.MarkDone(tutorialsLogged, next);
                FirebaseServices.Log("tutorial_show", ("step", next.ToString()));
            }
            shownTutorial = next;
            guide.Show(target, text);
        }

        /// <summary>The first hint whose feature can be used now and has not been seen.</summary>
        private Tutorial NextTutorial(out RectTransform target, out string text)
        {
            if (!Tutorials.IsDone(tutorialsDone, Tutorial.FirstEvolve) && upgrades.CanEvolve)
            {
                target = bottomBar.CardOf(UpgradeCard.Evolve);
                text = Strings.TutorialEvolve;
                return Tutorial.FirstEvolve;
            }
            if (!Tutorials.IsDone(tutorialsDone, Tutorial.FirstUpgrade))
            {
                target = bottomBar.AffordableCard();
                text = Strings.TutorialUpgrade;
                if (target != null)
                    return Tutorial.FirstUpgrade;
            }
            if (!Tutorials.IsDone(tutorialsDone, Tutorial.QueenMove) && prestige.CanMove(bloom.Fraction, economy.Honey))
            {
                target = queenPanel.OpenButton;
                text = Strings.TutorialQueen;
                return Tutorial.QueenMove;
            }
            if (!Tutorials.IsDone(tutorialsDone, Tutorial.Hive) && hivePanel.IsButtonShown)
            {
                target = hivePanel.OpenButton;
                text = Strings.TutorialHive;
                return Tutorial.Hive;
            }
            target = null;
            text = null;
            return Tutorial.None;
        }

        private void MarkTutorialDone(Tutorial tutorial)
        {
            if (Tutorials.IsDone(tutorialsDone, tutorial))
                return;
            tutorialsDone = Tutorials.MarkDone(tutorialsDone, tutorial);
            FirebaseServices.Log("tutorial_done", ("step", tutorial.ToString()));
            if (shownTutorial == tutorial)
            {
                guide.Hide();
                shownTutorial = Tutorial.None;
            }
        }
    }
}
