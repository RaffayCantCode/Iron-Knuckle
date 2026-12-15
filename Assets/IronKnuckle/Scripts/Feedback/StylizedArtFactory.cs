#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Creates crisp stylized hyper-casual / VOODOO-style procedural materials & textures:
    /// checkered floor tiles, hallway carpet runners, soft ground shadows, white oval floor pads,
    /// and clean matte-satin URP Lit materials for walls, props, and characters.
    /// </summary>
    public static class StylizedArtFactory
    {
        private static Shader cachedLitShader;
        private static Shader cachedUnlitShader;
        private static Shader cachedSpriteShader;
        private static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> checkerTextureCache = new Dictionary<string, Texture2D>();
        private static Material cachedContactShadowMat;
        private static Material cachedTrailMat;
        private static Texture2D ovalRingTexture;
        private static Texture2D softShadowTexture;
        private static Texture2D hazardStripeTexture;

        public static Shader LitShader
        {
            get
            {
                if (cachedLitShader == null)
                {
                    Material tmpl = Resources.Load<Material>("Materials/URP_Lit_Template");
                    if (tmpl != null) cachedLitShader = tmpl.shader;
                }
                if (cachedLitShader == null)
                {
                    var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                    if (rp != null && rp.defaultMaterial != null) cachedLitShader = rp.defaultMaterial.shader;
                }
                if (cachedLitShader == null) cachedLitShader = Shader.Find("Universal Render Pipeline/Lit");
                if (cachedLitShader == null) cachedLitShader = Shader.Find("Standard");
                if (cachedLitShader == null)
                {
                    GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Renderer r = tmp.GetComponent<Renderer>();
                    if (r != null && r.sharedMaterial != null) cachedLitShader = r.sharedMaterial.shader;
                    Object.DestroyImmediate(tmp);
                }
                return cachedLitShader;
            }
        }

        public static Shader UnlitShader
        {
            get
            {
                if (cachedUnlitShader == null)
                {
                    Material tmpl = Resources.Load<Material>("Materials/URP_Unlit_Template");
                    if (tmpl != null) cachedUnlitShader = tmpl.shader;
                }
                if (cachedUnlitShader == null) cachedUnlitShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (cachedUnlitShader == null) cachedUnlitShader = SpriteShader;
                return cachedUnlitShader;
            }
        }

        public static Shader SpriteShader
        {
            get
            {
                if (cachedSpriteShader == null)
                {
                    Material tmpl = Resources.Load<Material>("Materials/Sprites_Default_Template");
                    if (tmpl != null) cachedSpriteShader = tmpl.shader;
                }
                if (cachedSpriteShader == null) cachedSpriteShader = Shader.Find("Sprites/Default");
                if (cachedSpriteShader == null) cachedSpriteShader = Shader.Find("UI/Default");
                if (cachedSpriteShader == null) cachedSpriteShader = LitShader;
                return cachedSpriteShader;
            }
        }

        public static Material MakeSolidMaterial(Color color, float smoothness = 0.25f, float metallic = 0f, bool emissive = false)
        {
            string key = $"solid_{ColorUtility.ToHtmlStringRGBA(color)}_{smoothness:F2}_{metallic:F2}_{emissive}";
            if (materialCache.TryGetValue(key, out Material cached) && cached != null) return cached;

            Material mat = new Material(LitShader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.4f);
            }

            materialCache[key] = mat;
            return mat;
        }

        /// <summary>Creates a cached Walkers-Attack-style beveled checkered tile floor material with crisp grout & sheen.</summary>
        public static Material MakeCheckerFloorMaterial(Color tileA, Color tileB, float worldWidth, float worldLength, float tileSize = 2.0f)
        {
            Vector2 tiling = new Vector2(worldWidth / (tileSize * 2f), worldLength / (tileSize * 2f));
            string colKey = $"{ColorUtility.ToHtmlStringRGB(tileA)}_{ColorUtility.ToHtmlStringRGB(tileB)}";
            string matKey = $"chk_{colKey}_{tiling.x:F2}_{tiling.y:F2}";
            if (materialCache.TryGetValue(matKey, out Material cachedMat) && cachedMat != null) return cachedMat;

            if (!checkerTextureCache.TryGetValue(colKey, out Texture2D tex) || tex == null)
            {
                const int texSize = 64;
                tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, true);
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.filterMode = FilterMode.Bilinear;
                tex.anisoLevel = PerformanceOptimizer.IsLowEndDevice ? 1 : 2;

                Color grout = Color.Lerp(tileB, new Color(0.08f, 0.09f, 0.14f), 0.32f);
                Color[] pixels = new Color[texSize * texSize];
                int half = texSize / 2;

                for (int y = 0; y < texSize; y++)
                {
                    for (int x = 0; x < texSize; x++)
                    {
                        int lx = x % half;
                        int ly = y % half;
                        bool isBorder = (lx == 0) || (ly == 0);
                        bool isHighlight = !isBorder && (lx == 1 || ly == half - 1);
                        bool isShade = !isBorder && (lx == half - 1 || ly == 1);

                        bool evenX = x < half;
                        bool evenY = y < half;
                        Color baseCol = (evenX == evenY) ? tileA : tileB;
                        if (isBorder) baseCol = grout;
                        else if (isHighlight) baseCol = Color.Lerp(baseCol, Color.white, 0.16f);
                        else if (isShade) baseCol = Color.Lerp(baseCol, Color.black, 0.08f);

                        pixels[y * texSize + x] = baseCol;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply(true, true); // Release CPU copy to halve RAM on mobile!
                checkerTextureCache[colKey] = tex;
            }

            Material mat = new Material(LitShader);
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.36f);

            mat.mainTextureScale = tiling;
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling);
            materialCache[matKey] = mat;
            return mat;
        }

        /// <summary>Creates a cached yellow-and-charcoal diagonal caution hazard stripe material for Wave Doors & ramps.</summary>
        public static Material MakeHazardStripeMaterial(float worldWidth, float worldDepth)
        {
            Vector2 tiling = new Vector2(Mathf.Max(1f, worldWidth * 0.55f), Mathf.Max(1f, worldDepth * 0.55f));
            string matKey = $"haz_{tiling.x:F2}_{tiling.y:F2}";
            if (materialCache.TryGetValue(matKey, out Material cachedMat) && cachedMat != null) return cachedMat;

            if (hazardStripeTexture == null)
            {
                const int sz = 64;
                hazardStripeTexture = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
                hazardStripeTexture.wrapMode = TextureWrapMode.Repeat;
                hazardStripeTexture.filterMode = FilterMode.Bilinear;
                Color yellow = new Color(0.98f, 0.78f, 0.12f);
                Color dark = new Color(0.14f, 0.15f, 0.19f);
                Color[] px = new Color[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        bool stripe = ((x + y) / 8) % 2 == 0;
                        px[y * sz + x] = stripe ? yellow : dark;
                    }
                }
                hazardStripeTexture.SetPixels(px);
                hazardStripeTexture.Apply(true, true);
            }

            Material mat = new Material(LitShader);
            mat.mainTexture = hazardStripeTexture;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", hazardStripeTexture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            mat.mainTextureScale = tiling;
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling);
            materialCache[matKey] = mat;
            return mat;
        }

        /// <summary>Creates the iconic white rounded-rectangle / oval floor pad from Walkers Attack.</summary>
        public static Material MakeWhiteOvalPadMaterial(Color tint)
        {
            if (ovalRingTexture == null)
            {
                int w = 256, h = 160;
                ovalRingTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
                ovalRingTexture.wrapMode = TextureWrapMode.Clamp;
                Color[] px = new Color[w * h];
                float halfW = w * 0.5f - 8f;
                float halfH = h * 0.5f - 8f;
                float r = halfH;

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float dx = Mathf.Abs((x + 0.5f) - w * 0.5f);
                        float dy = Mathf.Abs((y + 0.5f) - h * 0.5f);
                        float qx = Mathf.Max(dx - (halfW - r), 0f);
                        float qy = Mathf.Max(dy - (halfH - r), 0f);
                        float sdf = Mathf.Sqrt(qx * qx + qy * qy) - r;

                        // Outer dark outline + crisp thick white ring + translucent inner tint
                        if (sdf > 4f) { px[y * w + x] = Color.clear; continue; }
                        if (sdf > 0f)
                        {
                            float a = Mathf.Clamp01(1f - sdf / 4f) * 0.55f;
                            px[y * w + x] = new Color(0.08f, 0.1f, 0.14f, a);
                        }
                        else if (sdf > -18f)
                        {
                            px[y * w + x] = new Color(1f, 1f, 1f, 0.96f);
                        }
                        else if (sdf > -22f)
                        {
                            px[y * w + x] = new Color(0.1f, 0.12f, 0.16f, 0.45f);
                        }
                        else
                        {
                            px[y * w + x] = new Color(1f, 1f, 1f, 0.18f);
                        }
                    }
                }
                ovalRingTexture.SetPixels(px);
                ovalRingTexture.Apply();
            }

            string ovalKey = "oval_" + ColorUtility.ToHtmlStringRGBA(tint);
            if (materialCache.TryGetValue(ovalKey, out Material cachedOval) && cachedOval != null) return cachedOval;
            Material mat = new Material(SpriteShader);
            mat.mainTexture = ovalRingTexture;
            mat.color = tint;
            materialCache[ovalKey] = mat;
            return mat;
        }

        /// <summary>Cached trail material for punch swing VFX.</summary>
        public static Material MakeTrailMaterial()
        {
            if (cachedTrailMat == null) cachedTrailMat = new Material(SpriteShader);
            return cachedTrailMat;
        }

        /// <summary>Cached soft dark radial contact shadow placed under every character's feet.</summary>
        public static Material MakeContactShadowMaterial()
        {
            if (cachedContactShadowMat != null) return cachedContactShadowMat;
            if (softShadowTexture == null)
            {
                int sz = 64;
                softShadowTexture = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                softShadowTexture.wrapMode = TextureWrapMode.Clamp;
                Color[] px = new Color[sz * sz];
                float half = sz * 0.5f;
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / (half - 2f);
                        float a = Mathf.Clamp01(1f - d * d) * 0.48f;
                        px[y * sz + x] = new Color(0f, 0f, 0f, a);
                    }
                }
                softShadowTexture.SetPixels(px);
                softShadowTexture.Apply(false, true);
            }

            cachedContactShadowMat = new Material(SpriteShader);
            cachedContactShadowMat.mainTexture = softShadowTexture;
            cachedContactShadowMat.color = Color.white;
            return cachedContactShadowMat;
        }

        /// <summary>Configures bright, clean, high-readability VOODOO-style stylized scene lighting.</summary>
        public static void ConfigureStylizedLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.76f, 0.82f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.60f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.30f, 0.36f);
            RenderSettings.ambientIntensity = 1.15f;

            Light mainLight = null;
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional) { mainLight = lights[i]; break; }
            }
            if (mainLight == null)
            {
                GameObject lObj = new GameObject("Stylized_DirectionalLight");
                mainLight = lObj.AddComponent<Light>();
                mainLight.type = LightType.Directional;
            }
            mainLight.color = new Color(1.0f, 0.96f, 0.91f);
            mainLight.intensity = 1.72f;
            mainLight.shadows = Application.isMobilePlatform ? LightShadows.Hard : LightShadows.Soft;
            mainLight.shadowStrength = 0.50f;
            mainLight.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
        }
    }
}
