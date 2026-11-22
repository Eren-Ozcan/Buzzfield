using Buzzfield.Core;
using TMPro;
using UnityEngine;

namespace Buzzfield.UI
{
    /// <summary>What the prize that shakes before it opens looks like.</summary>
    public enum RevealIcon
    {
        Gift = 0,
        Bee = 1,
    }

    /// <summary>
    /// Feedback drawn over the garden: "+honey" numbers that rise and fade where honey was
    /// earned, honey drops (or Dewdrop crystals) that fly into their counter for a gift, and a ring
    /// of sparkles around a card that was bought, the reason over a refused button and a prize that
    /// shakes harder and harder before it opens. Fixed pools made by the scene builder, reused oldest
    /// first; the numbers are written into reused buffers, so nothing allocates while it plays. With
    /// <see cref="ReducedMotion"/> nothing shakes or spins: sparkles stay off, numbers fade in place
    /// and only a couple of drops fly, straight to the counter.
    /// </summary>
    public sealed class UiEffectsView : MonoBehaviour
    {
        [SerializeField] private RectTransform layer;
        [SerializeField] private TMP_Text[] floatTexts;
        [SerializeField] private RectTransform[] drops;
        [SerializeField] private RectTransform[] sparks;
        [Tooltip("Where flying honey lands: the drop icon of the honey counter.")]
        [SerializeField] private RectTransform honeyTarget;
        [SerializeField] private RectTransform[] dewDrops;
        [Tooltip("Where flying Dewdrops land: the Dewdrops counter.")]
        [SerializeField] private RectTransform dewTarget;
        [Tooltip("Reasons over refused buttons, reused oldest first.")]
        [SerializeField] private TMP_Text[] notes;
        [Tooltip("The prize that shakes before it opens (a pouch, a new bee); one at a time.")]
        [SerializeField] private TMP_Text reveal;
        [SerializeField] private string giftGlyph;
        [SerializeField] private string beeGlyph;

        [Header("Rising numbers")]
        [SerializeField, Min(0.1f)] private float floatSeconds = 0.9f;
        [SerializeField] private float floatRise = 140f;

        [Header("Flying honey")]
        [SerializeField, Min(0.1f)] private float flySeconds = 0.65f;
        [Tooltip("Seconds between two drops of one gift.")]
        [SerializeField, Min(0f)] private float dropStagger = 0.06f;
        [Tooltip("Sideways bulge of the flight path, in canvas units.")]
        [SerializeField] private float flyArc = 160f;

        [Header("Sparkles")]
        [SerializeField, Min(0.1f)] private float sparkSeconds = 0.5f;
        [SerializeField] private float sparkDistance = 120f;

        private struct Motion
        {
            public float Time;
            public float Delay;
            public Vector2 From;
            public Vector2 To;
            public bool Active;
        }

        private static readonly BigNumber MinimumShown = BigNumber.FromDouble(0.1);

        /// <summary>One kind of flying icon: its pool, motions and the counter it lands on.</summary>
        private sealed class Flock
        {
            public RectTransform[] Items;
            public Motion[] Motions;
            public RectTransform Target;
            public int Next;
            public int Flying;
        }

        private Motion[] floats;
        private Flock honey;
        private Flock dew;
        private Motion[] sparkMotions;
        private char[][] buffers;
        private readonly char[] scratch = new char[NumberFormat.MaxLength];
        private int nextFloat;
        private int nextSpark;
        private Motion[] noteMotions;
        private int nextNote;
        private float revealTime;
        private float revealSeconds;
        private bool revealing;
        private const float RevealBurstSeconds = 0.18f;
        private Tweener tweener;
        private UiFeedbackSettings feedback;

        /// <summary>Honey drops in flight that have not landed yet.</summary>
        public int FlyingDrops => honey != null ? honey.Flying : 0;

        /// <summary>Dewdrop crystals in flight that have not landed yet.</summary>
        public int FlyingDew => dew != null ? dew.Flying : 0;

        /// <summary>Rising numbers on screen now.</summary>
        public int FloatingTexts { get; private set; }

        /// <summary>A refusal reason is on screen.</summary>
        public bool IsNoteShown
        {
            get
            {
                if (noteMotions == null)
                    return false;
                for (int i = 0; i < noteMotions.Length; i++)
                {
                    if (noteMotions[i].Active)
                        return true;
                }
                return false;
            }
        }

        /// <summary>The text of the newest refusal reason, for tests.</summary>
        public string LastNote { get; private set; }

        /// <summary>A prize is building up to open.</summary>
        public bool IsRevealing => revealing;

