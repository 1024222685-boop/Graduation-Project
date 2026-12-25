using UnityEngine;

namespace Silence
{
    public class ColossusRig
    {
        public Transform Root;
        public Vector3[] P;
        public float[] Half;
        public Vector3 Spawn;
        public float SpawnYaw;
        public Vector3 AltarSpot;
        public float AltarYaw;
        public Vector3 ChestCenter;
        public Vector3 HeadTop;
        public float Scale;
    }

    /// <summary>
    /// 巨人：既是景观也是关卡。
    /// 可行走路线完全在巨人体内：从掌心石门被送进胸腔下层的落脚石（P1），
    /// 然后沿着贴着胸腔内壁盘旋向上的石阶一路走到胸腔顶部（P22 额顶祭坛）。
    /// 躯体是"空心壳体"：外壳有完整的内壁、地板、顶板，壳体内部是空的，
    /// 所以玩家是真正在巨人体内走、看得见自己，不会陷进石头里。
    /// </summary>
    public static class Colossus
    {
        // 节点坐标（缩放前）：绕胸腔中轴 (0, y, 1.5)、半径 9.2 的螺旋，每 30° 一级台阶，每段抬升 0.96m。
        public static readonly Vector3[] Waypoints = new Vector3[]
        {
            new Vector3(44f, 0.2f, 30f),      // 0 掌心（洞口外的起点）
            new Vector3(-9.20f, 57.80f, 1.50f),  // 1  ·第一节（体内入口）
            new Vector3(-7.97f, 58.76f, -3.10f), // 2
            new Vector3(-4.60f, 59.72f, -6.47f), // 3
            new Vector3(0.00f, 60.68f, -7.70f),  // 4
            new Vector3(4.60f, 61.64f, -6.47f),  // 5  ·第二节
            new Vector3(7.97f, 62.60f, -3.10f),  // 6
            new Vector3(9.20f, 63.56f, 1.50f),   // 7
            new Vector3(7.97f, 64.52f, 6.10f),   // 8
            new Vector3(4.60f, 65.48f, 9.47f),   // 9
            new Vector3(0.00f, 66.44f, 10.70f),  // 10 ·第三节
            new Vector3(-4.60f, 67.40f, 9.47f),  // 11
            new Vector3(-7.97f, 68.36f, 6.10f),  // 12
            new Vector3(-9.20f, 69.32f, 1.50f),  // 13
            new Vector3(-7.97f, 70.28f, -3.10f), // 14
            new Vector3(-4.60f, 71.24f, -6.47f), // 15 ·第四节
            new Vector3(0.00f, 72.20f, -7.70f),  // 16
            new Vector3(4.60f, 73.16f, -6.47f),  // 17
            new Vector3(7.97f, 74.12f, -3.10f),  // 18 ·第五节
            new Vector3(9.20f, 75.08f, 1.50f),   // 19
            new Vector3(7.97f, 76.04f, 6.10f),   // 20
            new Vector3(4.60f, 77.00f, 9.47f),   // 21 ·第六节
            new Vector3(0.00f, 77.96f, 10.30f)   // 22 额顶祭坛
        };

        // 胸腔内净空（缩放前）：x∈[-17.8,17.8]，z∈[-11.8,13.8]，y∈[57,80.4]
        public const float InnerHalfX = 17.8f;
        public const float InnerFrontZ = -11.8f;
        public const float InnerBackZ = 13.8f;
        public const float FloorTop = 57f;
        public const float CeilBottom = 80.4f;

        public static ColossusRig Build(Transform parent, float s, bool sky, int[] skipSpans = null)
        {
            ColossusRig rig = new ColossusRig();
            rig.Scale = s;
            GameObject root = new GameObject("Colossus");
            root.transform.SetParent(parent, false);
            rig.Root = root.transform;

            int n = Waypoints.Length;
            rig.P = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 w = Waypoints[i];
                rig.P[i] = new Vector3(w.x * s, w.y * s, w.z * s);
            }

            BuildBody(root.transform, s, sky);
            BuildWalkway(root.transform, rig, s, sky);
            BuildInteriorBlockers(root.transform, s);   // 壳体内壁的碰撞（给相机避障用，玩家不会撞到）

