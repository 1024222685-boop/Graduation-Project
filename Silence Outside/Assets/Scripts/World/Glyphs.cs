using UnityEngine;

namespace Silence
{
    /// <summary>用细长条拼出的字形（O 由四条边构成），用于石碑与祭坛。</summary>
    public static class Glyphs
    {
        static readonly Vector2[] W = { new Vector2(0f, 1f), new Vector2(0.22f, 0f), new Vector2(0.5f, 0.62f), new Vector2(0.78f, 0f), new Vector2(1f, 1f) };
        static readonly Vector2[] A = { new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 0f), new Vector2(0.16f, 0.34f), new Vector2(0.84f, 0.34f) };
        static readonly Vector2[] T = { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f) };
        static readonly Vector2[] I = { new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0.18f, 1f), new Vector2(0.82f, 1f), new Vector2(0.18f, 0f), new Vector2(0.82f, 0f) };
        static readonly Vector2[] H = { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f) };
        static readonly Vector2[] N = { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f) };
        static readonly Vector2[] Y = { new Vector2(0f, 1f), new Vector2(0.5f, 0.52f), new Vector2(1f, 1f), new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0f) };
        static readonly Vector2[] C = { new Vector2(1f, 1f), new Vector2(0.12f, 1f), new Vector2(0.12f, 1f), new Vector2(0.12f, 0f), new Vector2(0.12f, 0f), new Vector2(1f, 0f) };
        static readonly Vector2[] O = { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f) };
        static readonly Vector2[] E = { new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0.5f), new Vector2(0.8f, 0.5f) };

        public static Vector2[] Strokes(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'W': return W;
                case 'A': return A;
                case 'T': return T;
                case 'I': return I;
                case 'H': return H;
                case 'N': return N;
                case 'Y': return Y;
                case 'C': return C;
                case 'O': return O;
                case 'E': return E;
                default: return H;
            }
        }

        /// <summary>在 XY 平面上生成字形，厚度沿 Z。size 为字高。</summary>
        public static GameObject Make(Transform parent, char c, Vector3 localPos, float size, Material mat, float depth, float thick)
        {
            GameObject root = new GameObject("Glyph_" + c);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            Vector2[] s = Strokes(c);
            for (int i = 0; i + 1 < s.Length; i += 2)
            {
                Vector2 a = s[i], b = s[i + 1];
                Vector2 d = b - a;
                float len = d.magnitude;
                if (len < 0.001f) continue;
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                Vector3 mid = new Vector3((a.x + b.x) * 0.5f - 0.5f, (a.y + b.y) * 0.5f - 0.5f, 0f) * size;
                GameObject bar = Prim.Box(root.transform, mid, new Vector3(len * size + thick, thick, depth), mat, "Bar");
                bar.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            }
            return root;
        }
    }
}
