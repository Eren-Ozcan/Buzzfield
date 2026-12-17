using Buzzfield.Core;
using Buzzfield.Economy;
using TMPro;
using UnityEngine;

namespace Buzzfield.UI
{
    /// <summary>
    /// Top bar readout: honey balance, measured honey per second, the Dewdrops balance (shown from
    /// the first Dewdrop) and garden bloom, written without allocating (<see cref="NumberLabel"/>,
    /// TextMeshPro SetText). The balance text
    /// is rebuilt at most once per frame after OnHoneyChanged; the rate is re-read on a
    /// slow timer because it also decays while nothing is deposited. The balance pops when it
    /// grows, at most once per <see cref="UiFeedbackSettings.HoneyPopInterval"/>. A lump (a goal, a
    /// gift, Welcome back) counts up from the old balance instead of jumping, and the Dewdrops
    /// balance always counts; <see cref="HoldCount"/> lets a counter wait for the icons flying to it.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text honeyText;
        [SerializeField] private TMP_Text rateText;
        [SerializeField] private TMP_Text bloomText;
        [Tooltip("Stretched from the left; its right anchor follows the bloom fraction.")]
        [SerializeField] private RectTransform bloomFill;
        [Tooltip("Dewdrops pill; hidden until the first Dewdrop.")]
        [SerializeField] private GameObject dewPill;
        [SerializeField] private TMP_Text dewText;

        private EconomyManager economy;
        private NumberLabel honeyLabel;
        private NumberLabel rateLabel;
        private Tweener tweener;
        private UiFeedbackSettings feedback;
        private BigNumber shownHoney = BigNumber.Zero;
        private float popCooldown;
        private float refreshInterval;
        private float refreshTimer;
        private BigNumber shownRate = BigNumber.Zero;
        private bool honeyDirty;
        private int shownBloomPercent = -1;
        private DewManager dew;
        private NumberLabel dewLabel;
        private long shownDew = -1;
        private bool dewDirty;

        // Counting: the label shows countFrom..countTo eased over countSeconds, after countWait.
        private bool counting;
        private BigNumber countFrom;
        private BigNumber countTo;
        private float countTime;
        private float countSeconds;
        private float countWait;
        private float holdNext;
        private float holdSetAt;
        private bool dewCounting;
        private long dewFrom;
        private long dewTo;
        private float dewTime;
        private float dewSeconds;
        private float dewWait;
        private float dewHoldNext;

        /// <summary>The honey counter is counting up a lump.</summary>
        public bool IsCountingHoney => counting;

        /// <summary>The Dewdrops counter is counting up.</summary>
        public bool IsCountingDew => dewCounting;

        /// <summary>
        /// The next gain of each counter waits <paramref name="seconds"/> before it counts, so it starts
        /// when the first icons flying to it land. Call it with the grant, before the next frame.
        /// </summary>
        public void HoldCount(float seconds)
        {
            holdNext = Mathf.Max(holdNext, seconds);
            dewHoldNext = Mathf.Max(dewHoldNext, seconds);
            holdSetAt = Time.unscaledTime;
        }

        /// <summary>A hold only counts for the gain granted with it, not for one much later.</summary>
        private const float HoldExpirySeconds = 0.5f;

        private bool HoldFresh => Time.unscaledTime - holdSetAt < HoldExpirySeconds;

        public void Init(EconomyManager economyManager, EconomySettings settings, Tweener tweenRunner, UiFeedbackSettings feedbackSettings)
        {
            Unsubscribe();
            economy = economyManager;
            tweener = tweenRunner;
            feedback = feedbackSettings;
            shownHoney = economy.Honey;
            honeyLabel ??= new NumberLabel(honeyText);
            rateLabel ??= new NumberLabel(rateText);
            if (bloomText != null && shownBloomPercent < 0)
                NumberLabel.Reserve(bloomText, Strings.BloomFormat.Length + 3);
            refreshInterval = settings.RateRefreshSeconds;
            economy.OnHoneyChanged += MarkHoneyDirty;
            honeyDirty = true;
            ShowRate(BigNumber.Zero);
        }

        /// <summary>Shows the Dewdrops balance from now on; the pill appears with the first Dewdrop.</summary>
        public void InitDew(DewManager dewManager)
        {
            if (dew != null)
                dew.OnChanged -= MarkDewDirty;
            dew = dewManager;
            dewLabel ??= new NumberLabel(dewText);
            dew.OnChanged += MarkDewDirty;
            dewDirty = true;
        }

        /// <summary>The Dewdrops pill is on screen.</summary>
        public bool IsDewShown => dewPill.activeSelf;