            rig.AltarSpot = rig.P[22] + new Vector3(0f, 0f, 0.15f * s);
            rig.AltarYaw = 0f;
            rig.ChestCenter = rig.P[13];
            rig.HeadTop = rig.P[22] + Vector3.up * 1.2f * s;
            rig.Spawn = rig.P[0] + Vector3.up * 0.4f;
            Vector3 sdir = new Vector3(36f - 44f, 0f, 18f - 30f);   // 掌心 → 手腕
            rig.SpawnYaw = Mathf.Atan2(sdir.x, sdir.z) * Mathf.Rad2Deg;

            return rig;
        }

        static void BuildWalkway(Transform p, ColossusRig rig, float s, bool sky)
        {
            int n = rig.P.Length;
            float[] half = new float[n];
            for (int i = 0; i < n; i++) half[i] = 1.3f * s;
            half[n - 1] = 2.6f * s;   // 额顶祭坛是大平台，放得下祭坛和站立位置
            rig.Half = half;

            // 落脚石
            for (int i = 0; i < n; i++)
            {
                float w = half[i] * 2f;
                float thick = 1.1f * s;
                Prim.Box(p, rig.P[i] + Vector3.down * (thick * 0.5f), new Vector3(w, thick, w),
                    i % 2 == 0 ? Pal.StoneGiantDark : Pal.StoneGiant, "Ledge");
            }

            // 石阶段：0→1 是由掌心石门传送（不铺台阶），其余每两节点之间都是真正的石阶
            for (int i = 1; i < n - 1; i++)
                RibbonSpan(p, rig.P[i], rig.P[i + 1], half[i], half[i + 1], 2.7f * s, s, i % 2 == 0 ? Pal.StoneGiant : Pal.StoneGiantDark);
        }

        /// <summary>
        /// 给胸腔壳体的六个内表面加一层看不见的碰撞体：
        /// 相机向后退时的球形射线会撞到它们，从而把镜头收在体内，不会穿到墙外只剩一片石纹。
        /// （放在 BuildBody 清空碰撞之后单独创建，不会被清掉。）
        /// </summary>
        static void BuildInteriorBlockers(Transform p, float s)
        {
            float xIn = InnerHalfX * s, zF = InnerFrontZ * s, zB = InnerBackZ * s;
            float yF = FloorTop * s, yC = CeilBottom * s;
            float t = 2.4f * s;
            float thick = 0.6f * s;
            float zc = (zF + zB) * 0.5f;
            float zLen = (zB - zF) + t * 2f;
            float xLen = (xIn + t) * 2f;
            float wallCy = (yF + yC) * 0.5f;
            float wallH = (yC - yF) + t * 2f + thick * 2f;

            Blocker(p, new Vector3(0f, yF - thick * 0.5f, zc), new Vector3(xLen + thick * 2f, thick, zLen + thick * 2f), "BlkFloor");
            Blocker(p, new Vector3(0f, yC + thick * 0.5f, zc), new Vector3(xLen + thick * 2f, thick, zLen + thick * 2f), "BlkCeil");
            // 内壁有肋条（凸出 0.7m）和脊柱浮雕（凸出 0.6m）：避障墙面再往里收 0.55m，镜头不会插进这些浮雕里
            float inset = 0.55f * s;
            float sideX = xIn - inset;
            float backZ = zB - 0.4f * s;
            float frontZ = zF + 0.15f * s;
            float sideThick = thick + inset;
            float frontThick = thick + 0.15f * s;
            float backThick = thick + 0.4f * s;
            Blocker(p, new Vector3(-(sideX + sideThick * 0.5f), wallCy, zc), new Vector3(sideThick, wallH, zLen + thick * 2f), "BlkWallL");
            Blocker(p, new Vector3(sideX + sideThick * 0.5f, wallCy, zc), new Vector3(sideThick, wallH, zLen + thick * 2f), "BlkWallR");
            Blocker(p, new Vector3(0f, wallCy, frontZ - frontThick * 0.5f), new Vector3(xLen + thick * 2f, wallH, frontThick), "BlkWallF");
            Blocker(p, new Vector3(0f, wallCy, backZ + backThick * 0.5f), new Vector3(xLen + thick * 2f, wallH, backThick), "BlkWallB");

            // 双肩球体有一部分鼓进胸腔内（装饰无碰撞）：给它们补上球形避障，避免镜头钻进球里
            BlockerSphere(p, new Vector3(21f * s, 72f * s, -6f * s), 7.9f * s, "BlkShoulderR");
            BlockerSphere(p, new Vector3(-21f * s, 72f * s, -2f * s), 7.9f * s, "BlkShoulderL");
        }

