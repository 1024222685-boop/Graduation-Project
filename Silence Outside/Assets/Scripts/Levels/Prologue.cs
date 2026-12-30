using UnityEngine;

namespace Silence
{
    public class PrologueSetup : MonoBehaviour
    {
        public Transform Car;
        public Transform CarSeat;
        public Transform LivingRoomCenter;
        public Transform VeraSpot;
        public ZoneTrigger Door;
        public ZoneTrigger TalkZone;
        public Vector3 Spawn;
        public float SpawnYaw;
        public Light PorchLight;
        public Transform DoorHinge;
    }

    /// <summary>
    /// 序章：阳光明媚的清晨，美国中产住宅区的一条安静街道。
    /// 草坪、白色尖桩栅栏、两层独立住宅、门廊、行道树、邮箱；车安静地停在车道上。
    /// </summary>
    public static class PrologueBuilder
    {
        public static Vector3 PlayerSpot = new Vector3(2.6f, 0.2f, 11.2f);
        public static float PlayerYaw = -15f;

        static Material _grass;
        static Material _asphalt;
        static Material _concrete;
        static Material _white;
        static Material _roofDark;
        static Material _brick;
        static Material _leafA;
        static Material _leafB;
        static Material _bark;
        static Material _winSheen;
        static Material _doorDark;
        static Material[] _nbWalls;
        static Material[] _nbRoofs;

        // 街区洋房共用的墙色 / 屋顶色（背景建筑共用同一批材质，避免每栋都新建材质）
        static readonly Color[] NeighborWalls = new Color[]
        {
            new Color(0.74f, 0.80f, 0.86f), new Color(0.90f, 0.86f, 0.76f), new Color(0.80f, 0.84f, 0.78f),
            new Color(0.86f, 0.82f, 0.74f), new Color(0.76f, 0.82f, 0.88f), new Color(0.88f, 0.84f, 0.78f),
            new Color(0.80f, 0.86f, 0.80f), new Color(0.84f, 0.78f, 0.70f)
        };
        static readonly Color[] NeighborRoofs = new Color[]
        {
            new Color(0.26f, 0.26f, 0.30f), new Color(0.32f, 0.24f, 0.20f), new Color(0.22f, 0.24f, 0.28f),
            new Color(0.28f, 0.22f, 0.20f), new Color(0.24f, 0.26f, 0.30f), new Color(0.30f, 0.24f, 0.22f),
            new Color(0.22f, 0.24f, 0.28f), new Color(0.26f, 0.22f, 0.19f)
        };

        static void EnsureMaterials()
        {
            if (_grass != null) return;
            Texture2D g = ProcTex.Sand(256, 77);
            _grass = Pal.Textured(g, new Color(0.34f, 0.56f, 0.22f), 0.02f, 0f, null, 120f);
            _asphalt = Pal.Lit(new Color(0.21f, 0.22f, 0.24f), 0.10f, 0f);
            _concrete = Pal.Lit(new Color(0.68f, 0.68f, 0.66f), 0.08f, 0f);
            _white = Pal.Lit(new Color(0.93f, 0.92f, 0.89f), 0.22f, 0f);
            _roofDark = Pal.Lit(new Color(0.20f, 0.21f, 0.24f), 0.16f, 0f);
            _brick = Pal.Lit(new Color(0.55f, 0.28f, 0.22f), 0.08f, 0f);
            _leafA = Pal.Lit(new Color(0.20f, 0.44f, 0.16f), 0.05f, 0f);
            _leafB = Pal.Lit(new Color(0.28f, 0.54f, 0.20f), 0.05f, 0f);
            _bark = Pal.Lit(new Color(0.28f, 0.21f, 0.15f), 0.06f, 0f);
            _winSheen = Pal.GlowMat(new Color(0.62f, 0.78f, 0.96f, 0.30f), 0.7f, true);
            _doorDark = Pal.Lit(new Color(0.20f, 0.16f, 0.13f), 0.3f, 0f);
            _nbWalls = new Material[NeighborWalls.Length];
            _nbRoofs = new Material[NeighborRoofs.Length];
            for (int i = 0; i < NeighborWalls.Length; i++)
            {
                _nbWalls[i] = Pal.Lit(NeighborWalls[i], 0.1f, 0f);
                _nbRoofs[i] = Pal.Lit(NeighborRoofs[i], 0.15f, 0f);
            }
        }

        public static PrologueSetup Build(GameDirector d)
        {
            EnsureMaterials();

            GameObject root = new GameObject("Prologue");
            PrologueSetup s = root.AddComponent<PrologueSetup>();
            Transform t = root.transform;

            // 草坪（整块地面）
            Prim.Box(t, new Vector3(0f, -0.5f, 40f), new Vector3(620f, 1f, 620f), _grass, "Lawn");

            BuildStreet(t);
            BuildFrontYard(t);
            BuildHouse(t, s);
            BuildNeighborhood(t);

            // 车：停在车道上，全程静止
            GameObject car = BuildCar(t);
            car.transform.localPosition = new Vector3(14.6f, 0.14f, 12.4f);
            car.transform.localRotation = Quaternion.Euler(0f, 2f, 0f);
            s.Car = car.transform;
            s.CarSeat = Prim.Group(car.transform, "CarSeat", new Vector3(-0.38f, 0.92f, -0.28f)).transform;

            // 傍晚的光：16:00 的秋日傍晚 —— 天空上半深蓝紫、地平线暖橙粉，太阳压得很低
            Env.SkyDome(t, new Color(0.16f, 0.20f, 0.44f), new Color(0.96f, 0.54f, 0.30f));
            Env.Key(t, new Vector3(0.42f, -0.25f, 0.87f), new Color(1f, 0.66f, 0.40f), 1.55f, true);
            Light fill = Env.Key(t, new Vector3(-0.45f, -0.28f, -0.85f), new Color(0.44f, 0.42f, 0.72f), 0.36f, false);
            fill.shadowStrength = 0f;
            Env.Point(t, new Vector3(0f, 6f, 12f), new Color(1f, 0.82f, 0.60f), 40f, 1.0f);
            Env.Point(t, new Vector3(0f, 5.4f, 27f), new Color(1f, 0.80f, 0.58f), 18f, 1.55f);
            Env.Dust(t, new Vector3(0f, 4.5f, 10f), new Vector3(120f, 10f, 120f), 26, 0.03f, 0.11f, new Color(1f, 0.78f, 0.50f, 0.26f));

            // 高空薄云
            Env.CloudBank(t, new Vector3(-90f, 66f, 170f), 150f, 36f, 0.62f);
            Env.CloudBank(t, new Vector3(70f, 78f, 210f), 170f, 40f, 0.55f);
            Env.CloudBank(t, new Vector3(-40f, 74f, -190f), 150f, 34f, 0.50f);
            Env.CloudBank(t, new Vector3(110f, 68f, 70f), 130f, 30f, 0.55f);

            s.Spawn = PlayerSpot;
            s.SpawnYaw = PlayerYaw;
            return s;
        }

        // ---------------- 街道 ----------------

        static void BuildStreet(Transform t)
        {
            // 沥青路：沿 X 方向横贯画面，z ∈ [-2.5, 6.5]
            Prim.Box(t, new Vector3(0f, 0.02f, 2f), new Vector3(420f, 0.12f, 9f), _asphalt, "Road");

            // 中央双黄虚线
            Material yellow = Pal.Lit(new Color(0.88f, 0.74f, 0.24f), 0.1f, 0f);
            for (int i = -34; i <= 34; i++)
            {
                Prim.Box(t, new Vector3(i * 6f, 0.09f, 1.86f), new Vector3(2.8f, 0.02f, 0.14f), yellow, "LaneA");
                Prim.Box(t, new Vector3(i * 6f, 0.09f, 2.14f), new Vector3(2.8f, 0.02f, 0.14f), yellow, "LaneB");
            }
            // 路缘白线
            Prim.Box(t, new Vector3(0f, 0.085f, -2.1f), new Vector3(420f, 0.02f, 0.14f), _white, "EdgeLine");
            Prim.Box(t, new Vector3(0f, 0.085f, 6.1f), new Vector3(420f, 0.02f, 0.14f), _white, "EdgeLine");

            // 近侧人行道：z ∈ [6.5, 8.5]
            Prim.Box(t, new Vector3(0f, 0.07f, 7.5f), new Vector3(420f, 0.14f, 2.0f), _concrete, "Sidewalk");
            Prim.Box(t, new Vector3(0f, 0.10f, 6.42f), new Vector3(420f, 0.20f, 0.22f), Pal.Lit(new Color(0.74f, 0.74f, 0.72f), 0.08f, 0f), "Curb");
            // 远侧人行道
            Prim.Box(t, new Vector3(0f, 0.07f, -3.5f), new Vector3(420f, 0.14f, 2.0f), _concrete, "SidewalkFar");
            Prim.Box(t, new Vector3(0f, 0.10f, -2.42f), new Vector3(420f, 0.20f, 0.22f), Pal.Lit(new Color(0.74f, 0.74f, 0.72f), 0.08f, 0f), "CurbFar");

            // 人行道分缝
            Material seam = Pal.Lit(new Color(0.52f, 0.52f, 0.50f), 0.05f, 0f);
            for (int i = -18; i <= 18; i++)
            {
                Prim.Box(t, new Vector3(i * 3.2f, 0.142f, 7.5f), new Vector3(0.06f, 0.01f, 2.0f), seam, "Seam");
                Prim.Box(t, new Vector3(i * 3.2f, 0.142f, -3.5f), new Vector3(0.06f, 0.01f, 2.0f), seam, "Seam");
            }

            // 车道：从路边一直铺到右翼车库门口
            Prim.Box(t, new Vector3(14.6f, 0.07f, 13.2f), new Vector3(4.2f, 0.16f, 11.2f), _concrete, "Driveway");
            for (int i = 0; i < 5; i++)
                Prim.Box(t, new Vector3(14.6f, 0.152f, 8.6f + i * 2.2f), new Vector3(4.2f, 0.012f, 0.05f), seam, "DriveSeam");

            // 对面人家的车道
            for (int k = -1; k <= 1; k++)
            {
                float cx = k * 34f;
                Prim.Box(t, new Vector3(cx + 3.6f, 0.06f, -10.2f), new Vector3(4.0f, 0.14f, 12.0f), _concrete, "DrivewayFar");
            }
        }

        // ---------------- 前院 ----------------

