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

        public static ColossusRig Build(Transform parent, float s, bool sky, int[] skipSpans = null, bool ice = true, bool sea = false)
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

            BuildBody(root.transform, s, sky, ice, sea);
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

            const float slabT = 0.26f;
            const float lipT = 0.13f;

            // 落脚石板：顶面浅色厚石板就是可行走面，下面用深色收边 + 两级短石托收底（不要落地的柱子），
            // 让"能走的石板"和下方不可走的沼泽 / 海水 / 虚空一眼就能分清。
            for (int i = 0; i < n; i++)
            {
                float w = half[i] * 2f;
                float st = slabT * s;
                Vector3 top = rig.P[i];
                Prim.Box(p, top + Vector3.down * (st * 0.5f), new Vector3(w, st, w), Pal.PathStone, "LedgeSlab");
                float lt = lipT * s;
                GameObject lip = Prim.Box(p, top + Vector3.down * (st + lt * 0.5f),
                    new Vector3(w * 0.94f, lt, w * 0.94f), Pal.PathStoneDark, "LedgeLip");
                Prim.NoCollider(lip);

                float under = top.y - st - lt;
                GameObject k1 = Prim.Box(p, new Vector3(top.x, under - 0.22f * s, top.z),
                    new Vector3(w * 0.56f, 0.44f * s, w * 0.56f), Pal.PathStoneDark, "LedgeKeel1");
                Prim.NoCollider(k1);
                GameObject k2 = Prim.Box(p, new Vector3(top.x, under - 0.44f * s - 0.19f * s, top.z),
                    new Vector3(w * 0.28f, 0.38f * s, w * 0.28f), Pal.PathStoneDark, "LedgeKeel2");
                Prim.NoCollider(k2);
            }

            // 石阶段：0→1 是由掌心石门传送（不铺台阶），其余每两节点之间都是真正的石阶
            for (int i = 1; i < n - 1; i++)
                RibbonSpan(p, rig.P[i], rig.P[i + 1], half[i], half[i + 1], 2.7f * s, s);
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

            // 注意：不再给胸腔底部加 BlkFloor 碰撞。玩家掉进沼泽 / 海水时要真正沉下去，
            // 不能被一块看不见的避障地板托住；镜头贴地由 PlayerCamera.FloorY 限制。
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

        static void RibbonSpan(Transform p, Vector3 a, Vector3 b, float halfA, float halfB, float width, float s)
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
            float capT = 0.26f * s;
            float h = Mathf.Abs(rise) + 0.42f * s;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

            for (int i = 0; i < steps; i++)
            {
                float along = padA + tread * (i + 0.5f);
                float top = a.y + rise * (i + 1);
                float px = a.x + dir.x * along, pz = a.z + dir.z * along;

                // 踏面石板（浅色、带碰撞）：顶面与原来的踏面齐平
                Prim.BoxRot(p, new Vector3(px, top - capT * 0.5f, pz),
                    new Vector3(width + 0.12f * s, capT, depth + 0.02f * s), rot, Pal.PathStone, "StepSlab");
                // 深色石基：比踏面略窄略短，露出台沿的阴影
                float coreH = Mathf.Max(0.08f * s, h - capT);
                GameObject core = Prim.BoxRot(p, new Vector3(px, top - capT - coreH * 0.5f, pz),
                    new Vector3(width * 0.86f, coreH, depth * 0.94f), rot, Pal.PathStoneDark, "StepCore");
                Prim.NoCollider(core);
            }
        }

        /// <summary>
        /// 巨人躯体：空心壳体。
        /// 胸腔由完整的四面墙 + 地板 + 顶板围成，内壁上有贴墙的肋条与脊柱浮雕，
        /// 壳体内部（玩家走动的区域）没有任何装饰几何体，所以不会再"陷进石头"。
        /// </summary>
        static void BuildBody(Transform p, float s, bool sky, bool ice, bool sea)
        {
            bool skyAct = sky && !sea;   // 第三幕·天空巨人：胸腔无底、骨盆中空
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
            // 大腿：顶面压到胸腔地板（沼泽/海水）以下，不在体内露出截平的柱顶平台；
            // 天空巨人的胸腔是镂空的，压得更低，只作为脚下远处的骨架。
            float thighY = (skyAct ? 38f : 44.8f) * s;
            Prim.Cyl(p, new Vector3(13f * s, thighY, 2f * s), 6.8f * s, 24f * s, stone, "ThighR");
            Prim.Cyl(p, new Vector3(-13f * s, thighY, 2f * s), 6.8f * s, 24f * s, stone, "ThighL");

            // 骨盆
            if (skyAct)
            {
                // 天空巨人：骨盆做成中空的石环（没有顶面和底面），从胸腔里低头就能看穿到脚下的云海；
                // 从外侧看轮廓与原来的实心骨盆一致。
                BuildHollowPelvis(p, s, stone);
            }
            else
            {
                // 地面 / 海之巨人：骨盆顶面压到胸腔地板之下，不再在体内鼓出一整块像"地面"的平台
                Prim.Box(p, new Vector3(0f, 52f * s, 2f * s), new Vector3(31f * s, 9.6f * s, 21f * s), stone, "Pelvis");
            }

            // ---------------- 胸腔：空心壳体 ----------------
            float xIn = InnerHalfX * s, xOut = xIn + 2.4f * s;
            float zF = InnerFrontZ * s, zB = InnerBackZ * s;
            float yF = FloorTop * s, yC = CeilBottom * s;
            float t = 2.4f * s;

            float zLen = (zB - zF) + t * 2f;
            float zc = (zF + zB) * 0.5f;
            float wallCy = (yF + yC) * 0.5f;

            // 体内底层（不可走的区域，必须和可行走的石板一眼区分开）：
            //   地面巨人 → 一整片暗绿色沼泽
            //   海之巨人 → 一整片墨青色海水
            //   天空巨人 → 不铺地板，底部直接镂空，看得到脚下云海
            if (!skyAct)
            {
                if (sea)
                {
                    Material bed = Pal.Lit(new Color(0.012f, 0.050f, 0.070f), 0.70f, 0.10f);
                    Prim.Box(p, new Vector3(0f, yF - t * 0.5f, zc), new Vector3((xOut) * 2f, t, zLen), bed, "ChestFloor");
                    BuildInteriorSea(p, s, xIn, zF, zB, yF);
                }
                else
                {
                    Prim.Box(p, new Vector3(0f, yF - t * 0.5f, zc), new Vector3((xOut) * 2f, t, zLen), Pal.SwampBed, "ChestFloor");
                    BuildSwamp(p, s, xIn, zF, zB, yF);
                }
            }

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

            if (sky && ice)
            {
                // 冰晶：只撒在胸腔之外（含一段余量），避免大冰柱穿进胸腔、横在石阶和机关门前
                float ix = (InnerHalfX + 7f) * s;
                float iz0 = (InnerFrontZ - 7f) * s, iz1 = (InnerBackZ + 7f) * s;
                float iy0 = (FloorTop - 5f) * s, iy1 = (CeilBottom + 7f) * s;
                for (int i = 0; i < 40; i++)
                {
                    Random.State st = Random.state;
                    Random.InitState(2000 + i);
                    Vector3 pos = new Vector3(Random.Range(-40f, 40f) * s, Random.Range(20f, 100f) * s, Random.Range(-30f, 30f) * s);
                    float radius = Random.Range(0.3f, 1.1f) * s;
                    float height = Random.Range(2f, 7f) * s;
                    Quaternion rot = Random.rotationUniform;
                    Random.state = st;
                    bool inChest = Mathf.Abs(pos.x) < ix && pos.z > iz0 && pos.z < iz1 && pos.y > iy0 && pos.y < iy1;
                    if (inChest) continue;
                    GameObject ic = Prim.Cyl(p, pos, radius, height, Pal.Glass);
                    ic.transform.localRotation = rot;
                    Prim.NoCollider(ic);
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

        /// <summary>天空巨人的中空骨盆：只砌四周的厚石壁，顶面与底面全空，从体内低头能直接看穿。</summary>
        static void BuildHollowPelvis(Transform p, float s, Material m)
        {
            float cy = 52f * s, h = 9.6f * s, wt = 2.6f * s;
            float hx = 15.5f * s, z0 = -8.5f * s, z1 = 12.5f * s;
            float zc = (z0 + z1) * 0.5f, zd = z1 - z0;
            Prim.Box(p, new Vector3(-(hx - wt * 0.5f), cy, zc), new Vector3(wt, h, zd), m, "PelvisWallL");
            Prim.Box(p, new Vector3(hx - wt * 0.5f, cy, zc), new Vector3(wt, h, zd), m, "PelvisWallR");
            Prim.Box(p, new Vector3(0f, cy, z0 + wt * 0.5f), new Vector3(hx * 2f, h, wt), m, "PelvisWallF");
            Prim.Box(p, new Vector3(0f, cy, z1 - wt * 0.5f), new Vector3(hx * 2f, h, wt), m, "PelvisWallB");
        }

        /// <summary>地面巨人体内的沼泽：暗绿泥水表层 + 芦苇 / 香蒲丛 + 半沉的泥丘草墩。</summary>
        static void BuildSwamp(Transform p, float s, float xIn, float zF, float zB, float yF)
        {
            float zc = (zF + zB) * 0.5f;
            float top = yF + 0.035f * s;
            GameObject surf = Prim.Box(p, new Vector3(0f, top - 0.04f * s, zc),
                new Vector3(xIn * 2f + 0.8f * s, 0.08f * s, (zB - zF) + 0.8f * s), Pal.Swamp, "SwampSurface");
            Prim.NoCollider(surf);

            Material reed = Pal.Lit(new Color(0.15f, 0.18f, 0.065f), 0.20f, 0f);
            Material reedDry = Pal.Lit(new Color(0.27f, 0.23f, 0.105f), 0.14f, 0f);
            Material cattail = Pal.Lit(new Color(0.11f, 0.07f, 0.035f), 0.16f, 0f);
            Material mound = Pal.Lit(new Color(0.075f, 0.09f, 0.04f), 0.14f, 0f);

            Random.State st = Random.state;
            // 芦苇丛只长在螺旋石阶的内圈（中心）和外圈（贴墙）水域，不会长到石板上
            for (int c = 0; c < 38; c++)
            {
                Random.InitState(4100 + c);
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float rad = (c % 3 == 0 ? Random.Range(1.9f, 5.4f) : Random.Range(12.6f, 16.0f)) * s;
                Vector3 pos = new Vector3(Mathf.Cos(ang) * rad, top, 1.5f * s + Mathf.Sin(ang) * rad);
                if (Mathf.Abs(pos.x) > xIn - 1.3f * s) continue;
                if (pos.z < zF + 1.2f * s || pos.z > zB - 1.2f * s) continue;
                int blades = Random.Range(3, 6);
                for (int k = 0; k < blades; k++)
                {
                    float ox = Random.Range(-0.42f, 0.42f) * s;
                    float oz = Random.Range(-0.42f, 0.42f) * s;
                    float h = Random.Range(0.75f, 1.6f) * s;
                    float r = Random.Range(0.016f, 0.028f) * s;
                    Vector3 bp = pos + new Vector3(ox, 0f, oz);
                    GameObject blade = Prim.Cyl(p, bp + Vector3.up * (h * 0.5f), r, h,
                        Random.value < 0.72f ? reed : reedDry, "Reed");
                    blade.transform.localRotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
                    Prim.NoCollider(blade);
                    if (Random.value < 0.35f)
                        Prim.Cyl(p, bp + Vector3.up * (h * 0.78f), r * 2.6f, h * 0.2f, cattail, "Cattail");
                }
            }
            // 半沉的泥丘 / 草墩，打破水面过于平整的观感
            for (int m = 0; m < 26; m++)
            {
                Random.InitState(4700 + m);
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float rad = (m % 2 == 0 ? Random.Range(2.0f, 5.8f) : Random.Range(12.4f, 15.6f)) * s;
                Vector3 pos = new Vector3(Mathf.Cos(ang) * rad, top, 1.5f * s + Mathf.Sin(ang) * rad);
                if (Mathf.Abs(pos.x) > xIn - 1.6f * s) continue;
                if (pos.z < zF + 1.5f * s || pos.z > zB - 1.5f * s) continue;
                float r = Random.Range(0.35f, 0.95f) * s;
                GameObject b = Prim.Sph(p, new Vector3(pos.x, top - r * 0.55f, pos.z), r, mound, "MudMound");
                b.transform.localScale = new Vector3(r * 2f, r * 0.85f, r * 2f);
            }
            Random.state = st;
        }

        /// <summary>海之巨人体内的海水：墨青色水面 + 缓缓漂动的浪纹。</summary>
        static void BuildInteriorSea(Transform p, float s, float xIn, float zF, float zB, float yF)
        {
            float zc = (zF + zB) * 0.5f;
            float top = yF + 0.20f * s;
            // 半透明海水：沉下去之后能透过水面看到身体与垂下的手脚，不会像一块实心板
            Material water = Pal.TransparentLit(new Color(0.026f, 0.115f, 0.155f), 0.78f, 0.93f, 0.20f);
            GameObject surf = Prim.Box(p, new Vector3(0f, top - 0.05f * s, zc),
                new Vector3(xIn * 2f + 0.8f * s, 0.10f * s, (zB - zF) + 0.8f * s), water, "InteriorSea");
            Prim.NoCollider(surf);

            GameObject waves = new GameObject("InteriorSeaWaves");
            waves.transform.SetParent(p, false);
            Material crest = Pal.Lit(new Color(0.16f, 0.33f, 0.40f), 0.22f, 0.55f);
            Material foam = Pal.Lit(new Color(0.52f, 0.70f, 0.76f), 0.08f, 0.45f);
            int count = 16;
            Transform[] strips = new Transform[count];
            Vector3[] bases = new Vector3[count];
            float[] phases = new float[count];
            float[] amps = new float[count];
            float[] speeds = new float[count];
            Random.State st = Random.state;
            Random.InitState(3300);
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(-(xIn - 4.5f * s), (xIn - 4.5f * s));
                float z = Random.Range(zF + 2.4f * s, zB - 2.4f * s);
                float len = Random.Range(1.8f, 5.2f) * s;
                float wid = Random.Range(0.10f, 0.26f) * s;
                Vector3 lp = new Vector3(x, top + 0.008f * s + (i % 3) * 0.004f * s, z);
                GameObject strip = Prim.Box(waves.transform, lp, new Vector3(len, 0.03f * s, wid), i % 4 == 0 ? foam : crest, "InteriorWave");
                Prim.NoCollider(strip);
                strip.transform.localRotation = Quaternion.Euler(0f, Random.Range(-30f, 30f), 0f);
                strips[i] = strip.transform;
                bases[i] = lp;
                phases[i] = Random.Range(0f, 6.28f);
                amps[i] = Random.Range(0.25f, 0.75f) * s;
                speeds[i] = Random.Range(0.30f, 0.60f);
            }
            Random.state = st;
            SeaWaves sw = waves.AddComponent<SeaWaves>();
            sw.Strips = strips; sw.Base = bases; sw.Phase = phases; sw.Amp = amps; sw.Speed = speeds;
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