        private void Update()
        {
            if (dewDirty && dew != null)
                RefreshDew();
            if (dewCounting)
                TickDewCount(Time.unscaledDeltaTime);
            if (economy == null)
                return;
            float dt = Time.unscaledDeltaTime;
            popCooldown -= dt;
            // Many deposits can land in one frame; the text is rebuilt once.
            if (honeyDirty)
            {
                honeyDirty = false;
                BigNumber honey = economy.Honey;
                if (honey < shownHoney)
                {
                    // Spending shows at once.
                    counting = false;
                    holdNext = 0f;
                    honeyLabel.ShowAbbreviated(honey);
                }
                else if (counting)
                {
                    // More honey while it counts: it counts to the new total.
                    countTo = honey;
                }
                else if (honey > shownHoney && IsLump(honey - shownHoney))
                {
                    StartCount(shownHoney, honey);
                }
                else
                {
                    holdNext = 0f;
                    honeyLabel.ShowAbbreviated(honey);
                    if (honey > shownHoney && popCooldown <= 0f)
                    {
                        popCooldown = feedback.HoneyPopInterval;
                        tweener.Pop(honeyText.transform, feedback.HoneyPop, feedback.HoneyPopDuration);
                    }
                }
                shownHoney = honey;
            }
            if (counting)
                TickCount(dt);
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f)
                return;
            refreshTimer = refreshInterval;
            BigNumber rate = economy.HoneyPerSecond(Time.timeAsDouble);
            if (rate != shownRate)
                ShowRate(rate);
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        /// <summary>Called when a flower blooms; text is rebuilt only when the whole percent changes.</summary>
        public void ShowBloom(int percent, float fraction)
        {
            if (bloomFill != null)
                bloomFill.anchorMax = new Vector2(Mathf.Clamp01(fraction), bloomFill.anchorMax.y);
            if (percent == shownBloomPercent || bloomText == null)
                return;
            shownBloomPercent = percent;
            bloomText.SetText(Strings.BloomFormat, percent);
        }

        /// <summary>A gain worth counting: several seconds of the current income at once.</summary>
        private bool IsLump(BigNumber gain)
        {
            BigNumber threshold = shownRate * BigNumber.FromDouble(feedback.CountUpMinRateSeconds);
            return gain > threshold;
        }

        private void StartCount(BigNumber from, BigNumber to)
        {
            counting = true;
            countFrom = from;
            countTo = to;
            countTime = 0f;
            countWait = HoldFresh ? holdNext : 0f;
            holdNext = 0f;
            double share = to.IsZero ? 1.0 : ((to - from) / to).ToDouble();
            countSeconds = FeelMath.CountUpSeconds(share, feedback.CountUpMinSeconds, feedback.CountUpMaxSeconds);
            if (countWait <= 0f)
                PopHoney();
        }

        private void PopHoney()
        {
            popCooldown = feedback.HoneyPopInterval;
            tweener.Pop(honeyText.transform, feedback.HoneyPop, feedback.HoneyPopDuration);
        }

        private void TickCount(float dt)
        {
            if (countWait > 0f)
            {
                countWait -= dt;
                if (countWait <= 0f)
                    PopHoney();
                return;
            }
            countTime += dt;
            float t = countTime / countSeconds;
            if (t >= 1f)
            {
                counting = false;
                honeyLabel.ShowAbbreviated(countTo);
                PopHoney();
                return;
            }
            float eased = FeelMath.CountUpEase(t);
            honeyLabel.ShowAbbreviated(countFrom + (countTo - countFrom) * BigNumber.FromDouble(eased));
        }

        private void MarkHoneyDirty(BigNumber _) => honeyDirty = true;

        private void MarkDewDirty() => dewDirty = true;

        private void RefreshDew()
        {
            dewDirty = false;
            bool show = dew.TotalEarned > 0;
            if (dewPill.activeSelf != show)
            {
                dewPill.SetActive(show);
                if (show)
                    tweener.PopIn(dewPill.transform, feedback.BadgePop, feedback.BadgePopDuration);
            }
            long balance = dew.Balance;
            if (balance == shownDew)
                return;
            if (shownDew >= 0 && balance > shownDew && show)
            {
                // Dewdrops are rare: every gain counts up, from what the counter shows now.
                dewFrom = dewCounting ? ShownDewNow() : shownDew;
                dewTo = balance;
                // A gain during a count starts a new one from there, after its own crystals land.
                dewWait = HoldFresh ? dewHoldNext : dewCounting ? dewWait : 0f;
                dewTime = 0f;
                dewCounting = true;
                dewHoldNext = 0f;
                dewSeconds = FeelMath.CountUpSeconds((double)(dewTo - dewFrom) / dewTo, feedback.CountUpMinSeconds, feedback.CountUpMaxSeconds);
            }
            else
            {
                dewCounting = false;
                dewHoldNext = 0f;
                dewLabel.ShowAbbreviated(BigNumber.FromDouble(balance));
            }
            shownDew = balance;
        }

        private long ShownDewNow()
        {
            float t = dewSeconds > 0f ? Mathf.Clamp01(dewTime / dewSeconds) : 1f;
            return dewFrom + (long)System.Math.Round((dewTo - dewFrom) * FeelMath.CountUpEase(t));
        }

        private void TickDewCount(float dt)
        {
            if (dewWait > 0f)
            {
                dewWait -= dt;
                return;
            }
            dewTime += dt;
            if (dewTime >= dewSeconds)
            {
                dewCounting = false;
                dewLabel.ShowAbbreviated(BigNumber.FromDouble(dewTo));
                tweener.Pop(dewText.transform, feedback.HoneyPop, feedback.HoneyPopDuration);
                return;
            }
            dewLabel.ShowAbbreviated(BigNumber.FromDouble(ShownDewNow()));
        }

        private void ShowRate(BigNumber rate)
        {
            shownRate = rate;
            rateLabel.ShowPerSecond(rate);
        }

        private void Unsubscribe()
        {
            if (economy != null)
                economy.OnHoneyChanged -= MarkHoneyDirty;
            if (dew != null)
                dew.OnChanged -= MarkDewDirty;
        }
    }
}
