using UnityEngine;

namespace Silence
{
    /// <summary>环境构件：洞窟、天空、尘、光、遗迹。</summary>
    public static class Env
    {
        public static GameObject Ground(Transform p, float size, Material m, float y)
        {
            GameObject go = Prim.Box(p, new Vector3(0f, y - 0.5f, 0f), new Vector3(size, 1f, size), m, "Ground");
            return go;
        }

        /// <summary>环形洞壁 + 顶。</summary>
        public static void CaveShell(Transform p, float radius, float height, int seg, Material m)
        {
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * radius;
                float z = Mathf.Sin(a) * radius;
                GameObject wall = Prim.BoxRot(p, new Vector3(x, height * 0.5f, z),
                    new Vector3(radius * 2f * Mathf.PI / seg * 1.35f, height * Random.Range(0.8f, 1.35f), 6f),
                    Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f), m, "CaveWall");
                wall.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, Random.Range(-3f, 3f));
            }
            Prim.Box(p, new Vector3(0f, height, 0f), new Vector3(radius * 2.2f, 2f, radius * 2.2f), m, "CaveRoof");

            // 钟乳石
            Random.State st = Random.state;
            Random.InitState(77);
            for (int i = 0; i < 40; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = Random.Range(6f, radius * 0.92f);
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float len = Random.Range(3f, 16f);
                GameObject g = Prim.Cyl(p, new Vector3(x, height - len * 0.5f, z), Random.Range(0.5f, 2.4f), len, m);
                Prim.NoCollider(g);
            }
            Random.state = st;
        }

        public static GameObject SkyDome(Transform p, Color top, Color bottom)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SkyDome";
            Prim.NoCollider(go);
            go.transform.SetParent(p, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0f);
            go.transform.localScale = Vector3.one * 1400f;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Pal.SkyMat(top, bottom, null);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            FollowCam fc = go.AddComponent<FollowCam>();
            fc.Offset = Vector3.zero;
            return go;
        }

        public static Light Key(Transform p, Vector3 dir, Color c, float intensity, bool shadow)
        {
            GameObject go = new GameObject("KeyLight");
            go.transform.SetParent(p, false);
            go.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = c;
            l.intensity = intensity;
            l.shadows = shadow ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.85f;
            l.shadowBias = 0.04f;
            l.shadowNormalBias = 0.4f;
            return l;
        }

        public static Light Point(Transform p, Vector3 pos, Color c, float range, float intensity)
        {
            GameObject go = new GameObject("PointLight");
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        public static void Dust(Transform p, Vector3 center, Vector3 box, int rate, float sizeMin, float sizeMax, Color c)
        {
            GameObject go = new GameObject("Dust");
            go.transform.SetParent(p, false);
            go.transform.localPosition = center;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.maxParticles = 900;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 26f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = c;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;
            main.prewarm = true;
            main.gravityModifier = 0.004f;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = Pal.Dust;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            pr.sortMode = ParticleSystemSortMode.Distance;
            ps.Play();
        }

        public static void Embers(Transform p, Vector3 center, Vector3 box, int rate, Color c)
        {
            GameObject go = new GameObject("Embers");
            go.transform.SetParent(p, false);
            go.transform.localPosition = center;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.maxParticles = 300;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.14f);
            main.startColor = c;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.004f;

            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.5f;
            noise.frequency = 0.4f;

            ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = Pal.Dust;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            ps.Play();
        }

        public static void Ruins(Transform p, float radius, int count, Material m, float y)
        {
            Random.State st = Random.state;
            Random.InitState(404);
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = Random.Range(radius * 0.4f, radius);
                Vector3 pos = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                float h = Random.Range(6f, 26f);
                GameObject pil = Prim.Pillar(p, pos, h, Random.Range(0.8f, 2.2f), m);
                pil.transform.rotation = Quaternion.Euler(Random.Range(-4f, 4f), Random.Range(0f, 360f), Random.Range(-4f, 4f));
            }
            Random.state = st;
        }

        /// <summary>巨大石锁链：从 anchor 拉到 target。</summary>
        public static void Chain(Transform p, Vector3 a, Vector3 b, float radius, int links)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            Quaternion rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            for (int i = 0; i < links; i++)
            {
                float t = (i + 0.5f) / links;
                Vector3 pos = a + d * t;
                GameObject link = Prim.BoxRot(p, pos, new Vector3(radius * 2.4f, radius * 1.5f, radius * 0.8f), rot, Pal.BronzeDark, "ChainLink");
                link.transform.localRotation = rot * Quaternion.Euler(0f, 0f, (i % 2 == 0) ? 0f : 90f);
                Prim.NoCollider(link);
            }
            Prim.Cyl(p, a, radius * 3f, 1.2f, Pal.Bronze);
        }

        public static void CloudBank(Transform p, Vector3 pos, float w, float h, float alpha)
        {
            Material m = new Material(Pal.Cloud);
            m.SetColor("_Color", new Color(0.80f, 0.84f, 0.90f, alpha));
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                Vector3 pp = pos + new Vector3((t - 0.5f) * w, Mathf.Sin(t * Mathf.PI) * h * 0.35f - h * 0.5f, Random.Range(-8f, 8f));
                GameObject q = Prim.Glow(p, pp, new Vector2(w * 0.42f, h), Quaternion.Euler(0f, 0f, 0f), m);
                q.transform.localScale = new Vector3(w * 0.42f, h, 1f);
            }
        }
    }

    /// <summary>跟随相机的天穹。</summary>
    public class FollowCam : MonoBehaviour
    {
        public Vector3 Offset = Vector3.zero;

        void LateUpdate()
        {
            if (PlayerCamera.I != null && PlayerCamera.I.Cam != null)
                transform.position = PlayerCamera.I.Cam.transform.position + Offset;
        }
    }
}
