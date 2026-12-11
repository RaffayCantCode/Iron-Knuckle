#pragma warning disable CS0649
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// High-clarity mobile game typography wrapper + Adaptive Portrait/Landscape Canvas Scaler.
    /// Renders crisp, chunky cartoon-outlined & drop-shadowed bold typography with automatic
    /// best-fit sizing so EVERY label in menus, shop, campaign map, and HUD is razor-sharp
    /// and never clips, blurs, or goes blank.
    /// </summary>
    public class UILabel : MonoBehaviour
    {
        private TextMeshProUGUI tmpText;
        private Text legacyText;

        private static Font cachedGameFont;

        public string text
        {
            get => tmpText != null ? tmpText.text : (legacyText != null ? legacyText.text : "");
            set
            {
                if (tmpText != null) tmpText.text = value;
                if (legacyText != null) legacyText.text = value;
            }
        }

        public Color color
        {
            get => tmpText != null ? tmpText.color : (legacyText != null ? legacyText.color : Color.white);
            set
            {
                if (tmpText != null) tmpText.color = value;
                if (legacyText != null) legacyText.color = value;
            }
        }

        public bool raycastTarget
        {
            get => tmpText != null ? tmpText.raycastTarget : (legacyText != null && legacyText.raycastTarget);
            set
            {
                if (tmpText != null) tmpText.raycastTarget = value;
                if (legacyText != null) legacyText.raycastTarget = value;
            }
        }

        public RectTransform rectTransform => transform as RectTransform;

        public static Font GameFont
        {
            get
            {
                if (cachedGameFont == null)
                {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    // Crisp, bold, modern geometric sans on Windows Editor & PC builds
                    cachedGameFont = Font.CreateDynamicFontFromOSFont(
                        new string[] { "Segoe UI Bold", "Bahnschrift", "Arial Bold", "Trebuchet MS", "Arial" }, 48);
#endif
                    if (cachedGameFont == null)
                        cachedGameFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (cachedGameFont == null)
                        cachedGameFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return cachedGameFont;
            }
        }

        public static bool IsTMPReady()
        {
            if (Resources.Load("TMP Settings") == null) return false;
            return Shader.Find("TextMeshPro/Mobile/Distance Field") != null
                && TMP_Settings.defaultFontAsset != null;
        }

        public static UILabel Create(string name, Transform parent, string content, float fontSize, TextAnchor anchor, Color color, bool addOutline = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            UILabel label = go.AddComponent<UILabel>();

            if (IsTMPReady())
            {
                TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.font = TMP_Settings.defaultFontAsset;
                tmp.text = content;
                tmp.fontSize = fontSize;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = Mathf.Max(14f, fontSize * 0.58f);
                tmp.fontSizeMax = fontSize;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = color;
                tmp.alignment = ToTmpAlign(anchor);
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.overflowMode = TextOverflowModes.Overflow;
                label.tmpText = tmp;
            }
            else
            {
                Text txt = go.AddComponent<Text>();
                txt.font = GameFont;
                txt.text = content;
                int maxSz = Mathf.Clamp(Mathf.RoundToInt(fontSize * 1.04f), 16, 84);
                txt.fontSize = maxSz;
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = Mathf.Max(14, Mathf.RoundToInt(maxSz * 0.62f));
                txt.resizeTextMaxSize = maxSz;
                txt.fontStyle = FontStyle.Bold;
                txt.lineSpacing = 1.12f;
                txt.alignment = anchor;
                txt.color = color;
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                txt.verticalOverflow = VerticalWrapMode.Overflow;

                if (addOutline)
                {
                    // Chunky mobile-game comic outline + 3D drop shadow for instant legibility over any background!
                    Outline outline = go.AddComponent<Outline>();
                    outline.effectColor = new Color(0.02f, 0.04f, 0.09f, 0.94f);
                    outline.effectDistance = new Vector2(2.2f, -2.2f);

                    Shadow shadow = go.AddComponent<Shadow>();
                    shadow.effectColor = new Color(0.01f, 0.02f, 0.06f, 0.85f);
                    shadow.effectDistance = new Vector2(0f, -4.0f);
                }

                label.legacyText = txt;
            }

            return label;
        }

        private static TextAlignmentOptions ToTmpAlign(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
                default: return TextAlignmentOptions.Center;
            }
        }
    }

    /// <summary>
    /// Keeps the 1080x1920 Mobile Portrait reference resolution crisp on BOTH 9:16 phones
    /// AND 16:9 Editor/PC screens by matching Height (1.0) in landscape so vertical elements never overlap.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class AdaptivePortraitScaler : MonoBehaviour
    {
        private CanvasScaler scaler;
        private int lastW;
        private int lastH;

        private void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            UpdateScaleMatch();
        }

        private void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH)
            {
                UpdateScaleMatch();
            }
        }

        private void UpdateScaleMatch()
        {
            lastW = Screen.width;
            lastH = Screen.height;
            if (scaler == null) return;
            scaler.matchWidthOrHeight = (lastW > lastH) ? 1.0f : 0.5f;
        }
    }
}