        static void BuildFrontYard(Transform t)
        {
            // 白色尖桩栅栏：z = 15.6，中间留出通往门廊的缺口
            PicketFence(t, new Vector3(-11.2f, 0f, 15.6f), new Vector3(-1.7f, 0f, 15.6f));
            PicketFence(t, new Vector3(1.7f, 0f, 15.6f), new Vector3(11.2f, 0f, 15.6f));
            // 两侧院墙
            PicketFence(t, new Vector3(-11.2f, 0f, 15.6f), new Vector3(-11.2f, 0f, 20f));
            PicketFence(t, new Vector3(11.2f, 0f, 15.6f), new Vector3(11.2f, 0f, 20f));

            // 门柱
            for (int i = -1; i <= 1; i += 2)
            {
                Prim.Box(t, new Vector3(i * 1.7f, 0.62f, 15.6f), new Vector3(0.22f, 1.24f, 0.22f), _white, "GatePost");
                Prim.Sph(t, new Vector3(i * 1.7f, 1.32f, 15.6f), 0.15f, _white, "GateBall");
            }

            // 邮箱
            Prim.Box(t, new Vector3(2.35f, 0.55f, 8.95f), new Vector3(0.10f, 1.10f, 0.10f), _white, "MailPost");
            Prim.Box(t, new Vector3(2.35f, 1.16f, 8.95f), new Vector3(0.26f, 0.24f, 0.50f), Pal.Lit(new Color(0.16f, 0.18f, 0.22f), 0.35f, 0.3f), "MailBox");
            Prim.Box(t, new Vector3(2.50f, 1.30f, 8.80f), new Vector3(0.03f, 0.20f, 0.10f), Pal.Lit(new Color(0.85f, 0.22f, 0.18f), 0.3f, 0f), "MailFlag");

            // 消防栓
            Prim.Cyl(t, new Vector3(-9.2f, 0.34f, 8.9f), 0.16f, 0.68f, Pal.Lit(new Color(0.78f, 0.16f, 0.12f), 0.35f, 0.2f), "Hydrant");
            Prim.Sph(t, new Vector3(-9.2f, 0.72f, 8.9f), 0.17f, Pal.Lit(new Color(0.78f, 0.16f, 0.12f), 0.35f, 0.2f), "HydrantCap");

            // 草坪上的树
            Tree(t, new Vector3(-7.6f, 0f, 12.6f), 2.8f, 1.9f);
            Tree(t, new Vector3(21.5f, 0f, 11.2f), 3.1f, 2.1f);
            Tree(t, new Vector3(-24.5f, 0f, 9.6f), 3.4f, 2.3f);
            Tree(t, new Vector3(31f, 0f, 9.4f), 3.2f, 2.2f);

            // 灌木花丛
            for (int i = 0; i < 6; i++)
            {
                float x = -9.6f + i * 1.5f;
                if (Mathf.Abs(x) < 2.2f) continue;
                Prim.Sph(t, new Vector3(x, 0.42f, 18.4f), 0.5f + (i % 2) * 0.12f, i % 2 == 0 ? _leafA : _leafB, "Bush");
            }
            for (int i = 0; i < 5; i++)
            {
                float x = 3.2f + i * 1.4f;
                Prim.Sph(t, new Vector3(x, 0.40f, 18.5f), 0.48f, i % 2 == 0 ? _leafB : _leafA, "Bush");
            }
        }

