using UnityEngine;

namespace Silence
{
    /// <summary>
    /// 写实向的程序化人体：不用方块堆剪影，而是按真实骨骼比例做椭圆体量，
    /// 五官单独建模（颅骨、颧骨、下颌、鼻梁/鼻翼、眼白/虹膜/瞳孔、眼睑、唇、耳），
    /// 衣物分层（胸衣、纱裙、手套、珍珠、翻领、领结）。
    /// 所有部件都不带碰撞体：人物网格一旦参与物理，会把 CharacterController 顶死。
    /// </summary>
    public static class FigMat
    {
        public static Material SkinF, SkinM, SkinWarm, Lip, HairBlond, HairDark, BrowDark, EyeWhite, IrisBlue, Pupil, Pearl, Velvet, Tulle, Satin, Wool, Canvas, Leather, Shirt, Boots, Gold;

        public static void Init()
        {
            if (SkinF != null) return;
            if (Pal.GlowWhite == null) Pal.Init();
            SkinF = Pal.Lit(new Color(0.80f, 0.65f, 0.575f), 0.30f, 0f);
            SkinM = Pal.Lit(new Color(0.70f, 0.545f, 0.465f), 0.26f, 0f);
            SkinWarm = Pal.Lit(new Color(0.78f, 0.56f, 0.485f), 0.32f, 0f);
            Lip = Pal.Lit(new Color(0.53f, 0.235f, 0.215f), 0.55f, 0f);
            HairBlond = Pal.Lit(new Color(0.66f, 0.525f, 0.335f), 0.52f, 0.05f);
            HairDark = Pal.Lit(new Color(0.115f, 0.085f, 0.068f), 0.46f, 0.02f);
            BrowDark = Pal.Lit(new Color(0.10f, 0.075f, 0.058f), 0.25f, 0f);
            EyeWhite = Pal.Lit(new Color(0.86f, 0.845f, 0.82f), 0.78f, 0f);
            IrisBlue = Pal.Lit(new Color(0.24f, 0.35f, 0.36f), 0.85f, 0f);
            Pupil = Pal.Lit(new Color(0.02f, 0.02f, 0.022f), 0.85f, 0f);
            Pearl = Pal.Lit(new Color(0.90f, 0.885f, 0.845f), 0.92f, 0.05f);
            Velvet = Pal.Lit(new Color(0.045f, 0.042f, 0.048f), 0.34f, 0f);
            Tulle = Pal.Lit(new Color(0.83f, 0.805f, 0.755f), 0.18f, 0f);
            Satin = Pal.Lit(new Color(0.055f, 0.052f, 0.058f), 0.62f, 0.10f);
            Wool = Pal.Lit(new Color(0.135f, 0.128f, 0.120f), 0.20f, 0f);
            Canvas = Pal.Lit(new Color(0.255f, 0.225f, 0.185f), 0.16f, 0f);
            Leather = Pal.Lit(new Color(0.165f, 0.115f, 0.082f), 0.34f, 0f);
            Shirt = Pal.Lit(new Color(0.86f, 0.845f, 0.805f), 0.24f, 0f);
            Boots = Pal.Lit(new Color(0.075f, 0.065f, 0.058f), 0.30f, 0f);
            Gold = Pal.Lit(new Color(0.62f, 0.50f, 0.26f), 0.72f, 0.75f);
        }
    }

    /// <summary>旧版程序化人体（保留作备用与供 Figures.Man 复用头部构件；游戏内已改用 Rocketbox 写实角色）。</summary>
    public class LegacyPlayerFigure
    {
        public Transform Root;
        public bool Talking;       // 对话时由 Cinematics 打开：头会点、手动、身体轻晃
        Transform _visual;
        Transform _legL, _legR;
        Transform _armL, _armR;
        Transform _head;
        Light _lantern;
        Transform _lanternGlow;
        float _phase;
        float _crouchK;
        Quaternion _bodyRot = Quaternion.identity;
        float _talkW;
        float _talkT;
        float _landDip;

