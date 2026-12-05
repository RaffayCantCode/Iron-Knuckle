#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Generates clean, high-resolution anti-aliased UI sprites (circles, dual-ring
    /// joystick pads, rounded rectangles with borders, pill badges, and icons) at runtime
    /// so UI never falls back to raw square rectangles or lost scene texture references.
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

        public static Sprite CircleDisc
        {
            get
            {
                if (circleDiscSprite == null) circleDiscSprite = MakeCircleSprite(128, 0f, 1f, 0f);
                return circleDiscSprite;
            }
        }

        /// <summary>Sleek mobile virtual joystick base: translucent dark disc + crisp outer ring + inner crosshair ticks.</summary>
        public static Sprite JoystickBaseRing
        {
            get
            {
                if (joystickRingSprite == null) joystickRingSprite = MakeJoystickBaseSprite(192);
                return joystickRingSprite;
            }
        }

        /// <summary>Glossy circular thumbstick knob with subtle rim border.</summary>
        public static Sprite JoystickKnob
        {
            get
            {
                if (joystickKnobSprite == null) joystickKnobSprite = MakeJoystickKnobSprite(128);
                return joystickKnobSprite;
            }
        }

        public static Sprite RoundedCard
        {
            get
            {
                if (roundedCardSprite == null) roundedCardSprite = MakeRoundedBoxSprite(96, 96, 18f, 3f);
                return roundedCardSprite;
            }
        }

        public static Sprite RoundedButton
        {
            get
            {
                if (roundedButtonSprite == null) roundedButtonSprite = MakeBeveledArcadeButtonSprite(112, 112, 24f);
                return roundedButtonSprite;
            }
        }

        public static Sprite RoundedBar
        {
            get
            {
                if (roundedBarSprite == null) roundedBarSprite = MakeRoundedBoxSprite(64, 64, 14f, 0f);
                return roundedBarSprite;
            }
        }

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

                    if (dist > maxR + 1.5f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float outerEdgeAA = Mathf.Clamp01(maxR + 1f - dist);
                    // Outer ring band (0.88 .. 1.0)
                    float outerRing = Mathf.Clamp01(1f - Mathf.Abs(norm - 0.93f) / 0.045f);
                    // Inner guide circle (0.48 .. 0.52)
                    float innerRing = Mathf.Clamp01(1f - Mathf.Abs(norm - 0.48f) / 0.025f) * 0.35f;

                    // Directional chevrons / ticks at N, S, E, W
                    float axisAligned = Mathf.Min(Mathf.Abs(dx), Mathf.Abs(dy));
                    float tick = (norm > 0.65f && norm < 0.82f && axisAligned < 3.2f) ? 0.45f : 0f;

                    float baseFill = 0.32f * (1f - norm * 0.25f);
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
                    if (edgeAA <= 0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Soft top-left highlight + crisp rim ring
                    float highlight = Mathf.Clamp01((-dx + dy) / (maxR * 1.4f)) * 0.18f;
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(norm - 0.88f) / 0.08f) * 0.25f;
                    float shade = Mathf.Clamp01(0.82f + highlight + rim - norm * 0.15f);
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
                    if (alpha <= 0f)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    float shade = 0.88f;
                    if (borderThickness > 0f && sdf > -borderThickness)
                    {
                        float borderFactor = Mathf.Clamp01((sdf + borderThickness) / borderThickness);
                        shade = Mathf.Lerp(0.88f, 1.0f, borderFactor);
                    }
                    else
                    {
                        // Subtle top-to-bottom gradient
                        float vGrad = (float)y / height;
                        shade = Mathf.Lerp(0.76f, 0.94f, vGrad);
                    }

                    pixels[y * width + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            int b = Mathf.RoundToInt(radius + 2f);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        /// <summary>VOODOO-style glossy 3D beveled arcade button: dark outline, bright top shine, and thick bottom lip.</summary>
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

                    if (sdf > -3.2f)
                    {
                        // Crisp dark cartoon outline
                        shade = 0.24f;
                    }
                    else if (y < 14)
                    {
                        // Thick 3D darker bottom bevel lip
                        shade = 0.62f;
                    }
                    else if (y > height - 15)
                    {
                        // Bright glossy top rim highlight
                        shade = 1.0f;
                    }
                    else
                    {
                        // Smooth glossy upper sheen + saturated mid body
                        shade = vNorm > 0.55f ? Mathf.Lerp(0.92f, 1.0f, (vNorm - 0.55f) / 0.45f) : Mathf.Lerp(0.82f, 0.92f, vNorm / 0.55f);
                    }

                    pixels[y * width + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            int b = Mathf.RoundToInt(radius + 4f);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }
    }
}