        /// <summary>Sparkles thrown so far, for tests (none under reduce motion).</summary>
        public int SparklesThrown { get; private set; }

        /// <summary>The reduce motion setting: no shaking, spinning or sparkles; fewer, straighter drops.</summary>
        public bool ReducedMotion { get; set; }

        public void Init(Tweener tweenRunner, UiFeedbackSettings feedbackSettings)
        {
            tweener = tweenRunner;
            feedback = feedbackSettings;
            floats = new Motion[floatTexts.Length];
            honey = CreateFlock(drops, honeyTarget);
            dew = CreateFlock(dewDrops, dewTarget);
            sparkMotions = new Motion[sparks.Length];
            buffers = new char[floatTexts.Length][];
            for (int i = 0; i < floatTexts.Length; i++)
            {
                buffers[i] = new char[NumberFormat.MaxLength + 1];
                NumberLabel.Reserve(floatTexts[i], NumberFormat.MaxLength + 1);
                floatTexts[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < sparks.Length; i++)
                sparks[i].gameObject.SetActive(false);
            notes = notes ?? new TMP_Text[0];
            noteMotions = new Motion[notes.Length];
            for (int i = 0; i < notes.Length; i++)
                notes[i].gameObject.SetActive(false);
            if (reveal != null)
                reveal.gameObject.SetActive(false);
        }

        /// <summary>Why a tap was refused, rising a little over the button and fading.</summary>
        public void FloatNote(RectTransform source, string text)
        {
            if (noteMotions == null || notes.Length == 0 || string.IsNullOrEmpty(text) || source == null)
                return;
            Vector3 top = source.TransformPoint(new Vector3(source.rect.center.x, source.rect.yMax, 0f));
            if (!ToLayer(RectTransformUtility.WorldToScreenPoint(null, top), out Vector2 at))
                return;
            TMP_Text note = notes[nextNote];
            // Kept on screen: a reason over a card at the edge would spill off it.
            float half = Mathf.Max(0f, layer.rect.width * 0.5f - note.rectTransform.rect.width * 0.5f);
            at.x = Mathf.Clamp(at.x, -half, half);
            at.y += note.rectTransform.rect.height * 0.5f;
            // A newer reason replaces the ones still showing: two would overlap.
            for (int n = 0; n < notes.Length; n++)
            {
                if (noteMotions[n].Active)
                {
                    noteMotions[n].Active = false;
                    notes[n].gameObject.SetActive(false);
                }
            }
            int i = nextNote;
            nextNote = (nextNote + 1) % notes.Length;
            note.text = text;
            note.gameObject.SetActive(true);
            note.rectTransform.anchoredPosition = at;
            SetAlpha(note, 1f);
            LastNote = text;
            float rise = ReducedMotion ? 0f : feedback.ReasonRise;
            noteMotions[i] = new Motion { From = at, To = at + new Vector2(0f, rise), Active = true };
        }

        /// <summary>
        /// A prize at a screen position that shakes harder and harder for <paramref name="seconds"/>,
        /// then bursts; the caller opens it (sparkles, flying crystals) with that delay.
        /// </summary>
        public void Reveal(Vector2 screenPosition, float seconds, RevealIcon icon)
        {
            if (reveal == null || !ToLayer(screenPosition, out Vector2 at))
                return;
            reveal.text = icon == RevealIcon.Bee ? beeGlyph : giftGlyph;
            reveal.rectTransform.anchoredPosition = at;
            reveal.rectTransform.localRotation = Quaternion.identity;
            reveal.rectTransform.localScale = Vector3.one * (ReducedMotion ? 1f : 0.8f);
            SetAlpha(reveal, 1f);
            reveal.gameObject.SetActive(true);
            revealTime = 0f;
            revealSeconds = Mathf.Max(0.01f, seconds);
            revealing = true;
        }

        /// <inheritdoc cref="Reveal(Vector2, float, RevealIcon)"/>
        public void Reveal(RectTransform source, float seconds, RevealIcon icon) => Reveal(ScreenCenter(source), seconds, icon);

        /// <summary>"+amount" rising from a screen position; amounts under 0.1 are not worth a number.</summary>
        public void FloatHoney(Vector2 screenPosition, BigNumber amount)
        {
            if (floats == null || floatTexts.Length == 0 || amount < MinimumShown || !ToLayer(screenPosition, out Vector2 at))
                return;
            int i = nextFloat;
            nextFloat = (nextFloat + 1) % floatTexts.Length;
            char[] buffer = buffers[i];
            buffer[0] = '+';
            int digits = NumberFormat.WriteGain(amount, scratch);
            System.Array.Copy(scratch, 0, buffer, 1, digits);
            int length = 1 + digits;
            TMP_Text text = floatTexts[i];
            text.SetCharArray(buffer, 0, length);
            text.gameObject.SetActive(true);
            text.rectTransform.anchoredPosition = at;
            SetAlpha(text, 1f);
            if (!floats[i].Active)
                FloatingTexts++;
            floats[i] = new Motion { From = at, To = at + new Vector2(0f, ReducedMotion ? 0f : floatRise), Active = true };
        }

        /// <summary>Honey drops flying from a screen position into the counter, which pops as they land.</summary>
        public void FlyHoney(Vector2 screenPosition, int count, float delay = 0f) => Launch(honey, screenPosition, count, delay);

        /// <summary>Honey flying from a UI element (the goal pill, a panel button) into the counter.</summary>
        public void FlyHoney(RectTransform source, int count, float delay = 0f) => Launch(honey, ScreenCenter(source), count, delay);

        /// <summary>Dewdrop crystals flying from a screen position into the Dewdrops counter.</summary>
        public void FlyDew(Vector2 screenPosition, int count, float delay = 0f) => Launch(dew, screenPosition, count, delay);

        /// <summary>Dewdrop crystals flying from a UI element into the Dewdrops counter.</summary>
        public void FlyDew(RectTransform source, int count, float delay = 0f) => Launch(dew, ScreenCenter(source), count, delay);

        /// <summary>Seconds a flying icon takes from its start to the counter.</summary>
        public float FlySeconds => flySeconds;

        /// <summary>A ring of sparkles thrown out around a UI element.</summary>
        public void Sparkle(RectTransform source, int count = 8, float delay = 0f)
        {
            if (source != null)
                Sparkle(ScreenCenter(source), count, delay);
        }

        /// <summary>A ring of <paramref name="count"/> sparkles thrown out from a screen position after <paramref name="delay"/>.</summary>
        public void Sparkle(Vector2 screenPosition, int count, float delay = 0f)
        {
            if (sparkMotions == null || sparks.Length == 0 || ReducedMotion
                || !ToLayer(screenPosition, out Vector2 at))
                return;
            count = Mathf.Min(count, sparks.Length);
            SparklesThrown += count;
            for (int n = 0; n < count; n++)
            {
                int i = nextSpark;
                nextSpark = (nextSpark + 1) % sparks.Length;
                float angle = (n + 0.5f) * Mathf.PI * 2f / count;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                sparkMotions[i] = new Motion { From = at, To = at + direction * sparkDistance, Delay = delay, Active = true };
                sparks[i].anchoredPosition = at;
                sparks[i].localScale = Vector3.zero;
                sparks[i].gameObject.SetActive(true);
            }
        }

        private void LateUpdate()
        {
            if (floats == null)
                return;
            float dt = Time.unscaledDeltaTime;

            for (int i = 0; i < floats.Length; i++)
            {
                if (!floats[i].Active)
                    continue;
                ref Motion m = ref floats[i];
                m.Time += dt;
                float t = m.Time / floatSeconds;
                TMP_Text text = floatTexts[i];
                if (t >= 1f)
                {
                    m.Active = false;
                    FloatingTexts--;
                    text.gameObject.SetActive(false);
                    continue;
                }
                text.rectTransform.anchoredPosition = Vector2.LerpUnclamped(m.From, m.To, 1f - (1f - t) * (1f - t));
                // Pops in, holds, then fades over the last half.
                float scale = t < 0.15f && !ReducedMotion ? Mathf.Lerp(0.6f, 1.1f, t / 0.15f) : 1f;
                text.rectTransform.localScale = Vector3.one * scale;
                SetAlpha(text, t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f);
            }

            Tick(honey, dt);
            Tick(dew, dt);
            TickNotes(dt);
            TickReveal(dt);

            for (int i = 0; i < sparkMotions.Length; i++)
            {
                if (!sparkMotions[i].Active)
                    continue;
                ref Motion m = ref sparkMotions[i];
                m.Time += dt;
                float t = (m.Time - m.Delay) / sparkSeconds;
                if (t < 0f)
                    continue;
                RectTransform spark = sparks[i];
                if (t >= 1f)
                {
                    m.Active = false;
                    spark.gameObject.SetActive(false);
                    continue;
                }
                spark.anchoredPosition = Vector2.LerpUnclamped(m.From, m.To, 1f - (1f - t) * (1f - t));
                spark.localScale = Vector3.one * (1f - t);
                spark.localRotation = Quaternion.Euler(0f, 0f, t * 180f);
            }
        }

        private void TickNotes(float dt)
        {
            for (int i = 0; i < noteMotions.Length; i++)
            {
                if (!noteMotions[i].Active)
                    continue;
                ref Motion m = ref noteMotions[i];
                m.Time += dt;
                float t = m.Time / feedback.ReasonSeconds;
                TMP_Text note = notes[i];
                if (t >= 1f)
                {
                    m.Active = false;
                    note.gameObject.SetActive(false);
                    continue;
                }
                note.rectTransform.anchoredPosition = Vector2.LerpUnclamped(m.From, m.To, 1f - (1f - t) * (1f - t));
                // Readable for most of its time, then fades.
                SetAlpha(note, t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f);
            }
        }

        private void TickReveal(float dt)
        {
            if (!revealing)
                return;
            revealTime += dt;
            RectTransform rect = reveal.rectTransform;
            if (revealTime < revealSeconds)
            {
                if (ReducedMotion)
                    return;
                float t = revealTime / revealSeconds;
                // Builds up: the shake grows and quickens, the prize swells a little.
                float angle = Mathf.Sin(revealTime * (28f + 30f * t)) * feedback.AnticipationDegrees * t;
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                rect.localScale = Vector3.one * (0.8f + 0.3f * t);
                return;
            }
            float burst = (revealTime - revealSeconds) / RevealBurstSeconds;
            if (burst >= 1f)
            {
                revealing = false;
                reveal.gameObject.SetActive(false);
                return;
            }
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * (ReducedMotion ? 1f : 1.1f + 0.6f * burst);
            SetAlpha(reveal, 1f - burst);
        }

        private bool ToLayer(Vector2 screenPosition, out Vector2 local) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screenPosition, null, out local);