        public static LegacyPlayerFigure Build(Transform parent, Vector3 localPos)
        {
            FigMat.Init();
            LegacyPlayerFigure f = new LegacyPlayerFigure();

            GameObject root = new GameObject("PlayerFigure");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            f.Root = root.transform;

            GameObject vis = new GameObject("Visual");
            vis.transform.SetParent(root.transform, false);
            f._visual = vis.transform;

            Material coat = FigMat.Wool;
            Material canvas = FigMat.Canvas;
            Material leather = FigMat.Leather;
            Material boots = FigMat.Boots;
            Material trousers = Pal.Lit(new Color(0.16f, 0.145f, 0.125f), 0.12f, 0f);

            // ---- 腿：髋 0.96 / 膝 0.52 / 踝 0.10 ----
            f._legL = Leg(vis.transform, new Vector3(-0.095f, 0.96f, 0f), trousers, boots);
            f._legR = Leg(vis.transform, new Vector3(0.095f, 0.96f, 0f), trousers, boots);

            // ---- 骨盆 / 腰 / 胸 ----
            Ell(vis.transform, new Vector3(0f, 1.00f, 0f), new Vector3(0.345f, 0.20f, 0.235f), trousers, "Hips");
            Ell(vis.transform, new Vector3(0f, 1.13f, 0.004f), new Vector3(0.315f, 0.19f, 0.215f), coat, "Waist");
            Ell(vis.transform, new Vector3(0f, 1.33f, 0.006f), new Vector3(0.405f, 0.30f, 0.245f), coat, "Ribcage");
            Ell(vis.transform, new Vector3(0f, 1.455f, 0.004f), new Vector3(0.44f, 0.14f, 0.235f), coat, "ShoulderMass");
            Prim.Box(vis.transform, new Vector3(0f, 1.075f, 0f), new Vector3(0.325f, 0.055f, 0.24f), leather, "Belt");
            Prim.Box(vis.transform, new Vector3(0f, 1.075f, 0.124f), new Vector3(0.07f, 0.05f, 0.018f), FigMat.Gold, "Buckle");

            // 长外套下摆（前后两片，走路时会分开）
            Prim.Box(vis.transform, new Vector3(0f, 0.80f, -0.10f), new Vector3(0.37f, 0.52f, 0.045f), coat, "CoattailBack");
            Prim.Box(vis.transform, new Vector3(-0.135f, 0.80f, 0.095f), new Vector3(0.14f, 0.50f, 0.04f), coat, "CoattailL");
            Prim.Box(vis.transform, new Vector3(0.135f, 0.80f, 0.095f), new Vector3(0.14f, 0.50f, 0.04f), coat, "CoattailR");
            // 斜挎带与皮包
            GameObject strap = Prim.Box(vis.transform, new Vector3(0f, 1.20f, 0.02f), new Vector3(0.03f, 0.66f, 0.24f), leather, "Strap");
            strap.transform.localRotation = Quaternion.Euler(0f, 0f, 34f);
            Prim.Box(vis.transform, new Vector3(0.19f, 0.94f, -0.12f), new Vector3(0.20f, 0.20f, 0.11f), leather, "Satchel");
            Prim.Box(vis.transform, new Vector3(0.19f, 1.035f, -0.10f), new Vector3(0.21f, 0.045f, 0.12f), Pal.Lit(new Color(0.11f, 0.08f, 0.06f), 0.22f, 0f), "SatchelFlap");

            // ---- 手臂 ----
            f._armL = Arm(vis.transform, new Vector3(-0.225f, 1.455f, 0f), coat, leather, -1f);
            f._armR = Arm(vis.transform, new Vector3(0.225f, 1.455f, 0f), coat, leather, 1f);

            // ---- 颈、围巾、头 ----
            Prim.Cyl(vis.transform, new Vector3(0f, 1.545f, 0f), 0.055f, 0.09f, FigMat.SkinM, "Neck");
            Ell(vis.transform, new Vector3(0f, 1.50f, 0.005f), new Vector3(0.20f, 0.075f, 0.19f), canvas, "Scarf");
            Prim.Box(vis.transform, new Vector3(0.02f, 1.44f, 0.10f), new Vector3(0.075f, 0.13f, 0.03f), canvas, "ScarfTail");

            f._head = new GameObject("Head").transform;
            f._head.SetParent(vis.transform, false);
            f._head.localPosition = new Vector3(0f, 1.655f, 0f);
            HeadOn(f._head, FigMat.HairDark);

            // 兜帽（后颈堆叠，不遮脸）
            Ell(vis.transform, new Vector3(0f, 1.545f, -0.115f), new Vector3(0.27f, 0.17f, 0.14f), coat, "HoodDown");
            Prim.Box(vis.transform, new Vector3(0f, 1.30f, -0.145f), new Vector3(0.34f, 0.30f, 0.05f), coat, "HoodBack");

            // ---- 提灯 ----
            GameObject lantern = new GameObject("Lantern");
            lantern.transform.SetParent(f.Root, false);
            lantern.transform.localPosition = new Vector3(0.30f, 0.98f, 0.12f);
            f._lanternGlow = lantern.transform;
            Prim.Box(lantern.transform, Vector3.zero, new Vector3(0.075f, 0.11f, 0.075f), Pal.BronzeDark, "LanternBody");
            Prim.Glow(lantern.transform, Vector3.zero, new Vector2(0.55f, 0.55f), Quaternion.identity, Pal.GlowWarm);
            GameObject lightGO = new GameObject("LanternLight");
            lightGO.transform.SetParent(lantern.transform, false);
            Light l = lightGO.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.74f, 0.46f);
            l.range = 12f;
            l.intensity = 2.1f;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            f._lantern = l;

            // 人物属于玩家层：既避免相机被自身挡住，也保证不参与世界射线
            Prim.SetLayer(root, 10);
            Prim.StripColliders(root);
            return f;
        }

        static Transform Leg(Transform parent, Vector3 hip, Material trousers, Material boots)
        {
            GameObject pivot = new GameObject("LegPivot");
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = hip;

            Prim.Cyl(pivot.transform, new Vector3(0f, -0.215f, 0f), 0.082f, 0.44f, trousers, "Thigh");
            Prim.Sph(pivot.transform, new Vector3(0f, -0.44f, 0.004f), 0.077f, trousers, "Knee");
            Prim.Cyl(pivot.transform, new Vector3(0f, -0.645f, 0.006f), 0.068f, 0.41f, trousers, "Calf");
            Prim.Box(pivot.transform, new Vector3(0f, -0.87f, 0.035f), new Vector3(0.135f, 0.105f, 0.265f), boots, "Boot");
            Prim.Box(pivot.transform, new Vector3(0f, -0.925f, 0.105f), new Vector3(0.125f, 0.045f, 0.175f), boots, "BootToe");
            return pivot.transform;
        }

