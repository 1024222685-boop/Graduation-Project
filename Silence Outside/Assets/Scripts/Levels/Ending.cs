using UnityEngine;

namespace Silence
{
    public class EndingSetup : MonoBehaviour
    {
        public Transform HubCenter;
        public Transform[] Nodes;
        public Vector3[] NodeBase;
        public Vector3 CamStart = new Vector3(5f, 2.2f, -28f);
        public Vector3 CamHigh = new Vector3(-2.5f, 23f, 106f);
    }

    /// <summary>
    /// 终章场景：一片黄沙中隐约露出楼房的废墟，远处是一座仍在运转的中心枢纽站，
    /// 站里几个像 AI 的大模型正在交换意见。
    /// </summary>
    public static class EndingBuilder
    {
        public static EndingSetup Build(GameDirector d)
        {
            GameObject root = new GameObject("Ending");
            EndingSetup s = root.AddComponent<EndingSetup>();
            Transform t = root.transform;

            // 沙原
            GameObject ground = Prim.Box(t, new Vector3(0f, -0.6f, 60f), new Vector3(1100f, 1.2f, 1100f), Pal.Sand, "Sand");
            ground.GetComponent<MeshRenderer>().sharedMaterial.mainTextureScale = new Vector2(130f, 130f);

            // 沙丘起伏（让开镜头上升的走廊）
            Random.State st = Random.state;
            Random.InitState(5150);
            for (int i = 0; i < 60; i++)
            {
                float x = Random.Range(-280f, 280f);
                float z = Random.Range(-140f, 320f);
                if (Mathf.Abs(x) < 46f && z > -50f && z < 170f) continue;
                GameObject dune = Prim.Sph(t, new Vector3(x, Random.Range(-8f, 0f), z), Random.Range(14f, 44f), Pal.Sand);
                Prim.NoCollider(dune);
                dune.transform.localScale = new Vector3(dune.transform.localScale.x * 1.7f, dune.transform.localScale.y * 0.26f, dune.transform.localScale.z * 1.7f);
            }

            // 半埋在沙里的楼群：只露出上半截，像“隐约露出一些楼房的废墟”
            for (int i = 0; i < 22; i++)
            {
                float x = Random.Range(-190f, 190f);
                float z = Random.Range(-60f, 175f);
                if (Mathf.Abs(x) < 30f) continue;           // 镜头走廊留空
                if (Mathf.Abs(x) < 60f && z > 120f) continue;
                float h = Random.Range(26f, 78f);
                float sink = h * Random.Range(0.42f, 0.64f);
                Vector3 pos = new Vector3(x, h * 0.5f - sink, z);
                float w = Random.Range(13f, 26f);
                float dep = Random.Range(12f, 24f);
                GameObject b = Prim.Box(t, pos, new Vector3(w, h, dep), Pal.Concrete, "Ruin");
                b.transform.localRotation = Quaternion.Euler(Random.Range(-5f, 5f), Random.Range(0f, 360f), Random.Range(-4f, 4f));
                Prim.NoCollider(b);

                // 立面上的窗洞（只贴在朝向镜头的那一面）
                int rows = Mathf.Clamp(Mathf.RoundToInt(h / 7f), 3, 9);
                for (int r = 0; r < rows; r++)
                {
                    if (Random.value < 0.35f) continue;
                    for (int c = 0; c < 4; c++)
                    {
                        if (Random.value < 0.4f) continue;
                        float wx = (c - 1.5f) * (w * 0.20f);
                        float wy = h * 0.5f - 4.5f - r * (h / rows) * 0.78f;
                        GameObject win = Prim.Box(b.transform, new Vector3(wx, wy, -dep * 0.5f - 0.08f),
                            new Vector3(w * 0.10f, h / rows * 0.30f, 0.25f), Pal.BlackMatte, "Win");
                        Prim.NoCollider(win);
                    }
                }
            }
            Random.state = st;

            // ---------------- 中心枢纽站 ----------------
            Vector3 hub = new Vector3(0f, 34f, 210f);
            s.HubCenter = Prim.Group(t, "HubCenter", hub).transform;

            // 基座与环形平台
            Prim.Box(t, new Vector3(0f, 3f, 210f), new Vector3(96f, 6f, 96f), Pal.Concrete, "HubBase");
            Prim.Cyl(t, new Vector3(0f, 6.6f, 210f), 30f, 1.2f, Pal.AIBody, "HubDisc");
            Prim.Glow(t, new Vector3(0f, 7.3f, 210f), new Vector2(46f, 46f), Quaternion.Euler(90f, 0f, 0f), Pal.GlowCyan);

            // 八根塔柱
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 30f, 26f, 210f + Mathf.Sin(a) * 30f);
                Prim.BoxRot(t, p, new Vector3(2.6f, 46f, 2.6f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), Pal.Concrete, "Pylon");
                Prim.Glow(t, p + Vector3.up * 22f, new Vector2(2.4f, 1.4f), Quaternion.identity, Pal.GlowCyan);
                Prim.Glow(t, p + new Vector3(-Mathf.Cos(a) * 1.4f, 0f, -Mathf.Sin(a) * 1.4f), new Vector2(1.2f, 34f), Quaternion.identity, Pal.GlowCyan);
            }

