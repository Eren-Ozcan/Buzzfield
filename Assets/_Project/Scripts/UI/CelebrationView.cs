using TMPro;
using UnityEngine;

namespace Buzzfield.UI
{
    /// <summary>The picture on a celebration banner.</summary>
    public enum CelebrationIcon
    {
        Crown = 0,
        Bee = 1,
    }

    /// <summary>
    /// Banner for the epic moments (a Queen move, a new rare bee): an icon, a title and one line
    /// that says what it means. It pops in over everything, panels included, holds and fades by
    /// itself; it never takes a touch, so the player is never held up. With reduced motion it fades
    /// in instead of popping.
    /// </summary>
    public sealed class CelebrationView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform banner;
        [SerializeField] private TMP_Text iconText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private string crownGlyph;
        [SerializeField] private string beeGlyph;
        [SerializeField, Min(0.05f)] private float popDuration = 0.35f;
        [SerializeField, Min(0f)] private float holdDuration = 1.9f;
        [SerializeField, Min(0.05f)] private float fadeDuration = 0.5f;

        private float time;

        public bool IsShowing => enabled;

        /// <summary>The banner, where its sparkles burst from.</summary>
        public RectTransform Banner => banner;

        /// <summary>The title on the banner now.</summary>
        public string Title => titleText.text;

        /// <summary>The reduce motion setting: fade in, no pop.</summary>
        public bool ReducedMotion { get; set; }

        /// <summary>Seconds from the start to fully gone.</summary>
        public float TotalSeconds => popDuration + holdDuration + fadeDuration;

        private void Awake()
        {
            group.interactable = false;
            group.blocksRaycasts = false;
            if (!enabled)
                return;
            Hide();
        }

        public void Play(CelebrationIcon icon, string title, string body)
        {
            iconText.text = icon == CelebrationIcon.Bee ? beeGlyph : crownGlyph;
            titleText.text = title;
            bodyText.text = body;
            time = 0f;
            group.alpha = ReducedMotion ? 0f : 1f;
            banner.localScale = ReducedMotion ? Vector3.one : Vector3.zero;
            gameObject.SetActive(true);
            enabled = true;
        }

        private void Update()
        {
            time += Time.unscaledDeltaTime;
            if (time < popDuration)
            {
                float t = time / popDuration;
                if (ReducedMotion)
                    group.alpha = t;
                else
                    banner.localScale = Vector3.one * (t < 0.7f ? Mathf.Lerp(0f, 1.12f, t / 0.7f) : Mathf.Lerp(1.12f, 1f, (t - 0.7f) / 0.3f));
                return;
            }
            banner.localScale = Vector3.one;
            float fadeStart = popDuration + holdDuration;
            if (time < fadeStart)
            {
                group.alpha = 1f;
                return;
            }
            float fade = (time - fadeStart) / fadeDuration;
            if (fade >= 1f)
            {
                Hide();
                return;
            }
            group.alpha = 1f - fade;
        }

        private void Hide()
        {
            group.alpha = 0f;
            enabled = false;
        }
    }
}