        static Transform Arm(Transform parent, Vector3 shoulder, Material coat, Material glove, float side)
        {
            GameObject pivot = new GameObject("ArmPivot");
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = shoulder;

            Prim.Cyl(pivot.transform, new Vector3(0f, -0.155f, 0f), 0.063f, 0.30f, coat, "UpperArm");
            Prim.Sph(pivot.transform, new Vector3(0f, -0.305f, 0.002f), 0.058f, coat, "Elbow");
            Prim.Cyl(pivot.transform, new Vector3(0f, -0.45f, 0.006f), 0.052f, 0.29f, coat, "Forearm");
            Prim.Box(pivot.transform, new Vector3(0f, -0.575f, 0.01f), new Vector3(0.045f, 0.075f, 0.052f), glove, "Cuff");
            Ell(pivot.transform, new Vector3(0f, -0.645f, 0.014f), new Vector3(0.072f, 0.105f, 0.098f), FigMat.SkinM, "Hand");
            // 自然下垂时手臂略微外张
            pivot.transform.localRotation = Quaternion.Euler(0f, 0f, side * 4f);
            return pivot.transform;
        }

        /// <summary>男性头部（詹姆斯·斯图尔特式的长脸、宽额、直鼻、薄唇、深色侧分背头）。</summary>
        internal static void HeadOn(Transform h, Material hair)
        {
            Material skin = FigMat.SkinM;

            // 简约头部：颅骨 + 下颌 + 楔形鼻，不做写实五官
            Ell(h, new Vector3(0f, 0.004f, -0.004f), new Vector3(0.170f, 0.212f, 0.188f), skin, "Head");
            Ell(h, new Vector3(0f, -0.064f, 0.026f), new Vector3(0.128f, 0.108f, 0.132f), skin, "Jaw");
            GameObject nose = Prim.Box(h, new Vector3(0f, -0.012f, 0.090f), new Vector3(0.030f, 0.060f, 0.030f), skin, "Nose");
            nose.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Prim.Box(h, new Vector3(0f, 0.046f, 0.090f), new Vector3(0.098f, 0.010f, 0.010f), FigMat.HairDark, "Brow");

            // 深色短发：帽状 + 后脑
            Ell(h, new Vector3(0f, 0.062f, -0.008f), new Vector3(0.178f, 0.118f, 0.192f), hair, "Hair");
            Ell(h, new Vector3(0f, 0.006f, -0.072f), new Vector3(0.172f, 0.146f, 0.088f), hair, "HairBack");
        }

        internal static GameObject Ell(Transform p, Vector3 pos, Vector3 size, Material mat, string name)
        {
            GameObject g = Prim.Sph(p, pos, 0.5f, mat, name);
            g.transform.localScale = size;
            return g;
        }

        public void SnapRoot(Vector3 pos, bool crouch)
        {
            if (Root == null) return;
            Root.position = pos;
        }

