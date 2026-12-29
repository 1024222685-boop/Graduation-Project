using UnityEngine;

namespace Silence
{
    /// <summary>材质库：全部在运行时程序化生成。</summary>
    public static class Pal
    {
        public static bool Ready;

        public static Material StoneWall;
        public static Material StoneFloor;
        public static Material StoneGiant;
        public static Material StoneGiantDark;
        public static Material StoneLight;
        public static Material PathStone;
        public static Material PathStoneDark;
        public static Material Swamp;
        public static Material SwampBed;
        public static Material Rock;
        public static Material Bronze;
        public static Material BronzeDark;
        public static Material GlyphStone;
        public static Material GlyphLit;
        public static Material RuneWall;
        public static Material RuneGlow;
        public static Material RuneField;
        public static Material Sand;
        public static Material Concrete;
        public static Material AIBody;
        public static Material AIEye;
        public static Material Cloud;
        public static Material Dust;
        public static Material GlowCyan;
        public static Material GlowWarm;
        public static Material GlowWhite;
        public static Material GlowRed;
        public static Material BlackMatte;
        public static Material Wood;
        public static Material Plaster;
        public static Material Glass;
        public static Material CarPaint;
        public static Material CarGlass;
        public static Material CarTrim;
        public static Material CarLightF;
        public static Material CarLightR;
        public static Material FabricDress;
        public static Material SkinDark;
        public static Material SkyCave;
        public static Material SkyDay;

        static Shader _std;
        static Renderer[] _runeRenderers;

        static Shader StdShader
        {
            get
            {
                if (_std == null)
                {
                    _std = Shader.Find("Standard");
                    if (_std == null) _std = Shader.Find("Legacy Shaders/Diffuse");
                    if (_std == null) _std = Shader.Find("Unlit/Texture");
                }
                return _std;
            }
        }

        public static Material Lit(Color c, float smooth, float metal)
        {
            Material m = new Material(StdShader);
            m.color = c;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            return m;
        }

        public static Material Textured(Texture2D tex, Color tint, float smooth, float metal, Texture2D normal, float tile)
        {
            Material m = Lit(tint, smooth, metal);
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(tile, tile);
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", 1.1f);
                m.EnableKeyword("_NORMALMAP");
            }
            return m;
        }

        /// <summary>半透明 Standard 材质（水面等）：Fade 模式，颜色 alpha 控制透明度。</summary>
        public static Material TransparentLit(Color c, float alpha, float smooth, float metal)
        {
            Material m = Lit(c, smooth, metal);
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 3f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            m.SetColor("_Color", new Color(c.r, c.g, c.b, alpha));
            return m;
        }

