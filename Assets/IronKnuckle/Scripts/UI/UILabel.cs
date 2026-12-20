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
        private static Material cachedDisplayCleanMat;
        private static Material cachedBodyOutlineMat;
        private static Material cachedBodyCleanMat;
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
                {
                    Material src = Resources.Load<Material>("Fonts/LilitaOne-Regular SDF - Outlined");
                    if (src != null)
                    {
                        try
                        {
                            cachedDisplayOutlineMat = new Material(src);
                            cachedDisplayOutlineMat.name = "LilitaOne-Regular SDF - SoftOutlined";
                            if (cachedDisplayOutlineMat.HasProperty("_OutlineWidth")) cachedDisplayOutlineMat.SetFloat("_OutlineWidth", 0.13f);
                            if (cachedDisplayOutlineMat.HasProperty("_OutlineSoftness")) cachedDisplayOutlineMat.SetFloat("_OutlineSoftness", 0.07f);
                            if (cachedDisplayOutlineMat.HasProperty("_FaceDilate")) cachedDisplayOutlineMat.SetFloat("_FaceDilate", 0.02f);
                            if (cachedDisplayOutlineMat.HasProperty("_OutlineColor")) cachedDisplayOutlineMat.SetColor("_OutlineColor", new Color(0.05f, 0.08f, 0.15f, 0.86f));
                        }
                        catch
                        {
                            cachedDisplayOutlineMat = src;
                        }
                    }
                }
                return cachedDisplayOutlineMat;
            }
        }

        public static Material DisplayCleanMaterial
        {
            get
            {
                if (cachedDisplayCleanMat == null && DisplayTmpFont != null)
                {
                    Material src = DisplayOutlineMaterial;
                    try
                    {
                        Shader fullSdf = Shader.Find("TextMeshPro/Distance Field");
                        Shader fallback = src != null ? src.shader : (DisplayTmpFont.material != null ? DisplayTmpFont.material.shader : null);
                        Shader targetShader = fullSdf != null ? fullSdf : fallback;
                        if (targetShader != null)
                        {
                            cachedDisplayCleanMat = new Material(targetShader);
                            cachedDisplayCleanMat.name = "LilitaOne-Regular SDF - Clean";
                            cachedDisplayCleanMat.SetTexture("_MainTex", DisplayTmpFont.atlasTexture);
                            if (cachedDisplayCleanMat.HasProperty("_TextureWidth")) cachedDisplayCleanMat.SetFloat("_TextureWidth", DisplayTmpFont.atlasWidth);
                            if (cachedDisplayCleanMat.HasProperty("_TextureHeight")) cachedDisplayCleanMat.SetFloat("_TextureHeight", DisplayTmpFont.atlasHeight);
                            if (cachedDisplayCleanMat.HasProperty("_GradientScale")) cachedDisplayCleanMat.SetFloat("_GradientScale", 9f);
                            if (cachedDisplayCleanMat.HasProperty("_ScaleX")) cachedDisplayCleanMat.SetFloat("_ScaleX", 1f);
                            if (cachedDisplayCleanMat.HasProperty("_ScaleY")) cachedDisplayCleanMat.SetFloat("_ScaleY", 1f);
                            if (cachedDisplayCleanMat.HasProperty("_PerspectiveFilter")) cachedDisplayCleanMat.SetFloat("_PerspectiveFilter", 0.875f);
                            if (cachedDisplayCleanMat.HasProperty("_FaceDilate")) cachedDisplayCleanMat.SetFloat("_FaceDilate", 0.05f);
                            if (cachedDisplayCleanMat.HasProperty("_FaceColor")) cachedDisplayCleanMat.SetColor("_FaceColor", Color.white);
                        }
                        else
                        {
                            cachedDisplayCleanMat = src != null ? src : DisplayTmpFont.material;
                        }
                    }
                    catch
                    {
                        cachedDisplayCleanMat = src != null ? src : DisplayTmpFont.material;
                    }
                }
                return cachedDisplayCleanMat;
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

        public static Material BodyCleanMaterial
        {
            get
            {
                if (cachedBodyCleanMat == null)
                {
                    Material src = BodyOutlineMaterial;
                    if (src != null)
                    {
                        try
                        {
                            Shader fullSdf = Shader.Find("TextMeshPro/Distance Field");
                            Shader targetShader = fullSdf != null ? fullSdf : src.shader;
                            if (targetShader != null && BodyTmpFont != null)
                            {
                                cachedBodyCleanMat = new Material(targetShader);
                                cachedBodyCleanMat.name = "Fredoka-Variable SDF - Clean";
                                cachedBodyCleanMat.SetTexture("_MainTex", BodyTmpFont.atlasTexture);
                                if (cachedBodyCleanMat.HasProperty("_TextureWidth")) cachedBodyCleanMat.SetFloat("_TextureWidth", BodyTmpFont.atlasWidth);
                                if (cachedBodyCleanMat.HasProperty("_TextureHeight")) cachedBodyCleanMat.SetFloat("_TextureHeight", BodyTmpFont.atlasHeight);
                                if (cachedBodyCleanMat.HasProperty("_GradientScale")) cachedBodyCleanMat.SetFloat("_GradientScale", 9f);
                                if (cachedBodyCleanMat.HasProperty("_ScaleX")) cachedBodyCleanMat.SetFloat("_ScaleX", 1f);
                                if (cachedBodyCleanMat.HasProperty("_ScaleY")) cachedBodyCleanMat.SetFloat("_ScaleY", 1f);
                                if (cachedBodyCleanMat.HasProperty("_PerspectiveFilter")) cachedBodyCleanMat.SetFloat("_PerspectiveFilter", 0.875f);
                                // Chunky mobile-readable weight for Fredoka-Variable SDF on small phone screens
                                if (cachedBodyCleanMat.HasProperty("_FaceDilate")) cachedBodyCleanMat.SetFloat("_FaceDilate", 0.14f);
                                if (cachedBodyCleanMat.HasProperty("_WeightNormal")) cachedBodyCleanMat.SetFloat("_WeightNormal", 0.35f);
                                if (cachedBodyCleanMat.HasProperty("_WeightBold")) cachedBodyCleanMat.SetFloat("_WeightBold", 0.65f);
                                if (cachedBodyCleanMat.HasProperty("_OutlineSoftness")) cachedBodyCleanMat.SetFloat("_OutlineSoftness", 0.04f);
                                if (cachedBodyCleanMat.HasProperty("_FaceColor")) cachedBodyCleanMat.SetColor("_FaceColor", Color.white);
                            }
                            else
                            {
                                cachedBodyCleanMat = src;
                            }
                        }
                        catch
                        {
                            cachedBodyCleanMat = src;
                        }
                    }
                }
                return cachedBodyCleanMat;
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
                // Fix #9 readability bug: only Display text (>=26pt) gets heavy GPU dark outline;
                // small body/sub-label copy (<26pt) uses clean Fredoka material (OUTLINE_ON with 0 width)
                // because the un-keyworded Fredoka default material variant renders magenta in Editor/URP.
                Material targetMat = isDisplay
                    ? (addOutline ? DisplayOutlineMaterial : DisplayCleanMaterial)
                    : BodyCleanMaterial;

                TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.font = fontAsset;
                if (targetMat != null)
                {
                    tmp.fontSharedMaterial = targetMat;
                }
                tmp.text = content;
                tmp.fontSize = fontSize;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = Mathf.Max(16f, fontSize * 0.72f);
                tmp.fontSizeMax = fontSize;
                tmp.fontStyle = isDisplay ? FontStyles.Normal : FontStyles.Bold;
                tmp.fontWeight = isDisplay ? FontWeight.Regular : FontWeight.Bold;
                // Soften pure stark white to comfortable OLED off-white (#F8FAFC)
                Color softColor = (color.r > 0.985f && color.g > 0.985f && color.b > 0.985f)
                    ? new Color(0.973f, 0.980f, 0.988f, color.a)
                    : color;
                tmp.color = softColor;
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
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Match Width (0f) in ALL portrait aspect ratios (16:9, 19.5:9, 20:9, 21:9) so horizontal
            // width is ALWAYS 1080px and top-left/top-right controls never clip on tall phones!
            scaler.matchWidthOrHeight = (lastW > lastH) ? 1.0f : 0f;
        }
    }
}