        public void Animate(Vector3 feetPos, float rate, bool crouch, bool grounded, float dt)
        {
            if (Root == null) return;
            Root.position = feetPos;

            _crouchK = Mathf.MoveTowards(_crouchK, crouch ? 1f : 0f, dt * 6f);
            float speedK = Mathf.Clamp01(rate);
            float sprintK = Mathf.Clamp01((rate - 1.0f) / 0.75f);      // 走=0，冲刺≈1
            float tw = Mathf.MoveTowards(_talkW, Talking ? 1f : 0f, dt * 3.5f);
            _talkW = tw;
            if (tw > 0.001f) _talkT += dt;

            // 步频跟着速度走：走 → 小跑 → 冲刺逐渐加快
            float strideSpeed = grounded ? (1.5f + speedK * 5.6f + sprintK * 2.6f) : 1.0f;
            _phase += dt * strideSpeed;

            float s = Mathf.Sin(_phase);
            float c = Mathf.Cos(_phase);
            float stride = (24f + speedK * 32f) * Mathf.Lerp(1f, 0.5f, _crouchK);

            float legL = 0f, legR = 0f, armL = 0f, armR = 0f, armOut = 6f;
            float bobY = 0f, leanX = 0f, leanZ = 0f, twistY = 0f;
            float headX = 0f, headY = 0f, headZ = 0f;

            if (tw > 0.5f)
            {
                // ---- 对话姿态：偶尔点头、抬手比划、身体轻晃（对话时不动腿） ----
                float w = tw;
                float nod = Mathf.Sin(_talkT * 3.0f) * 4.5f + Mathf.Sin(_talkT * 5.3f) * 1.4f;
                headX = nod * w;
                headY = Mathf.Sin(_talkT * 1.3f) * 4.0f * w;
                headZ = Mathf.Sin(_talkT * 1.9f + 0.6f) * 2.2f * w;
                armL = -6f - Mathf.Max(0f, Mathf.Sin(_talkT * 2.5f)) * 24f * w;
                armR = -6f - Mathf.Max(0f, Mathf.Sin(_talkT * 2.1f + 1.8f)) * 30f * w;
                armOut = 6f + 5f * w;
                leanX = 2f + Mathf.Sin(_talkT * 1.1f) * 1.2f * w;
                leanZ = Mathf.Sin(_talkT * 0.8f) * 1.2f * w;
                twistY = Mathf.Sin(_talkT * 0.9f) * 3.0f * w;
                bobY = Mathf.Sin(_talkT * 1.4f) * 0.006f * w;
            }
            else if (grounded && speedK > 0.04f)
            {
                legL = s * stride;
                legR = -s * stride;
                armL = -6f - s * stride * (0.62f + 0.18f * sprintK);
                armR = -6f + s * stride * (0.62f + 0.18f * sprintK);
                armOut = 6f + sprintK * 5f;
                bobY = Mathf.Abs(c) * (0.018f + 0.024f * speedK) - _landDip;
                leanX = 3.5f + sprintK * 8.5f + _crouchK * 9f;      // 前倾：走一点、冲刺更多、蹲伏更低
                leanZ = s * (1.2f + 1.4f * speedK);
                twistY = s * (2.5f + 4.0f * speedK);
                headX = -leanX * 0.5f + Mathf.Sin(_phase * 2f) * 1.2f;
                headY = -twistY * 0.5f;
            }
            else if (grounded)
            {
                // 站立：呼吸起伏与重心轻晃
                float br = Mathf.Sin(Time.time * 1.6f);
                armL = br * 1.8f - 2f;
                armR = -br * 1.8f - 2f;
                armOut = 6f + br * 0.8f;
                leanX = 1.5f + _crouchK * 7f;
                headX = Mathf.Sin(Time.time * 0.5f) * 1.6f;
                headY = Mathf.Sin(Time.time * 0.33f + 0.7f) * 3.5f;
                bobY = br * 0.007f - _landDip;
            }
            else
            {
                // 腾空：一腿前一腿后、手臂略抬
                legL = -20f;
                legR = 15f;
                armL = -24f;
                armR = -24f;
                armOut = 16f;
                leanX = 4f;
            }

            _landDip = Mathf.MoveTowards(_landDip, 0f, dt * 0.9f);

            float k = 1f - Mathf.Exp(-12f * dt);
            _legL.localRotation = Quaternion.Slerp(_legL.localRotation, Quaternion.Euler(legL, 0f, -1.5f), k);
            _legR.localRotation = Quaternion.Slerp(_legR.localRotation, Quaternion.Euler(legR, 0f, 1.5f), k);
            _armL.localRotation = Quaternion.Slerp(_armL.localRotation, Quaternion.Euler(armL, 0f, armOut), k);
            _armR.localRotation = Quaternion.Slerp(_armR.localRotation, Quaternion.Euler(armR, 0f, -armOut), k);
            _head.localRotation = Quaternion.Slerp(_head.localRotation, Quaternion.Euler(headX, headY, headZ), k);

            _bodyRot = Quaternion.Slerp(_bodyRot, Quaternion.Euler(leanX, twistY, leanZ), k);
            _visual.localRotation = _bodyRot;
            _visual.localScale = new Vector3(Mathf.Lerp(1f, 1.05f, _crouchK), Mathf.Lerp(1f, 0.80f, _crouchK), 1f);
            _visual.localPosition = new Vector3(0f, Mathf.Clamp(bobY, -0.12f, 0.08f), 0f);

            if (_lantern != null)
            {
                float flicker = 0.85f + Mathf.PerlinNoise(Time.time * 3.1f, 0.2f) * 0.3f;
                _lantern.intensity = Mathf.Lerp(_lantern.intensity, 1.45f * flicker, dt * 6f);
            }
        }

        /// <summary>落地时给一个缓冲下蹲（由 PlayerController 在重落地时调用）。</summary>
        public void LandDip(float depth)
        {
            _landDip = Mathf.Max(_landDip, depth);
        }

