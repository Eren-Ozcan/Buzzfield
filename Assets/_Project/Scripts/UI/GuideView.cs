using TMPro;
using UnityEngine;

namespace Buzzfield.UI
{
    /// <summary>
    /// "Show me" hint for a feature the player can use for the first time: the screen dims around
    /// the element, a hand taps on it and one line says what it does. The player learns by doing
    /// it: the game marks the hint seen when the feature is used. Purely visual: the dim and the
    /// hand never take a touch, so the whole screen stays playable. With reduced motion the hand
    /// rests on the element instead of tapping.
    /// </summary>
    public sealed class GuideView : MonoBehaviour
    {
        [SerializeField] private RectTransform layer;
        [Tooltip("Four dim strips around the hole: above, below, left and right of the target.")]
        [SerializeField] private RectTransform[] dims;
        [Tooltip("How far the dim reaches past the safe area, under the notch and the system bars.")]
        [SerializeField, Min(0f)] private float screenBleed = 400f;
        [SerializeField] private RectTransform hand;
        [SerializeField] private RectTransform labelPill;
        [SerializeField] private TMP_Text label;
        [Tooltip("Room left around the target inside the hole, in canvas units.")]
        [SerializeField] private float holeMargin = 16f;
        [Tooltip("Seconds of one tap of the hand.")]
        [SerializeField, Min(0.2f)] private float tapSeconds = 1.1f;
        [SerializeField] private float tapTravel = 34f;
        [SerializeField] private float labelGap = 40f;

        private RectTransform target;
        private float time;
        private readonly Vector3[] corners = new Vector3[4];

        public bool IsShowing => layer.gameObject.activeSelf;

        /// <summary>The element the hint points at, or null.</summary>
        public RectTransform Target => target;

        /// <summary>The line on the hint.</summary>
        public string Text => label.text;

        /// <summary>The reduce motion setting: the hand rests instead of tapping.</summary>
        public bool ReducedMotion { get; set; }

        private void Awake()
        {
            if (target == null)
                layer.gameObject.SetActive(false);
        }

        public void Show(RectTransform element, string text)
        {
            if (element == null)
            {
                Hide();
                return;
            }
            if (target != element)
                time = 0f;
            target = element;
            if (label.text != text)
                label.text = text;
            if (!layer.gameObject.activeSelf)
                layer.gameObject.SetActive(true);
            Follow();
        }

        public void Hide()
        {
            target = null;
            if (layer.gameObject.activeSelf)
                layer.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (target == null)
                return;
            if (!target.gameObject.activeInHierarchy)
            {
                Hide();
                return;
            }
            time += Time.unscaledDeltaTime;
            Follow();
        }

        private void Follow()
        {
            target.GetWorldCorners(corners);
            Vector2 min = layer.InverseTransformPoint(corners[0]);
            Vector2 max = layer.InverseTransformPoint(corners[2]);
            min -= Vector2.one * holeMargin;
            max += Vector2.one * holeMargin;
            Rect area = layer.rect;
            min = Vector2.Max(min, area.min);
            max = Vector2.Min(max, area.max);

            // Above, below, left, right of the hole; together they cover the rest of the screen.
            Vector2 outerMin = area.min - Vector2.one * screenBleed;
            Vector2 outerMax = area.max + Vector2.one * screenBleed;
            Place(dims[0], new Vector2(outerMin.x, max.y), outerMax);
            Place(dims[1], outerMin, new Vector2(outerMax.x, min.y));
            Place(dims[2], new Vector2(outerMin.x, min.y), new Vector2(min.x, max.y));
            Place(dims[3], new Vector2(max.x, min.y), new Vector2(outerMax.x, max.y));

            // The hand comes from below and right of the middle, tapping down on it.
            Vector2 centre = (min + max) * 0.5f;
            float press = ReducedMotion ? 0f : Mathf.Abs(Mathf.Sin(time * Mathf.PI / tapSeconds));
            hand.anchoredPosition = ToAnchored(hand, centre + new Vector2(20f, -20f - tapTravel * press));
            hand.localScale = Vector3.one * (ReducedMotion ? 1f : 1f - 0.08f * (1f - press));

            // The line goes on the roomier side: above a target in the lower half, below one up top.
            bool above = centre.y < area.center.y;
            float half = labelPill.rect.height * 0.5f;
            float y = above ? max.y + labelGap + half : min.y - labelGap - half;
            float halfWidth = Mathf.Max(0f, area.width * 0.5f - labelPill.rect.width * 0.5f - 12f);
            float x = Mathf.Clamp(centre.x, area.center.x - halfWidth, area.center.x + halfWidth);
            labelPill.anchoredPosition = ToAnchored(labelPill, new Vector2(x, y));
        }

        /// <summary>Sizes a strip to the box from <paramref name="min"/> to <paramref name="max"/> in layer space.</summary>
        private void Place(RectTransform strip, Vector2 min, Vector2 max)
        {
            Vector2 size = Vector2.Max(Vector2.zero, max - min);
            strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 0.5f);
            strip.pivot = new Vector2(0.5f, 0.5f);
            strip.sizeDelta = size;
            strip.anchoredPosition = (min + max) * 0.5f - layer.rect.center;
        }

        /// <summary>Anchored position for a child with centred anchors that puts its pivot at a layer point.</summary>
        private Vector2 ToAnchored(RectTransform child, Vector2 layerPoint) => layerPoint - layer.rect.center;
    }
}
