using UnityEngine;

namespace Buzzfield.UI
{
    /// <summary>
    /// Feel of the interface in one place: button press, purchase pop, "cannot buy" wiggle and its
    /// reason, honey and badge pops, counting counters, the one pulse that asks for attention, the
    /// build-up before a prize opens and how much of all that the reduce motion setting keeps.
    /// Which moment gets which sound and vibration is the feel table (FeelSettings).
    /// </summary>
    [CreateAssetMenu(menuName = "Buzzfield/UI Feedback Settings", fileName = "UiFeedbackSettings")]
    public sealed class UiFeedbackSettings : ScriptableObject
    {
        [Tooltip("Tweens that can run at once; extra requests are dropped.")]
        [SerializeField, Min(1)] private int tweenCapacity = 96;

        [Header("Touch area")]
        [Tooltip("Smallest touch area of a button, in canvas units; a smaller button takes taps around it too. " +
                 "120 is 48 dp, Android's minimum, on the common phones.")]
        [SerializeField, Min(0f)] private float minTapSize = 120f;

        [Header("Button press")]
        [Tooltip("Scale while a button is held down.")]
        [SerializeField, Range(0.5f, 1f)] private float pressScale = 0.93f;
        [SerializeField, Min(0.01f)] private float pressDuration = 0.08f;
        [Tooltip("Small overshoot when the button is let go.")]
        [SerializeField, Min(0f)] private float releasePop = 0.05f;
        [SerializeField, Min(0.01f)] private float releaseDuration = 0.18f;

        [Header("Purchase")]
        [SerializeField, Min(0f)] private float purchasePop = 0.14f;
        [SerializeField, Min(0.01f)] private float purchasePopDuration = 0.26f;

        [Header("Cannot buy")]
        [Tooltip("Peak rotation of the wiggle in degrees.")]
        [SerializeField, Min(0f)] private float shakeDegrees = 7f;
        [SerializeField, Min(0.5f)] private float shakeCycles = 3f;
        [SerializeField, Min(0.01f)] private float shakeDuration = 0.35f;

        [Header("Honey counter")]
        [SerializeField, Min(0f)] private float honeyPop = 0.1f;
        [SerializeField, Min(0.01f)] private float honeyPopDuration = 0.2f;
        [Tooltip("Shortest time between two honey pops, so a swarm of deposits does not keep the counter pulsing.")]
        [SerializeField, Min(0f)] private float honeyPopInterval = 0.35f;

        [Header("Badges")]
        [Tooltip("Overshoot when a badge appears; it grows from zero.")]
        [SerializeField, Min(0f)] private float badgePop = 0.35f;
        [SerializeField, Min(0.01f)] private float badgePopDuration = 0.35f;

        [Header("Counting counters")]
        [Tooltip("A gain bigger than this many seconds of the current honey per second counts up instead of jumping.")]
        [SerializeField, Min(0f)] private float countUpMinRateSeconds = 3f;
        [Tooltip("Seconds of counting for a small gain; a gain that is most of the balance takes the longest.")]
        [SerializeField, Min(0.05f)] private float countUpMinSeconds = 0.4f;
        [SerializeField, Min(0.05f)] private float countUpMaxSeconds = 1.2f;
        [Tooltip("Wait before a counter counts a gain that flies to it, so it starts when the first drops land.")]
        [SerializeField, Min(0f)] private float countUpFlyDelay = 0.4f;

        [Header("Attention")]
        [Tooltip("Scale swing of the one element that breathes for attention (0.06 = 6%).")]
        [SerializeField, Min(0f)] private float attentionPulse = 0.06f;
        [Tooltip("Seconds of one breath.")]
        [SerializeField, Min(0.2f)] private float attentionPeriod = 1.2f;
        [Tooltip("Seconds without a touch before an affordable upgrade starts to breathe.")]
        [SerializeField, Min(0.5f)] private float idleHintSeconds = 4f;
        [Tooltip("Seconds a \"show me\" hint stays while the player keeps playing; it comes back when they pause.")]
        [SerializeField, Min(1f)] private float guideSeconds = 10f;

        [Header("Refused tap")]
        [Tooltip("Seconds the reason (\"Need 1.2K more honey\") stays over a refused button.")]
        [SerializeField, Min(0.2f)] private float reasonSeconds = 1.6f;
        [SerializeField] private float reasonRise = 60f;

        [Header("Prize reveal")]
        [Tooltip("Build-up before the smallest and the rarest prize opens, in seconds.")]
        [SerializeField, Min(0f)] private float anticipationMinSeconds = 0.3f;
        [SerializeField, Min(0f)] private float anticipationMaxSeconds = 0.8f;
        [Tooltip("Peak rotation of the shaking prize at the end of the build-up, in degrees.")]
        [SerializeField, Min(0f)] private float anticipationDegrees = 14f;
        [SerializeField, Min(1)] private int revealSparklesMin = 8;
        [SerializeField, Min(1)] private int revealSparklesMax = 16;

        [Header("Reduce motion")]
        [Tooltip("Share of every pop, press and wiggle kept when the player turns on reduce motion; breathing, " +
                 "confetti and the build-up shake stop altogether.")]
        [SerializeField, Range(0f, 1f)] private float reducedMotionScale = 0.35f;

        public int TweenCapacity => tweenCapacity;
        public float MinTapSize => minTapSize;
        public float PressScale => pressScale;
        public float PressDuration => pressDuration;
        public float ReleasePop => releasePop;
        public float ReleaseDuration => releaseDuration;
        public float PurchasePop => purchasePop;
        public float PurchasePopDuration => purchasePopDuration;
        public float ShakeDegrees => shakeDegrees;
        public float ShakeCycles => shakeCycles;
        public float ShakeDuration => shakeDuration;
        public float HoneyPop => honeyPop;
        public float HoneyPopDuration => honeyPopDuration;
        public float HoneyPopInterval => honeyPopInterval;
        public float BadgePop => badgePop;
        public float BadgePopDuration => badgePopDuration;
        public float CountUpMinRateSeconds => countUpMinRateSeconds;
        public float CountUpMinSeconds => countUpMinSeconds;
        public float CountUpMaxSeconds => Mathf.Max(countUpMinSeconds, countUpMaxSeconds);
        public float CountUpFlyDelay => countUpFlyDelay;
        public float AttentionPulse => attentionPulse;
        public float AttentionPeriod => attentionPeriod;
        public float IdleHintSeconds => idleHintSeconds;
        public float GuideSeconds => guideSeconds;
        public float ReasonSeconds => reasonSeconds;
        public float ReasonRise => reasonRise;
        public float AnticipationMinSeconds => anticipationMinSeconds;
        public float AnticipationMaxSeconds => Mathf.Max(anticipationMinSeconds, anticipationMaxSeconds);
        public float AnticipationDegrees => anticipationDegrees;
        public int RevealSparklesMin => revealSparklesMin;
        public int RevealSparklesMax => Mathf.Max(revealSparklesMin, revealSparklesMax);
        public float ReducedMotionScale => reducedMotionScale;

        /// <summary>Breathing scale of an attention pulse at <paramref name="time"/> seconds (1 at rest).</summary>
        public float Breath(float time) => 1f + attentionPulse * Mathf.Sin(time * (2f * Mathf.PI / attentionPeriod));
    }
}