        public void SetLantern(bool on)
        {
            if (_lantern != null) _lantern.enabled = on;
            if (_lanternGlow != null)
            {
                Renderer[] rs = _lanternGlow.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < rs.Length; i++) rs[i].enabled = on;
            }
        }
    }

    public static class Figures
    {
        static GameObject Ell(Transform p, Vector3 pos, Vector3 size, Material mat, string name)
        {
            GameObject g = Prim.Sph(p, pos, 0.5f, mat, name);
            g.transform.localScale = size;
            return g;
        }

        /// <summary>薇拉：格蕾丝·凯利式的金色波波头、黑色天鹅绒胸衣与象牙色纱裙、长手套与珍珠。</summary>
        public static GameObject Vera(Transform parent, Vector3 localPos, Vector3 euler)
        {
            FigMat.Init();
            Material skin = FigMat.SkinF;
            Material hair = FigMat.HairBlond;
            Material velvet = FigMat.Velvet;
            Material tulle = FigMat.Tulle;
            Material glove = Pal.Lit(new Color(0.87f, 0.855f, 0.815f), 0.40f, 0f);

            GameObject root = new GameObject("Vera");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(euler);

            // ---- 鞋 ----
            Prim.Box(root.transform, new Vector3(-0.065f, 0.030f, 0.055f), new Vector3(0.085f, 0.060f, 0.225f), velvet, "ShoeL");
            Prim.Box(root.transform, new Vector3(0.065f, 0.030f, 0.055f), new Vector3(0.085f, 0.060f, 0.225f), velvet, "ShoeR");
            Ell(root.transform, new Vector3(-0.065f, 0.022f, 0.155f), new Vector3(0.075f, 0.045f, 0.060f), velvet, "ToeL");
            Ell(root.transform, new Vector3(0.065f, 0.022f, 0.155f), new Vector3(0.075f, 0.045f, 0.060f), velvet, "ToeR");

            // ---- 纱裙：四层钟形，越往下越宽 ----
            float[] radii = new float[] { 0.135f, 0.185f, 0.235f, 0.285f };
            float[] yTop = new float[] { 0.95f, 0.74f, 0.50f, 0.26f };
            float[] yBot = new float[] { 0.74f, 0.50f, 0.26f, 0.075f };
            for (int i = 0; i < 4; i++)
            {
                float h = yTop[i] - yBot[i];
                Material m = i % 2 == 0 ? tulle : Pal.Lit(new Color(0.80f, 0.775f, 0.725f), 0.16f, 0f);
                Prim.Cyl(root.transform, new Vector3(0f, yBot[i] + h * 0.5f, 0f), radii[i], h, m, "Tulle" + i);
                // 下摆褶边
                Prim.Cyl(root.transform, new Vector3(0f, yBot[i] + 0.012f, 0f), radii[i] + 0.006f, 0.024f, Pal.Lit(new Color(0.88f, 0.865f, 0.825f), 0.22f, 0f), "Hem" + i);
            }
            // 竖向褶：让裙面不是光滑圆柱
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                float r = 0.205f;
                GameObject pleat = Prim.Box(root.transform,
                    new Vector3(Mathf.Sin(a) * r, 0.52f, Mathf.Cos(a) * r),
                    new Vector3(0.028f, 0.90f, 0.012f), Pal.Lit(new Color(0.90f, 0.885f, 0.845f), 0.14f, 0f), "Pleat");
                pleat.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, -6f);
            }

            // ---- 腰臀与黑色胸衣 ----
            Ell(root.transform, new Vector3(0f, 0.985f, 0f), new Vector3(0.275f, 0.175f, 0.195f), velvet, "Hips");
            Ell(root.transform, new Vector3(0f, 1.105f, 0f), new Vector3(0.230f, 0.180f, 0.172f), velvet, "Waist");
            Prim.Box(root.transform, new Vector3(0f, 1.115f, 0f), new Vector3(0.238f, 0.040f, 0.180f), FigMat.Satin, "Sash");
            Ell(root.transform, new Vector3(0f, 1.255f, 0.004f), new Vector3(0.300f, 0.200f, 0.185f), velvet, "Bodice");
            Ell(root.transform, new Vector3(0f, 1.375f, 0.006f), new Vector3(0.355f, 0.115f, 0.180f), velvet, "Bust");
            // 领口露出的皮肤与 V 形开口
            Ell(root.transform, new Vector3(0f, 1.415f, 0.038f), new Vector3(0.200f, 0.090f, 0.095f), skin, "Décolletage");
            GameObject vneck = Prim.Box(root.transform, new Vector3(0f, 1.335f, 0.088f), new Vector3(0.085f, 0.115f, 0.02f), skin, "VNeck");
            vneck.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            // 肩带
            Prim.Box(root.transform, new Vector3(-0.098f, 1.425f, 0.02f), new Vector3(0.036f, 0.055f, 0.150f), velvet, "StrapL");
            Prim.Box(root.transform, new Vector3(0.098f, 1.425f, 0.02f), new Vector3(0.036f, 0.055f, 0.150f), velvet, "StrapR");

            // ---- 手臂：裸上臂 + 长手套 ----
            ArmSlim(root.transform, -0.180f, 0.255f, 1.40f, -1f, skin, glove);
            ArmSlim(root.transform, 0.180f, 0.255f, 1.40f, 1f, skin, glove);

            // ---- 颈、头 ----
            Prim.Cyl(root.transform, new Vector3(0f, 1.475f, 0f), 0.042f, 0.085f, skin, "Neck");
            Transform head = new GameObject("VeraHead").transform;
            head.SetParent(root.transform, false);
            head.localPosition = new Vector3(0f, 1.605f, 0f);
            BuildFemaleHead(head);

            // ---- 珍珠项链与耳坠 ----
            for (int i = 0; i < 15; i++)
            {
                float a = Mathf.Lerp(-96f, 96f, i / 14f) * Mathf.Deg2Rad;
                float px = Mathf.Sin(a) * 0.062f;
                float pz = 0.055f - Mathf.Cos(a) * 0.020f;
                float py = 1.438f + Mathf.Cos(a) * 0.012f - Mathf.Abs(Mathf.Sin(a)) * 0.030f;
                Prim.Sph(root.transform, new Vector3(px, py, pz), 0.0115f, FigMat.Pearl, "Pearl");
            }
            Prim.Sph(root.transform, new Vector3(-0.070f, 1.575f, 0.006f), 0.011f, FigMat.Pearl, "EarringL");
            Prim.Sph(root.transform, new Vector3(0.070f, 1.575f, 0.006f), 0.011f, FigMat.Pearl, "EarringR");

            // 站姿：双手在身前交叠
            Transform armL = root.transform.Find("ArmL");
            Transform armR = root.transform.Find("ArmR");
            if (armL != null) armL.localRotation = Quaternion.Euler(-34f, 0f, 22f);
            if (armR != null) armR.localRotation = Quaternion.Euler(-38f, 0f, -26f);

            Prim.SetLayer(root, 2);
            Prim.StripColliders(root);

            VeraGaze gaze = root.AddComponent<VeraGaze>();
            gaze.Head = head;
            return root;
        }

        static void ArmSlim(Transform root, float x, float y, float shoulderY, float side, Material skin, Material glove)
        {
            GameObject arm = new GameObject(side < 0 ? "ArmL" : "ArmR");
            arm.transform.SetParent(root, false);
            arm.transform.localPosition = new Vector3(x, shoulderY, 0.006f);
            // 上臂（裸露）
            Prim.Cyl(arm.transform, new Vector3(0f, -0.115f, 0f), 0.036f, 0.22f, skin, "UpperArm");
            Prim.Sph(arm.transform, new Vector3(0f, -0.225f, 0.002f), 0.034f, skin, "Elbow");
            // 长手套
            Prim.Cyl(arm.transform, new Vector3(0f, -0.345f, 0.004f), 0.031f, 0.235f, glove, "GloveForearm");
            Prim.Cyl(arm.transform, new Vector3(0f, -0.222f, 0.004f), 0.033f, 0.030f, glove, "GloveCuff");
            Ell(arm.transform, new Vector3(0f, -0.475f, 0.012f), new Vector3(0.052f, 0.080f, 0.070f), glove, "Hand");
        }

        /// <summary>女性头部：格蕾丝·凯利式的鹅蛋脸、金色下巴长度波波头。</summary>
        static void BuildFemaleHead(Transform h)
        {
            Material skin = FigMat.SkinF;
            Material hair = FigMat.HairBlond;

            // 简约女性头部：颅骨 + 下颌 + 楔形鼻，不做写实五官
            Ell(h, new Vector3(0f, 0.004f, -0.004f), new Vector3(0.152f, 0.200f, 0.176f), skin, "Head");
            Ell(h, new Vector3(0f, -0.060f, 0.024f), new Vector3(0.114f, 0.100f, 0.122f), skin, "Jaw");
            GameObject nose = Prim.Box(h, new Vector3(0f, -0.010f, 0.084f), new Vector3(0.024f, 0.054f, 0.026f), skin, "Nose");
            nose.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Prim.Box(h, new Vector3(0f, 0.044f, 0.084f), new Vector3(0.082f, 0.008f, 0.008f), hair, "Brow");

            // 金色头发：贴合的发帽 + 后脑发髻
            Ell(h, new Vector3(0f, 0.046f, -0.014f), new Vector3(0.164f, 0.128f, 0.176f), hair, "HairCap");
            Ell(h, new Vector3(0f, 0.012f, -0.084f), new Vector3(0.104f, 0.100f, 0.090f), hair, "Bun");
        }

        /// <summary>男主（立于门口/车旁）：深色晚礼服、白衬衫、黑领结，斯图尔特式侧分背头。</summary>
        public static GameObject Man(Transform parent, Vector3 localPos, Vector3 euler)
        {
            FigMat.Init();
            GameObject root = new GameObject("Man");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(euler);

            Material suit = FigMat.Satin;
            Material shirt = FigMat.Shirt;
            Material skin = FigMat.SkinM;

            // 腿与鞋
            Prim.Cyl(root.transform, new Vector3(-0.09f, 0.53f, 0f), 0.078f, 0.94f, suit, "LegL");
            Prim.Cyl(root.transform, new Vector3(0.09f, 0.53f, 0f), 0.078f, 0.94f, suit, "LegR");
            Prim.Box(root.transform, new Vector3(-0.09f, 0.045f, 0.05f), new Vector3(0.12f, 0.08f, 0.27f), FigMat.Boots, "ShoeL");
            Prim.Box(root.transform, new Vector3(0.09f, 0.045f, 0.05f), new Vector3(0.12f, 0.08f, 0.27f), FigMat.Boots, "ShoeR");

            // 躯干
            Ell(root.transform, new Vector3(0f, 1.08f, 0f), new Vector3(0.355f, 0.26f, 0.235f), suit, "Waist");
            Ell(root.transform, new Vector3(0f, 1.32f, 0.006f), new Vector3(0.415f, 0.32f, 0.245f), suit, "Chest");
            Ell(root.transform, new Vector3(0f, 1.45f, 0.004f), new Vector3(0.445f, 0.14f, 0.235f), suit, "Shoulders");
            // 白衬衫前襟与 V 领
            Prim.Box(root.transform, new Vector3(0f, 1.30f, 0.118f), new Vector3(0.115f, 0.30f, 0.03f), shirt, "Shirt");
            GameObject v = Prim.Box(root.transform, new Vector3(0f, 1.40f, 0.115f), new Vector3(0.10f, 0.10f, 0.02f), skin, "ChestSkin");
            v.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            // 缎面翻领
            GameObject lapelL = Prim.Box(root.transform, new Vector3(-0.085f, 1.36f, 0.118f), new Vector3(0.075f, 0.33f, 0.028f), FigMat.Satin, "LapelL");
            lapelL.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            GameObject lapelR = Prim.Box(root.transform, new Vector3(0.085f, 1.36f, 0.118f), new Vector3(0.075f, 0.33f, 0.028f), FigMat.Satin, "LapelR");
            lapelR.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            // 领结
            Prim.Box(root.transform, new Vector3(-0.035f, 1.442f, 0.128f), new Vector3(0.055f, 0.032f, 0.02f), FigMat.Velvet, "BowL");
            Prim.Box(root.transform, new Vector3(0.035f, 1.442f, 0.128f), new Vector3(0.055f, 0.032f, 0.02f), FigMat.Velvet, "BowR");
            Prim.Box(root.transform, new Vector3(0f, 1.442f, 0.132f), new Vector3(0.020f, 0.026f, 0.018f), FigMat.Satin, "BowKnot");
            // 口袋巾
            Prim.Box(root.transform, new Vector3(-0.145f, 1.28f, 0.122f), new Vector3(0.055f, 0.035f, 0.01f), shirt, "PocketSquare");

            // 手臂（袖 + 手）
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject arm = new GameObject(s < 0 ? "ArmL" : "ArmR");
                arm.transform.SetParent(root.transform, false);
                arm.transform.localPosition = new Vector3(s * 0.225f, 1.44f, 0.004f);
                Prim.Cyl(arm.transform, new Vector3(0f, -0.16f, 0f), 0.062f, 0.31f, suit, "UpperArm");
                Prim.Sph(arm.transform, new Vector3(0f, -0.315f, 0.002f), 0.056f, suit, "Elbow");
                Prim.Cyl(arm.transform, new Vector3(0f, -0.45f, 0.006f), 0.054f, 0.29f, suit, "Forearm");
                Prim.Box(arm.transform, new Vector3(0f, -0.585f, 0.01f), new Vector3(0.05f, 0.04f, 0.05f), shirt, "Cuff");
                Ell(arm.transform, new Vector3(0f, -0.635f, 0.012f), new Vector3(0.065f, 0.10f, 0.09f), skin, "Hand");
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, s * 3f);
            }

            // 颈与头
            Prim.Cyl(root.transform, new Vector3(0f, 1.545f, 0f), 0.050f, 0.085f, skin, "Neck");
            Transform head = new GameObject("ManHead").transform;
            head.SetParent(root.transform, false);
            head.localPosition = new Vector3(0f, 1.665f, 0f);
            LegacyPlayerFigure.HeadOn(head, FigMat.HairDark);

            Prim.SetLayer(root, 2);
            Prim.StripColliders(root);
            return root;
        }

        /// <summary>车内男性剪影：深色礼服、侧分背头。</summary>
        public static GameObject Driver(Transform parent, Vector3 localPos)
        {
            FigMat.Init();
            Material suit = FigMat.Satin;
            Material skin = FigMat.SkinM;

            GameObject root = new GameObject("Driver");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            Ell(root.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.36f, 0.52f, 0.28f), suit, "Torso");
            Prim.Sph(root.transform, new Vector3(0f, 0.66f, 0.02f), 0.095f, skin, "Head");
            Ell(root.transform, new Vector3(0f, 0.715f, -0.01f), new Vector3(0.175f, 0.075f, 0.175f), FigMat.HairDark, "Hair");
            Prim.Box(root.transform, new Vector3(-0.23f, 0.40f, 0.06f), new Vector3(0.10f, 0.28f, 0.11f), suit, "ArmL");
            Prim.Box(root.transform, new Vector3(0.23f, 0.40f, 0.06f), new Vector3(0.10f, 0.28f, 0.11f), suit, "ArmR");
            Prim.Box(root.transform, new Vector3(0f, 0.40f, 0.16f), new Vector3(0.32f, 0.26f, 0.12f), suit, "Legs");

            Prim.SetLayer(root, 2);
            Prim.StripColliders(root);
            return root;
        }

        /// <summary>AI 主体：悬浮柱体 + 光环 + 眼。</summary>
        public static GameObject AINode(Transform parent, Vector3 localPos, float scale, Color tint)
        {
            if (Pal.GlowCyan == null) Pal.Init();
            GameObject root = new GameObject("AINode");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localScale = Vector3.one * scale;

            Prim.Cyl(root.transform, new Vector3(0f, 1.6f, 0f), 0.55f, 1.9f, Pal.AIBody);
            Prim.Sph(root.transform, new Vector3(0f, 2.7f, 0f), 0.30f, Pal.AIBody);
            Prim.Glow(root.transform, new Vector3(0f, 1.65f, 0f), new Vector2(1.6f, 3.2f), Quaternion.Euler(0f, 0f, 90f), Pal.GlowCyan);
            Prim.Sph(root.transform, new Vector3(0f, 2.05f, 0.42f), 0.07f, Pal.AIEye);

            GameObject ring = new GameObject("Ring");
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f * Mathf.PI * 2f;
                Prim.Box(ring.transform, new Vector3(Mathf.Cos(a) * 0.78f, Mathf.Sin(a) * 0.78f, 0f), new Vector3(0.055f, 0.055f, 0.02f), Pal.Bronze);
            }
            ring.transform.localRotation = Quaternion.Euler(72f, 0f, 0f);
            RingSpinner sp = root.AddComponent<RingSpinner>();
            sp.Ring = ring.transform;
            sp.Speed = 22f;

            Light l = root.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = tint;
            l.range = 9f * scale;
            l.intensity = 2.2f;
            l.shadows = LightShadows.None;
            return root;
        }
    }

    public class RingSpinner : MonoBehaviour
    {
        public Transform Ring;
        public float Speed = 20f;
        void Update()
        {
            if (Ring != null) Ring.Rotate(0f, Speed * Time.deltaTime, 0f, Space.Self);
        }
    }

    /// <summary>薇拉会缓慢地把头转向玩家，并叠加说话时的点头 / 侧倾；在骨骼动画之上做增量旋转，不破坏动作。</summary>
    public class VeraGaze : MonoBehaviour
    {
        public Transform Head;
        public float Range = 62f;
        public float NodX, NodY, TiltZ;   // 由 TalkRig 驱动

        float _yaw, _pitch;

        void LateUpdate()
        {
            if (Head == null || GameDirector.I == null || GameDirector.I.PlayerTransform == null) return;
            Vector3 target = GameDirector.I.PlayerTransform.position + Vector3.up * 1.55f;
            Vector3 dir = target - Head.position;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            float targetYaw = 0f, targetPitch = 0f;
            if (flat.sqrMagnitude > 0.0001f && fwd.sqrMagnitude > 0.0001f)
            {
                flat.Normalize();
                fwd.Normalize();
                if (Vector3.Angle(fwd, flat) <= Range)
                {
                    Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                    targetYaw = Mathf.Clamp(Mathf.Atan2(Vector3.Dot(flat, right), Vector3.Dot(flat, fwd)) * Mathf.Rad2Deg, -34f, 34f);
                    targetPitch = Mathf.Clamp(Mathf.Atan2(dir.y, flat.magnitude) * Mathf.Rad2Deg, -18f, 18f);
                }
            }
            float k = 1f - Mathf.Exp(-4f * Time.deltaTime);
            _yaw = Mathf.Lerp(_yaw, targetYaw, k);
            _pitch = Mathf.Lerp(_pitch, targetPitch, k);

            Vector3 f = transform.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 0.0001f) f = Vector3.forward;
            f.Normalize();
            Vector3 up = Vector3.up;
            Vector3 rightAxis = Vector3.Cross(up, f).normalized;
            Quaternion delta = Quaternion.AngleAxis(_yaw + NodY, up)
                             * Quaternion.AngleAxis(-_pitch + NodX, rightAxis)
                             * Quaternion.AngleAxis(TiltZ, f);
            Head.rotation = delta * Head.rotation;
        }
    }

    /// <summary>
    /// 对话用的简易表演器：谁在说话，谁就点头、抬一点手、身体轻晃；听的人只有很小的侧头。
    /// 由 Cinematics 在过场里加到薇拉身上（她同时由 VeraGaze 负责看向玩家）。
    /// </summary>
    public class TalkRig : MonoBehaviour
    {
        public Transform ArmL;
        public Transform ArmR;
        public VeraGaze Gaze;
        public float Speaking;       // 0..1 目标值：1 表示正在说话
        public float Seed;

        float _s;
        float _t;
        Vector3 _restL, _restR;
        RocketboxRig _rig;

        void Start()
        {
            _t = Seed;
            _rig = GetComponent<RocketboxRig>();
            if (ArmL != null) _restL = ArmL.localEulerAngles;
            if (ArmR != null) _restR = ArmR.localEulerAngles;
        }

        public void Say(bool on)
        {
            Speaking = on ? 1f : 0f;
            if (_rig != null) _rig.Talking = on;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _s = Mathf.MoveTowards(_s, Speaking, dt * 3.5f);
            _t += dt;
            float w = _s;

            // 头部：说话时点头 / 侧倾 / 轻微左右；倾听时只有很轻的侧头
            float nod = (Mathf.Sin(_t * 3.1f) * 4.2f + Mathf.Sin(_t * 5.7f) * 1.3f) * w;
            float yaw = Mathf.Sin(_t * 1.6f + Seed) * 3.2f * w;
            float tilt = Mathf.Sin(_t * 1.25f + Seed * 2f) * 3.0f * w + Mathf.Sin(_t * 0.7f + Seed) * 1.6f * (1f - w);
            if (Gaze != null)
            {
                Gaze.NodX = nod;
                Gaze.NodY = yaw;
                Gaze.TiltZ = tilt;
            }

            // 手臂：说话时左右手交替小幅抬起（在原本交叠的站姿上叠加）
            if (ArmL != null && ArmR != null)
            {
                float g1 = Mathf.Max(0f, Mathf.Sin(_t * 2.3f + Seed)) * w;
                float g2 = Mathf.Max(0f, Mathf.Sin(_t * 1.9f + Seed + 1.7f)) * w;
                ArmL.localEulerAngles = _restL + new Vector3(-12f * g1, 0f, 7f * g1);
                ArmR.localEulerAngles = _restR + new Vector3(-15f * g2, 0f, -8f * g2);
            }
        }
    }
}