        public static Material Emissive(Color c, float intensity, float smooth)
        {
            Material m = Lit(c, smooth, 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        public static Material GlowMat(Color tint, float intensity, bool additive)
        {
            Shader s = Shader.Find("Silence/Glow");
            if (s == null) s = Shader.Find("Sprites/Default");
            Material m = new Material(s);
            m.SetColor("_Color", new Color(tint.r, tint.g, tint.b, tint.a));
            if (m.HasProperty("_Intensity")) m.SetFloat("_Intensity", intensity);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", 5f);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", additive ? 1f : 10f);
            if (m.HasProperty("_FogAmount")) m.SetFloat("_FogAmount", additive ? 0.35f : 0.6f);
            m.renderQueue = 3000;
            return m;
        }

        public static Material SkyMat(Color top, Color bottom, Texture2D tex)
        {
            Shader s = Shader.Find("Silence/Sky");
            if (s == null) s = Shader.Find("Unlit/Color");
            Material m = new Material(s);
            if (m.HasProperty("_Top")) m.SetColor("_Top", top);
            if (m.HasProperty("_Bottom")) m.SetColor("_Bottom", bottom);
            if (tex != null && m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_SkyBlend")) m.SetFloat("_SkyBlend", 0f);
            m.SetColor("_Color", Color.white);
            m.renderQueue = 900;
            return m;
        }

        public static void Init()
        {
            if (Ready) return;
            Ready = true;

            Texture2D giantA = ProcTex.Stone(512, new Color(0.42f, 0.42f, 0.38f), new Color(0.14f, 0.145f, 0.14f), new Color(0.20f, 0.26f, 0.17f), 7, 0.55f);
            Texture2D giantN = ProcTex.NormalFromFBM(256, 7, 3.2f);
            Texture2D caveA = ProcTex.Stone(512, new Color(0.30f, 0.29f, 0.27f), new Color(0.08f, 0.08f, 0.085f), new Color(0.14f, 0.18f, 0.13f), 23, 0.8f);
            Texture2D caveN = ProcTex.NormalFromFBM(256, 23, 4.0f);
            Texture2D floorA = ProcTex.Stone(512, new Color(0.26f, 0.25f, 0.23f), new Color(0.06f, 0.06f, 0.065f), new Color(0.11f, 0.14f, 0.11f), 41, 0.7f);
            Texture2D runeA = ProcTex.RuneWall(512, 5);
            Texture2D sandA = ProcTex.Sand(512, 88);
            Texture2D swampA = ProcTex.Swamp(512, 117);

            StoneGiant = Textured(giantA, Color.white, 0.12f, 0f, giantN, 3f);
            StoneGiantDark = Textured(giantA, new Color(0.62f, 0.63f, 0.60f), 0.08f, 0f, giantN, 5f);
            StoneWall = Textured(caveA, Color.white, 0.10f, 0f, caveN, 6f);
            StoneFloor = Textured(floorA, Color.white, 0.14f, 0f, caveN, 10f);
            StoneLight = Textured(giantA, new Color(1.25f, 1.2f, 1.1f), 0.18f, 0f, giantN, 4f);
            Rock = Textured(caveA, new Color(0.75f, 0.74f, 0.72f), 0.06f, 0f, caveN, 2f);
            Sand = Textured(sandA, Color.white, 0.05f, 0f, null, 24f);
            // 可行走石板：偏暖的浅色石，和沼泽 / 海水 / 虚空都能一眼分开
            PathStone = Textured(giantA, new Color(1.50f, 1.32f, 1.02f), 0.20f, 0f, giantN, 3.2f);
            PathStoneDark = Textured(giantA, new Color(0.72f, 0.64f, 0.52f), 0.12f, 0f, giantN, 4.4f);
            // 沼泽：自然界的暗橄榄绿 / 褐泥 / 浮萍色
            Swamp = Textured(swampA, Color.white, 0.72f, 0f, null, 4f);
            SwampBed = Lit(new Color(0.055f, 0.060f, 0.036f), 0.30f, 0f);

            Bronze = Lit(new Color(0.42f, 0.34f, 0.22f), 0.62f, 0.85f);
            BronzeDark = Lit(new Color(0.23f, 0.19f, 0.13f), 0.42f, 0.7f);

            Concrete = Lit(new Color(0.34f, 0.35f, 0.36f), 0.18f, 0.05f);
            AIBody = Lit(new Color(0.86f, 0.87f, 0.88f), 0.88f, 0.35f);
            AIEye = Emissive(new Color(0.55f, 0.85f, 1f), 3.2f, 0.9f);
            BlackMatte = Lit(new Color(0.035f, 0.035f, 0.04f), 0.2f, 0f);

            GlyphStone = Lit(new Color(0.55f, 0.54f, 0.50f), 0.3f, 0f);
            GlyphLit = Emissive(new Color(0.62f, 0.95f, 1f), 2.4f, 0.6f);

            RuneWall = Textured(runeA, new Color(0.6f, 0.9f, 1f), 0.4f, 0f, null, 1f);
            RuneWall.EnableKeyword("_EMISSION");
            RuneWall.SetColor("_EmissionColor", new Color(0.28f, 0.55f, 0.75f) * 1.1f);
            RuneWall.SetFloat("_Mode", 2f);
            RuneWall.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            RuneWall.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            RuneWall.SetInt("_ZWrite", 0);
            RuneWall.DisableKeyword("_ALPHATEST_ON");
            RuneWall.EnableKeyword("_ALPHABLEND_ON");
            RuneWall.renderQueue = 3000;

            RuneGlow = GlowMat(new Color(0.55f, 0.92f, 1f), 1.6f, true);
            RuneField = GlowMat(new Color(0.50f, 0.90f, 1f, 0.35f), 1.2f, true);
            RuneField.mainTexture = runeA;
            RuneField.mainTextureScale = new Vector2(2f, 1f);
            GlowCyan = GlowMat(new Color(0.45f, 0.85f, 1f), 1f, true);
            GlowWarm = GlowMat(new Color(1f, 0.72f, 0.42f), 1f, true);
            GlowWhite = GlowMat(new Color(1f, 1f, 1f), 1f, true);
            GlowRed = GlowMat(new Color(1f, 0.35f, 0.28f), 1f, true);

            Dust = GlowMat(new Color(0.85f, 0.9f, 1f, 0.30f), 1f, true);
            Dust.mainTexture = ProcTex.SoftCircle(64, 2.6f);
            Cloud = GlowMat(new Color(0.72f, 0.78f, 0.86f, 0.55f), 1f, false);
            Cloud.mainTexture = ProcTex.Cloud(256, 61);
            Cloud.SetFloat("_FogAmount", 0.8f);

            Wood = Lit(new Color(0.20f, 0.13f, 0.09f), 0.28f, 0f);
            Plaster = Lit(new Color(0.52f, 0.48f, 0.42f), 0.12f, 0f);
            Glass = Lit(new Color(0.30f, 0.38f, 0.42f, 1f), 0.95f, 0.25f);
            FabricDress = Lit(new Color(0.36f, 0.30f, 0.32f), 0.15f, 0f);
            SkinDark = Lit(new Color(0.30f, 0.24f, 0.21f), 0.22f, 0f);

            CarPaint = Lit(new Color(0.055f, 0.075f, 0.10f), 0.86f, 0.9f);
            CarGlass = Lit(new Color(0.05f, 0.07f, 0.09f), 0.95f, 0.3f);
            CarTrim = Lit(new Color(0.36f, 0.36f, 0.38f), 0.8f, 0.9f);
            CarLightF = Emissive(new Color(0.85f, 0.93f, 1f), 3.4f, 0.9f);
            CarLightR = Emissive(new Color(1f, 0.22f, 0.16f), 2.6f, 0.9f);

            SkyCave = SkyMat(new Color(0.02f, 0.022f, 0.026f), new Color(0.0f, 0.0f, 0.0f), null);
            SkyDay = SkyMat(new Color(0.36f, 0.47f, 0.58f), new Color(0.72f, 0.66f, 0.55f), null);

            _runeRenderers = null;
            Ready = true;
        }

        /// <summary>由感知值驱动的符文亮度与色温。</summary>
        public static void SetRuneLevel(float k, Color hot)
        {
            float t = Mathf.Clamp01(k);
            Color c = Color.Lerp(new Color(0.45f, 0.82f, 1f), hot, Mathf.Clamp01((t - 0.55f) * 2.2f));
            if (RuneField != null)
            {
                RuneField.SetColor("_Color", new Color(c.r, c.g, c.b, 0.10f + 0.90f * t));
                RuneField.SetFloat("_Intensity", 0.65f + 2.8f * t);
            }
            if (RuneWall != null)
                RuneWall.SetColor("_EmissionColor", c * (0.22f + 1.7f * t));
            if (GlyphLit != null)
                GlyphLit.SetColor("_EmissionColor", new Color(0.62f, 0.95f, 1f) * (0.75f + 1.5f * t));
            if (RuneGlow != null)
                RuneGlow.SetFloat("_Intensity", 0.8f + 1.8f * t);
        }
    }
}
