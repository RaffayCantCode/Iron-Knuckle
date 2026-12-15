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
        VideoAd
    }

    /// <summary>
    /// High-resolution procedural mobile-game UI sprites (Walkers Attack / Brawl Stars / modern RPG style):
    /// - Glossy 3D-beveled cartoon-outlined buttons & pill frames
    /// - RPG rarity gear slot frames & circular chapter medallions
    /// - Crisp anti-aliased SDF mobile icon library (Heart, Coin, Star, Glove, Shield, Boot, Magnet,
    ///   Home, Map, Shop, Gear, Lock, Keycard, Play, Pause, Trophy, Bolt)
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
        private static readonly Dictionary<MobileIconType, Sprite> iconCache = new Dictionary<MobileIconType, Sprite>();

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

        public static Sprite CircleDisc => circleDiscSprite ??= MakeCircleSprite(128, 0f, 1f, 0f);
        public static Sprite JoystickBaseRing => joystickRingSprite ??= MakeJoystickBaseSprite(192);
        public static Sprite JoystickKnob => joystickKnobSprite ??= MakeJoystickKnobSprite(128);
        public static Sprite RoundedCard => roundedCardSprite ??= MakeCartoonCardSprite(112, 112, 22f);
        public static Sprite RoundedButton => roundedButtonSprite ??= MakeBeveledArcadeButtonSprite(112, 112, 24f);
        public static Sprite RoundedBar => roundedBarSprite ??= MakeRoundedBoxSprite(64, 64, 14f, 0f);
        public static Sprite CartoonPill => cartoonPillSprite ??= MakeCartoonPillSprite(128, 64);
        public static Sprite GearSlotFrame => gearSlotFrameSprite ??= MakeGearSlotFrameSprite(128);
        public static Sprite ChapterMedallion => medallionSprite ??= MakeMedallionSprite(160);

        public static Sprite HeaderRibbon
        {
            get
            {
                if (headerRibbonSprite == null)
                {
                    Texture2D tex = Resources.Load<Texture2D>("UI/HeaderRibbon");
                    if (tex != null)
                        headerRibbonSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(100, 24, 100, 24));
                    else
                        headerRibbonSprite = RoundedButton;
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
                    Texture2D tex = Resources.Load<Texture2D>("UI/VictorySunburst");
                    if (tex != null)
                        victorySunburstSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
                return victorySunburstSprite;
            }
        }

        public static Sprite GetIcon(MobileIconType type)
        {
            if (iconCache.TryGetValue(type, out Sprite cached) && cached != null) return cached;

            string resName = GetIllustratedResourceName(type);
            if (!string.IsNullOrEmpty(resName))
            {
                Texture2D tex = Resources.Load<Texture2D>("UI/Icons/" + resName);
                if (tex != null)
                {
                    Sprite artSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    iconCache[type] = artSprite;
                    return artSprite;
                }
            }

            Sprite s = BuildIconSprite(type, 96);
            iconCache[type] = s;
            return s;
        }

        private static string GetIllustratedResourceName(MobileIconType type)
        {
            switch (type)
            {
                case MobileIconType.Glove: return "Icon_Glove";
                case MobileIconType.Shield: return "Icon_Shield";
                case MobileIconType.Boot: return "Icon_Boot";
                case MobileIconType.Magnet: return "Icon_Magnet";
                case MobileIconType.Heart: return "Icon_Heart";
                case MobileIconType.Coin: return "Icon_Coin";
                case MobileIconType.StarFilled: return "Icon_Star";
                case MobileIconType.StarEmpty: return "Icon_StarEmpty";
                case MobileIconType.Keycard: return "Icon_Keycard";
                case MobileIconType.Home: return "Icon_Home";
                case MobileIconType.Map: return "Icon_Map";
                case MobileIconType.Shop: return "Icon_Shop";
                case MobileIconType.Gear: return "Icon_Gear";
                case MobileIconType.Lock: return "Icon_Lock";
                case MobileIconType.Play: return "Icon_Play";
                case MobileIconType.Pause: return "Icon_Pause";
                case MobileIconType.Trophy: return "Icon_Trophy";
                case MobileIconType.Bolt: return "Icon_Thunder";
                case MobileIconType.StanceJab: return "Icon_Stance_Jab";
                case MobileIconType.StanceHook: return "Icon_Stance_Hook";
                case MobileIconType.StanceUppercut: return "Icon_Stance_Uppercut";
                case MobileIconType.Vampire: return "Icon_Vampire";
                case MobileIconType.Thunder: return "Icon_Thunder";
                case MobileIconType.Crit: return "Icon_Crit";
                case MobileIconType.CashSurge: return "Icon_CashSurge";
                case MobileIconType.VideoAd: return "Icon_VideoAd";
                default: return null;
            }
        }

        // ====================================================================
        // CHUNKY CARTOON FRAMES & MEDALLIONS (9-SLICED)
        // ====================================================================
        private static Sprite MakeCartoonCardSprite(int width, int height, float radius)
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

                    float alpha = Mathf.Clamp01(0.5f - sdf);
                    if (alpha <= 0f) { pixels[y * width + x] = Color.clear; continue; }

                    float v = (float)y / height;
                    float shade;
                    if (sdf > -3.5f) shade = 0.20f;           // Crisp dark outline
                    else if (sdf > -6.5f) shade = 1.0f;       // Subtle crisp inner highlight rim
                    else shade = Mathf.Lerp(0.76f, 0.96f, v); // Rich vertical card gradient

                    pixels[y * width + x] = new Color(shade, shade, shade, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            int b = Mathf.RoundToInt(radius + 6f);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private static Sprite MakeCartoonPillSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[width * height];
            float halfW = width * 0.5f - 2f;
            float halfH = height * 0.5f - 2f;
            float r = halfH;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - width * 0.5f);
                    float py = Mathf.Abs((y + 0.5f) - height * 0.5f);
                    float qx = Mathf.Max(px - (halfW - r), 0f);
                    float qy = Mathf.Max(py - (halfH - r), 0f);
                    float sdf = Mathf.Sqrt(qx * qx + qy * qy) - r;

                    float alpha = Mathf.Clamp01(0.5f - sdf);
                    if (alpha <= 0f) { pixels[y * width + x] = Color.clear; continue; }

                    float v = (float)y / height;
                    float shade;
                    if (sdf > -3.5f) shade = 0.16f;
                    else if (sdf > -6.0f) shade = 1.0f;
                    else if (v > 0.62f) shade = 1.0f;
                    else shade = Mathf.Lerp(0.84f, 0.96f, v / 0.62f);

                    pixels[y * width + x] = new Color(shade, shade, shade, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            int b = Mathf.RoundToInt(r + 2f);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, 14, b, 14));
        }

        /// <summary>RPG chamfered gear/upgrade slot frame (inspired by Hero Gear mobile UI).</summary>
        private static Sprite MakeGearSlotFrameSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            float half = size * 0.5f - 3f;
            float chamfer = size * 0.16f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - size * 0.5f);
                    float py = Mathf.Abs((y + 0.5f) - size * 0.5f);
                    float box = Mathf.Max(px - half, py - half);
                    float diag = (px + py - (half * 2f - chamfer)) * 0.7071f;
                    float sdf = Mathf.Max(box, diag);

                    float alpha = Mathf.Clamp01(0.5f - sdf);
                    if (alpha <= 0f) { pixels[y * size + x] = Color.clear; continue; }

                    float v = (float)y / size;
                    float shade;
                    if (sdf > -3.5f) shade = 0.15f;            // Bold dark outer contour
                    else if (sdf > -10.0f) shade = Mathf.Lerp(0.82f, 1.0f, v); // Glowing rarity frame rim
                    else if (sdf > -13.0f) shade = 0.25f;      // Inner recess groove
                    else shade = Mathf.Lerp(0.32f, 0.48f, v);  // Deep slot interior

                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            int b = 26;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        /// <summary>Bold circular Campaign Chapter Medallion with thick cartoon outline & glossy bevel.</summary>
        private static Sprite MakeMedallionSprite(int size)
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
                    float alpha = Mathf.Clamp01(maxR + 1f - dist);
                    if (alpha <= 0f) { pixels[y * size + x] = Color.clear; continue; }

                    float norm = dist / maxR;
                    float v = (float)y / size;
                    float shade;
                    if (norm > 0.91f) shade = 0.14f;           // Heavy cartoon outer border
                    else if (norm > 0.80f) shade = Mathf.Lerp(0.84f, 1.0f, v); // Thick bright bezel ring
                    else if (norm > 0.75f) shade = 0.28f;      // Inner seam
                    else
                    {
                        float gloss = (dy > maxR * 0.15f && norm < 0.65f) ? 0.16f : 0f;
                        shade = Mathf.Clamp01(Mathf.Lerp(0.68f, 0.94f, v) + gloss);
                    }
                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeBeveledArcadeButtonSprite(int width, int height, float radius)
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

                    float alpha = Mathf.Clamp01(0.5f - sdf);
                    if (alpha <= 0f) { pixels[y * width + x] = Color.clear; continue; }

                    float vNorm = (float)y / height;
                    float shade;
                    if (sdf > -3.6f) shade = 0.16f;                 // Heavy dark comic outline
                    else if (y < 16) shade = 0.58f;                 // Deep 3D bottom lip
                    else if (y > height - 15) shade = 1.0f;         // Top bright rim shine
                    else if (vNorm > 0.58f) shade = 0.99f;          // Glossy candy upper band
                    else shade = Mathf.Lerp(0.80f, 0.92f, vNorm / 0.58f);

                    pixels[y * width + x] = new Color(shade, shade, shade, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            int b = Mathf.RoundToInt(radius + 5f);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        // ====================================================================
        // CRISP SDF MOBILE ICON LIBRARY (96x96 ANTI-ALIASED WITH DARK OUTLINE)
        // ====================================================================
        private static Sprite BuildIconSprite(MobileIconType type, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Normalized coordinates u, v in [-1, 1]
                    float u = ((x + 0.5f) / size) * 2f - 1f;
                    float v = ((y + 0.5f) / size) * 2f - 1f;

                    float sdf = EvaluateIconSdf(type, u, v);
                    float outlineWidth = 0.085f;

                    if (sdf > outlineWidth + 0.03f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float outerAlpha = Mathf.Clamp01((outlineWidth - sdf) * 28f);
                    float innerMask = Mathf.Clamp01((-sdf) * 28f);
                    float shine = Mathf.Lerp(0.84f, 1.0f, Mathf.Clamp01(v * 0.5f + 0.5f));
                    if (v > 0.18f && sdf < -0.10f) shine = Mathf.Min(1f, shine + 0.08f);

                    Color outlineCol = new Color(0.08f, 0.10f, 0.16f, 1f);
                    Color fillCol = new Color(shine, shine, shine, 1f);
                    Color finalCol = Color.Lerp(outlineCol, fillCol, innerMask);
                    finalCol.a = outerAlpha;
                    pixels[y * size + x] = finalCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static float EvaluateIconSdf(MobileIconType type, float x, float y)
        {
            switch (type)
            {
                case MobileIconType.Heart:
                {
                    float ax = Mathf.Abs(x);
                    float ty = y + 0.12f;
                    float d1 = Vector2.Distance(new Vector2(ax, ty), new Vector2(0.32f, 0.34f)) - 0.36f;
                    // Smooth lower triangle point
                    float tri = Mathf.Max(ax * 0.86f - ty * 0.72f - 0.34f, ty - 0.34f);
                    return Mathf.Min(d1, tri);
                }
                case MobileIconType.Coin:
                {
                    float disc = Mathf.Sqrt(x * x + y * y) - 0.72f;
                    float innerCut = Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.52f) - 0.045f;
                    float bar = SdBox(x, y, 0.10f, 0.36f);
                    return Mathf.Max(disc, -Mathf.Min(innerCut, -1f) > 0 ? disc : disc) + (bar < 0 ? 0f : 0f);
                }
                case MobileIconType.StarFilled:
                    return SdStar5(x, y, 0.74f, 0.38f);
                case MobileIconType.StarEmpty:
                {
                    float s = SdStar5(x, y, 0.74f, 0.38f);
                    return Mathf.Max(s, -(s + 0.16f));
                }
                case MobileIconType.Glove:
                {
                    // Chunky Boxing Glove silhouette: rounded padded fist + thumb + wrist cuff
                    float fist = SdRoundBox(x - 0.06f, y - 0.10f, 0.46f, 0.42f, 0.24f);
                    float thumb = SdRoundBox(x + 0.42f, y + 0.02f, 0.22f, 0.24f, 0.14f);
                    float cuff = SdRoundBox(x - 0.04f, y + 0.52f, 0.36f, 0.16f, 0.06f);
                    return Mathf.Min(fist, Mathf.Min(thumb, cuff));
                }
                case MobileIconType.Shield:
                {
                    float ax = Mathf.Abs(x);
                    float top = y - 0.64f;
                    float sides = ax - 0.60f;
                    float taper = (ax * 0.92f - y * 0.62f) - 0.48f;
                    return Mathf.Max(top, Mathf.Max(sides, taper));
                }
                case MobileIconType.Boot:
                {
                    // Running boxing boot + speed wing
                    float ankle = SdRoundBox(x + 0.16f, y - 0.18f, 0.24f, 0.42f, 0.08f);
                    float foot = SdRoundBox(x - 0.08f, y + 0.38f, 0.52f, 0.20f, 0.10f);
                    return Mathf.Min(ankle, foot);
                }
                case MobileIconType.Magnet:
                {
                    // Classic U-shaped horseshoe magnet
                    float outer = SdRoundBox(x, y - 0.05f, 0.58f, 0.62f, 0.48f);
                    float inner = SdRoundBox(x, y - 0.22f, 0.26f, 0.56f, 0.22f);
                    return Mathf.Max(outer, -inner);
                }
                case MobileIconType.Home:
                {
                    float roof = Mathf.Max(Mathf.Abs(x) * 0.85f + y - 0.62f, -y - 0.04f);
                    float body = SdBox(x, y + 0.32f, 0.48f, 0.36f);
                    float door = SdBox(x, y + 0.46f, 0.14f, 0.22f);
                    return Mathf.Max(Mathf.Min(roof, body), -door);
                }
                case MobileIconType.Map:
                {
                    // Map pin / marker icon
                    float head = Vector2.Distance(new Vector2(x, y - 0.20f), Vector2.zero) - 0.48f;
                    float tip = Mathf.Max(Mathf.Abs(x) * 0.85f - y * 0.55f - 0.36f, y - 0.15f);
                    float hole = Vector2.Distance(new Vector2(x, y - 0.20f), Vector2.zero) - 0.18f;
                    return Mathf.Max(Mathf.Min(head, tip), -hole);
                }
                case MobileIconType.Shop:
                {
                    // Shopping bag / store icon
                    float bag = SdRoundBox(x, y + 0.14f, 0.54f, 0.46f, 0.10f);
                    float handleOuter = Vector2.Distance(new Vector2(x, y - 0.34f), Vector2.zero) - 0.32f;
                    float handleInner = Vector2.Distance(new Vector2(x, y - 0.34f), Vector2.zero) - 0.19f;
                    float handle = Mathf.Max(Mathf.Max(handleOuter, -handleInner), -y + 0.22f);
                    return Mathf.Min(bag, handle);
                }
                case MobileIconType.Gear:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float ang = Mathf.Atan2(y, x);
                    float teeth = 0.58f + 0.14f * Mathf.Clamp(Mathf.Cos(ang * 8f) * 3f, -1f, 1f);
                    float outer = r - teeth;
                    float hole = r - 0.24f;
                    return Mathf.Max(outer, -hole);
                }
                case MobileIconType.Lock:
                {
                    float body = SdRoundBox(x, y + 0.22f, 0.50f, 0.40f, 0.10f);
                    float shackleOut = Vector2.Distance(new Vector2(x, y - 0.20f), Vector2.zero) - 0.36f;
                    float shackleIn = Vector2.Distance(new Vector2(x, y - 0.20f), Vector2.zero) - 0.22f;
                    float shackle = Mathf.Max(Mathf.Max(shackleOut, -shackleIn), -y + 0.08f);
                    return Mathf.Min(body, shackle);
                }
                case MobileIconType.Keycard:
                {
                    // Key icon: circular bow + notched shaft
                    float bowOut = Vector2.Distance(new Vector2(x + 0.34f, y), Vector2.zero) - 0.32f;
                    float bowIn = Vector2.Distance(new Vector2(x + 0.34f, y), Vector2.zero) - 0.14f;
                    float bow = Mathf.Max(bowOut, -bowIn);
                    float shaft = SdRoundBox(x - 0.24f, y, 0.42f, 0.10f, 0.04f);
                    float tooth1 = SdBox(x - 0.38f, y + 0.16f, 0.08f, 0.14f);
                    float tooth2 = SdBox(x - 0.58f, y + 0.14f, 0.08f, 0.12f);
                    return Mathf.Min(bow, Mathf.Min(shaft, Mathf.Min(tooth1, tooth2)));
                }
                case MobileIconType.Play:
                {
                    float d1 = -x - 0.42f;
                    float d2 = y * 0.86f + x * 0.50f - 0.36f;
                    float d3 = -y * 0.86f + x * 0.50f - 0.36f;
                    return Mathf.Max(d1, Mathf.Max(d2, d3));
                }
                case MobileIconType.Pause:
                {
                    float left = SdRoundBox(x + 0.26f, y, 0.16f, 0.54f, 0.06f);
                    float right = SdRoundBox(x - 0.26f, y, 0.16f, 0.54f, 0.06f);
                    return Mathf.Min(left, right);
                }
                case MobileIconType.Trophy:
                {
                    float cup = SdRoundBox(x, y - 0.22f, 0.44f, 0.38f, 0.18f);
                    float stem = SdBox(x, y + 0.28f, 0.11f, 0.24f);
                    float baseBar = SdRoundBox(x, y + 0.52f, 0.40f, 0.11f, 0.05f);
                    return Mathf.Min(cup, Mathf.Min(stem, baseBar));
                }
                case MobileIconType.Bolt:
                {
                    // Lightning bolt (two skewed triangles)
                    float top = Mathf.Max(Mathf.Abs(x + 0.06f - y * 0.45f) - 0.22f, Mathf.Abs(y - 0.28f) - 0.42f);
                    float bot = Mathf.Max(Mathf.Abs(x - 0.08f - y * 0.45f) - 0.22f, Mathf.Abs(y + 0.26f) - 0.42f);
                    return Mathf.Min(top, bot);
                }
                default:
                    return Mathf.Sqrt(x * x + y * y) - 0.65f;
            }
        }

        private static float SdBox(float x, float y, float bx, float by)
        {
            float dx = Mathf.Abs(x) - bx;
            float dy = Mathf.Abs(y) - by;
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        private static float SdRoundBox(float x, float y, float bx, float by, float r)
        {
            return SdBox(x, y, bx - r, by - r) - r;
        }

        private static float SdStar5(float x, float y, float rOuter, float rInner)
        {
            float angle = Mathf.Atan2(y, x) - Mathf.PI * 0.5f;
            float sector = Mathf.PI * 2f / 5f;
            float a = Mathf.Repeat(angle + sector * 0.5f, sector) - sector * 0.5f;
            float r = Mathf.Sqrt(x * x + y * y);
            float px = Mathf.Abs(Mathf.Sin(a)) * r;
            float py = Mathf.Cos(a) * r;

            Vector2 p = new Vector2(px, py);
            Vector2 aPt = new Vector2(0f, rOuter);
            Vector2 bPt = new Vector2(Mathf.Sin(sector * 0.5f) * rInner, Mathf.Cos(sector * 0.5f) * rInner);
            Vector2 ba = bPt - aPt;
            Vector2 pa = p - aPt;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            float dist = (pa - ba * h).magnitude;
            float sign = (pa.x * ba.y - pa.y * ba.x) < 0f ? -1f : 1f;
            return dist * sign;
        }

        // ====================================================================
        // EXISTING CIRCLE / JOYSTICK / ROUNDED BAR GENERATORS
        // ====================================================================
        private static Sprite MakeCircleSprite(int size, float innerRadiusNorm, float fillAlpha, float rimBoost)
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
                    float norm = dist / maxR;

                    float outerAA = Mathf.Clamp01((maxR - dist) * 0.8f);
                    float innerAA = innerRadiusNorm > 0f ? Mathf.Clamp01((dist - maxR * innerRadiusNorm) * 0.8f) : 1f;
                    float a = outerAA * innerAA * fillAlpha;
                    float b = 1f + rimBoost * Mathf.Clamp01(norm);
                    pixels[y * size + x] = new Color(b, b, b, a);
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
                    float outerRing = Mathf.Clamp01(1f - Mathf.Abs(norm - 0.93f) / 0.045f);
                    float innerRing = Mathf.Clamp01(1f - Mathf.Abs(norm - 0.48f) / 0.025f) * 0.35f;
                    float axisAligned = Mathf.Min(Mathf.Abs(dx), Mathf.Abs(dy));
                    float tick = (norm > 0.65f && norm < 0.82f && axisAligned < 3.2f) ? 0.45f : 0f;

                    float baseFill = 0.34f * (1f - norm * 0.25f);
                    float alpha = Mathf.Clamp01(baseFill + outerRing * 0.68f + innerRing + tick) * outerEdgeAA;
                    float brightness = Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(outerRing + tick));

                    pixels[y * size + x] = new Color(brightness, brightness, brightness, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeJoystickKnobSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            float maxR = half - 2.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float norm = dist / maxR;

                    float edgeAA = Mathf.Clamp01(maxR + 1f - dist);
                    if (edgeAA <= 0f) { pixels[y * size + x] = Color.clear; continue; }

                    float highlight = Mathf.Clamp01((-dx + dy) / (maxR * 1.4f)) * 0.22f;
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(norm - 0.88f) / 0.08f) * 0.28f;
                    float shade = norm > 0.92f ? 0.20f : Mathf.Clamp01(0.84f + highlight + rim - norm * 0.14f);
                    pixels[y * size + x] = new Color(shade, shade, shade, edgeAA);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite MakeRoundedBoxSprite(int width, int height, float radius, float borderThickness)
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

                    float alpha = Mathf.Clamp01(0.5f - sdf);
                    if (alpha <= 0f) { pixels[y * width + x] = Color.clear; continue; }

                    float vGrad = (float)y / height;
                    float shade = Mathf.Lerp(0.82f, 1.0f, vGrad);
                    if (borderThickness > 0f && sdf > -borderThickness) shade = 1.0f;
                    pixels[y * width + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            int b = Mathf.RoundToInt(radius + 2f);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }
    }
}
