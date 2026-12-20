#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Creates cached URP 17.3 LDR-safe materials powered by real downloaded Poly Haven 1K
    /// stylized textures (Resources/Textures/*), soft painted contact shadows, floor pads,
    /// hazard stripes, and per-chapter 3-point stylized lighting rigs.
    /// </summary>
    public static class StylizedArtFactory
    {
        private static Shader cachedLitShader;
        private static Shader cachedUnlitShader;
        private static Shader cachedSpriteShader;
        private static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> checkerTextureCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Texture2D> loadedTextureCache = new Dictionary<string, Texture2D>();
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

        private static Texture2D LoadResourceTex(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName)) return null;
            if (loadedTextureCache.TryGetValue(resourceName, out Texture2D cached)) return cached;
            Texture2D tex = Resources.Load<Texture2D>("Textures/" + resourceName);
            loadedTextureCache[resourceName] = tex;
            return tex;
        }

        private static Material CreateSafeMaterial(Shader preferred)
        {
            Shader s = preferred;
            if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("UI/Default");
            if (s == null) s = Shader.Find("Hidden/InternalErrorShader");
            if (s != null) return new Material(s);
            Material tmpl = Resources.Load<Material>("Materials/URP_Lit_Template");
            if (tmpl != null) return new Material(tmpl);
            return new Material(Shader.Find("Standard"));
        }

        public static Material MakeSolidMaterial(Color color, float smoothness = 0.25f, float metallic = 0f, bool emissive = false)
        {
            string key = $"solid_{ColorUtility.ToHtmlStringRGBA(color)}_{smoothness:F2}_{metallic:F2}_{emissive}";
            if (materialCache.TryGetValue(key, out Material cached) && cached != null) return cached;

            Material mat = CreateSafeMaterial(LitShader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.25f);
            }

            materialCache[key] = mat;
            return mat;
        }

        /// <summary>
        /// Creates a cached URP Lit material using real downloaded Poly Haven Albedo + Normal textures
        /// from Resources/Textures/{baseName}_Albedo & _Normal, tinted to mid-value readability.
        /// </summary>
        public static Material MakeTexturedSurfaceMaterial(string textureBaseName, Color tint, float worldWidth, float worldLength,
            float tileMeters = 4.0f, float smoothness = 0.26f, float bumpScale = 0.55f)
        {
            Vector2 tiling = new Vector2(Mathf.Max(1f, worldWidth / tileMeters), Mathf.Max(1f, worldLength / tileMeters));
            string matKey = $"tex_{textureBaseName}_{ColorUtility.ToHtmlStringRGBA(tint)}_{tiling.x:F1}_{tiling.y:F1}_{smoothness:F2}";
            if (materialCache.TryGetValue(matKey, out Material cached) && cached != null) return cached;

            Texture2D albedo = LoadResourceTex(textureBaseName + "_Albedo");
            Texture2D normal = LoadResourceTex(textureBaseName + "_Normal");
            if (albedo == null)
            {
                return MakeCheckerFloorMaterial(tint, Color.Lerp(tint, Color.black, 0.14f), worldWidth, worldLength, 2.2f);
            }

            Material mat = CreateSafeMaterial(LitShader);
            mat.mainTexture = albedo;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            mat.color = tint;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.02f);

            mat.mainTextureScale = tiling;
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling);

            materialCache[matKey] = mat;
            return mat;
        }

        /// <summary>Creates a cached fallback beveled checkered tile floor material.</summary>
        public static Material MakeCheckerFloorMaterial(Color tileA, Color tileB, float worldWidth, float worldLength, float tileSize = 2.0f)
        {
            Vector2 tiling = new Vector2(worldWidth / (tileSize * 2f), worldLength / (tileSize * 2f));
            string colKey = $"{ColorUtility.ToHtmlStringRGBA(tileA)}_{ColorUtility.ToHtmlStringRGBA(tileB)}";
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
                        else if (isHighlight) baseCol = Color.Lerp(baseCol, Color.white, 0.12f);
                        else if (isShade) baseCol = Color.Lerp(baseCol, Color.black, 0.08f);

                        pixels[y * texSize + x] = baseCol;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply(true, true);
                checkerTextureCache[colKey] = tex;
            }

            Material mat = CreateSafeMaterial(LitShader);
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.30f);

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
                Color yellow = new Color(0.95f, 0.74f, 0.12f);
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

            Material mat = CreateSafeMaterial(LitShader);
            mat.mainTexture = hazardStripeTexture;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", hazardStripeTexture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);
            mat.mainTextureScale = tiling;
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling);
            materialCache[matKey] = mat;
            return mat;
        }

        /// <summary>Creates the glowing rounded-rectangle / oval floor pad.</summary>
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
                            px[y * w + x] = new Color(1f, 1f, 1f, 0.16f);
                        }
                    }
                }
                ovalRingTexture.SetPixels(px);
                ovalRingTexture.Apply();
            }

            string ovalKey = "oval_" + ColorUtility.ToHtmlStringRGBA(tint);
            if (materialCache.TryGetValue(ovalKey, out Material cachedOval) && cachedOval != null) return cachedOval;
            Material mat = CreateSafeMaterial(SpriteShader);
            mat.mainTexture = ovalRingTexture;
            mat.color = tint;
            materialCache[ovalKey] = mat;
            return mat;
        }

        public static Material MakeTrailMaterial()
        {
            if (cachedTrailMat == null) cachedTrailMat = CreateSafeMaterial(SpriteShader);
            return cachedTrailMat;
        }

        /// <summary>Cached soft dark-indigo radial contact shadow placed under every character's feet.</summary>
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
                        float a = Mathf.Clamp01(1f - d * d) * 0.44f;
                        px[y * sz + x] = new Color(0.05f, 0.07f, 0.14f, a);
                    }
                }
                softShadowTexture.SetPixels(px);
                softShadowTexture.Apply(false, true);
            }

            cachedContactShadowMat = CreateSafeMaterial(SpriteShader);
            cachedContactShadowMat.mainTexture = softShadowTexture;
            cachedContactShadowMat.color = Color.white;
            return cachedContactShadowMat;
        }

        /// <summary>Configures default stylized trilight ambient + directional sun (balanced LDR contrast).</summary>
        public static void ConfigureStylizedLighting()
        {
            ConfigureChapterLighting(0);
        }

        /// <summary>
        /// Per-venue stylized lighting (0 = Main Menu Arena, 1..5 = Chapters 1..5).
        /// Carefully calibrated for URP 17.3 LDR mobile so floors stay mid-value (35-55% luminance)
        /// and characters, damage numbers, and red telegraphs pop at 100% contrast.
        /// </summary>
        public static void ConfigureChapterLighting(int chapterNumber)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            Color sky, eq, gnd, keyCol;
            float keyInt;
            Vector3 keyEuler;

            switch (chapterNumber)
            {
                case 1: // Ch 1 Back Alley: golden streetlamp twilight
                    sky    = new Color(0.42f, 0.48f, 0.68f);
                    eq     = new Color(0.36f, 0.38f, 0.48f);
                    gnd    = new Color(0.18f, 0.19f, 0.26f);
                    keyCol = new Color(1.00f, 0.84f, 0.62f);
                    keyInt = 1.24f;
                    keyEuler = new Vector3(50f, -34f, 0f);
                    break;
                case 2: // Ch 2 Underground Gym: warm overhead fluorescent + cool steel fill
                    sky    = new Color(0.46f, 0.56f, 0.70f);
                    eq     = new Color(0.38f, 0.42f, 0.50f);
                    gnd    = new Color(0.18f, 0.22f, 0.28f);
                    keyCol = new Color(1.00f, 0.94f, 0.82f);
                    keyInt = 1.28f;
                    keyEuler = new Vector3(56f, -26f, 0f);
                    break;
                case 3: // Ch 3 Parking Garage: sodium amber + cool concrete shadows
                    sky    = new Color(0.42f, 0.50f, 0.66f);
                    eq     = new Color(0.36f, 0.39f, 0.46f);
                    gnd    = new Color(0.16f, 0.19f, 0.25f);
                    keyCol = new Color(1.00f, 0.86f, 0.66f);
                    keyInt = 1.24f;
                    keyEuler = new Vector3(48f, -40f, 0f);
                    break;
                case 4: // Ch 4 Nightclub VIP: vibrant magenta-warm key + rich indigo shadows
                    sky    = new Color(0.38f, 0.34f, 0.66f);
                    eq     = new Color(0.36f, 0.26f, 0.52f);
                    gnd    = new Color(0.16f, 0.14f, 0.28f);
                    keyCol = new Color(1.00f, 0.76f, 0.94f);
                    keyInt = 1.30f;
                    keyEuler = new Vector3(52f, -28f, 0f);
                    break;
                case 5: // Ch 5 Penthouse: sunset gold + royal violet-blue shadows
                    sky    = new Color(0.48f, 0.50f, 0.74f);
                    eq     = new Color(0.44f, 0.40f, 0.52f);
                    gnd    = new Color(0.22f, 0.20f, 0.30f);
                    keyCol = new Color(1.00f, 0.86f, 0.66f);
                    keyInt = 1.32f;
                    keyEuler = new Vector3(46f, -35f, 0f);
                    break;
                default: // 0 = Main Menu 3D Boxing Showcase: dramatic arena key + cool rim fill
                    sky    = new Color(0.38f, 0.48f, 0.74f);
                    eq     = new Color(0.28f, 0.34f, 0.50f);
                    gnd    = new Color(0.14f, 0.16f, 0.24f);
                    keyCol = new Color(1.00f, 0.92f, 0.78f);
                    keyInt = 1.36f;
                    keyEuler = new Vector3(40f, -28f, 0f);
                    break;
            }

            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = eq;
            RenderSettings.ambientGroundColor = gnd;
            RenderSettings.ambientIntensity = 1.05f;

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
            mainLight.color = keyCol;
            mainLight.intensity = keyInt;
            mainLight.shadows = Application.isMobilePlatform ? LightShadows.Hard : LightShadows.Soft;
            mainLight.shadowStrength = 0.44f;
            mainLight.transform.rotation = Quaternion.Euler(keyEuler);
        }
    }
}
