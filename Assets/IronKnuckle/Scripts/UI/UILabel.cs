#pragma warning disable CS0649
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Guaranteed-visible UI text wrapper + Adaptive Portrait/Landscape Canvas Scaler.
    /// Uses TextMeshProUGUI when TMP Essential Resources (SDF shaders) are imported,
    /// and seamlessly renders crisp outlined UGUI Text if TMP shaders are not yet imported,
    /// so menus and buttons are NEVER blank.
    /// </summary>
    public class UILabel : MonoBehaviour
    {
        private TextMeshProUGUI tmpText;
        private Text legacyText;

        private static Font cachedBuiltinFont;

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

        public static bool IsTMPReady()
        {
            // Check Resources directly without touching TMP_Settings.instance, because
            // TMP_Settings.instance pops open TMP_PackageResourceImporterWindow during Play Mode!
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
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = color;
                tmp.alignment = ToTmpAlign(anchor);
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.overflowMode = TextOverflowModes.Overflow;
                label.tmpText = tmp;
            }
            else
            {
                if (cachedBuiltinFont == null)
                {
                    cachedBuiltinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (cachedBuiltinFont == null) cachedBuiltinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    if (cachedBuiltinFont == null) cachedBuiltinFont = Font.CreateDynamicFontFromOSFont("Arial", 32);
                }

                Text txt = go.AddComponent<Text>();
                txt.font = cachedBuiltinFont;
                txt.text = content;
                txt.fontSize = Mathf.RoundToInt(fontSize * 0.86f);
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = anchor;
                txt.color = color;
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                txt.verticalOverflow = VerticalWrapMode.Overflow;

                if (addOutline)
                {
                    Outline outline = go.AddComponent<Outline>();
                    outline.effectColor = new Color(0f, 0f, 0f, 0.82f);
                    outline.effectDistance = new Vector2(2f, -2f);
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
            // Portrait (mobile): 0.5 balanced match; Landscape (PC / wide Game View): 1.0 height match so 1920px stack never clips!
            scaler.matchWidthOrHeight = (lastW > lastH) ? 1.0f : 0.5f;
        }
    }
}
