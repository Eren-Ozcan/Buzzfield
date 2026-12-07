using Buzzfield.Core;
using Buzzfield.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Buzzfield.Editor
{
    /// <summary>
    /// The scene builder's part for guiding the eye and the big moments: the glow behind an
    /// affordable upgrade, the "show me" hint (dim with a hole, a tapping hand, one line) and the
    /// celebration banner. None of them takes a touch.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        /// <summary>Honey glow behind the bottom bar's cards: first child of the bar, outside its layout.</summary>
        static AttentionGlowView CreateAttentionGlow(RectTransform bar)
        {
            RectTransform glow = CreateRect("AttentionGlow", bar);
            glow.SetAsFirstSibling();
            glow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            glow.anchorMin = glow.anchorMax = new Vector2(0.5f, 0.5f);
            glow.pivot = new Vector2(0.5f, 0.5f);
            glow.sizeDelta = new Vector2(200f, 200f);
            Image image = AddImage(glow, roundSprite, new Color(UiTheme.Honey.r, UiTheme.Honey.g, UiTheme.Honey.b, 0.6f), false);
            glow.gameObject.SetActive(false);

            var view = bar.gameObject.AddComponent<AttentionGlowView>();
            EditorAssets.Set(view, ("glow", glow), ("image", image));
            return view;
        }

        /// <summary>Full-screen "show me" layer: four dim strips round a hole, a hand and a line of text; hidden until used.</summary>
        static GuideView CreateGuide(Transform root)
        {
            RectTransform layer = CreateRect("Guide", root);
            Stretch(layer);
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var dim = new Color(UiTheme.Scrim.r, UiTheme.Scrim.g, UiTheme.Scrim.b, 0.42f);
            var dims = new RectTransform[4];
            string[] names = { "DimAbove", "DimBelow", "DimLeft", "DimRight" };
            for (int i = 0; i < dims.Length; i++)
            {
                RectTransform strip = CreateRect(names[i], layer);
                strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 0.5f);
                AddImage(strip, null, dim, false);
                dims[i] = strip;
            }

            RectTransform hand = CreateRect("Hand", layer);
            hand.anchorMin = hand.anchorMax = new Vector2(0.5f, 0.5f);
            hand.sizeDelta = new Vector2(150f, 150f);
            // The fingertip, not the middle of the glyph, sits on the target.
            hand.pivot = new Vector2(0.42f, 0.86f);
            TMP_Text shade = CreateIcon("Shadow", hand, UiTheme.IconTouch, 132f, new Color(0.1f, 0.06f, 0.02f, 0.35f));
            Stretch((RectTransform)shade.transform);
            ((RectTransform)shade.transform).anchoredPosition = new Vector2(6f, -8f);
            TMP_Text glyph = CreateIcon("Glyph", hand, UiTheme.IconTouch, 132f, UiTheme.Cream);
            Stretch((RectTransform)glyph.transform);

            RectTransform pill = CreateRect("Label", layer);
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 0.5f);
            pill.pivot = new Vector2(0.5f, 0.5f);
            pill.sizeDelta = new Vector2(820f, 112f);
            AddImage(pill, pillSprite, UiTheme.Cream, false);
            TMP_Text label = CreateText("Text", pill, Vector2.zero, 112f, 40f, FontStyles.Normal, UiTheme.TextDark);
            var labelRect = (RectTransform)label.transform;
            Stretch(labelRect);
            labelRect.offsetMin = new Vector2(36f, 0f);
            labelRect.offsetMax = new Vector2(-36f, 0f);
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.text = Strings.TutorialUpgrade;
            AutoSize(label, 24f);

            var view = root.gameObject.AddComponent<GuideView>();
            EditorAssets.Set(view, ("layer", layer), ("dims", dims), ("hand", hand), ("labelPill", pill), ("label", label),
                ("screenBleed", ScreenBleed));
            layer.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Royal banner for the epic moments, drawn over the panels: icon on the left, title and one line.</summary>
        static CelebrationView CreateCelebration(Transform root)
        {
            RectTransform overlay = CreateRect("Celebration", root);
            Stretch(overlay);
            var group = overlay.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            RectTransform banner = CreateRect("Banner", overlay);
            banner.anchorMin = new Vector2(0f, 0.5f);
            banner.anchorMax = new Vector2(1f, 0.5f);
            banner.sizeDelta = new Vector2(-120f, 260f);
            banner.anchoredPosition = new Vector2(0f, 420f);
            RectTransform shadow = CreateRect("Shadow", banner);
            Stretch(shadow);
            shadow.offsetMin = new Vector2(-22f, -30f);
            shadow.offsetMax = new Vector2(22f, 14f);
            AddImage(shadow, shadowSprite, UiTheme.ShadowTint, false);
            RectTransform face = CreateRect("Face", banner);
            Stretch(face);
            AddImage(face, buttonSprite, UiTheme.Royal, false);

            TMP_Text icon = CreateIcon("Icon", banner, UiTheme.IconCrown, 110f, UiTheme.Honey);
            PlaceLeft((RectTransform)icon.transform, 30f, 140f);
            ((RectTransform)icon.transform).anchoredPosition += new Vector2(0f, ButtonLip * 0.5f);

            TMP_Text title = CreateText("Title", banner, new Vector2(0f, -26f), 110f, 72f, FontStyles.Normal, UiTheme.TextLight);
            var titleRect = (RectTransform)title.transform;
            titleRect.offsetMin = new Vector2(180f, titleRect.offsetMin.y);
            titleRect.offsetMax = new Vector2(-40f, titleRect.offsetMax.y);
            title.fontSharedMaterial = outlinedText;
            title.alignment = TextAlignmentOptions.Left;
            title.verticalAlignment = VerticalAlignmentOptions.Middle;
            title.text = Strings.QueenMovedTitle;
            AutoSize(title, 36f);

            TMP_Text body = CreateText("Body", banner, new Vector2(0f, -136f), 80f, 40f, FontStyles.Normal, UiTheme.TextLight);
            var bodyRect = (RectTransform)body.transform;
            bodyRect.offsetMin = new Vector2(180f, bodyRect.offsetMin.y);
            bodyRect.offsetMax = new Vector2(-40f, bodyRect.offsetMax.y);
            body.alignment = TextAlignmentOptions.Left;
            body.verticalAlignment = VerticalAlignmentOptions.Middle;
            body.text = Strings.RareBeeJoinedBody;
            AutoSize(body, 24f);

            var view = overlay.gameObject.AddComponent<CelebrationView>();
            EditorAssets.Set(view, ("group", group), ("banner", banner), ("iconText", icon), ("titleText", title), ("bodyText", body),
                ("crownGlyph", UiTheme.IconCrown), ("beeGlyph", UiTheme.IconBee));
            return view;
        }
    }
}
