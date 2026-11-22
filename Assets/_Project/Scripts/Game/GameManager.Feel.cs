using Buzzfield.Audio;
using Buzzfield.Core;
using Buzzfield.Flowers;
using Buzzfield.Platform;
using Buzzfield.UI;
using Buzzfield.Upgrades;
using UnityEngine;

namespace Buzzfield.Game
{
    /// <summary>
    /// How the game sounds and feels: the sound manager (effects, music, ambience by bloom,
    /// swarm by bee count), the phone's vibration, the "+honey" numbers and flying honey, the
    /// celebration banner and the interface cues every button sends. Every player-facing moment
    /// goes through <see cref="Feel(FeelEvent)"/>, which reads its sound, vibration and sparkles
    /// from the feel table (<see cref="FeelSettings"/>). Everything follows the player's settings,
    /// reduce motion included.
    /// </summary>
    public sealed partial class GameManager : IUiCues
    {
        [Header("Feel")]
        [SerializeField] private SoundLibrary soundLibrary;
        [SerializeField] private UiEffectsView uiEffects;
        [SerializeField] private FeelSettings feelSettings;
        [SerializeField] private CelebrationView celebration;

        private SoundManager sound;
        private IHapticService haptics;
        private double lastTickPulse = double.MinValue;
        private bool modalWasOpen;
        private int[] feelCounts;

        /// <summary>A moment that plays a little later: a prize opens after its build-up.</summary>
        private struct DelayedFeel
        {
            public float Left;
            public FeelEvent Event;
            public bool HasPoint;
            public Vector2 Point;
            public bool Celebrate;
            public CelebrationIcon Icon;
            public string Title;
            public string Body;
        }

        private readonly DelayedFeel[] delayed = new DelayedFeel[4];
        private int delayedCount;

        /// <summary>The player's settings; the save holds the same object.</summary>
        private readonly PlayerSettings playerSettings = new PlayerSettings();

        public SoundManager Sound => sound;
        public PlayerSettings Settings => playerSettings;

        /// <summary>Vibration pulses asked for that the setting let through.</summary>
        public int PulsesSent { get; private set; }

        /// <summary>Strength of the last pulse the setting let through.</summary>
        public HapticStrength LastPulse { get; private set; }

        /// <summary>How often a moment has played its feel, for tests.</summary>
        public int FeelCount(FeelEvent feelEvent) =>
            feelCounts != null && (int)feelEvent < feelCounts.Length ? feelCounts[(int)feelEvent] : 0;

        /// <summary>Moments waiting for their build-up to end.</summary>
        public int DelayedFeels => delayedCount;

        /// <summary>Needs the bee, bloom, upgrade and economy managers.</summary>
        private void InitFeel()
        {
            sound = new SoundManager(soundLibrary, transform);
            haptics = PlatformServices.CreateHaptics();
            feelCounts = new int[FeelMath.EventCount];
            uiEffects.Init(tweener, feedbackSettings);
            upgrades.OnPurchased += HandleUpgradePurchased;
            bloom.OnSproutActivated += HandleSproutActivated;
            welcomeBack.OnCollected += HandleWelcomeBackCollected;
            ApplySettings();
        }

        private void DisposeFeel()
        {
            if (upgrades != null)
                upgrades.OnPurchased -= HandleUpgradePurchased;
            if (bloom != null)
                bloom.OnSproutActivated -= HandleSproutActivated;
            if (welcomeBack != null)
                welcomeBack.OnCollected -= HandleWelcomeBackCollected;
            sound?.Dispose();
        }

        /// <summary>Applies the music, sound and motion switches.</summary>
        private void ApplySettings()
        {
            sound.MusicOn = playerSettings.musicOn;
            sound.EffectsOn = playerSettings.soundOn;
            bool reduce = playerSettings.reduceMotion;
            tweener.MotionScale = reduce ? feedbackSettings.ReducedMotionScale : 1f;
            uiEffects.ReducedMotion = reduce;
            celebration.ReducedMotion = reduce;
            gardenComplete.ReducedMotion = reduce;
            bloom.ConfettiOn = !reduce;
            ApplyGuideMotion(reduce);
        }

        /// <summary>Panels opening and closing, the loops following the garden, silence under ads, moments waiting to play.</summary>
        private void TickFeel(float unscaledDeltaTime)
        {
            bool modal = IsModalOpen();
            if (modal != modalWasOpen)
            {
                modalWasOpen = modal;
                sound.Play(modal ? Sfx.UiOpen : Sfx.UiClose);
            }
            sound.SetBloom(bloom.Fraction);
            sound.SetBees(beeManager.Count);
            sound.SetPaused(ads.IsShowing);
            sound.Tick(unscaledDeltaTime);
            TickDelayedFeels(unscaledDeltaTime);
            TickGuide(unscaledDeltaTime);
        }

        /// <summary>A moment with nothing to point at: its sound and vibration.</summary>
        public void Feel(FeelEvent feelEvent) => PlayFeel(feelEvent, false, default);

        /// <summary>A moment at a UI element: sparkles burst around it when its tier has them.</summary>
        public void Feel(FeelEvent feelEvent, RectTransform at) =>
            PlayFeel(feelEvent, at != null, at != null ? RectTransformUtility.WorldToScreenPoint(null, at.TransformPoint(at.rect.center)) : default);

        /// <summary>A moment at a screen position.</summary>
        public void Feel(FeelEvent feelEvent, Vector2 screenPoint) => PlayFeel(feelEvent, true, screenPoint);

