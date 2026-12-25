using UnityEngine;

namespace Silence
{
    /// <summary>程序化贴图：石材、符文、暗角、噪点、云、天空渐变。</summary>
    public static class ProcTex
    {
        static int Seed(int s) { return (s * 1103515245 + 12345) & 0x7fffffff; }

        static float Hash(float x, float y, int seed)
        {
            float v = Mathf.Sin(x * 127.1f + y * 311.7f + seed * 74.7f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        static float ValueNoise(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi, seed);
            float b = Hash(xi + 1, yi, seed);
            float c = Hash(xi, yi + 1, seed);
            float d = Hash(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        public static float FBM(float x, float y, int seed, int oct)
        {
            float sum = 0f, amp = 0.5f, f = 1f;
            for (int i = 0; i < oct; i++)
            {
                sum += ValueNoise(x * f, y * f, seed + i * 17) * amp;
                f *= 2.03f; amp *= 0.5f;
            }
            return sum;
        }

        /// <summary>石材：分层噪声 + 裂纹 + 苔痕。</summary>
        public static Texture2D Stone(int size, Color light, Color dark, Color moss, int seed, float crackAmount)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            Color[] px = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float n = FBM(u * 6f, v * 6f, seed, 5);
                    float fine = FBM(u * 34f, v * 34f, seed + 91, 3);
                    float strata = Mathf.Abs(Mathf.Sin((v + n * 0.35f) * 22f));
                    strata = Mathf.Pow(strata, 3f);

                    Color c = Color.Lerp(dark, light, Mathf.Clamp01(n * 1.25f - 0.12f + fine * 0.22f));
                    c = Color.Lerp(c, dark * 0.55f, strata * crackAmount);

                    // 裂纹：脊状噪声
                    float cr = Mathf.Abs(FBM(u * 9f, v * 9f, seed + 331, 4) - 0.5f) * 2f;
                    if (cr < 0.045f) c = Color.Lerp(c, dark * 0.35f, 1f - cr / 0.045f);

                    // 苔/菌斑
                    float m = Mathf.SmoothStep(0.62f, 0.82f, FBM(u * 4.5f + 3f, v * 4.5f, seed + 77, 4));
                    c = Color.Lerp(c, moss, m * 0.65f);

                    // 微颗粒
                    float g = (Hash(x * 0.7f, y * 0.7f, seed) - 0.5f) * 0.06f;
                    c.r += g; c.g += g; c.b += g;
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>由高度场生成法线贴图（与 Stone 使用同一噪声场）。</summary>
        public static Texture2D NormalFromFBM(int size, int seed, float strength)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            Color[] px = new Color[size * size];
            float step = 1f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float hL = FBM((u - step) * 34f, v * 34f, seed + 91, 3);
                    float hR = FBM((u + step) * 34f, v * 34f, seed + 91, 3);
                    float hD = FBM(u * 34f, (v - step) * 34f, seed + 91, 3);
                    float hU = FBM(u * 34f, (v + step) * 34f, seed + 91, 3);
                    Vector3 n = new Vector3((hL - hR) * strength, (hD - hU) * strength, 1f).normalized;
                    px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>符文墙贴：透明底上的一排排刻痕。</summary>
        public static Texture2D RuneWall(int size, int seed)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[size * size];
            Color32 clear = new Color32(255, 255, 255, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            int cell = size / 4;
            for (int gy = 0; gy < 4; gy++)
            {
                for (int gx = 0; gx < 4; gx++)
                {
                    int s = seed + gx * 31 + gy * 197;
                    int cx = gx * cell + cell / 2;
                    int cy = gy * cell + cell / 2;
                    int strokes = 2 + (s % 3);
                    for (int k = 0; k < strokes; k++)
                    {
                        int rr = Seed(s + k);
                        float a = (rr % 100) / 100f * Mathf.PI;
                        int len = cell / 3 + (rr >> 5) % (cell / 4);
                        int x0 = cx - Mathf.RoundToInt(Mathf.Cos(a) * len * 0.5f);
                        int y0 = cy - Mathf.RoundToInt(Mathf.Sin(a) * len * 0.5f);
                        int x1 = cx + Mathf.RoundToInt(Mathf.Cos(a) * len * 0.5f);
                        int y1 = cy + Mathf.RoundToInt(Mathf.Sin(a) * len * 0.5f);
                        int dot = 2 + (rr >> 11) % 3;
                        if ((rr >> 9) % 2 == 0) { x1 = x0 + (rr >> 7) % 9 - 4; }
                        DrawLine(px, size, x0, y0, x1, y1, dot, 255);
                        if ((rr >> 13) % 3 == 0)
                            DrawDot(px, size, x1, y1, dot + 1, 255);
                    }
                }
            }
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        static void DrawLine(Color32[] px, int size, int x0, int y0, int x1, int y1, int thick, byte a)
        {
            int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            int guard = 0;
            while (guard++ < 4096)
            {
                for (int oy = -thick; oy <= thick; oy++)
                    for (int ox = -thick; ox <= thick; ox++)
                    {
                        if (ox * ox + oy * oy > thick * thick) continue;
                        int X = x0 + ox, Y = y0 + oy;
                        if (X < 0 || Y < 0 || X >= size || Y >= size) continue;
                        px[Y * size + X] = new Color32(255, 255, 255, a);
                    }
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        static void DrawDot(Color32[] px, int size, int cx, int cy, int r, byte a)
        {
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y > r * r) continue;
                    int X = cx + x, Y = cy + y;
                    if (X < 0 || Y < 0 || X >= size || Y >= size) continue;
                    px[Y * size + X] = new Color32(255, 255, 255, a);
                }
        }

        /// <summary>径向柔化圆：粒子、光晕、暗角共用。</summary>
        public static Texture2D SoftCircle(int size, float power)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    a = Mathf.Pow(a, power);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>屏幕暗角（含轻微颗粒），用于 UI 覆盖层。</summary>
        public static Texture2D Vignette(int size, float inner, float outer)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x / (float)size - 0.5f) * 2f;
                    float v = (y / (float)size - 0.5f) * 2f;
                    float d = Mathf.Sqrt(u * u * 1.0f + v * v * 1.35f);
                    float a = Mathf.SmoothStep(inner, outer, d);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        public static Texture2D Grain(int size, int seed)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Point;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float v = Hash(x, y, seed);
                    px[y * size + x] = new Color(v, v, v, v * 0.5f);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        public static Texture2D VerticalGradient(int h, Color top, Color bottom)
        {
            Texture2D t = new Texture2D(4, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[4 * h];
            for (int y = 0; y < h; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (float)(h - 1));
                for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>云团：柔边噪声斑块。</summary>
        public static Texture2D Cloud(int size, int seed)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float fall = Mathf.Clamp01(1f - d);
                    float n = FBM(u * 5f, v * 5f, seed, 5);
                    float a = Mathf.Clamp01(fall * 1.5f * (n * 1.6f - 0.25f));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>沙地：蜿蜒纹理。</summary>
        public static Texture2D Sand(int size, int seed)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float n = FBM(u * 3f, v * 3f, seed, 4);
                    float ripple = Mathf.Sin((v * 40f + n * 6f)) * 0.5f + 0.5f;
                    float fine = FBM(u * 60f, v * 60f, seed + 13, 2);
                    float k = 0.72f + n * 0.24f + ripple * 0.08f + fine * 0.08f;
                    px[y * size + x] = new Color(k, k * 0.94f, k * 0.80f, 1f);
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }
    }
}
