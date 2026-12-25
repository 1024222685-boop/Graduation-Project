using UnityEngine;

namespace Silence
{
    /// <summary>几何/材质构造小工具。位置参数均为父物体的局部坐标。</summary>
    public static class Prim
    {
        static Mesh _quad;

        public static Mesh QuadMesh
        {
            get
            {
                if (_quad != null) return _quad;
                Mesh m = new Mesh();
                m.name = "Quad";
                m.vertices = new Vector3[]
                {
                    new Vector3(-0.5f,-0.5f,0f),
                    new Vector3( 0.5f,-0.5f,0f),
                    new Vector3( 0.5f, 0.5f,0f),
                    new Vector3(-0.5f, 0.5f,0f)
                };
                m.uv = new Vector2[]
                {
                    new Vector2(0f,0f), new Vector2(1f,0f), new Vector2(1f,1f), new Vector2(0f,1f)
                };
                m.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
                m.normals = new Vector3[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                m.RecalculateBounds();
                _quad = m;
                return _quad;
            }
        }

        public static GameObject Group(Transform parent, string name, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material mat, string name)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = string.IsNullOrEmpty(name) ? "Box" : name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            return Box(parent, pos, size, mat, null);
        }

        public static GameObject BoxRot(Transform parent, Vector3 pos, Vector3 size, Quaternion rot, Material mat, string name)
        {
            GameObject go = Box(parent, pos, size, mat, name);
            go.transform.localRotation = rot;
            return go;
        }

        public static GameObject BoxRot(Transform parent, Vector3 pos, Vector3 size, Quaternion rot, Material mat)
        {
            return BoxRot(parent, pos, size, rot, mat, null);
        }

        /// <summary>圆柱（装饰用，无碰撞）。高度沿 Y。</summary>
        public static GameObject Cyl(Transform parent, Vector3 pos, float radius, float height, Material mat, string name)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = string.IsNullOrEmpty(name) ? "Cyl" : name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            NoCollider(go);
            return go;
        }

        public static GameObject Cyl(Transform parent, Vector3 pos, float radius, float height, Material mat)
        {
            return Cyl(parent, pos, radius, height, mat, null);
        }

        /// <summary>球体（装饰用，默认无碰撞；需要实体时自行加 Collider）。</summary>
        public static GameObject Sph(Transform parent, Vector3 pos, float radius, Material mat, string name)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = string.IsNullOrEmpty(name) ? "Sph" : name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * (radius * 2f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            NoCollider(go);
            return go;
        }

        /// <summary>剥掉整棵子树上的碰撞体：人物模型绝不能参与物理，否则会顶死 CharacterController。</summary>
        public static void StripColliders(GameObject root)
        {
            if (root == null) return;
            Collider[] cs = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cs.Length; i++)
            {
                if (cs[i] != null) cs[i].enabled = false;
                Object.Destroy(cs[i]);
            }
        }

        public static GameObject Sph(Transform parent, Vector3 pos, float radius, Material mat)
        {
            return Sph(parent, pos, radius, mat, null);
        }

        /// <summary>发光片（加色混合，无碰撞）。</summary>
        public static GameObject Glow(Transform parent, Vector3 pos, Vector2 size, Quaternion rot, Material mat)
        {
            GameObject go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = QuadMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        public static GameObject Glow(Transform parent, Vector3 pos, Vector2 size, Quaternion rot, Material mat, float roll)
        {
            GameObject go = Glow(parent, pos, size, rot, mat);
            go.transform.localRotation = rot * Quaternion.Euler(0f, 0f, roll);
            return go;
        }

        /// <summary>由 a 到 b 的斜板（可行走）。</summary>
        public static GameObject Ramp(Transform parent, Vector3 a, Vector3 b, float width, float thickness, Material mat)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) len = 0.01f;
            GameObject go = Box(parent, (a + b) * 0.5f, new Vector3(width, thickness, len), mat, "Ramp");
            go.transform.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            return go;
        }

        /// <summary>水平台阶序列：从 start 沿 dir 方向逐级上升。</summary>
        public static GameObject Steps(Transform parent, Vector3 start, Vector3 dir, int count, float rise, float run, float width, Material mat)
        {
            GameObject g = new GameObject("Steps");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = Vector3.zero;
            Vector3 d = dir.normalized;
            for (int i = 0; i < count; i++)
            {
                float y = start.y + rise * (i + 1);
                Vector3 p = start + d * (run * (i + 1)) + Vector3.up * (rise * (i + 1));
                p.y = y;
                GameObject s = Box(g.transform, Vector3.zero, new Vector3(width, rise * 1.6f, run * 1.35f), mat, "Step" + i);
                s.transform.position = parent != null ? parent.TransformPoint(p) : p;
                s.transform.localRotation = Quaternion.LookRotation(d, Vector3.up);
            }
            return g;
        }

        public static GameObject Pillar(Transform parent, Vector3 basePos, float height, float radius, Material mat)
        {
            GameObject g = new GameObject("Pillar");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = basePos;
            Box(g.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(radius * 2.3f, height, radius * 2.3f), mat, "Shaft");
            Box(g.transform, new Vector3(0f, 0.35f, 0f), new Vector3(radius * 3.1f, 0.7f, radius * 3.1f), mat, "Base");
            Box(g.transform, new Vector3(0f, height - 0.3f, 0f), new Vector3(radius * 3.0f, 0.6f, radius * 3.0f), mat, "Cap");
            return g;
        }

        public static void NoCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                c.enabled = false;
                Object.Destroy(c);
            }
        }

        public static void NoShadows(GameObject go)
        {
            MeshRenderer[] rs = go.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                rs[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rs[i].receiveShadows = false;
            }
        }

        public static void SetLayer(GameObject go, int layer)
        {
            Transform[] ts = go.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < ts.Length; i++) ts[i].gameObject.layer = layer;
        }

        public static void RandomizeRock(GameObject go, int seed, float jitter)
        {
            Random.State st = Random.state;
            Random.InitState(seed);
            go.transform.localRotation = Random.rotationUniform;
            Vector3 s = go.transform.localScale;
            go.transform.localScale = new Vector3(s.x * Random.Range(1f - jitter, 1f + jitter),
                                                  s.y * Random.Range(1f - jitter, 1f + jitter),
                                                  s.z * Random.Range(1f - jitter, 1f + jitter));
            Random.state = st;
        }

        /// <summary>贴图平铺设置。</summary>
        public static Material Tiled(Material m, float scale)
        {
            m.mainTextureScale = new Vector2(scale, scale);
            return m;
        }
    }
}