        static void PicketFence(Transform t, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float len = new Vector2(d.x, d.z).magnitude;
            if (len < 0.1f) return;
            Vector3 dir = new Vector3(d.x, 0f, d.z) / len;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.34f));
            for (int i = 0; i <= n; i++)
            {
                Vector3 p = a + dir * (len * i / n);
                Prim.BoxRot(t, new Vector3(p.x, 0.52f, p.z), new Vector3(0.075f, 0.92f, 0.03f), rot, _white, "Picket");
                Prim.BoxRot(t, new Vector3(p.x, 1.00f, p.z), new Vector3(0.075f, 0.10f, 0.03f), rot, _white, "PicketTip");
            }
            Vector3 mid = (a + b) * 0.5f;
            Prim.BoxRot(t, new Vector3(mid.x, 0.34f, mid.z), new Vector3(len, 0.06f, 0.05f), rot, _white, "FenceRail");
            Prim.BoxRot(t, new Vector3(mid.x, 0.76f, mid.z), new Vector3(len, 0.06f, 0.05f), rot, _white, "FenceRail");
        }

        static void Tree(Transform t, Vector3 p, float trunkH, float r)
        {
            Prim.Cyl(t, p + Vector3.up * (trunkH * 0.5f), 0.20f, trunkH, _bark, "Trunk");
            Prim.Cyl(t, p + Vector3.up * (trunkH * 0.85f), 0.12f, 1.0f, _bark, "Branch");
            Prim.Sph(t, p + Vector3.up * (trunkH + r * 0.30f), r, _leafA, "Canopy");
            Prim.Sph(t, p + new Vector3(r * 0.62f, trunkH + r * 0.05f, r * 0.18f), r * 0.74f, _leafB, "Canopy");
            Prim.Sph(t, p + new Vector3(-r * 0.58f, trunkH + r * 0.12f, -r * 0.22f), r * 0.80f, _leafA, "Canopy");
            Prim.Sph(t, p + new Vector3(0.08f, trunkH + r * 0.85f, 0.10f), r * 0.62f, _leafB, "Canopy");
        }

        // ---------------- 卡琳宅 ----------------

        static void BuildHouse(Transform t, PrologueSetup s)
        {
            Material wall = Pal.Lit(new Color(0.86f, 0.84f, 0.78f), 0.12f, 0f);
            Material trim = _white;
            Material glass = Pal.Glass;

            // 主体：z 20..34，x ±11
            Prim.Box(t, new Vector3(0f, 0.15f, 26f), new Vector3(24f, 0.3f, 16f), _concrete, "Slab");

            // 前墙（留门洞 x ±1.4）
            Prim.Box(t, new Vector3(-6.6f, 3.4f, 20f), new Vector3(9.2f, 6.8f, 0.4f), wall, "FrontL");
            Prim.Box(t, new Vector3(6.6f, 3.4f, 20f), new Vector3(9.2f, 6.8f, 0.4f), wall, "FrontR");
            Prim.Box(t, new Vector3(0f, 4.9f, 20f), new Vector3(4.0f, 3.82f, 0.4f), wall, "FrontTop");
            // 侧墙 / 后墙
            Prim.Box(t, new Vector3(-11.2f, 3.4f, 27f), new Vector3(0.4f, 6.8f, 14f), wall, "SideL");
            Prim.Box(t, new Vector3(11.2f, 3.4f, 27f), new Vector3(0.4f, 6.8f, 14f), wall, "SideR");
            Prim.Box(t, new Vector3(0f, 3.4f, 34f), new Vector3(22.8f, 6.8f, 0.4f), wall, "Back");
            Prim.Box(t, new Vector3(0f, 7.0f, 27f), new Vector3(23f, 0.5f, 15f), Pal.Wood, "Ceiling");

            // 人字屋顶：两片坡板，屋脊沿 X 方向
            float halfD = 8.6f, rise = 2.9f;
            float slopeLen = Mathf.Sqrt(halfD * halfD + rise * rise) + 0.3f;
            float ang = Mathf.Atan2(rise, halfD) * Mathf.Rad2Deg;
            Prim.BoxRot(t, new Vector3(0f, 7.55f + rise * 0.5f, 27f - halfD * 0.5f), new Vector3(25.6f, 0.34f, slopeLen),
                Quaternion.Euler(-ang, 0f, 0f), _roofDark, "RoofFront");
            Prim.BoxRot(t, new Vector3(0f, 7.55f + rise * 0.5f, 27f + halfD * 0.5f), new Vector3(25.6f, 0.34f, slopeLen),
                Quaternion.Euler(ang, 0f, 0f), _roofDark, "RoofBack");
            Prim.Box(t, new Vector3(0f, 7.5f, 27f), new Vector3(25.4f, 0.22f, 17.4f), trim, "Eave");
            // 山墙（两侧阶梯状收口）
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 11.0f;
                Prim.Box(t, new Vector3(x, 7.55f + rise * 0.24f, 27f), new Vector3(0.36f, rise * 0.48f, 15.6f), wall, "Gable");
                Prim.Box(t, new Vector3(x, 7.55f + rise * 0.66f, 27f), new Vector3(0.36f, rise * 0.36f, 9.6f), wall, "Gable");
                Prim.Box(t, new Vector3(x, 7.55f + rise * 0.93f, 27f), new Vector3(0.36f, rise * 0.2f, 4.2f), wall, "Gable");
            }
            // 烟囱
            Prim.Box(t, new Vector3(-7.8f, 9.4f, 29.6f), new Vector3(1.1f, 4.4f, 1.1f), _brick, "Chimney");
            Prim.Box(t, new Vector3(-7.8f, 11.7f, 29.6f), new Vector3(1.3f, 0.25f, 1.3f), _concrete, "ChimneyCap");

            // 右翼车库
            Prim.Box(t, new Vector3(14.6f, 1.9f, 22.6f), new Vector3(6.6f, 3.8f, 8.2f), wall, "Garage");
            Prim.Box(t, new Vector3(14.6f, 3.9f, 22.6f), new Vector3(7.1f, 0.30f, 8.8f), _roofDark, "GarageRoof");
            Prim.Box(t, new Vector3(14.6f, 1.55f, 18.46f), new Vector3(5.0f, 2.7f, 0.14f), _white, "GarageDoor");
            for (int i = 0; i < 4; i++)
                Prim.Box(t, new Vector3(14.6f, 0.62f + i * 0.62f, 18.38f), new Vector3(5.0f, 0.05f, 0.03f), seamMat(), "GarageGroove");

            // 地板
            Prim.Box(t, new Vector3(0f, 0.32f, 27f), new Vector3(22f, 0.16f, 14f), Pal.Wood, "Floor");

            // 门框与门
            Prim.Box(t, new Vector3(-1.55f, 1.4f, 20.1f), new Vector3(0.24f, 2.8f, 0.3f), trim, "DoorFrameL");
            Prim.Box(t, new Vector3(1.55f, 1.4f, 20.1f), new Vector3(0.24f, 2.8f, 0.3f), trim, "DoorFrameR");
            Prim.Box(t, new Vector3(0f, 2.85f, 20.1f), new Vector3(3.3f, 0.28f, 0.3f), trim, "DoorLintel");
            // 门：铰链在左门框，初始关闭；玩家走到门口时再向内推开
            GameObject hinge = new GameObject("DoorHinge");
            hinge.transform.SetParent(t, false);
            hinge.transform.localPosition = new Vector3(-1.42f, 0.4f, 19.92f);
            hinge.transform.localRotation = Quaternion.identity;
            s.DoorHinge = hinge.transform;
            Material doorMat = Pal.Lit(new Color(0.23f, 0.17f, 0.13f), 0.32f, 0f);
            Prim.Box(hinge.transform, new Vector3(1.31f, 1.32f, 0f), new Vector3(2.62f, 2.64f, 0.11f), doorMat, "DoorPanel");
            Prim.Box(hinge.transform, new Vector3(1.31f, 0.70f, 0.062f), new Vector3(2.28f, 0.98f, 0.012f), Pal.Lit(new Color(0.19f, 0.14f, 0.10f), 0.35f, 0f), "DoorInsetLow");
            Prim.Box(hinge.transform, new Vector3(1.31f, 1.94f, 0.062f), new Vector3(2.28f, 0.98f, 0.012f), Pal.Lit(new Color(0.19f, 0.14f, 0.10f), 0.35f, 0f), "DoorInsetHigh");
            Prim.Box(hinge.transform, new Vector3(2.42f, 1.32f, 0.085f), new Vector3(0.055f, 0.055f, 0.06f), Pal.Bronze, "DoorKnob");

            // 窗（白天：映着天光的玻璃 + 白色窗框 + 深色百叶）
            Material shutter = Pal.Lit(new Color(0.16f, 0.24f, 0.30f), 0.2f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -6.4f : 6.4f;
                // 注意：前墙外表面在 z = 19.8，窗必须挂在它前面，否则会被墙面埋住
                Prim.Box(t, new Vector3(x, 3.8f, 19.74f), new Vector3(3.6f, 2.6f, 0.08f), glass, "Window");
                Prim.Glow(t, new Vector3(x, 3.8f, 19.66f), new Vector2(3.5f, 2.5f), Quaternion.identity, _winSheen);
                Prim.Box(t, new Vector3(x, 4.65f, 19.70f), new Vector3(3.9f, 0.16f, 0.2f), trim, "WinTrimH");
                Prim.Box(t, new Vector3(x, 2.95f, 19.70f), new Vector3(3.9f, 0.16f, 0.2f), trim, "WinTrimH2");
                Prim.Box(t, new Vector3(x - 1.9f, 3.8f, 19.70f), new Vector3(0.16f, 2.8f, 0.2f), trim, "WinTrimV");
                Prim.Box(t, new Vector3(x + 1.9f, 3.8f, 19.70f), new Vector3(0.16f, 2.8f, 0.2f), trim, "WinTrimV2");
                Prim.Box(t, new Vector3(x, 3.8f, 19.66f), new Vector3(0.10f, 2.6f, 0.06f), trim, "WinMullionV");
                Prim.Box(t, new Vector3(x, 3.8f, 19.66f), new Vector3(3.6f, 0.10f, 0.06f), trim, "WinMullionH");
                for (int sd = -1; sd <= 1; sd += 2)
                    Prim.Box(t, new Vector3(x + sd * 2.25f, 3.8f, 19.72f), new Vector3(0.42f, 2.7f, 0.08f), shutter, "Shutter");
            }
            // 两层之间的腰线
            Prim.Box(t, new Vector3(0f, 5.35f, 19.74f), new Vector3(23.6f, 0.26f, 0.18f), trim, "BeltCourse");

            // 门廊灯（清晨关着，只留一点余温）
            Prim.Box(t, new Vector3(0f, 3.5f, 19.62f), new Vector3(0.3f, 0.5f, 0.3f), Pal.Bronze, "LampBody");
            Prim.Glow(t, new Vector3(0f, 3.5f, 19.42f), new Vector2(1.0f, 1.0f), Quaternion.identity, Pal.GlowWarm);
            GameObject lamp = new GameObject("PorchLight");
            lamp.transform.SetParent(t, false);
            lamp.transform.localPosition = new Vector3(0f, 3.5f, 19f);
            s.PorchLight = lamp.AddComponent<Light>();
            s.PorchLight.type = LightType.Point;
            s.PorchLight.color = new Color(1f, 0.82f, 0.62f);
            s.PorchLight.range = 12f;
            s.PorchLight.intensity = 0.45f;
            s.PorchLight.shadows = LightShadows.None;

            // 门廊台阶
            Prim.Box(t, new Vector3(0f, 0.12f, 18.6f), new Vector3(4.4f, 0.24f, 2.4f), _concrete, "PorchStep");
            Prim.Box(t, new Vector3(0f, 0.28f, 19.9f), new Vector3(4.4f, 0.3f, 1.2f), _concrete, "PorchStep2");

            // 门廊屋顶与立柱
            Prim.Box(t, new Vector3(0f, 3.92f, 18.1f), new Vector3(6.4f, 0.22f, 3.9f), trim, "PorchRoof");
            Prim.Box(t, new Vector3(0f, 4.12f, 18.1f), new Vector3(6.7f, 0.12f, 4.2f), _roofDark, "PorchRoofTrim");
            for (int i = -1; i <= 1; i += 2)
            {
                Prim.Box(t, new Vector3(i * 2.75f, 2.0f, 16.6f), new Vector3(0.24f, 4.0f, 0.24f), trim, "PorchPost");
                Prim.Box(t, new Vector3(i * 2.2f, 1.25f, 17.6f), new Vector3(0.10f, 0.09f, 2.2f), trim, "PorchRail");
                Prim.Box(t, new Vector3(i * 2.2f, 0.75f, 17.6f), new Vector3(0.08f, 0.07f, 2.2f), trim, "PorchRailLow");
                for (int k = 0; k < 4; k++)
                    Prim.Box(t, new Vector3(i * 2.2f, 1.0f, 16.9f + k * 0.5f), new Vector3(0.055f, 0.55f, 0.055f), trim, "Baluster");
            }

            // 从人行道通向门廊的石板路
            Material slabMat = Pal.Lit(new Color(0.56f, 0.55f, 0.52f), 0.12f, 0f);
            for (int i = 0; i < 9; i++)
            {
                float z = 15.4f + i * 0.62f;
                float x = (i % 3 - 1) * 0.16f;
                GameObject slab = Prim.Box(t, new Vector3(x, 0.055f, z), new Vector3(1.15f, 0.09f, 0.52f), slabMat, "PathSlab");
                slab.transform.localRotation = Quaternion.Euler(0f, (i % 4 - 1.5f) * 3.5f, 0f);
            }
            for (int i = 0; i < 8; i++)
            {
                float z = 7.6f + i * 1.0f;
                Prim.Box(t, new Vector3((i % 2 == 0 ? 0.35f : -0.35f), 0.045f, z), new Vector3(0.95f, 0.07f, 0.44f), slabMat, "PathStone");
            }

            // 门边的手提箱与客厅里的信
            Material leather = Pal.Lit(new Color(0.24f, 0.15f, 0.10f), 0.28f, 0f);
            Prim.Box(t, new Vector3(2.7f, 0.46f, 18.9f), new Vector3(0.62f, 0.34f, 0.26f), leather, "Suitcase");
            Prim.Box(t, new Vector3(2.7f, 0.64f, 18.9f), new Vector3(0.18f, 0.05f, 0.05f), Pal.BronzeDark, "CaseHandle");
            Prim.Box(t, new Vector3(2.7f, 0.46f, 19.04f), new Vector3(0.64f, 0.03f, 0.03f), Pal.BronzeDark, "CaseStrap");
            Prim.Box(t, new Vector3(-5.6f, 0.84f, 25.2f), new Vector3(0.34f, 0.015f, 0.22f), Pal.Lit(new Color(0.78f, 0.72f, 0.60f), 0.3f, 0f), "Letter");

            // 客厅家具
            Prim.Box(t, new Vector3(-6f, 0.85f, 28f), new Vector3(4.2f, 0.9f, 1.7f), Pal.Lit(new Color(0.26f, 0.18f, 0.14f), 0.2f, 0f), "Sofa");
            Prim.Box(t, new Vector3(-6f, 1.45f, 27.4f), new Vector3(4.2f, 0.8f, 0.5f), Pal.Lit(new Color(0.24f, 0.16f, 0.12f), 0.2f, 0f), "SofaBack");
            Prim.Box(t, new Vector3(-6f, 0.55f, 25.2f), new Vector3(2.2f, 0.5f, 1.1f), Pal.Wood, "Table");
            Prim.Box(t, new Vector3(6.5f, 0.9f, 30.5f), new Vector3(3.0f, 1.6f, 1.0f), Pal.Wood, "Sideboard");
            Prim.Box(t, new Vector3(0f, 0.36f, 26.5f), new Vector3(6.5f, 0.06f, 3.6f), Pal.Lit(new Color(0.34f, 0.20f, 0.16f), 0.15f, 0f), "Rug");

            // 壁炉
            Prim.Box(t, new Vector3(6.5f, 1.9f, 33.6f), new Vector3(4.0f, 3.8f, 0.8f), Pal.Lit(new Color(0.30f, 0.28f, 0.26f), 0.1f, 0f), "Fireplace");
            Prim.Box(t, new Vector3(6.5f, 1.0f, 33.2f), new Vector3(2.2f, 2.0f, 0.5f), Pal.BlackMatte, "FireBox");
            Prim.Glow(t, new Vector3(6.5f, 0.75f, 32.9f), new Vector2(2.2f, 1.6f), Quaternion.identity, Pal.GlowWarm);
            Env.Point(t, new Vector3(6.5f, 1.1f, 32.6f), new Color(1f, 0.62f, 0.36f), 12f, 1.6f);
            Env.Embers(t, new Vector3(6.5f, 0.9f, 32.8f), new Vector3(1.6f, 0.5f, 0.5f), 14, new Color(1f, 0.6f, 0.3f, 0.8f));

            // 挂画
            Prim.Box(t, new Vector3(-11f, 3.9f, 27f), new Vector3(0.08f, 2.2f, 1.6f), Pal.Lit(new Color(0.16f, 0.14f, 0.12f), 0.4f, 0f), "Painting");
            Prim.Box(t, new Vector3(0f, 3.6f, 33.7f), new Vector3(2.6f, 1.9f, 0.1f), Pal.Lit(new Color(0.18f, 0.15f, 0.13f), 0.4f, 0f), "Painting2");

            BuildInteriorDetail(t);

            // 薇拉（卡琳）：Rocketbox 写实女性角色
            GameObject vera = VeraBuilder.Build(t, new Vector3(0.4f, 0.4f, 31.5f), new Vector3(0f, 186f, 0f));
            s.VeraSpot = vera.transform;
            s.LivingRoomCenter = Prim.Group(t, "LivingRoomCenter", new Vector3(0f, 1.6f, 27f)).transform;
            Env.Point(t, new Vector3(0f, 5.4f, 27f), new Color(1f, 0.86f, 0.72f), 18f, 0.9f);

            // 触发：入门
            ZoneTrigger doorZ = ZoneTrigger.Create(t, new Vector3(0f, 1.2f, 21.6f), new Vector3(5f, 3f, 4f), "door");
            s.Door = doorZ;
            ZoneTrigger talkZ = ZoneTrigger.Create(t, new Vector3(0f, 1.2f, 25.5f), new Vector3(11f, 3f, 7f), "talk");
            s.TalkZone = talkZ;
        }

        static Material seamMat()
        {
            return Pal.Lit(new Color(0.72f, 0.72f, 0.70f), 0.1f, 0f);
        }

        /// <summary>室内陈设：踢脚线、护墙板、窗帘、台灯、书、壁炉柴火、衣帽架。</summary>
        static void BuildInteriorDetail(Transform t)
        {
            Material wood = Pal.Wood;
            Material trim = Pal.Lit(new Color(0.36f, 0.30f, 0.24f), 0.18f, 0f);
            Material cloth = Pal.Lit(new Color(0.42f, 0.33f, 0.27f), 0.05f, 0f);
            Material shade = Pal.Lit(new Color(0.62f, 0.50f, 0.36f), 0.12f, 0f);

            // 踢脚线
            Prim.Box(t, new Vector3(0f, 0.52f, 20.3f), new Vector3(21.8f, 0.16f, 0.09f), trim, "BaseboardFront");
            Prim.Box(t, new Vector3(0f, 0.52f, 33.75f), new Vector3(21.8f, 0.16f, 0.09f), trim, "BaseboardBack");
            Prim.Box(t, new Vector3(-10.95f, 0.52f, 27f), new Vector3(0.09f, 0.16f, 13.4f), trim, "BaseboardL");
            Prim.Box(t, new Vector3(10.95f, 0.52f, 27f), new Vector3(0.09f, 0.16f, 13.4f), trim, "BaseboardR");
            // 天花横梁
            for (int i = 0; i < 3; i++)
                Prim.Box(t, new Vector3(0f, 6.72f, 22.5f + i * 4.5f), new Vector3(21.6f, 0.22f, 0.34f), wood, "Beam");

            // 窗帘（两扇窗，左右各一幅，带帘头）
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -6.4f : 6.4f;
                Prim.Cyl(t, new Vector3(x, 5.28f, 19.72f), 0.045f, 4.4f, wood, "CurtainRod").transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                for (int s = -1; s <= 1; s += 2)
                {
                    GameObject c = Prim.Box(t, new Vector3(x + s * 1.72f, 3.75f, 19.74f),
                        new Vector3(0.62f, 2.95f, 0.10f), cloth, "Curtain");
                    c.transform.localRotation = Quaternion.Euler(0f, s * 8f, 0f);
                    Prim.NoCollider(c);
                }
                Prim.Box(t, new Vector3(x, 5.2f, 19.72f), new Vector3(4.1f, 0.28f, 0.12f), cloth, "Valance");
            }

            // 边柜台灯
            Prim.Cyl(t, new Vector3(5.5f, 1.78f, 30.5f), 0.11f, 0.16f, Pal.Bronze, "LampBase");
            Prim.Cyl(t, new Vector3(5.5f, 2.05f, 30.5f), 0.045f, 0.42f, Pal.Bronze, "LampStem");
            Prim.Cyl(t, new Vector3(5.5f, 2.36f, 30.5f), 0.30f, 0.34f, shade, "LampShade");
            Prim.Glow(t, new Vector3(5.5f, 2.30f, 30.34f), new Vector2(1.5f, 1.4f), Quaternion.identity, Pal.GlowWarm);
            Env.Point(t, new Vector3(5.5f, 2.32f, 30.1f), new Color(1f, 0.72f, 0.44f), 7.5f, 1.3f);

            // 边柜上的书与酒
            Color[] spines = new Color[]
            {
                new Color(0.32f, 0.12f, 0.11f), new Color(0.16f, 0.22f, 0.24f),
                new Color(0.29f, 0.24f, 0.14f), new Color(0.14f, 0.16f, 0.13f)
            };
            for (int i = 0; i < 9; i++)
            {
                Material bm = Pal.Lit(spines[i % spines.Length], 0.16f, 0f);
                Prim.Box(t, new Vector3(6.0f + i * 0.085f, 1.82f, 30.18f), new Vector3(0.07f, 0.27f, 0.20f), bm, "Book");
            }
            Prim.Cyl(t, new Vector3(7.55f, 1.82f, 30.2f), 0.055f, 0.20f, Pal.Glass, "Bottle");
            Prim.Cyl(t, new Vector3(7.55f, 1.985f, 30.2f), 0.022f, 0.14f, Pal.Glass, "BottleNeck");
            Prim.Cyl(t, new Vector3(7.05f, 1.75f, 30.2f), 0.038f, 0.09f, Pal.Glass, "GlassA");
            Prim.Cyl(t, new Vector3(7.20f, 1.75f, 30.35f), 0.038f, 0.09f, Pal.Glass, "GlassB");

            // 壁炉上的钟与柴
            Prim.Box(t, new Vector3(6.5f, 4.15f, 33.2f), new Vector3(0.55f, 0.62f, 0.22f), Pal.Lit(new Color(0.28f, 0.21f, 0.15f), 0.4f, 0f), "MantelClock");
            Prim.Sph(t, new Vector3(6.5f, 4.28f, 33.08f), 0.17f, Pal.Lit(new Color(0.72f, 0.66f, 0.55f), 0.6f, 0f), "ClockFace");
            for (int i = 0; i < 3; i++)
            {
                GameObject log = Prim.Cyl(t, new Vector3(6.2f + i * 0.3f, 0.72f, 32.95f), 0.12f, 0.9f, Pal.Lit(new Color(0.16f, 0.11f, 0.08f), 0.08f, 0f), "FireLog");
                log.transform.localRotation = Quaternion.Euler(88f, i * 24f, 0f);
                Prim.NoCollider(log);
            }

            // 衣帽架
            Prim.Cyl(t, new Vector3(3.4f, 1.05f, 21.2f), 0.05f, 2.1f, wood, "CoatRack");
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                GameObject hook = Prim.Box(t, new Vector3(3.4f + Mathf.Cos(a) * 0.16f, 1.98f, 21.2f + Mathf.Sin(a) * 0.16f),
                    new Vector3(0.26f, 0.035f, 0.035f), wood, "Hook");
                hook.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }
            Prim.Box(t, new Vector3(3.62f, 1.42f, 21.2f), new Vector3(0.16f, 0.95f, 0.42f), cloth, "HangingCoat");

            // 墙上两张小相框
            for (int i = 0; i < 2; i++)
            {
                Prim.Box(t, new Vector3(4.2f + i * 1.1f, 4.15f, 33.68f), new Vector3(0.72f, 0.92f, 0.07f), Pal.Lit(new Color(0.14f, 0.12f, 0.10f), 0.3f, 0f), "Frame");
                Prim.Box(t, new Vector3(4.2f + i * 1.1f, 4.15f, 33.63f), new Vector3(0.58f, 0.78f, 0.02f), Pal.Lit(new Color(0.52f, 0.46f, 0.38f), 0.2f, 0f), "Photo");
            }
        }

        // ---------------- 邻居与街区 ----------------

        static void BuildNeighborhood(Transform t)
        {
            // 街道两侧成排的洋房（保证开场时两边都是房子，不显得空）
            float[] xs = new float[] { -108f, -72f, -36f, 0f, 36f, 72f, 108f };
            Color[] wallsA = new Color[]
            {
                new Color(0.74f, 0.80f, 0.86f), new Color(0.90f, 0.86f, 0.76f), new Color(0.80f, 0.84f, 0.78f),
                new Color(0.86f, 0.82f, 0.74f), new Color(0.76f, 0.82f, 0.88f), new Color(0.88f, 0.84f, 0.78f),
                new Color(0.80f, 0.86f, 0.80f)
            };
            Color[] roofsA = new Color[]
            {
                new Color(0.26f, 0.26f, 0.30f), new Color(0.32f, 0.24f, 0.20f), new Color(0.22f, 0.24f, 0.28f),
                new Color(0.28f, 0.22f, 0.20f), new Color(0.24f, 0.26f, 0.30f), new Color(0.30f, 0.24f, 0.22f),
                new Color(0.22f, 0.24f, 0.28f)
            };
            for (int i = 0; i < xs.Length; i++)
            {
                Neighbor(t, xs[i], -17.5f, false, wallsA[i], roofsA[i], true, 100 + i);
                // 对面人行道边的行道树
                Tree(t, new Vector3(xs[i] - 16f, 0f, -6.2f), 3.2f, 2.2f);
            }
            // 同侧邻居（正面朝 -Z）：主角家在 x=0，两侧各排两栋
            Neighbor(t, -73f, 24f, true, new Color(0.80f, 0.84f, 0.78f), new Color(0.26f, 0.24f, 0.24f), true, 202);
            Neighbor(t, -37f, 24f, true, new Color(0.84f, 0.80f, 0.72f), new Color(0.28f, 0.22f, 0.20f), true, 200);
            Neighbor(t, 46f, 24f, true, new Color(0.78f, 0.82f, 0.86f), new Color(0.22f, 0.24f, 0.28f), false, 201);
            Neighbor(t, 82f, 24f, true, new Color(0.88f, 0.84f, 0.76f), new Color(0.30f, 0.24f, 0.20f), true, 203);

            // 对面一排的补位洋房：填进原有两栋之间的空隙，不再露出大片空草坪
            for (int i = 0; i < 6; i++)
            {
                float cx = -86.5f + i * 36f;   // 原排每 36m 一栋，这里补在每两栋之间
                Neighbor(t, cx, -17.5f, false, NeighborWalls[(i * 2 + 1) % NeighborWalls.Length],
                    NeighborRoofs[(i * 2 + 3) % NeighborRoofs.Length], false, 110 + i, false);
            }
            // 同侧补位洋房（不放车库、不另种院树，避免和左右邻居的车库相碰）
            Neighbor(t, -52f, 24f, true, new Color(0.82f, 0.86f, 0.80f), new Color(0.24f, 0.24f, 0.28f), false, 204, false);
            Neighbor(t, 29f, 24f, true, new Color(0.88f, 0.84f, 0.74f), new Color(0.30f, 0.24f, 0.20f), false, 205, false);
            Neighbor(t, 64f, 24f, true, new Color(0.76f, 0.80f, 0.86f), new Color(0.22f, 0.24f, 0.28f), false, 206, false);
            // 主角家与左侧邻居车库之间的窄地块
            BgHouse(t, -18.0f, 24f, true, 299, 0, 9.0f, 8.2f);

            // 街道两端继续排满洋房，并在住宅后方铺出第二、三、四排街区
            BuildBackdrop(t);

            // 近侧人行道边的行道树（避开主角家门前的车道和门口）
            Tree(t, new Vector3(-14f, 0f, 9.4f), 3.3f, 2.3f);
            Tree(t, new Vector3(24f, 0f, 9.2f), 3.5f, 2.4f);
            Tree(t, new Vector3(-33f, 0f, 9.3f), 3.2f, 2.2f);
            Tree(t, new Vector3(-58f, 0f, 9.4f), 3.4f, 2.3f);
            Tree(t, new Vector3(-90f, 0f, 9.2f), 3.2f, 2.2f);
            Tree(t, new Vector3(46f, 0f, 9.4f), 3.3f, 2.3f);
            Tree(t, new Vector3(70f, 0f, 9.2f), 3.5f, 2.4f);
            Tree(t, new Vector3(98f, 0f, 9.4f), 3.2f, 2.2f);
            // 对面人行道补种几棵
            Tree(t, new Vector3(52f, 0f, -6.0f), 3.3f, 2.2f);
            Tree(t, new Vector3(88f, 0f, -6.0f), 3.4f, 2.3f);

            // 电线杆与电线
            for (int i = 0; i < 5; i++)
            {
                float x = -56f + i * 28f;
                Prim.Cyl(t, new Vector3(x, 4.4f, -5.2f), 0.14f, 8.8f, _bark, "Pole");
                Prim.Box(t, new Vector3(x, 8.1f, -5.2f), new Vector3(2.2f, 0.12f, 0.12f), _bark, "Crossarm");
                for (int k = -1; k <= 1; k += 2)
                {
                    Prim.Box(t, new Vector3(x + k * 0.9f, 8.24f, -5.2f), new Vector3(0.09f, 0.18f, 0.09f), Pal.Glass, "Insulator");
                    if (i < 4) Cable(t, new Vector3(x + k * 0.9f, 8.3f, -5.2f), new Vector3(x + 28f + k * 0.9f, 8.3f, -5.2f), 0.9f);
                }
            }

            // 延伸段人行道树：让长街两端的行道树也连成一线
            for (float x = -240f; x <= 240f; x += 18f)
            {
                if (x > -112f && x < 112f) continue;   // 中段已有行道树
                Tree(t, new Vector3(x, 0f, 9.3f), 3.2f, 2.2f);
                Tree(t, new Vector3(x + 9f, 0f, -6.1f), 3.3f, 2.2f);
            }
            // 前后院之间的树，把成排的房子隔成有生活气的街区
            for (int i = 0; i < 18; i++)
            {
                float x = -232f + i * 27f + (i % 3) * 3f;
                Tree(t, new Vector3(x, 0f, -35f - (i % 2) * 2f), 3.1f, 2.0f);
                if (Mathf.Abs(x) > 24f)
                    Tree(t, new Vector3(x + 8f, 0f, 39f + (i % 2) * 3f), 3.2f, 2.1f);
            }

            // 远处的树带，让地平线不至于是一根直线
            Random.State st = Random.state;
            Random.InitState(2024);
            for (int i = 0; i < 22; i++)
            {
                float x = Random.Range(-240f, 240f);
                float z = Random.Range(-170f, 170f);
                if (Mathf.Abs(z) < 134f) continue;   // 中段已经排满住宅，树带只放在更远的地平线上
                Tree(t, new Vector3(x, 0f, z), Random.Range(3f, 4.6f), Random.Range(2.2f, 3.4f));
            }
            Random.state = st;
        }

        /// <summary>
        /// 街区延伸：把长街两端的洋房接上，并在住宅后方铺出第二、三、四排房子，
        /// 让开场动画和主菜单镜头里不再是一大片空草坪。
        /// </summary>
        static void BuildBackdrop(Transform t)
        {
            // 第一排向长街两端延伸
            for (int i = 0; i < 6; i++)
            {
                BgHouse(t, -128f - i * 23f, -17.5f, false, 300 + i, 0);
                BgHouse(t, 133f + i * 23f, -17.5f, false, 320 + i, 0);
            }
            for (int i = 0; i < 7; i++)
            {
                BgHouse(t, -92f - i * 23f, 24f, true, 340 + i, 0);
                BgHouse(t, 110f + i * 22.5f, 24f, true, 360 + i, 0);
            }

            // 第二、三排：街道两侧纵深铺开
            for (int i = 0; i < 19; i++)
            {
                BgHouse(t, -247f + i * 27.5f, -48f, false, 400 + i, 1);
                BgHouse(t, -238f + i * 27.5f, 57f, true, 500 + i, 1);
            }
            for (int i = 0; i < 18; i++)
            {
                BgHouse(t, -238f + i * 28f, -80f, false, 600 + i, 1);
                BgHouse(t, -233f + i * 28f, 89f, true, 700 + i, 1);
            }
            // 第四排：更远，用简化体量收住天际线
            for (int i = 0; i < 17; i++)
            {
                BgHouse(t, -248f + i * 30.5f, -114f, false, 800 + i, 2);
                BgHouse(t, -242f + i * 30.5f, 123f, true, 900 + i, 2);
            }
        }

        /// <summary>
        /// 背景洋房：统一两层、人字顶、山墙、烟囱、门廊与窗。
        /// lod 0/1 带完整门窗门廊，lod 2 只保留体量与屋顶轮廓；全部剥掉碰撞、不投影。
        /// </summary>
        static void BgHouse(Transform t, float cx, float cz, bool frontNeg, int seed, int lod, float forceW = 0f, float forceD = 0f)
        {
            Random.State st = Random.state;
            Random.InitState(seed * 7919 + 101);
            Material wall = _nbWalls[Mathf.Abs(seed * 5 + 3) % _nbWalls.Length];
            Material roof = _nbRoofs[Mathf.Abs(seed * 3 + 1) % _nbRoofs.Length];
            float w = forceW > 0f ? forceW : Random.Range(11.6f, 13.6f);
            float d = forceD > 0f ? forceD : Random.Range(8.4f, 9.2f);
            float h = lod == 2 ? Random.Range(5.4f, 6.3f) : Random.Range(5.9f, 6.7f);
            float rise = Random.Range(2.3f, 2.8f);
            Random.state = st;

            GameObject g = new GameObject("BG_House");
            g.transform.SetParent(t, false);
            Transform gt = g.transform;

            float dirZ = frontNeg ? -1f : 1f;
            float frontZ = cz + dirZ * d * 0.5f;
            float baseY = 0.3f;

            Prim.Box(gt, new Vector3(cx, 0.2f, cz), new Vector3(w + 0.5f, 0.4f, d + 0.5f), _concrete, "BG_Found");
            Prim.Box(gt, new Vector3(cx, baseY + h * 0.5f, cz), new Vector3(w, h, d), wall, "BG_Body");

            // 人字顶
            float halfD = d * 0.5f + 0.5f;
            float slopeLen = Mathf.Sqrt(halfD * halfD + rise * rise) + 0.25f;
            float ang = Mathf.Atan2(rise, halfD) * Mathf.Rad2Deg;
            float roofY = baseY + h + rise * 0.5f;
            Prim.BoxRot(gt, new Vector3(cx, roofY, cz + dirZ * halfD * 0.5f), new Vector3(w + 1.0f, 0.30f, slopeLen),
                Quaternion.Euler(dirZ > 0 ? ang : -ang, 0f, 0f), roof, "BG_RoofFront");
            Prim.BoxRot(gt, new Vector3(cx, roofY, cz - dirZ * halfD * 0.5f), new Vector3(w + 1.0f, 0.30f, slopeLen),
                Quaternion.Euler(dirZ > 0 ? -ang : ang, 0f, 0f), roof, "BG_RoofBack");
            Prim.Box(gt, new Vector3(cx, baseY + h + 0.04f, cz), new Vector3(w + 1.2f, 0.20f, d + 1.2f), _white, "BG_Eave");

            // 山墙收口
            for (int side = -1; side <= 1; side += 2)
            {
                float x = cx + side * (w * 0.5f - 0.08f);
                Prim.Box(gt, new Vector3(x, baseY + h + rise * 0.24f, cz), new Vector3(0.32f, rise * 0.48f, d * 0.86f), wall, "BG_Gable");
                Prim.Box(gt, new Vector3(x, baseY + h + rise * 0.66f, cz), new Vector3(0.32f, rise * 0.36f, d * 0.52f), wall, "BG_Gable");
                if (lod < 2)
                    Prim.Box(gt, new Vector3(x, baseY + h + rise * 0.93f, cz), new Vector3(0.32f, rise * 0.20f, d * 0.22f), wall, "BG_Gable");
            }
            // 烟囱
            Prim.Box(gt, new Vector3(cx - w * 0.26f, baseY + h + rise * 0.75f, cz + d * 0.12f),
                new Vector3(0.95f, rise + 1.7f, 0.95f), _brick, "BG_Chimney");

            // 正门
            float doorX = cx - w * 0.06f;
            Prim.Box(gt, new Vector3(doorX, 1.35f, frontZ + dirZ * 0.05f), new Vector3(1.1f, 2.15f, 0.10f), _doorDark, "BG_Door");

            // 窗：lod 0/1 两层带窗楣，lod 2 只留两个暗窗
            float[] offs = new float[] { w * 0.28f, -w * 0.28f };
            int rows = lod == 2 ? 1 : 2;
            for (int i = 0; i < offs.Length; i++)
            {
                for (int row = 0; row < rows; row++)
                {
                    float wx = cx + offs[i];
                    float wy = row == 0 ? 1.95f : 4.35f;
                    Prim.Box(gt, new Vector3(wx, wy, frontZ + dirZ * 0.06f), new Vector3(2.0f, 1.45f, 0.08f), Pal.Glass, "BG_Window");
                    if (lod < 2)
                    {
                        Prim.Box(gt, new Vector3(wx, wy + 0.78f, frontZ + dirZ * 0.10f), new Vector3(2.24f, 0.12f, 0.15f), _white, "BG_WinTrim");
                        Prim.Box(gt, new Vector3(wx, wy - 0.78f, frontZ + dirZ * 0.10f), new Vector3(2.24f, 0.12f, 0.15f), _white, "BG_WinTrim");
                    }
                }
            }
            if (lod < 2)
                Prim.Box(gt, new Vector3(cx, 3.25f, frontZ + dirZ * 0.10f), new Vector3(w + 0.2f, 0.18f, 0.14f), _white, "BG_Belt");

            // 门廊
            if (lod < 2)
            {
                float pz = frontZ + dirZ * 1.0f;
                float pw = Mathf.Min(5.0f, w * 0.52f);
                Prim.Box(gt, new Vector3(doorX, 0.26f, pz), new Vector3(pw, 0.52f, 2.2f), _concrete, "BG_Porch");
                Prim.Box(gt, new Vector3(doorX, 3.15f, pz), new Vector3(pw + 0.6f, 0.20f, 2.5f), roof, "BG_PorchRoof");
                for (int k = -1; k <= 1; k += 2)
                    Prim.Box(gt, new Vector3(doorX + k * (pw * 0.5f - 0.25f), 1.8f, frontZ + dirZ * 1.85f),
                        new Vector3(0.16f, 2.7f, 0.16f), _white, "BG_Post");
            }

            if (lod > 0)
            {
                // 第一排与近邻一样参与碰撞和光影；后几排只做远景，剥掉碰撞与投影
                Prim.StripColliders(g);
                Prim.NoShadows(g);
            }
        }

        /// <summary>邻居家的洋房：两层、门廊、人字顶、山墙、可选车库。</summary>
        static void Neighbor(Transform t, float cx, float cz, bool frontNeg, Color wallCol, Color roofCol, bool garage, int seed, bool frontTree = true)
        {
            Material wall = Pal.Lit(wallCol, 0.1f, 0f);
            Material roof = Pal.Lit(roofCol, 0.15f, 0f);
            Material trim = _white;
            Material glass = Pal.Glass;
            float w = 13f, d = 9f, h = 6.2f;
            float dirZ = frontNeg ? -1f : 1f;
            float frontZ = cz + dirZ * d * 0.5f;

            Prim.Box(t, new Vector3(cx, 0.22f, cz), new Vector3(w + 0.5f, 0.44f, d + 0.5f), _concrete, "NB_Base");
            Prim.Box(t, new Vector3(cx, h * 0.5f + 0.3f, cz), new Vector3(w, h, d), wall, "NB_Body");

            // 人字顶（屋脊沿 X，坡面朝街）
            float halfD = d * 0.5f + 0.5f, rise = 2.6f;
            float slopeLen = Mathf.Sqrt(halfD * halfD + rise * rise) + 0.25f;
            float ang = Mathf.Atan2(rise, halfD) * Mathf.Rad2Deg;
            float baseY = h + 0.3f;
            // 朝街的一面：+Z 侧用正角度，-Z 侧用负角度
            Prim.BoxRot(t, new Vector3(cx, baseY + rise * 0.5f, cz + dirZ * halfD * 0.5f),
                new Vector3(w + 1.0f, 0.3f, slopeLen), Quaternion.Euler(dirZ > 0 ? ang : -ang, 0f, 0f), roof, "NB_RoofFront");
            Prim.BoxRot(t, new Vector3(cx, baseY + rise * 0.5f, cz - dirZ * halfD * 0.5f),
                new Vector3(w + 1.0f, 0.3f, slopeLen), Quaternion.Euler(dirZ > 0 ? -ang : ang, 0f, 0f), roof, "NB_RoofBack");
            Prim.Box(t, new Vector3(cx, baseY + 0.05f, cz), new Vector3(w + 1.2f, 0.2f, d + 1.2f), trim, "NB_Eave");

            // 山墙收口
            for (int side = -1; side <= 1; side += 2)
            {
                float x = cx + side * (w * 0.5f - 0.1f) * 1.0f;
                Prim.Box(t, new Vector3(x, baseY + rise * 0.24f, cz), new Vector3(0.34f, rise * 0.48f, d * 0.86f), wall, "NB_Gable");
                Prim.Box(t, new Vector3(x, baseY + rise * 0.66f, cz), new Vector3(0.34f, rise * 0.36f, d * 0.52f), wall, "NB_Gable");
                Prim.Box(t, new Vector3(x, baseY + rise * 0.93f, cz), new Vector3(0.34f, rise * 0.2f, d * 0.22f), wall, "NB_Gable");
            }
            // 烟囱
            Prim.Box(t, new Vector3(cx - w * 0.28f, baseY + rise * 0.85f, cz + 1.2f), new Vector3(1.0f, rise + 1.5f, 1.0f), _brick, "NB_Chimney");

            // 门廊
            float pz = frontZ + dirZ * 1.1f;
            Prim.Box(t, new Vector3(cx, 0.26f, pz), new Vector3(5.4f, 0.52f, 2.4f), _concrete, "NB_Porch");
            Prim.Box(t, new Vector3(cx, 3.2f, pz), new Vector3(5.9f, 0.2f, 2.7f), roof, "NB_PorchRoof");
            for (int i = -1; i <= 1; i += 2)
                Prim.Box(t, new Vector3(cx + i * 2.55f, 1.85f, frontZ + dirZ * 2.05f), new Vector3(0.18f, 2.8f, 0.18f), trim, "NB_Post");

            // 门与窗
            Prim.Box(t, new Vector3(cx - 1.5f, 1.42f, frontZ + dirZ * 0.28f), new Vector3(1.15f, 2.2f, 0.12f), Pal.Lit(new Color(0.20f, 0.16f, 0.13f), 0.3f, 0f), "NB_Door");
            Prim.Box(t, new Vector3(cx - 1.5f, 2.62f, frontZ + dirZ * 0.28f), new Vector3(1.5f, 0.16f, 0.16f), trim, "NB_DoorTrim");
            float[] wxs = new float[] { 3.6f, -4.1f };
            for (int i = 0; i < wxs.Length; i++)
            {
                float wx = cx + wxs[i];
                for (int row = 0; row < 2; row++)
                {
                    float wy = row == 0 ? 1.9f : 4.4f;
                    if (row == 0 && i == 0) continue;   // 下层右侧留给车库/窗的留白
                    Prim.Box(t, new Vector3(wx, wy, frontZ + dirZ * 0.06f), new Vector3(2.1f, 1.5f, 0.08f), glass, "NB_Window");
                    Prim.Glow(t, new Vector3(wx, wy, frontZ + dirZ * 0.10f), new Vector2(2.0f, 1.4f),
                        Quaternion.Euler(0f, frontNeg ? 180f : 0f, 0f), _winSheen);
                    Prim.Box(t, new Vector3(wx, wy + 0.80f, frontZ + dirZ * 0.10f), new Vector3(2.3f, 0.12f, 0.16f), trim, "NB_WinTrim");
                    Prim.Box(t, new Vector3(wx, wy - 0.80f, frontZ + dirZ * 0.10f), new Vector3(2.3f, 0.12f, 0.16f), trim, "NB_WinTrim");
                }
            }

            // 车库翼
            float gx = cx - dirZ * 0f;
            if (garage)
            {
                // 车库放在房子的 +X 一侧
                gx = cx + w * 0.5f + 3.3f;
                Prim.Box(t, new Vector3(gx, 1.95f, cz + dirZ * 0.6f), new Vector3(6.4f, 3.9f, 7.4f), wall, "NB_Garage");
                Prim.Box(t, new Vector3(gx, 4.0f, cz + dirZ * 0.6f), new Vector3(6.9f, 0.28f, 7.9f), roof, "NB_GarageRoof");
                Prim.Box(t, new Vector3(gx, 1.55f, frontZ + dirZ * 0.36f), new Vector3(4.6f, 2.6f, 0.12f), trim, "NB_GarageDoor");
            }

            // 前院灌木与树
            for (int i = 0; i < 4; i++)
            {
                float bx = cx - 4.8f + i * 1.4f + (seed % 3) * 0.1f;
                Prim.Sph(t, new Vector3(bx, 0.42f, frontZ + dirZ * 0.9f), 0.5f, i % 2 == 0 ? _leafA : _leafB, "NB_Bush");
            }
            if (frontTree)
                Tree(t, new Vector3(cx - w * 0.5f - 2.6f, 0f, frontZ + dirZ * 2.8f), 2.9f, 1.9f);
        }

        static void Cable(Transform t, Vector3 a, Vector3 b, float sag)
        {
            Vector3 mid = (a + b) * 0.5f + Vector3.down * sag;
            Segment(t, a, mid);
            Segment(t, mid, b);
        }

        static void Segment(Transform t, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            GameObject g = Prim.Box(t, (a + b) * 0.5f, new Vector3(0.028f, 0.028f, len),
                Pal.Lit(new Color(0.045f, 0.045f, 0.05f), 0.2f, 0f), "Wire");
            g.transform.localRotation = Quaternion.LookRotation(d / len, Vector3.up);
            Prim.NoCollider(g);
        }

        // ---------------- 车 ----------------

        /// <summary>免费 CC0 复古跑车（grab3d.com · 1960s Sports Car）：长车头快背双门跑车、四圆尾灯、镀铬轮毂。</summary>
        static GameObject BuildCar(Transform t)
        {
            GameObject car = new GameObject("Car");
            car.transform.SetParent(t, false);

            GameObject prefab = Resources.Load<GameObject>("Cars/ClassicSportsCar/classic-sports-car");
            GameObject model = null;
            if (prefab != null)
            {
                GameObject visual = new GameObject("CarVisual");
                visual.transform.SetParent(car.transform, false);
                model = Object.Instantiate(prefab, visual.transform, false);
                model.name = "ClassicSportsCarModel";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;
                Prim.StripColliders(model);
                NormalizeCarVisual(visual);
                ApplyRetroCarMaterials(model);

                // 车头灯：暖白光束（清晨微光）
                for (int s = -1; s <= 1; s += 2)
                {
                    GameObject hl = new GameObject("Headlight");
                    hl.transform.SetParent(car.transform, false);
                    hl.transform.localPosition = new Vector3(s * 0.62f, 0.66f, 2.12f);
                    hl.transform.localRotation = Quaternion.Euler(2f, s * -2f, 0f);
                    Light l = hl.AddComponent<Light>();
                    l.type = LightType.Spot;
                    l.color = new Color(1f, 0.93f, 0.80f);
                    l.range = 22f;
                    l.spotAngle = 38f;
                    l.intensity = 0.35f;
                    l.shadows = LightShadows.None;
                }
                // 车尾四圆灯的红色微光
                for (int s = -1; s <= 1; s += 2)
                {
                    GameObject tail = new GameObject("TailLight");
                    tail.transform.SetParent(car.transform, false);
                    tail.transform.localPosition = new Vector3(s * 0.42f, 0.68f, -2.14f);
                    Light l = tail.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1f, 0.28f, 0.18f);
                    l.range = 2.4f;
                    l.intensity = 0.8f;
                    l.shadows = LightShadows.None;
                }
            }
            else
            {
                // 兜底：模型缺失时游戏仍能正常进行
                Material paint = Pal.CarPaint;
                Prim.Box(car.transform, new Vector3(0f, 0.62f, 0f), new Vector3(1.9f, 0.54f, 4.4f), paint, "Body");
                Prim.Box(car.transform, new Vector3(0f, 1.05f, -0.3f), new Vector3(1.6f, 0.5f, 1.8f), Pal.CarGlass, "Cabin");
                for (int i = 0; i < 4; i++)
                {
                    float x = i % 2 == 0 ? -0.86f : 0.86f;
                    float z = i < 2 ? 1.34f : -1.16f;
                    GameObject wheel = Prim.Cyl(car.transform, new Vector3(x, 0.33f, z), 0.33f, 0.22f, Pal.BlackMatte);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Prim.NoCollider(wheel);
                }
            }

            // 车内的詹姆斯：直接用主角的写实模型摆成坐姿驾驶，替换掉原来粗糙的方块剪影
            // 座舱是浅舱（车顶 1.30m、座椅面约 0.78m），驾驶员按 0.78m 高摆在座椅上，
            // 头顶 1.15m 低于车顶、双手在仪表台上方、双脚收在舱内，不再穿出车体
            GameObject drv = CarDriverBuilder.Build(car.transform, new Vector3(-0.32f, 0.37f, -0.40f));

            // 仪表微光与读数（为结局留的伏笔）
            GameObject readout = new GameObject("SeedReadout");
            readout.transform.SetParent(car.transform, false);
            readout.transform.localPosition = new Vector3(0f, 0.98f, 0.36f);
            readout.transform.localRotation = Quaternion.Euler(2f, 180f, 0f);
            TextMesh tm = readout.AddComponent<TextMesh>();
            tm.text = "SIM // SEED 0041";
            tm.fontSize = 44;
            tm.characterSize = 0.0055f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.55f, 0.92f, 1f, 0.85f);
            Prim.Glow(car.transform, new Vector3(0f, 0.975f, 0.32f), new Vector2(0.42f, 0.06f), Quaternion.Euler(0f, 180f, 0f), Pal.GlowCyan);

            BoxCollider bc = car.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.72f, -0.05f);
            bc.size = new Vector3(1.9f, 1.44f, 4.45f);
            return car;
        }

        /// <summary>
        /// 把 FBX 车模摆正：车长沿 Z、车顶朝上、车轮在下方、车头朝 +Z，并缩放到约 4.4m 车长，
        /// 最后让轮胎底面正好落在 y=0、车身中心对齐原点。自动尝试候选朝向并依据车轮位置选优。
        /// </summary>
        static void NormalizeCarVisual(GameObject visual)
        {
            Transform car = visual.transform.parent;
            Quaternion[] baseRots = new Quaternion[]
            {
                Quaternion.identity,
                Quaternion.Euler(90f, 0f, 0f),
                Quaternion.Euler(-90f, 0f, 0f),
                Quaternion.Euler(180f, 0f, 0f),
                Quaternion.Euler(0f, 0f, 90f),
                Quaternion.Euler(0f, 0f, -90f)
            };
            Quaternion[] cands = new Quaternion[baseRots.Length * 2];
            for (int i = 0; i < baseRots.Length; i++)
            {
                cands[i * 2] = baseRots[i];
                cands[i * 2 + 1] = Quaternion.Euler(0f, 180f, 0f) * baseRots[i];
            }

            Quaternion best = Quaternion.identity;
            float bestScore = -1e9f;
            for (int ci = 0; ci < cands.Length; ci++)
            {
                visual.transform.localRotation = cands[ci];
                Bounds b = CarBoundsIn(car, visual);
                if (b.size.y < 0.05f || b.size.x < 0.05f || b.size.z < 0.05f) continue;
                float score = 0f;
                // 车身长度必须沿 Z，且明显比宽和高长
                if (b.size.z < b.size.x * 1.5f || b.size.z < b.size.y * 1.5f) score -= 100f;
                Vector3 front, rear; bool hasF, hasR;
                WheelCenters(car, visual, out front, out rear, out hasF, out hasR);
                if (hasF && hasR)
                {
                    float wheelY = (front.y + rear.y) * 0.5f;
                    // 车轮中心应在车身底部附近（约总高的 23%），四轮的高度差要小
                    float hRatio = (wheelY - b.min.y) / b.size.y;
                    score -= Mathf.Abs(hRatio - 0.23f) * 40f;
                    score -= Mathf.Abs(front.y - rear.y) / b.size.y * 20f;
                    // 车头（fl/fr 前轮）在 +Z 方向
                    score += front.z > rear.z ? 12f : -12f;
                }
                else
                {
                    // 没找到轮子名字时，优先选高度最小的摆法
                    score -= b.size.y * 2f;
                }
                // 车高应明显小于车长
                if (b.size.y > b.size.x * 0.95f) score -= 6f;
                if (score > bestScore) { bestScore = score; best = cands[ci]; }
            }
            visual.transform.localRotation = best;

            // 缩放到真实车长 4.4m
            Bounds nb = CarBoundsIn(car, visual);
            if (nb.size.z > 0.05f)
            {
                float sc = 4.40f / nb.size.z;
                if (Mathf.Abs(sc - 1f) > 0.02f) visual.transform.localScale = Vector3.one * sc;
            }
            // 让底面贴地、水平中心对准原点
            Bounds fb = CarBoundsIn(car, visual);
            visual.transform.localPosition -= new Vector3(fb.center.x, fb.min.y, fb.center.z);
        }

        static Bounds CarBoundsIn(Transform space, GameObject visual)
        {
            Bounds total = new Bounds();
            bool has = false;
            Renderer[] rs = visual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null || !r.gameObject.activeInHierarchy || !r.enabled) continue;
                Bounds rb = r.bounds;
                Vector3 c = rb.center, e = rb.extents;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 corner = c + new Vector3((k & 1) == 0 ? -e.x : e.x, (k & 2) == 0 ? -e.y : e.y, (k & 4) == 0 ? -e.z : e.z);
                    Vector3 p = space.InverseTransformPoint(corner);
                    if (!has) { total = new Bounds(p, Vector3.zero); has = true; }
                    else total.Encapsulate(p);
                }
            }
            return total;
        }

        static void WheelCenters(Transform space, GameObject visual, out Vector3 front, out Vector3 rear, out bool hasF, out bool hasR)
        {
            front = rear = Vector3.zero;
            int nf = 0, nr = 0;
            Transform[] ts = visual.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < ts.Length; i++)
            {
                string n = ts[i].name.ToLowerInvariant();
                if (!n.Contains("wheel")) continue;
                Vector3 p = space.InverseTransformPoint(ts[i].position);
                if (n.Contains("_fl") || n.Contains("_fr") || n.Contains("front"))
                {
                    front += p; nf++;
                }
                else if (n.Contains("_rl") || n.Contains("_rr") || n.Contains("rear"))
                {
                    rear += p; nr++;
                }
            }
            hasF = nf > 0;
            hasR = nr > 0;
            if (hasF) front /= nf;
            if (hasR) rear /= nr;
        }

        static void ApplyRetroCarMaterials(GameObject model)
        {
            const string carRoot = "Cars/ClassicSportsCar/";
            Texture2D baseCol = Resources.Load<Texture2D>(carRoot + "body_basecolor");
            Texture2D bodyNrm = Resources.Load<Texture2D>(carRoot + "body_normal");
            Texture2D bodyMetal = Resources.Load<Texture2D>(carRoot + "body_metal");
            Texture2D tireCol = Resources.Load<Texture2D>(carRoot + "tire_color");
            Texture2D tireNrm = Resources.Load<Texture2D>(carRoot + "tire_normal");

            Material body = RetroCarLit(baseCol, bodyNrm, bodyMetal, 0.62f);
            Material tire = RetroCarLit(tireCol, tireNrm, null, 0.22f);
            Material chrome = RetroCarLit(null, null, null, 0.86f);
            if (chrome.HasProperty("_Color")) chrome.SetColor("_Color", new Color(0.78f, 0.80f, 0.84f));
            if (chrome.HasProperty("_Metallic")) chrome.SetFloat("_Metallic", 1f);
            Material cream = RetroCarLit(null, null, null, 0.58f);
            if (cream.HasProperty("_Color")) cream.SetColor("_Color", new Color(0.86f, 0.82f, 0.72f));
            if (cream.HasProperty("_Metallic")) cream.SetFloat("_Metallic", 0.15f);
            Material charcoal = RetroCarLit(null, null, null, 0.42f);
            if (charcoal.HasProperty("_Color")) charcoal.SetColor("_Color", new Color(0.09f, 0.09f, 0.10f));
            if (charcoal.HasProperty("_Metallic")) charcoal.SetFloat("_Metallic", 0.35f);
            Material glass = RetroCarGlass();

            Renderer[] rs = model.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < rs.Length; r++)
            {
                Renderer rend = rs[r];
                if (rend == null || !rend.gameObject.activeInHierarchy) continue;
                Material[] src = rend.sharedMaterials;
                Material[] dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string n = src[i] != null ? src[i].name.ToLowerInvariant() : "";
                    if (n.Contains("window") || n.Contains("glass")) dst[i] = glass;
                    else if (n.Contains("tire")) dst[i] = tire;
                    else if (n.Contains("rim") || n.Contains("hubcap")) dst[i] = chrome;
                    else if (n.Contains("white")) dst[i] = cream;
                    else if (n.Contains("body")) dst[i] = body;
                    else dst[i] = charcoal;
                }
                rend.sharedMaterials = dst;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                rend.receiveShadows = true;
            }
        }

        static Material RetroCarLit(Texture2D color, Texture2D normal, Texture2D metal, float gloss)
        {
            Shader sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Diffuse");
            Material m = new Material(sh);
            if (color != null) m.mainTexture = color;
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", 0.85f);
            }
            if (metal != null)
            {
                // 金属度贴图只提供金属通道（JPEG 无 alpha），光泽用传入的 gloss 统一控制
                m.SetTexture("_MetallicGlossMap", metal);
                m.EnableKeyword("_METALLICGLOSSMAP");
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 1f);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            }
            else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            return m;
        }

        static Material RetroCarGlass()
        {
            Shader sh = Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Transparent/Diffuse");
            Material m = new Material(sh);
            if (m.HasProperty("_Mode")) m.SetFloat("_Mode", 3f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            m.color = new Color(0.42f, 0.52f, 0.58f, 0.34f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.93f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.1f);
            return m;
        }

        static GameObject BuildCarLegacy(Transform t)
        {
            GameObject car = new GameObject("Car");
            car.transform.SetParent(t, false);

            Material paint = Pal.CarPaint;
            Material trim = Pal.CarTrim;
            Material glass = Pal.CarGlass;

            // 车身：长、低、宽臀
            Prim.Box(car.transform, new Vector3(0f, 0.62f, 0f), new Vector3(1.96f, 0.52f, 4.72f), paint, "Body");
            Prim.Box(car.transform, new Vector3(0f, 0.36f, 0f), new Vector3(1.84f, 0.30f, 4.30f), paint, "Skirt");
            Prim.Box(car.transform, new Vector3(0f, 0.95f, -0.62f), new Vector3(1.72f, 0.22f, 2.05f), paint, "CabinBase");

            // 座舱（前倾风挡 + 快背）
            Prim.Box(car.transform, new Vector3(0f, 1.18f, -0.42f), new Vector3(1.58f, 0.48f, 1.78f), paint, "Cabin");
            GameObject wind = Prim.Box(car.transform, new Vector3(0f, 1.20f, 0.72f), new Vector3(1.50f, 0.60f, 0.10f), glass, "Windshield");
            wind.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            GameObject rear = Prim.Box(car.transform, new Vector3(0f, 1.16f, -1.55f), new Vector3(1.44f, 0.46f, 0.10f), glass, "RearGlass");
            rear.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            Prim.Box(car.transform, new Vector3(0.81f, 1.16f, -0.42f), new Vector3(0.04f, 0.40f, 1.56f), glass, "SideGlassR");
            Prim.Box(car.transform, new Vector3(-0.81f, 1.16f, -0.42f), new Vector3(0.04f, 0.40f, 1.56f), glass, "SideGlassL");

            // 长引擎盖与前唇
            Prim.Box(car.transform, new Vector3(0f, 0.86f, 1.52f), new Vector3(1.78f, 0.14f, 1.66f), paint, "Hood");
            Prim.Box(car.transform, new Vector3(0f, 0.50f, 2.34f), new Vector3(1.86f, 0.24f, 0.22f), trim, "Splitter");

            // 灯带（清晨只留一点微光）
            Prim.Box(car.transform, new Vector3(0.62f, 0.74f, 2.32f), new Vector3(0.56f, 0.06f, 0.08f), Pal.CarLightF, "HeadR");
            Prim.Box(car.transform, new Vector3(-0.62f, 0.74f, 2.32f), new Vector3(0.56f, 0.06f, 0.08f), Pal.CarLightF, "HeadL");
            Prim.Glow(car.transform, new Vector3(0.62f, 0.74f, 2.36f), new Vector2(1.2f, 0.45f), Quaternion.identity, Pal.GlowWhite);
            Prim.Glow(car.transform, new Vector3(-0.62f, 0.74f, 2.36f), new Vector2(1.2f, 0.45f), Quaternion.identity, Pal.GlowWhite);
            for (int i = -1; i <= 1; i += 2)
            {
                GameObject hl = new GameObject("Headlight");
                hl.transform.SetParent(car.transform, false);
                hl.transform.localPosition = new Vector3(i * 0.62f, 0.74f, 2.36f);
                hl.transform.localRotation = Quaternion.Euler(2.5f, i * -2f, 0f);
                Light l = hl.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = new Color(1f, 0.95f, 0.86f);
                l.range = 26f;
                l.spotAngle = 40f;
                l.intensity = 0.45f;
                l.shadows = LightShadows.None;
            }
            Prim.Box(car.transform, new Vector3(0f, 0.80f, -2.36f), new Vector3(1.60f, 0.05f, 0.06f), Pal.CarLightR, "TailBar");
            Prim.Glow(car.transform, new Vector3(0f, 0.80f, -2.40f), new Vector2(2.2f, 0.42f), Quaternion.identity, Pal.GlowRed);

            // 侧裙光缝
            Prim.Glow(car.transform, new Vector3(0.99f, 0.52f, 0f), new Vector2(4.2f, 0.12f), Quaternion.Euler(0f, 0f, 90f), Pal.GlowCyan);
            Prim.Glow(car.transform, new Vector3(-0.99f, 0.52f, 0f), new Vector2(4.2f, 0.12f), Quaternion.Euler(0f, 0f, 90f), Pal.GlowCyan);

            // 轮
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.92f : 0.92f;
                float z = i < 2 ? 1.48f : -1.52f;
                GameObject wheel = Prim.Cyl(car.transform, new Vector3(x, 0.42f, z), 0.42f, 0.26f, Pal.BlackMatte);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Prim.NoCollider(wheel);
                GameObject hub = Prim.Cyl(car.transform, new Vector3(x * 1.02f, 0.42f, z), 0.20f, 0.29f, trim);
                hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Prim.NoCollider(hub);
            }

            AddCarDetail(car.transform, trim, glass, paint);

            // 车内剪影
            GameObject drv = Figures.Driver(car.transform, new Vector3(-0.42f, 0.62f, -0.38f));
            drv.transform.localRotation = Quaternion.Euler(0f, 4f, 0f);

            // 碰撞体（供玩家贴近）
            BoxCollider bc = car.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.8f, 0f);
            bc.size = new Vector3(2.0f, 1.5f, 4.8f);

            return car;
        }

        /// <summary>DB7 式的长车头、宽臀、快背，以及一点不属于这个年代的车内读数。</summary>
        static void AddCarDetail(Transform car, Material trim, Material glass, Material paint)
        {
            // 快背：三段下沉的车顶
            Prim.Box(car.transform, new Vector3(0f, 1.425f, -0.60f), new Vector3(1.50f, 0.05f, 1.62f), paint, "RoofPanel");
            GameObject f1 = Prim.Box(car.transform, new Vector3(0f, 1.395f, -1.28f), new Vector3(1.46f, 0.05f, 0.56f), paint, "Fastback1");
            f1.transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
            GameObject f2 = Prim.Box(car.transform, new Vector3(0f, 1.325f, -1.60f), new Vector3(1.38f, 0.05f, 0.38f), paint, "Fastback2");
            f2.transform.localRotation = Quaternion.Euler(-17f, 0f, 0f);
            GameObject f3 = Prim.Box(car.transform, new Vector3(0f, 1.235f, -1.86f), new Vector3(1.22f, 0.05f, 0.28f), paint, "Fastback3");
            f3.transform.localRotation = Quaternion.Euler(-26f, 0f, 0f);

            // 悬浮车顶的冷光缝
            Prim.Box(car.transform, new Vector3(0.745f, 1.398f, -0.60f), new Vector3(0.025f, 0.018f, 1.60f), Pal.GlowCyan, "RoofGlowR");
            Prim.Box(car.transform, new Vector3(-0.745f, 1.398f, -0.60f), new Vector3(0.025f, 0.018f, 1.60f), Pal.GlowCyan, "RoofGlowL");

            // 宽臀与前后翼子板
            Prim.Box(car.transform, new Vector3(0.82f, 0.79f, -1.52f), new Vector3(0.42f, 0.38f, 1.55f), paint, "HaunchR");
            Prim.Box(car.transform, new Vector3(-0.82f, 0.79f, -1.52f), new Vector3(0.42f, 0.38f, 1.55f), paint, "HaunchL");
            Prim.Box(car.transform, new Vector3(0.86f, 0.81f, 1.46f), new Vector3(0.32f, 0.26f, 1.34f), paint, "FenderR");
            Prim.Box(car.transform, new Vector3(-0.86f, 0.81f, 1.46f), new Vector3(0.32f, 0.26f, 1.34f), paint, "FenderL");

            // 前格栅
            Prim.Box(car.transform, new Vector3(0f, 0.57f, 2.38f), new Vector3(1.18f, 0.20f, 0.05f), Pal.BlackMatte, "Grille");
            for (int i = 0; i < 7; i++)
            {
                float x = -0.45f + i * 0.15f;
                Prim.Box(car.transform, new Vector3(x, 0.57f, 2.405f), new Vector3(0.025f, 0.16f, 0.03f), Pal.Bronze, "GrilleSlat");
            }
            Prim.Box(car.transform, new Vector3(0f, 0.70f, 2.405f), new Vector3(1.19f, 0.022f, 0.02f), Pal.GlowCyan, "GrilleGlow");

            // 轮拱压条
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.985f : 0.985f;
                float z = i < 2 ? 1.48f : -1.52f;
                Prim.Box(car.transform, new Vector3(x, 0.845f, z), new Vector3(0.035f, 0.055f, 1.02f), trim, "ArchTrim");
            }

            // 侧鳃、门缝、把手
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.992f;
                for (int i = 0; i < 3; i++)
                    Prim.Box(car.transform, new Vector3(x, 0.82f - i * 0.045f, 1.02f - i * 0.035f), new Vector3(0.018f, 0.028f, 0.24f), Pal.BronzeDark, "Vent");
                Prim.Box(car.transform, new Vector3(x, 0.66f, 0.92f), new Vector3(0.018f, 0.58f, 0.022f), trim, "DoorSeamF");
                Prim.Box(car.transform, new Vector3(x, 0.66f, -0.38f), new Vector3(0.018f, 0.56f, 0.022f), trim, "DoorSeamR");
                Prim.Box(car.transform, new Vector3(x, 0.92f, -0.12f), new Vector3(0.028f, 0.03f, 0.18f), Pal.Bronze, "Handle");
            }

            // 尾部：小鸭尾、牌照、排气
            Prim.Box(car.transform, new Vector3(0f, 1.16f, -2.06f), new Vector3(1.52f, 0.045f, 0.20f), paint, "Ducktail");
            Prim.Box(car.transform, new Vector3(0f, 0.55f, -2.405f), new Vector3(0.44f, 0.14f, 0.02f), Pal.Lit(new Color(0.74f, 0.72f, 0.63f), 0.35f, 0f), "Plate");
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject pipe = Prim.Cyl(car.transform, new Vector3(side * 0.54f, 0.35f, -2.36f), 0.070f, 0.18f, Pal.BronzeDark);
                pipe.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // 座舱内的仪表读数（为结局留的伏笔）
            GameObject readout = new GameObject("SeedReadout");
            readout.transform.SetParent(car.transform, false);
            readout.transform.localPosition = new Vector3(0f, 1.03f, 0.30f);
            readout.transform.localRotation = Quaternion.Euler(2f, 180f, 0f);
            TextMesh tm = readout.AddComponent<TextMesh>();
            tm.text = "SIM // SEED 0041";
            tm.fontSize = 44;
            tm.characterSize = 0.0065f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.55f, 0.92f, 1f, 0.85f);
            Prim.Glow(car.transform, new Vector3(0f, 1.035f, 0.315f), new Vector2(0.52f, 0.075f), Quaternion.Euler(0f, 180f, 0f), Pal.GlowCyan);
            Prim.Glow(car.transform, new Vector3(0f, 1.02f, 0.62f), new Vector2(1.28f, 0.10f), Quaternion.Euler(0f, 180f, 0f), Pal.GlowCyan);
            Prim.Box(car.transform, new Vector3(0f, 1.00f, 0.58f), new Vector3(1.34f, 0.07f, 0.10f), glass, "DashGlass");
        }
    }
}
