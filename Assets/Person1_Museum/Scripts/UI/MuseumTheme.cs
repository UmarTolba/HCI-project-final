using GameMuseum.Person1.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameMuseum.Person1.UI
{
    /// <summary>
    /// Centralized visual design tokens for Person 1's Game Museum kiosk UI.
    /// Visual direction: Sleek dark-slate museum exhibit kiosk with cyan interactive highlights and warm amber exhibit accents.
    /// </summary>
    public static class MuseumTheme
    {
        // Palette tokens
        public static readonly Color BgDeep = new Color32(15, 23, 42, 255);        // #0F172A
        public static readonly Color PanelBase = new Color32(30, 41, 59, 245);     // #1E293B
        public static readonly Color PanelElevated = new Color32(51, 65, 85, 245); // #334155
        public static readonly Color PanelHeader = new Color32(17, 24, 39, 252);   // #111827
        public static readonly Color AccentCyan = new Color32(56, 189, 248, 255);  // #38BDF8
        public static readonly Color AccentAmber = new Color32(245, 158, 11, 255); // #F59E0B
        public static readonly Color AccentGreen = new Color32(34, 197, 94, 255);  // #22C55E
        public static readonly Color AccentRose = new Color32(244, 63, 94, 255);   // #F43F5E

        public static readonly Color TextPrimary = new Color32(248, 250, 252, 255);   // #F8FAFC
        public static readonly Color TextSecondary = new Color32(148, 163, 184, 255); // #94A3B8
        public static readonly Color TextDark = new Color32(15, 23, 42, 255);         // #0F172A

        public static readonly Color PieNormal = new Color32(30, 41, 59, 235);
        public static readonly Color PieHover = new Color32(14, 116, 144, 248);
        public static readonly Color PieSelected = new Color32(56, 189, 248, 255);

        // Type scale (1920x1080 reference)
        public const float FontCaption = 15f;
        public const float FontBody = 19f;
        public const float FontLabel = 22f;
        public const float FontHeading = 30f;
        public const float FontDisplay = 40f;

        // Shared UI creation helpers to keep Builder & Runtime scripts concise and DRY
        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static void StretchFill(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static UnityEngine.UI.Image CreatePanel(string name, Transform parent, Color color, bool raycastTarget = true)
        {
            RectTransform rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return img;
        }

        public static TextMeshProUGUI CreateLabel(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            FontStyles style = FontStyles.Normal,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left,
            bool raycastTarget = false)
        {
            RectTransform rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = raycastTarget;
            return tmp;
        }

        public static UnityEngine.UI.Button CreateButton(
            string name,
            Transform parent,
            string labelText,
            Color bgColor,
            Color textColor,
            float fontSize,
            out TextMeshProUGUI labelOut)
        {
            RectTransform rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            cb.fadeDuration = 0.12f;
            btn.colors = cb;

            labelOut = CreateLabel("Label", rt, labelText, fontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center, false);
            StretchFill(labelOut.rectTransform, 12, 6, 12, 6);
            return btn;
        }

        public static void ApplyLanguage(TextMeshProUGUI label, string text, MuseumLanguage lang, bool center = false)
        {
            LocalizationService.ApplyText(label, text, lang, center);
        }
    }
}
