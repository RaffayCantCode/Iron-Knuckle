#pragma warning disable CS0649
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// High-clarity mobile game typography wrapper powered by pre-baked static TextMeshPro SDF fonts
    /// (LilitaOne-Regular SDF for chunky display titles/buttons, Fredoka-Variable SDF for crisp body/HUD text)
    /// with single-pass GPU outline + drop-shadow Material Presets.
    /// Zero legacy UI.Text bitmap blur, zero 5x Outline/Shadow vertex duplication on low-end phones.
    /// </summary>
    public class UILabel : MonoBehaviour
    {
        private TextMeshProUGUI tmpText;
        private Text legacyText;

        private static TMP_FontAsset cachedDisplayTmpFont;
        private static TMP_FontAsset cachedBodyTmpFont;
        private static Material cachedDisplayOutlineMat;
        private static Material cachedBodyOutlineMat;
        private static Font cachedGameFont;
        private static Font cachedBodyFont;

        public string text
        {
            get => tmpText != null ? tmpText.text : (legacyText != null ? legacyText.text : "");
            set
            {
                if (tmpText != null)
                {
                    if (tmpText.text != value) tmpText.text = value;
                }
                if (legacyText != null)
                {
                    if (legacyText.text != value) legacyText.text = value;
                }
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
        public TextMeshProUGUI TmpText => tmpText;

        /// <summary>Locks a live-updating counter label to a fixed font size to eliminate runtime AutoSize CPU cost.</summary>
        public void SetDynamicCounterMode(float fixedFontSize)
        {
            if (tmpText != null)
            {
                tmpText.enableAutoSizing = false;
                tmpText.fontSize = fixedFontSize;
                tmpText.richText = false;
            }
            else if (legacyText != null)
            {
                legacyText.resizeTextForBestFit = false;
                legacyText.fontSize = Mathf.RoundToInt(fixedFontSize);
                legacyText.supportRichText = false;
            }
        }

        public static TMP_FontAsset DisplayTmpFont
        {
            get
            {
                if (cachedDisplayTmpFont == null)
                    cachedDisplayTmpFont = Resources.Load<TMP_FontAsset>("Fonts/LilitaOne-Regular SDF");
                if (cachedDisplayTmpFont == null)
                    cachedDisplayTmpFont = BodyTmpFont;
                if (cachedDisplayTmpFont == null && Resources.Load("TMP Settings") != null)
                    cachedDisplayTmpFont = TMP_Settings.defaultFontAsset;
                return cachedDisplayTmpFont;
            }
        }

        public static TMP_FontAsset BodyTmpFont
        {
            get
            {
                if (cachedBodyTmpFont == null)
                    cachedBodyTmpFont = Resources.Load<TMP_FontAsset>("Fonts/Fredoka-Variable SDF");
                if (cachedBodyTmpFont == null && cachedDisplayTmpFont != null)
                    cachedBodyTmpFont = cachedDisplayTmpFont;
                if (cachedBodyTmpFont == null && Resources.Load("TMP Settings") != null)
                    cachedBodyTmpFont = TMP_Settings.defaultFontAsset;
                return cachedBodyTmpFont;
            }
        }

        public static Material DisplayOutlineMaterial
        {
            get
            {
                if (cachedDisplayOutlineMat == null)
                    cachedDisplayOutlineMat = Resources.Load<Material>("Fonts/LilitaOne-Regular SDF - Outlined");
                return cachedDisplayOutlineMat;
            }
        }

        public static Material BodyOutlineMaterial
        {
            get
            {
                if (cachedBodyOutlineMat == null)
                    cachedBodyOutlineMat = Resources.Load<Material>("Fonts/Fredoka-Variable SDF - Outlined");
                return cachedBodyOutlineMat;
            }
        }

        public static Font GameFont
        {
            get
            {
                if (cachedGameFont == null)
                {
                    cachedGameFont = Resources.Load<Font>("Fonts/LilitaOne-Regular");
                    if (cachedGameFont == null) cachedGameFont = Resources.Load<Font>("Fonts/Fredoka-Variable");
                    if (cachedGameFont == null) cachedGameFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return cachedGameFont;
            }
        }

        public static Font BodyFont
        {
            get
            {
                if (cachedBodyFont == null)
                {
                    cachedBodyFont = Resources.Load<Font>("Fonts/Fredoka-Variable");
                    if (cachedBodyFont == null) cachedBodyFont = GameFont;
                }
                return cachedBodyFont;
            }
        }

        public static bool IsTMPReady()
        {
            return DisplayTmpFont != null && DisplayTmpFont.material != null;
        }

        public static UILabel Create(string name, Transform parent, string content, float fontSize, TextAnchor anchor, Color color, bool addOutline = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            UILabel label = go.AddComponent<UILabel>();

            if (IsTMPReady())
            {
                bool isDisplay = fontSize >= 26f;
                TMP_FontAsset fontAsset = isDisplay ? DisplayTmpFont : BodyTmpFont;
                Material outlineMat = isDisplay ? DisplayOutlineMaterial : BodyOutlineMaterial;

                TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.font = fontAsset;
                if (addOutline && outlineMat != null)
                {
                    tmp.fontSharedMaterial = outlineMat;
                }
                tmp.text = content;
                tmp.fontSize = fontSize;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = Mathf.Max(14f, fontSize * 0.62f);
                tmp.fontSizeMax = fontSize;
                // LilitaOne is already Extra-Black; Fredoka uses Bold cleanly for crisp mobile strokes
                tmp.fontStyle = isDisplay ? FontStyles.Normal : FontStyles.Bold;
                tmp.color = color;
                tmp.alignment = ToTmpAlign(anchor);
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.extraPadding = true;
                tmp.raycastTarget = false;
                label.tmpText = tmp;
            }
            else
            {
                Text txt = go.AddComponent<Text>();
                bool isDisplay = fontSize >= 30f;
                txt.font = isDisplay ? GameFont : BodyFont;
                txt.text = content;
                int maxSz = Mathf.Clamp(Mathf.RoundToInt(fontSize * 1.04f), 16, 84);
                txt.fontSize = maxSz;
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = Mathf.Max(14, Mathf.RoundToInt(maxSz * 0.62f));
                txt.resizeTextMaxSize = maxSz;
                txt.fontStyle = isDisplay ? FontStyle.Normal : FontStyle.Bold;
                txt.lineSpacing = 1.14f;
                txt.alignment = anchor;
                txt.color = color;
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                txt.verticalOverflow = VerticalWrapMode.Overflow;
                txt.raycastTarget = false;

                if (addOutline)
                {
                    float outDist = isDisplay ? 1.8f : 1.15f;
                    Outline outline = go.AddComponent<Outline>();
                    outline.effectColor = new Color(0.02f, 0.04f, 0.09f, 0.92f);
                    outline.effectDistance = new Vector2(outDist, -outDist);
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