        private static Flock CreateFlock(RectTransform[] items, RectTransform target)
        {
            items = items ?? new RectTransform[0];
            for (int i = 0; i < items.Length; i++)
                items[i].gameObject.SetActive(false);
            return new Flock { Items = items, Motions = new Motion[items.Length], Target = target };
        }

        private void Launch(Flock flock, Vector2 screenPosition, int count, float delay)
        {
            if (ReducedMotion)
                count = Mathf.Min(count, 2);
            if (flock == null || flock.Items.Length == 0 || flock.Target == null
                || !ToLayer(screenPosition, out Vector2 from) || !ToLayer(ScreenCenter(flock.Target), out Vector2 to))
                return;
            for (int n = 0; n < count; n++)
            {
                int i = flock.Next;
                flock.Next = (flock.Next + 1) % flock.Items.Length;
                if (!flock.Motions[i].Active)
                    flock.Flying++;
                flock.Motions[i] = new Motion { From = from, To = to, Delay = delay + n * dropStagger, Active = true };
                RectTransform item = flock.Items[i];
                item.anchoredPosition = from;
                item.localScale = Vector3.zero;
                item.gameObject.SetActive(true);
            }
        }

        /// <summary>Moves a flock along its arcs; each icon that lands pops its counter.</summary>
        private void Tick(Flock flock, float dt)
        {
            for (int i = 0; i < flock.Motions.Length; i++)
            {
                if (!flock.Motions[i].Active)
                    continue;
                ref Motion m = ref flock.Motions[i];
                m.Time += dt;
                float t = (m.Time - m.Delay) / flySeconds;
                RectTransform item = flock.Items[i];
                if (t < 0f)
                    continue;
                if (t >= 1f)
                {
                    m.Active = false;
                    flock.Flying--;
                    item.gameObject.SetActive(false);
                    if (tweener != null)
                        tweener.Pop(flock.Target, feedback.HoneyPop, feedback.HoneyPopDuration);
                    continue;
                }
                float eased = t * t * (3f - 2f * t);
                Vector2 straight = Vector2.LerpUnclamped(m.From, m.To, eased);
                Vector2 side = Vector2.Perpendicular(m.To - m.From).normalized;
                float arc = ReducedMotion ? 0f : flyArc;
                item.anchoredPosition = straight + side * (arc * Mathf.Sin(t * Mathf.PI) * (i % 2 == 0 ? 1f : -0.6f));
                item.localScale = Vector3.one * (t < 0.2f ? t / 0.2f : 1f - 0.4f * (t - 0.2f));
            }
        }

        private static void SetAlpha(TMP_Text text, float alpha)
        {
            Color color = text.color;
            if (!Mathf.Approximately(color.a, alpha))
            {
                color.a = alpha;
                text.color = color;
            }
        }

        /// <summary>Screen position of the middle of a UI element on the overlay canvas.</summary>
        private static Vector2 ScreenCenter(RectTransform rect) =>
            RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    }
}