        static void Blocker(Transform p, Vector3 center, Vector3 size, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.localPosition = center;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            go.layer = 0;
        }

        static void BlockerSphere(Transform p, Vector3 center, float radius, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.localPosition = center;
            SphereCollider sc = go.AddComponent<SphereCollider>();
            sc.radius = radius;
            go.layer = 0;
        }

        /// <summary>沿 Z 方向开三扇大窗的墙（第二幕天空巨人用）。</summary>
        static void SkyWallZ(Transform p, float xCenter, float z0, float z1, float sill, float head, float yBot, float yTop, float thick, Material m, float s)
        {
            float L = z1 - z0, zc = (z0 + z1) * 0.5f;
            Prim.Box(p, new Vector3(xCenter, (yBot + sill) * 0.5f, zc), new Vector3(thick, sill - yBot, L), m, "SkySill");
            Prim.Box(p, new Vector3(xCenter, (head + yTop) * 0.5f, zc), new Vector3(thick, yTop - head, L), m, "SkyHead");
            float pierW = 1.5f * s;
            float winW = (L - pierW * 4f) / 3f;
            for (int i = 0; i < 4; i++)
            {
                float pz = z0 + pierW * 0.5f + i * (winW + pierW);
                Prim.Box(p, new Vector3(xCenter, (sill + head) * 0.5f, pz), new Vector3(thick, head - sill, pierW), m, "SkyPier");
            }
        }

        /// <summary>沿 X 方向开三扇大窗的墙。</summary>
        static void SkyWallX(Transform p, float zCenter, float x0, float x1, float sill, float head, float yBot, float yTop, float thick, Material m, float s)
        {
            float L = x1 - x0, xc = (x0 + x1) * 0.5f;
            Prim.Box(p, new Vector3(xc, (yBot + sill) * 0.5f, zCenter), new Vector3(L, sill - yBot, thick), m, "SkySill");
            Prim.Box(p, new Vector3(xc, (head + yTop) * 0.5f, zCenter), new Vector3(L, yTop - head, thick), m, "SkyHead");
            float pierW = 1.5f * s;
            float winW = (L - pierW * 4f) / 3f;
            for (int i = 0; i < 4; i++)
            {
                float px = x0 + pierW * 0.5f + i * (winW + pierW);
                Prim.Box(p, new Vector3(px, (sill + head) * 0.5f, zCenter), new Vector3(pierW, head - sill, thick), m, "SkyPier");
            }
        }

