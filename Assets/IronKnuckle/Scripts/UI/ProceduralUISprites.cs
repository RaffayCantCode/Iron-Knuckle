#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    public enum MobileIconType
    {
        Heart,
        Coin,
        StarFilled,
        StarEmpty,
        Glove,
        Shield,
        Boot,
        Magnet,
        Home,
        Map,
        Shop,
        Gear,
        Lock,
        Keycard,
        Play,
        Pause,
        Trophy,
        Bolt,
        StanceJab,
        StanceHook,
        StanceUppercut,
        Vampire,
        Thunder,
        Crit,
        CashSurge,
        VideoAd,
        Skull,
        Crown,
        Fist,
        Punch,
        BoxingRing,
        PunchingBag,
        MuscleUp
    }

    public enum UIButtonStyle
    {
        Green,
        Blue,
        Gold,
        Red,
        Slate
    }

    /// <summary>
    /// Central UI Sprite & Theme Registry for Iron Knuckle.
    /// Loads REAL downloaded HiDPI 9-sliced sprites from Flat Casual UI Free + Kenney UI Pack
    /// (Resources/UI/Theme/*) and crisp 256px vector icons (Resources/UI/Icons/*),
    /// with safe procedural fallbacks so nothing can ever render blank or pink.
    /// </summary>
    public static class ProceduralUISprites
    {
        private static Sprite whiteSprite;
        private static Sprite circleDiscSprite;
        private static Sprite joystickRingSprite;
        private static Sprite joystickKnobSprite;
        private static Sprite roundedCardSprite;
        private static Sprite roundedButtonSprite;
        private static Sprite roundedBarSprite;
        private static Sprite cartoonPillSprite;
        private static Sprite gearSlotFrameSprite;
        private static Sprite medallionSprite;
        private static Sprite headerRibbonSprite;
        private static Sprite victorySunburstSprite;
        private static Sprite singleCoinSprite;

        private static readonly Dictionary<string, Sprite> themeCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<MobileIconType, Sprite> iconCache = new Dictionary<MobileIconType, Sprite>();

        // ====================================================================
        // REAL DOWNLOADED 9-SLICED THEME SPRITES (FlatCasualUI + KenneyUIPack)
        // ====================================================================
        public static Sprite LoadTheme(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (themeCache.TryGetValue(name, out Sprite cached) && cached != null) return cached;
            Sprite s = Resources.Load<Sprite>("UI/Theme/" + name);
            if (s != null)
            {
                themeCache[name] = s;
                return s;
            }
            Texture2D tex = Resources.Load<Texture2D>("UI/Theme/" + name);
            if (tex != null)
            {
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                themeCache[name] = s;
                return s;
            }
            return null;
        }

        public static Sprite WindowDark         => LoadTheme("window-dark") ?? RoundedCard;
        public static Sprite WindowLight        => LoadTheme("window-light") ?? RoundedCard;
        public static Sprite PanelDark          => LoadTheme("panel-dark") ?? RoundedCard;
        public static Sprite CardDark           => LoadTheme("card-dark") ?? RoundedCard;
        public static Sprite WellDark           => LoadTheme("well-dark") ?? CartoonPill;
        public static Sprite ToastDark          => LoadTheme("toast-dark") ?? CartoonPill;
        public static Sprite RibbonBlue         => LoadTheme("ribbon-blue") ?? HeaderRibbon;
        public static Sprite BadgeBlue          => LoadTheme("badge-blue") ?? CartoonPill;
        public static Sprite BadgeDot           => LoadTheme("badge-dot") ?? CircleDisc;
        public static Sprite ProgressFrameDark  => LoadTheme("progress-frame-dark") ?? CartoonPill;
        public static Sprite ProgressFillBlue   => LoadTheme("progress-fill-blue") ?? WhiteSprite;
        public static Sprite SliderTrackDark    => LoadTheme("slider-track-dark") ?? CartoonPill;
        public static Sprite SliderKnobBlue     => LoadTheme("slider-knob-blue") ?? JoystickKnob;
        public static Sprite TabActiveBlue      => LoadTheme("tab-active-blue") ?? RoundedButton;
        public static Sprite TabInactiveDark    => LoadTheme("tab-inactive-dark") ?? RoundedCard;
        public static Sprite LevelMedallionBlue => LoadTheme("level-blue") ?? ChapterMedallion;
        public static Sprite LevelMedallionLock => LoadTheme("level-locked") ?? ChapterMedallion;
        public static Sprite StarBig            => LoadTheme("star-big") ?? GetIcon(MobileIconType.StarFilled);
        public static Sprite StarFullGlossy     => LoadTheme("star-full") ?? GetIcon(MobileIconType.StarFilled);
        public static Sprite StarEmptyGlossy    => LoadTheme("star-empty") ?? GetIcon(MobileIconType.StarEmpty);
        public static Sprite SlotSquareNeutral  => LoadTheme("slot-square-neutral") ?? GearSlotFrame;
        public static Sprite FrameOutlineRect   => LoadTheme("frame-outline-rect") ?? RoundedCard;
        public static Sprite FrameOutlineSquare => LoadTheme("frame-outline-square") ?? GearSlotFrame;

        /// <summary>Pre-colored glossy 3D-beveled rectangular button (always use Image.color = Color.white!).</summary>
        public static Sprite GetRectButton(UIButtonStyle style)
        {
            switch (style)
            {
                case UIButtonStyle.Green: return LoadTheme("btn-rect-green") ?? RoundedButton;
                case UIButtonStyle.Gold:  return LoadTheme("btn-rect-gold") ?? RoundedButton;
                case UIButtonStyle.Red:   return LoadTheme("btn-rect-red") ?? RoundedButton;
                case UIButtonStyle.Slate: return LoadTheme("btn-rect-slate") ?? RoundedButton;
                default:                  return LoadTheme("btn-rect-blue") ?? RoundedButton;
            }
        }

        /// <summary>Pre-colored glossy 3D-beveled circular button (Pause, Stances, Joystick knob).</summary>
        public static Sprite GetRoundButton(UIButtonStyle style)
        {
            switch (style)
            {
                case UIButtonStyle.Green: return LoadTheme("btn-round-green") ?? CircleDisc;
                case UIButtonStyle.Gold:  return LoadTheme("btn-round-gold") ?? CircleDisc;
                case UIButtonStyle.Red:   return LoadTheme("btn-round-red") ?? CircleDisc;
                case UIButtonStyle.Slate: return LoadTheme("btn-round-slate") ?? CircleDisc;
                default:                  return LoadTheme("btn-round-blue") ?? CircleDisc;
            }
        }

        // ====================================================================
        // BACKWARD-COMPATIBLE PROPERTIES (Now backed by real UI Theme packs!)
        // ====================================================================
        public static Sprite WhiteSprite
        {
            get
            {
                if (whiteSprite == null)
                {
                    Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    Color[] cols = new Color[16];
                    for (int i = 0; i < 16; i++) cols[i] = Color.white;
                    tex.SetPixels(cols);
                    tex.Apply();
                    whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                }
                return whiteSprite;
            }
        }

        public static Sprite CircleDisc       => circleDiscSprite ??= MakeCircleSprite(128);
        public static Sprite JoystickBaseRing => joystickRingSprite ??= MakeJoystickBaseSprite(192);
        public static Sprite JoystickKnob     => LoadTheme("btn-round-blue") ?? (joystickKnobSprite ??= MakeCircleSprite(128));
        public static Sprite RoundedCard      => LoadTheme("card-dark") ?? (roundedCardSprite ??= MakeFallbackRounded(96, 96, 20f));
        public static Sprite RoundedButton    => LoadTheme("btn-rect-blue") ?? (roundedButtonSprite ??= MakeFallbackRounded(96, 96, 22f));
        public static Sprite RoundedBar       => LoadTheme("progress-frame-dark") ?? (roundedBarSprite ??= MakeFallbackRounded(64, 64, 14f));
        public static Sprite CartoonPill      => LoadTheme("well-dark") ?? (cartoonPillSprite ??= MakeFallbackRounded(96, 48, 18f));
        public static Sprite GearSlotFrame    => LoadTheme("slot-square-neutral") ?? (gearSlotFrameSprite ??= MakeFallbackRounded(96, 96, 18f));
        public static Sprite ChapterMedallion => LoadTheme("level-blue") ?? (medallionSprite ??= MakeCircleSprite(128));

        /// <summary>Clean, chunky single gold coin medallion for small HUD/TopBar/Button pills (zero noisy multi-stack lines).</summary>
        public static Sprite SingleCoinIcon => singleCoinSprite ??= MakeSingleCoinSprite(128);

        private static Sprite MakeSingleCoinSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            float rOuter = half - 3f;
            float rRim = rOuter * 0.82f;
            float rInner = rOuter * 0.72f;

            Color darkEdge = new Color(0.54f, 0.30f, 0.03f, 1f);
            Color rimGold = new Color(1.00f, 0.86f, 0.22f, 1f);
            Color rimShade = new Color(0.88f, 0.58f, 0.06f, 1f);
            Color faceTop = new Color(1.00f, 0.94f, 0.44f, 1f);
            Color faceBot = new Color(0.95f, 0.66f, 0.10f, 1f);
            Color innerRing = new Color(0.76f, 0.45f, 0.04f, 1f);
            Color embossLight = new Color(1.00f, 0.98f, 0.76f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > rOuter + 1.2f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float aa = Mathf.Clamp01(rOuter + 1.2f - dist);
                    float ny = Mathf.Clamp01((dy + rOuter) / (2f * rOuter));
                    Color c;

                    if (dist > rOuter - 5.5f)
                    {
                        c = darkEdge;
                    }
                    else if (dist > rRim)
                    {
                        c = Color.Lerp(rimShade, rimGold, ny);
                    }
                    else if (dist > rInner)
                    {
                        c = Color.Lerp(innerRing, embossLight, ny * 0.75f);
                    }
                    else
                    {
                        c = Color.Lerp(faceBot, faceTop, ny);
                        // Crisp vertical specular sheen strip + chunky bold center bar ($)
                        float nx = dx / rInner;
                        float nvy = dy / rInner;
                        bool verticalBar = Mathf.Abs(nx) < 0.14f && Mathf.Abs(nvy) < 0.62f;
                        bool topCurve = Mathf.Abs(Mathf.Sqrt(nx * nx + (nvy - 0.24f) * (nvy - 0.24f)) - 0.26f) < 0.11f && (nvy > 0.06f || nx < 0.05f);
                        bool botCurve = Mathf.Abs(Mathf.Sqrt(nx * nx + (nvy + 0.24f) * (nvy + 0.24f)) - 0.26f) < 0.11f && (nvy < -0.06f || nx > -0.05f);
                        bool midSlash = Mathf.Abs(nvy + nx * 0.45f) < 0.10f && Mathf.Abs(nx) < 0.28f;
                        if (verticalBar || topCurve || botCurve || midSlash)
                        {
                            c = Color.Lerp(innerRing, darkEdge, 0.30f);
                        }
                        else if (dy > 0f && dx < 0f && dist < rInner * 0.85f && (dx + dy) > rInner * 0.18f && (dx + dy) < rInner * 0.48f)
                        {
                            c = Color.Lerp(c, Color.white, 0.32f);
                        }
                    }

                    c.a *= aa;
                    px[y * size + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite HeaderRibbon
        {
            get
            {
                if (headerRibbonSprite == null)
                {
                    headerRibbonSprite = LoadTheme("ribbon-blue");
                    if (headerRibbonSprite == null)
                    {
                        Texture2D tex = Resources.Load<Texture2D>("UI/HeaderRibbon");
                        if (tex != null)
                            headerRibbonSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(100, 24, 100, 24));
                        else
                            headerRibbonSprite = RoundedButton;
                    }
                }
                return headerRibbonSprite;
            }
        }

        public static Sprite VictorySunburst
        {
            get
            {
                if (victorySunburstSprite == null)
                {
                    Sprite s = Resources.Load<Sprite>("UI/VictorySunburst");
                    if (s != null) victorySunburstSprite = s;
                    else
                    {
                        Texture2D tex = Resources.Load<Texture2D>("UI/VictorySunburst");
                        if (tex != null)
                            victorySunburstSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    }
                }
                return victorySunburstSprite;
            }
        }

        // ====================================================================
        // CRISP 256x256 VECTOR ICON LIBRARY (Game-icons.net CC BY 3.0 + CC0)
        // ====================================================================
        public static Sprite GetIcon(MobileIconType type)
        {
            if (iconCache.TryGetValue(type, out Sprite cached) && cached != null) return cached;

            // Use glossy FlatCasualUI stars for StarFilled / StarEmpty
            if (type == MobileIconType.StarFilled)
            {
                Sprite star = LoadTheme("star-full");
                if (star != null) { iconCache[type] = star; return star; }
            }
            if (type == MobileIconType.StarEmpty)
            {
                Sprite starE = LoadTheme("star-empty");
                if (starE != null) { iconCache[type] = starE; return starE; }
            }

            string resName = GetIllustratedResourceName(type);
            if (!string.IsNullOrEmpty(resName))
            {
                Sprite imported = Resources.Load<Sprite>("UI/Icons/" + resName);
                if (imported != null)
                {
                    iconCache[type] = imported;
                    return imported;
                }
                Texture2D tex = Resources.Load<Texture2D>("UI/Icons/" + resName);
                if (tex != null)
                {
                    Sprite artSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    iconCache[type] = artSprite;
                    return artSprite;
                }
            }

            iconCache[type] = CircleDisc;
            return CircleDisc;
        }

        private static string GetIllustratedResourceName(MobileIconType type)
        {
            switch (type)
            {
                case MobileIconType.Glove:          return "Icon_Glove";
                case MobileIconType.Shield:         return "Icon_Shield";
                case MobileIconType.Boot:           return "Icon_Boot";
                case MobileIconType.Magnet:         return "Icon_Magnet";
                case MobileIconType.Heart:          return "Icon_Heart";
                case MobileIconType.Coin:           return "Icon_Coin";
                case MobileIconType.StarFilled:     return "Icon_Star";
                case MobileIconType.StarEmpty:      return "Icon_StarEmpty";
                case MobileIconType.Keycard:        return "Icon_Keycard";
                case MobileIconType.Home:           return "Icon_Home";
                case MobileIconType.Map:            return "Icon_Map";
                case MobileIconType.Shop:           return "Icon_Shop";
                case MobileIconType.Gear:           return "Icon_Gear";
                case MobileIconType.Lock:           return "Icon_Lock";
                case MobileIconType.Play:           return "Icon_Play";
                case MobileIconType.Pause:          return "Icon_Pause";
                case MobileIconType.Trophy:         return "Icon_Trophy";
                case MobileIconType.Bolt:           return "Icon_Thunder";
                case MobileIconType.StanceJab:      return "Icon_Stance_Jab";
                case MobileIconType.StanceHook:     return "Icon_Stance_Hook";
                case MobileIconType.StanceUppercut: return "Icon_Stance_Uppercut";
                case MobileIconType.Vampire:        return "Icon_Vampire";
                case MobileIconType.Thunder:        return "Icon_Thunder";
                case MobileIconType.Crit:           return "Icon_Crit";
                case MobileIconType.CashSurge:      return "Icon_CashSurge";
                case MobileIconType.VideoAd:        return "Icon_VideoAd";
                case MobileIconType.Skull:          return "Icon_Skull";
                case MobileIconType.Crown:          return "Icon_Crown";
                case MobileIconType.Fist:           return "Icon_Fist";
                case MobileIconType.Punch:          return "Icon_Punch";
                case MobileIconType.BoxingRing:     return "Icon_BoxingRing";
                case MobileIconType.PunchingBag:    return "Icon_PunchingBag";
                case MobileIconType.MuscleUp:       return "Icon_MuscleUp";
                default: return null;
            }
        }

        // ====================================================================
        // CLEAN MINIMAL FALLBACK GENERATORS (Joystick Ring & Circle Disc)
        // ====================================================================
        private static Sprite MakeCircleSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            float maxR = half - 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((maxR - dist) * 0.85f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeJoystickBaseSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            float maxR = half - 3f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float norm = dist / maxR;
                    if (dist > maxR + 1.5f) { pixels[y * size + x] = Color.clear; continue; }

                    float outerEdgeAA = Mathf.Clamp01(maxR + 1f - dist);
                    float outerRing = Mathf.Clamp01(1f - Mathf.Abs(norm - 0.91f) / 0.055f);
                    float innerRing = Mathf.Clamp01(1f - Mathf.Abs(norm - 0.44f) / 0.025f) * 0.25f;
                    float baseFill = 0.20f * (1f - norm * 0.25f);
                    float alpha = Mathf.Clamp01(baseFill + outerRing * 0.72f + innerRing) * outerEdgeAA;
                    float brightness = Mathf.Lerp(0.82f, 1f, outerRing);
                    pixels[y * size + x] = new Color(brightness, brightness, brightness, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeFallbackRounded(int width, int height, float radius)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = width * 0.5f - 2f;
            float halfH = height * 0.5f - 2f;
            float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - width * 0.5f);
                    float py = Mathf.Abs((y + 0.5f) - height * 0.5f);
                    float qx = Mathf.Max(px - (halfW - r), 0f);
                    float qy = Mathf.Max(py - (halfH - r), 0f);
                    float sdf = Mathf.Sqrt(qx * qx + qy * qy) - r;
                    float a = Mathf.Clamp01(0.5f - sdf);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            int b = Mathf.RoundToInt(radius + 2f);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }
    }
}