            // 中央塔：核心光柱 + 顶环
            Prim.Cyl(t, new Vector3(0f, 30f, 216f), 4.2f, 48f, Pal.AIBody, "Spire");
            Prim.Glow(t, new Vector3(0f, 34f, 214.4f), new Vector2(5.2f, 40f), Quaternion.identity, Pal.GlowCyan);
            Prim.Sph(t, new Vector3(0f, 56f, 216f), 2.6f, Pal.AIEye, "SpireCore");
            Env.Point(t, new Vector3(0f, 40f, 210f), new Color(0.55f, 0.85f, 1f), 120f, 1.35f);
            Env.Point(t, new Vector3(0f, 22f, 196f), new Color(0.72f, 0.86f, 1f), 40f, 0.85f);

            // 悬浮环
            GameObject ringRoot = new GameObject("HubRing");
            ringRoot.transform.SetParent(t, false);
            ringRoot.transform.localPosition = new Vector3(0f, 48f, 210f);
            ringRoot.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            for (int i = 0; i < 56; i++)
            {
                float a = i / 56f * Mathf.PI * 2f;
                Prim.BoxRot(ringRoot.transform, new Vector3(Mathf.Cos(a) * 33f, 0f, Mathf.Sin(a) * 33f),
                    new Vector3(3.2f, 0.7f, 0.7f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), Pal.AIBody, "RingSeg");
                if (i % 7 == 0)
                    Prim.Glow(ringRoot.transform, new Vector3(Mathf.Cos(a) * 33f, 0.5f, Mathf.Sin(a) * 33f),
                        new Vector2(2.6f, 1.0f), Quaternion.identity, Pal.GlowCyan);
            }
            RingSpinner sp = ringRoot.AddComponent<RingSpinner>();
            sp.Ring = ringRoot.transform;
            sp.Speed = 3.0f;
            RingBob bob = ringRoot.AddComponent<RingBob>();
            bob.Base = ringRoot.transform.localPosition;
            bob.Amp = 1.4f;
            bob.Speed = 0.35f;

            // AI 平台与三个模型
            Prim.Box(t, new Vector3(0f, 20f, 200f), new Vector3(28f, 1.2f, 18f), Pal.AIBody, "AIPlatform");
            Prim.Glow(t, new Vector3(0f, 20.65f, 200f), new Vector2(24f, 14f), Quaternion.Euler(90f, 0f, 0f), Pal.GlowCyan);
            Prim.Box(t, new Vector3(0f, 19.2f, 200f), new Vector3(30f, 1.0f, 20f), Pal.Concrete, "AIPlatformBase");

            Vector3[] bases = new Vector3[]
            {
                new Vector3(-7.2f, 20.7f, 198.6f),
                new Vector3(0f, 20.7f, 200.9f),
                new Vector3(7.2f, 20.7f, 198.6f)
            };
            s.Nodes = new Transform[3];
            s.NodeBase = new Vector3[3];
            Color[] tints = new Color[]
            {
                new Color(0.62f, 0.86f, 1f), new Color(0.78f, 0.92f, 1f), new Color(0.55f, 0.80f, 1f)
            };
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = bases[i];
                GameObject node = Figures.AINode(t, p, 1.25f, tints[i]);
                node.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 16f : (i == 2 ? -16f : 0f), 0f);
                s.Nodes[i] = node.transform;
                s.NodeBase[i] = p;
            }

            // 环境（比之前暗一档：黄昏余晖的感觉，沙面与枢纽站不再泛白）
            Env.Key(t, new Vector3(0.42f, -0.42f, -0.80f), new Color(0.96f, 0.74f, 0.50f), 0.62f, true);
            Env.Dust(t, new Vector3(0f, 14f, 90f), new Vector3(340f, 60f, 340f), 90, 0.06f, 0.30f, new Color(0.92f, 0.80f, 0.62f, 0.22f));
            Env.CloudBank(t, new Vector3(0f, 12f, 330f), 460f, 100f, 0.24f);

            // 玩家远置（过场中不可见）
            d.Player.KillY = -900f;
            s.CamStart = new Vector3(5f, 2.2f, -28f);
            s.CamHigh = new Vector3(-2.5f, 23f, 106f);
            return s;
        }
    }

    /// <summary>悬浮环的缓慢上下浮动。</summary>
    public class RingBob : MonoBehaviour
    {
        public Vector3 Base;
        public float Amp = 1.2f;
        public float Speed = 0.35f;

        void Update()
        {
            transform.localPosition = Base + Vector3.up * (Mathf.Sin(Time.time * Speed) * Amp);
        }
    }
}