        static void RibbonSpan(Transform p, Vector3 a, Vector3 b, float halfA, float halfB, float width, float s, Material m)
        {
            Vector3 d = b - a;
            float len = Mathf.Sqrt(d.x * d.x + d.z * d.z);
            if (len < 0.05f) return;
            Vector3 dir = new Vector3(d.x / len, 0f, d.z / len);
            float maxc = Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.z));
            float padA = Mathf.Min(halfA / maxc, len * 0.36f);
            float padB = Mathf.Min(halfB / maxc, len * 0.36f);
            float climb = Mathf.Max(len - padA - padB, 0.4f * s);
            float dy = d.y;

            // 单级抬升 ≤ 0.15m，单级踏面 ≤ 0.5m；每级踏面独立，深度只留 3% 搭接
            int steps = Mathf.Clamp(Mathf.Max(
                Mathf.CeilToInt(Mathf.Abs(dy) / (0.15f * s)),
                Mathf.CeilToInt(climb / (0.5f * s))), 2, 120);
            float rise = dy / steps;
            float tread = climb / steps;
            float depth = tread * 1.03f;
            float h = Mathf.Abs(rise) + 0.42f * s;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

            for (int i = 0; i < steps; i++)
            {
                float along = padA + tread * (i + 0.5f);
                float top = a.y + rise * (i + 1);
                Prim.BoxRot(p, new Vector3(a.x + dir.x * along, top - h * 0.5f, a.z + dir.z * along),
                    new Vector3(width, h, depth), rot, m, "Step");
            }
        }

        /// <summary>
        /// 巨人躯体：空心壳体。
        /// 胸腔由完整的四面墙 + 地板 + 顶板围成，内壁上有贴墙的肋条与脊柱浮雕，
        /// 壳体内部（玩家走动的区域）没有任何装饰几何体，所以不会再"陷进石头"。
        /// </summary>
        static void BuildBody(Transform p, float s, bool sky)
        {
            Material stone = Pal.StoneGiant;
            Material dark = Pal.StoneGiantDark;
            Material rune = Pal.RuneField;

            // 脚
            Prim.Box(p, new Vector3(13f * s, 3f * s, 8f * s), new Vector3(15f * s, 6f * s, 26f * s), stone, "FootR");
            Prim.Box(p, new Vector3(-13f * s, 3f * s, 8f * s), new Vector3(15f * s, 6f * s, 26f * s), stone, "FootL");

            // 小腿 / 膝盖 / 大腿
            Prim.Cyl(p, new Vector3(13f * s, 20f * s, 6f * s), 6f * s, 30f * s, stone);
            Prim.Cyl(p, new Vector3(-13f * s, 20f * s, 6f * s), 6f * s, 30f * s, stone);
            Prim.Sph(p, new Vector3(13f * s, 35f * s, 5f * s), 6.4f * s, dark);
            Prim.Sph(p, new Vector3(-13f * s, 35f * s, 5f * s), 6.4f * s, dark);
            Prim.Cyl(p, new Vector3(13f * s, 46f * s, 2f * s), 6.8f * s, 24f * s, stone);
            Prim.Cyl(p, new Vector3(-13f * s, 46f * s, 2f * s), 6.8f * s, 24f * s, stone);

            // 骨盆
            Prim.Box(p, new Vector3(0f, 53f * s, 2f * s), new Vector3(31f * s, 10f * s, 21f * s), stone, "Pelvis");

            // ---------------- 胸腔：空心壳体 ----------------
            float xIn = InnerHalfX * s, xOut = xIn + 2.4f * s;
            float zF = InnerFrontZ * s, zB = InnerBackZ * s;
            float yF = FloorTop * s, yC = CeilBottom * s;
            float t = 2.4f * s;

            float zLen = (zB - zF) + t * 2f;
            float zc = (zF + zB) * 0.5f;
            float wallCy = (yF + yC) * 0.5f;

            // 地板（顶面 y = yF）
            Prim.Box(p, new Vector3(0f, yF - t * 0.5f, zc), new Vector3((xOut) * 2f, t, zLen), dark, "ChestFloor");

            if (!sky)
            {
                // 第一幕：封闭的胸腔壳体
                Prim.Box(p, new Vector3(0f, yC + t * 0.5f, zc), new Vector3((xOut) * 2f, t, zLen), stone, "ChestCeil");
                float wallH = (yC - yF) + t * 2f;
                Prim.Box(p, new Vector3(-(xIn + t * 0.5f), wallCy, zc), new Vector3(t, wallH, zLen), stone, "WallL");
                Prim.Box(p, new Vector3(xIn + t * 0.5f, wallCy, zc), new Vector3(t, wallH, zLen), stone, "WallR");
                Prim.Box(p, new Vector3(0f, wallCy, zF - t * 0.5f), new Vector3((xOut) * 2f, wallH, t), stone, "WallFront");
                Prim.Box(p, new Vector3(0f, wallCy, zB + t * 0.5f), new Vector3((xOut) * 2f, wallH, t), stone, "WallBack");
            }
            else
            {
                // 第二幕：天空巨人的胸腔是"半敞开"的 ——
                // 顶板开一个大天窗、四面墙各开三扇大窗，从体内就能直接看见天空、云层与阳光。
                float hx = 6.0f * s, hz0 = -11.0f * s, hz1 = -5.8f * s;
                // 顶板（围绕天窗的 4 片）
                Prim.Box(p, new Vector3(-(xOut + hx) * 0.5f, yC + t * 0.5f, zc), new Vector3(xOut - hx, t, zLen), stone, "CeilL");
                Prim.Box(p, new Vector3((xOut + hx) * 0.5f, yC + t * 0.5f, zc), new Vector3(xOut - hx, t, zLen), stone, "CeilR");
                float cF0 = zF - t, cF1 = hz0;
                Prim.Box(p, new Vector3(0f, yC + t * 0.5f, (cF0 + cF1) * 0.5f), new Vector3(hx * 2f, t, cF1 - cF0), stone, "CeilFront");
                float cB0 = hz1, cB1 = zB + t;
                Prim.Box(p, new Vector3(0f, yC + t * 0.5f, (cB0 + cB1) * 0.5f), new Vector3(hx * 2f, t, cB1 - cB0), stone, "CeilBack");

                // 窗台 / 窗楣高度
                float sill = yF + 5.5f * s;
                float head = yC - 4.5f * s;
                // 左右墙（沿 Z 开三扇窗）
                SkyWallZ(p, -(xIn + t * 0.5f), zF - t, zB + t, sill, head, yF - t, yC + t, t, stone, s);
                SkyWallZ(p, xIn + t * 0.5f, zF - t, zB + t, sill, head, yF - t, yC + t, t, stone, s);
                // 前墙 / 后墙（沿 X 开三扇窗）
                SkyWallX(p, zF - t * 0.5f, -(xIn + t), xIn + t, sill, head, yF - t, yC + t, t, stone, s);
                SkyWallX(p, zB + t * 0.5f, -(xIn + t), xIn + t, sill, head, yF - t, yC + t, t, stone, s);
            }

            // 内壁装饰：两侧贴墙的肋条（从内壁凸出 0.7m，离石阶 6m 以上）、后壁脊柱浮雕
            for (int i = 0; i < 7; i++)
            {
                float ry = yF + (3f + i * 3.0f) * s;
                Prim.Box(p, new Vector3(-(xIn - 0.35f * s), ry, 1.5f * s), new Vector3(0.7f * s, 1.2f * s, 20f * s), dark, "RibL");
                Prim.Box(p, new Vector3(xIn - 0.35f * s, ry, 1.5f * s), new Vector3(0.7f * s, 1.2f * s, 20f * s), dark, "RibR");
            }
            for (int i = 0; i < 9; i++)
            {
                float sy = yF + (3f + i * 2.3f) * s;
                Prim.Box(p, new Vector3(-1.5f * s, sy, zB - 0.3f * s), new Vector3(5.5f * s, 1.3f * s, 0.6f * s), dark, "Vertebra");
            }
            // 内墙符文带（贴近地面的冷光，照明 + 氛围）
            for (int i = 0; i < 6; i++)
            {
                float wy = yF + (2.0f + i * 3.6f) * s;
                Prim.Glow(p, new Vector3(0f, wy, zB - 0.03f * s), new Vector2(14f * s, 0.5f * s), Quaternion.Euler(0f, 180f, 0f), rune);
                Prim.Glow(p, new Vector3(0f, wy, zF + 0.03f * s), new Vector2(14f * s, 0.5f * s), Quaternion.identity, rune);
            }
            // 外壁符文带
            RuneBand(p, new Vector3(0f, 66f * s, zF - t - 0.04f * s), Vector3.forward, 14f * s, 10f * s, 2);
            RuneBand(p, new Vector3(0f, 66f * s, zB + t + 0.04f * s), Vector3.back, 14f * s, 10f * s, 2);

            // 肩
            Prim.Sph(p, new Vector3(21f * s, 72f * s, -6f * s), 8f * s, stone, "ShoulderR");
            Prim.Sph(p, new Vector3(-21f * s, 72f * s, -2f * s), 8f * s, stone, "ShoulderL");

            // 右臂（垂下，装饰）
            Prim.Cyl(p, new Vector3(-22f * s, 62f * s, -2f * s), 5.4f * s, 20f * s, stone);
            Prim.Cyl(p, new Vector3(-23f * s, 44f * s, 0f), 4.6f * s, 18f * s, stone);
            Prim.Sph(p, new Vector3(-24f * s, 33f * s, 1f * s), 4.2f * s, dark);

            // 左臂（撑地）
            Vector3 sh = new Vector3(21f * s, 72f * s, -6f * s);
            Vector3 el = new Vector3(27f * s, 25f * s, -3f * s);
            Vector3 wr = new Vector3(36f * s, 5f * s, 18f * s);
            Bone(p, sh, el, 5.6f * s, stone);
            Bone(p, el, wr, 4.6f * s, stone);
            Prim.Sph(p, el, 5.2f * s, dark);
            Prim.Box(p, new Vector3(41f * s, 0.8f * s, 23f * s), new Vector3(9f * s, 1.6f * s, 11f * s), dark, "HandSlab");

            // 颈与头（整体抬高：全部位于胸腔顶板之上，不会垂进体内挡住玩家和镜头）
            Prim.Cyl(p, new Vector3(1f * s, 87f * s, 9f * s), 5.4f * s, 8f * s, stone);
            Prim.Box(p, new Vector3(1f * s, 92f * s, 2f * s), new Vector3(16f * s, 9f * s, 15f * s), stone, "Skull");
            Prim.Box(p, new Vector3(1f * s, 84.5f * s, 0f), new Vector3(12f * s, 5f * s, 11f * s), dark, "Jaw");
            Prim.Box(p, new Vector3(1f * s, 96.5f * s, -6.5f * s), new Vector3(14f * s, 2.2f * s, 4f * s), dark, "Brow");
            Prim.Sph(p, new Vector3(1f * s, 100f * s, 2f * s), 7f * s, stone);

            // 眼窝
            Prim.Glow(p, new Vector3(-4.5f * s, 94f * s, -6.2f * s), new Vector2(3.4f * s, 1.8f * s), Quaternion.identity, rune);
            Prim.Glow(p, new Vector3(6.5f * s, 94f * s, -6.2f * s), new Vector2(3.4f * s, 1.8f * s), Quaternion.identity, rune);

            // 腿上的符文带
            RuneBand(p, new Vector3(13f * s, 18f * s, 12.2f * s), Vector3.forward, 5f * s, 12f * s, 3);
            RuneBand(p, new Vector3(-13f * s, 18f * s, 12.2f * s), Vector3.forward, 5f * s, 12f * s, 3);

            // 贴着外壳外表面的风化碎块（都在壳体之外，不会出现在体内）
            for (int i = 0; i < 26; i++)
            {
                Random.State st = Random.state;
                Random.InitState(1000 + i);
                float ang = Random.value * Mathf.PI * 2f;
                float rad = Random.Range(22f, 30f) * s;
                float y = Random.Range(4f, 80f) * s;
                Vector3 pos = new Vector3(Mathf.Cos(ang) * rad, y, 1.5f * s + Mathf.Sin(ang) * rad);
                GameObject r = Prim.Box(p, pos, Vector3.one * Random.Range(1.5f, 4f) * s, Random.value > 0.5f ? stone : dark, "Debris");
                r.transform.localRotation = Random.rotationUniform;
                Prim.NoCollider(r);
                Random.state = st;
            }

            if (sky)
            {
                // 冰晶
                for (int i = 0; i < 40; i++)
                {
                    Random.State st = Random.state;
                    Random.InitState(2000 + i);
                    Vector3 pos = new Vector3(Random.Range(-40f, 40f) * s, Random.Range(20f, 100f) * s, Random.Range(-30f, 30f) * s);
                    GameObject ic = Prim.Cyl(p, pos, Random.Range(0.3f, 1.1f) * s, Random.Range(2f, 7f) * s, Pal.Glass);
                    ic.transform.localRotation = Random.rotationUniform;
                    Prim.NoCollider(ic);
                    Random.state = st;
                }
            }

            // 躯体只作为景观：去掉全部碰撞，可行走面完全由落脚石 / 石阶 / 闸门提供
            Collider[] hull = p.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < hull.Length; i++)
            {
                hull[i].enabled = false;
                Object.Destroy(hull[i]);
            }
        }

        static void Bone(Transform p, Vector3 a, Vector3 b, float radius, Material m)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            GameObject go = Prim.Cyl(p, (a + b) * 0.5f, radius, len, m);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            go.transform.localScale = new Vector3(radius * 2f, len * 0.5f, radius * 2f);
        }

        static void RuneBand(Transform p, Vector3 center, Vector3 normal, float w, float h, int count)
        {
            Quaternion rot = Quaternion.LookRotation(normal, Vector3.up);
            for (int i = 0; i < count; i++)
            {
                float off = (i - (count - 1) * 0.5f) * (h / count + 0.6f);
                Vector3 pos = center + rot * new Vector3(0f, off, 0.06f);
                Prim.Glow(p, pos, new Vector2(w, h / count * 0.92f), rot, Pal.RuneField);
            }
        }
    }
}
