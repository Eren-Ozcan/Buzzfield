using UnityEngine;
using UnityEngine.UI;

namespace Buzzfield.UI
{
    /// <summary>
    /// A soft honey glow behind one element that breathes to ask for a tap (an upgrade the player
    /// can pay for, after a few idle seconds). There is only one, so only one thing ever pulses
    /// through it. It follows its target every frame, never takes a touch and, with reduced motion,
    /// glows without breathing. The target itself is not scaled, so its press feel stays its own.
    /// </summary>
    public sealed class AttentionGlowView : MonoBehaviour
    {
        [SerializeField] private RectTransform glow;
        [SerializeField] private Image image;
        [Tooltip("How far the glow reaches past the target on every side, in canvas units.")]
        [SerializeField] private float margin = 18f;
        [SerializeField, Range(0f, 1f)] private float minAlpha = 0.35f;
        [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.85f;

        private UiFeedbackSettings feedback;
        private RectTransform target;
        private readonly Vector3[] corners = new Vector3[4];

        /// <summary>The element the glow sits behind, or null.</summary>
        public RectTransform Target => target;

        public bool IsShowing => glow.gameObject.activeSelf;

        /// <summary>The reduce motion setting: the glow stays still.</summary>
        public bool ReducedMotion { get; set; }

        public void Init(UiFeedbackSettings feedbackSettings)
        {
            feedback = feedbackSettings;
            image.raycastTarget = false;
            Hide();
        }

        public void Show(RectTransform element)
        {
            if (element == null)
            {
                Hide();
                return;
            }
            target = element;
            if (!glow.gameObject.activeSelf)
                glow.gameObject.SetActive(true);
            Follow();
        }

        public void Hide()
        {
            target = null;
            if (glow.gameObject.activeSelf)
                glow.gameObject.SetActive(false);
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
            Follow();
        }

        private void Follow()
        {
            var parent = (RectTransform)glow.parent;
            target.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            glow.anchorMin = glow.anchorMax = new Vector2(0.5f, 0.5f);
            Vector2 pivotOffset = (Vector2.one * 0.5f - parent.pivot) * parent.rect.size;
            glow.anchoredPosition = (min + max) * 0.5f - pivotOffset;
            glow.sizeDelta = max - min + Vector2.one * (margin * 2f);

            float wave = 0.5f;
            float scale = 1f;
            if (!ReducedMotion && feedback != null)
            {
                float breath = feedback.Breath(Time.unscaledTime);
                scale = breath;
                // 0..1 with the breath: brightest at the widest.
                wave = feedback.AttentionPulse > 0f ? Mathf.Clamp01((breath - 1f) / feedback.AttentionPulse * 0.5f + 0.5f) : 0.5f;
            }
            glow.localScale = Vector3.one * scale;
            Color color = image.color;
            color.a = Mathf.Lerp(minAlpha, maxAlpha, wave);
            image.color = color;
        }
    }
}