        private void PlayFeel(FeelEvent feelEvent, bool hasPoint, Vector2 point, int sparkles = -1)
        {
            EventFeel row = feelSettings.Event(feelEvent);
            TierFeel tier = feelSettings.Tier(row.tier);
            if (row.hasSound)
                sound.Play(row.sound);
            Pulse(tier.haptic);
            if (tier.sparkle && hasPoint)
                uiEffects.Sparkle(point, sparkles >= 0 ? sparkles : tier.sparkles);
            feelCounts[(int)feelEvent]++;
        }

        /// <summary>
        /// A prize at <paramref name="point"/> that shakes for a while before it opens: longer and with
        /// more sparkles the rarer it is (<paramref name="rarity"/> 0 to 1). The moment's sound and
        /// vibration play when it opens. Returns the build-up's length, so the caller can time the
        /// flying icons to it; the prize itself is already paid and saved.
        /// </summary>
        private float FeelAfterReveal(FeelEvent feelEvent, Vector2 point, float rarity, RevealIcon icon)
        {
            float seconds = FeelMath.AnticipationSeconds(rarity, feedbackSettings.AnticipationMinSeconds, feedbackSettings.AnticipationMaxSeconds);
            uiEffects.Reveal(point, seconds, icon);
            int sparkles = FeelMath.SparkleCount(rarity, feedbackSettings.RevealSparklesMin, feedbackSettings.RevealSparklesMax);
            uiEffects.Sparkle(point, sparkles, seconds);
            Schedule(new DelayedFeel { Left = seconds, Event = feelEvent, HasPoint = false, Point = point });
            return seconds;
        }

        /// <summary>
        /// An epic moment: its sound and vibration, then the banner with <paramref name="title"/> and one
        /// line, with sparkles around it. With a <paramref name="delay"/> (a build-up) all of it waits.
        /// </summary>
        private void Celebrate(FeelEvent feelEvent, CelebrationIcon icon, string title, string body, float delay = 0f)
        {
            var entry = new DelayedFeel { Left = delay, Event = feelEvent, Celebrate = true, Icon = icon, Title = title, Body = body };
            if (delay <= 0f)
                PlayDelayed(entry);
            else
                Schedule(entry);
        }

        private void Schedule(DelayedFeel entry)
        {
            if (delayedCount == delayed.Length)
            {
                // Full: the oldest plays now rather than being lost.
                PlayDelayed(delayed[0]);
                RemoveDelayed(0);
            }
            delayed[delayedCount++] = entry;
        }

        private void TickDelayedFeels(float dt)
        {
            for (int i = delayedCount - 1; i >= 0; i--)
            {
                delayed[i].Left -= dt;
                if (delayed[i].Left > 0f)
                    continue;
                DelayedFeel entry = delayed[i];
                RemoveDelayed(i);
                PlayDelayed(entry);
            }
        }

        private void RemoveDelayed(int index)
        {
            for (int i = index; i < delayedCount - 1; i++)
                delayed[i] = delayed[i + 1];
            delayedCount--;
            delayed[delayedCount] = default;
        }

        private void PlayDelayed(DelayedFeel entry)
        {
            PlayFeel(entry.Event, entry.HasPoint, entry.Point);
            if (!entry.Celebrate)
                return;
            celebration.Play(entry.Icon, entry.Title, entry.Body);
            uiEffects.Sparkle(celebration.Banner, feedbackSettings.RevealSparklesMax);
        }

        /// <summary>One vibration pulse, if the setting allows it; light ticks close together merge.</summary>
        private void Pulse(HapticStrength strength)
        {
            if (!HapticRules.Plays(playerSettings.vibration, strength))
                return;
            if (strength == HapticStrength.Light)
            {
                double now = Time.unscaledTimeAsDouble;
                if (now - lastTickPulse < HapticRules.MinTickGapSeconds)
                    return;
                lastTickPulse = now;
            }
            PulsesSent++;
            LastPulse = strength;
            haptics.Pulse(strength);
        }

        void IUiCues.Tap()
        {
            MarkInput();
            sound.Play(Sfx.UiTap);
        }

        void IUiCues.Refused(RectTransform source, string reason)
        {
            MarkInput();
            Feel(FeelEvent.Refused);
            uiEffects.FloatNote(source, reason);
        }

        private Vector2 ScreenPoint(Vector3 world) => worldCamera.WorldToScreenPoint(world);

        private void HandleUpgradePurchased(UpgradeCard card)
        {
            // Evolve sounds when the merge lands (HandleBeeEvolved), not when it is paid for.
            FeelEvent feelEvent = card == UpgradeCard.AddBee ? FeelEvent.BeeAdded
                : card == UpgradeCard.Evolve ? FeelEvent.EvolvePaid
                : FeelEvent.UpgradeBought;
            Feel(feelEvent, bottomBar.CardOf(card));
            MarkTutorialDone(Tutorial.FirstUpgrade);
            if (card == UpgradeCard.Evolve)
                MarkTutorialDone(Tutorial.FirstEvolve);
        }

        private void HandleSproutActivated(Flower _) => sound.Play(Sfx.SproutPop);

        private void HandleWelcomeBackCollected()
        {
            // The honey was credited when the panel opened; the counter already counted it.
            uiEffects.FlyHoney(welcomeBack.CollectButton, 8);
            Feel(FeelEvent.WelcomeBackCollected);
        }
    }
}
