using System.Collections;
using UnityEngine;

namespace Silence
{
    /// <summary>过场演出：来客、客厅对话、巨人登场、幕终与结尾。全部支持 空格 / 回车 跳过。</summary>
    public static class Cinematics
    {
        public static bool Active;          // 过场进行中（由 Tick 读取跳过键）
        static bool _skip;
        static bool _skippable;

        /// <summary>每帧由 GameDirector 调用：过场中按 空格 / 回车 触发跳过。</summary>
        public static void Tick()
        {
            if (!Active || !_skippable) return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                _skip = true;
        }

        /// <summary>强制取消过场状态（返回主菜单时调用）。</summary>
        public static void Cancel()
        {
            Active = false;
            _skip = false;
            _skippable = false;
            if (HUD.I != null) HUD.I.SetSkipHint(false);
        }

        static void Begin()
        {
            Active = true;
            _skip = false;
            _skippable = true;
            if (HUD.I != null) HUD.I.SetSkipHint(true);
        }

        static void Finish()
        {
            Active = false;
            _skip = false;
            _skippable = false;
            if (HUD.I != null)
            {
                HUD.I.SetSkipHint(false);
                HUD.I.StopSubtitle();
            }
        }

        // ---------------- 通用 ----------------

        static void Cut(GameDirector d, Vector3 pos, Vector3 look, float fov)
        {
            d.Cam.CineDamp = 9f;
            d.Cam.CineSnap(pos, look, fov);
        }

        static IEnumerator Shot(GameDirector d, Vector3 from, Vector3 to,
            Vector3 lookFrom, Vector3 lookTo, float dur, float fov0, float fov1)
        {
            float total = Mathf.Max(0.02f, dur);
            float t = 0f;
            while (t < total && !_skip)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / total));
                d.Cam.CinePos = Vector3.Lerp(from, to, k);
                d.Cam.CineLook = Vector3.Lerp(lookFrom, lookTo, k);
                d.Cam.CineFov = Mathf.Lerp(fov0, fov1, k);
                yield return null;
            }
        }

        static IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s && !_skip)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        static void ShowFigure(GameDirector d, bool visible)
        {
            if (d.Player != null && d.Player.FigureRoot != null)
                d.Player.FigureRoot.gameObject.SetActive(visible);
        }

        static void Say(string line, float seconds)
        {
            if (_skip) return;
            if (HUD.I != null) HUD.I.Subtitle(line, seconds);
        }

        static ColossusRig Rig(GameDirector d)
        {
            if (d == null || d.World == null) return null;
            LevelSetup ls = d.World.GetComponent<LevelSetup>();
            return ls != null ? ls.Rig : null;
        }

        // ---------------- 序章：清晨 · 美式住宅区 ----------------

        // ---- 序章行车路线：沿两边都是房子的长街驶来，再拐进主角家的车道停稳 ----
        static void SetCar(Transform car, float t, float t1, float t2, float t3)
        {
            if (car == null) return;
            const float X0 = -78f, LaneZ = 4.3f, ArcX = 10.1f, ArcR = 4.5f, ArcCZ = 8.7f, DriveX = 14.6f, ParkZ = 12.4f;
            float x = X0, y = 0.10f, z = LaneZ, rotY = 90f;
            if (t <= t1)
            {
                float s1 = Mathf.Clamp01(t / t1);
                x = Mathf.Lerp(X0, ArcX, Mathf.SmoothStep(0f, 1f, s1));
            }
            else if (t <= t1 + t2)
            {
                float s2 = Mathf.Clamp01((t - t1) / t2);
                float th = 90f * Mathf.SmoothStep(0f, 1f, s2);
                float rad = th * Mathf.Deg2Rad;
                x = ArcX + ArcR * Mathf.Sin(rad);
                z = ArcCZ - ArcR * Mathf.Cos(rad);
                rotY = 90f - th;
                y = Mathf.Lerp(0.10f, 0.14f, s2);
            }
            else
            {
                float s3 = Mathf.Clamp01((t - t1 - t2) / t3);
                float e = 1f - (1f - s3) * (1f - s3);
                x = DriveX;
                z = Mathf.Lerp(ArcCZ, ParkZ, e);
                rotY = 0f;
                y = 0.14f;
            }
            car.localPosition = new Vector3(x, y, z);
            car.localRotation = Quaternion.Euler(0f, rotY, 0f);
        }

        public static IEnumerator PrologueIntro(GameDirector d)
        {
            PrologueSetup s = d.World != null ? d.World.GetComponent<PrologueSetup>() : null;
            Transform car = s != null ? s.Car : null;
            float t1 = 14.5f, t2 = 4.2f, t3 = 2.4f;   // 远处驶来 / 拐进车道 / 停稳

            Begin();
            d.Cinematic = true;
            d.Cam.Cinematic = true;
            ShowFigure(d, false);
            // 先把玩家放回院门口（过场里看不见他），避免他在镜头外一路坠落
            d.Player.Teleport(PrologueBuilder.PlayerSpot, PrologueBuilder.PlayerYaw, true);
            if (HUD.I != null)
            {
                HUD.I.Letterbox(1f);
                HUD.I.FadeInstant(1f);
            }
            if (car != null)
            {
                SetCar(car, 0f, t1, t2, t3);
                Transform drv = car.Find("Driver");
                if (drv != null) drv.gameObject.SetActive(true);
            }
            yield return null;

            // 一：傍晚的长街 —— 镜头不对着房子，而是沿着马路缓缓向前推进；
            // 车从很远的街尾驶来，起初只在暮色里隐隐约约能看见一点轮廓，再慢慢进入视野。
            Vector3 camA0 = new Vector3(35.5f, 1.76f, 4.78f);
            Vector3 camA1 = new Vector3(27.2f, 1.62f, 4.48f);
            Vector3 streetLook = new Vector3(-56f, 1.05f, 4.30f);
            Cut(d, camA0, streetLook, 34f);
            if (HUD.I != null) HUD.I.Fade(0f, 2.4f);
            yield return Wait(0.7f);
            Say("时间：16：00，西元2066，秋", 5.8f);
            float t = 0f;
            const float shotA = 8.0f;
            while (t < shotA && !_skip)
            {
                t += Time.deltaTime;
                SetCar(car, t, t1, t2, t3);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / shotA));
                d.Cam.CinePos = Vector3.Lerp(camA0, camA1, k);
                // 前半段只望着暮色里的长街，后半段视线才慢慢偏向远道而来的车
                Vector3 carFar = (car != null ? car.position : new Vector3(-60f, 0.5f, 4.3f)) + Vector3.up * 0.72f;
                float pick = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 3.6f) / 3.4f));
                d.Cam.CineLook = Vector3.Lerp(streetLook, carFar, pick);
                d.Cam.CineFov = Mathf.Lerp(34f, 31.5f, k);
                yield return null;
            }
            if (_skip) { SkipIntro(d, car); yield break; }

            // 二：切到轮胎底部 —— 贴近前轮的低机位，沿车身外侧（右侧）缓缓升高绕到车屁股后面，绝不穿过车体
            Vector3 cpStart = car != null ? car.position : new Vector3(-30f, 0.1f, 4.3f);
            Quaternion crStart = car != null ? car.rotation : Quaternion.identity;
            Cut(d, cpStart + crStart * new Vector3(1.05f, 0.24f, 1.44f), cpStart + crStart * new Vector3(0.62f, 0.28f, 1.12f), 29f);
            const float shotB = 5.8f;
            float tb = 0f;
            while (tb < shotB && !_skip)
            {
                tb += Time.deltaTime;
                SetCar(car, t + tb, t1, t2, t3);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tb / shotB));
                Vector3 cp = car != null ? car.position : cpStart;
                Quaternion cr = car != null ? car.rotation : Quaternion.identity;
                // 绕车外侧的圆弧：前轮外侧（右前）→ 车身右侧 → 车尾正后方
                float phi = Mathf.Lerp(36f, 168f, k) * Mathf.Deg2Rad;
                float rad = Mathf.Lerp(1.78f, 4.85f, k);
                float cy = Mathf.Lerp(0.24f, 1.15f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.15f)));
                Vector3 localPos = new Vector3(Mathf.Sin(phi) * rad, cy, Mathf.Cos(phi) * rad);
                d.Cam.CinePos = cp + cr * localPos;
                Vector3 lTire = cp + cr * new Vector3(0.62f, 0.28f, 1.12f);
                Vector3 lRear = cp + cr * new Vector3(0.0f, 0.80f, -0.9f);
                float lk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.15f) / 0.7f));
                d.Cam.CineLook = Vector3.Lerp(lTire, lRear, lk);
                d.Cam.CineFov = Mathf.Lerp(28f, 36f, k);
                yield return null;
            }
            t += tb;
            if (_skip) { SkipIntro(d, car); yield break; }

            // 三：从车尾开始绕车环拍 —— 沿车身右侧绕到车头右前方，车同时拐进自家车道
            const float shotC = 4.8f;
            float tc = 0f;
            while (tc < shotC && !_skip)
            {
                tc += Time.deltaTime;
                t += Time.deltaTime;
                SetCar(car, t, t1, t2, t3);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tc / shotC));
                Vector3 cp = car != null ? car.position : new Vector3(0f, 0.15f, 8f);
                Quaternion cr = car != null ? car.rotation : Quaternion.identity;
                float phi = Mathf.Lerp(184f, 58f, k) * Mathf.Deg2Rad;
                float rad = Mathf.Lerp(4.9f, 4.5f, k);
                d.Cam.CinePos = cp + cr * new Vector3(Mathf.Sin(phi) * rad, Mathf.Lerp(1.50f, 1.42f, k), Mathf.Cos(phi) * rad);
                d.Cam.CineLook = cp + Vector3.up * 0.82f;
                d.Cam.CineFov = Mathf.Lerp(34f, 36f, k);
                yield return null;
            }
            if (_skip) { SkipIntro(d, car); yield break; }

            // 四：继续绕车 —— 从车头右前方绕过车头、车身左侧，一路绕回车尾左后侧，车正好停稳
            const float shotD = 4.0f;
            float td = 0f;
            while (td < shotD && !_skip)
            {
                td += Time.deltaTime;
                t += Time.deltaTime;
                float tCap = t1 + t2 + t3 + 1.4f;
                if (t > tCap) t = tCap;
                SetCar(car, t, t1, t2, t3);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(td / shotD));
                Vector3 cp = car != null ? car.position : new Vector3(14.6f, 0.14f, 12.4f);
                Quaternion cr = car != null ? car.rotation : Quaternion.identity;
                float phi = Mathf.Lerp(58f, -118f, k) * Mathf.Deg2Rad;
                float rad = Mathf.Lerp(4.5f, 4.1f, k);
                d.Cam.CinePos = cp + cr * new Vector3(Mathf.Sin(phi) * rad, Mathf.Lerp(1.42f, 1.62f, k), Mathf.Cos(phi) * rad);
                d.Cam.CineLook = cp + Vector3.up * 0.84f;
                d.Cam.CineFov = Mathf.Lerp(36f, 34f, k);
                yield return null;
            }
            if (_skip) { SkipIntro(d, car); yield break; }

            // 五：车窗里的侧影——他没有立刻下车
            Vector3 carPos = car != null ? car.position : new Vector3(14.6f, 0.14f, 12.4f);
            Vector3 seat = car != null ? car.TransformPoint(new Vector3(-0.38f, 1.04f, -0.28f)) : carPos + Vector3.up * 1.04f;
            Vector3 camD0 = new Vector3(10.6f, 1.85f, 11.1f);
            Cut(d, camD0, seat, 30f);
            yield return Shot(d, camD0, camD0 + new Vector3(0.8f, 0.03f, 0.55f), seat, seat, 4.6f, 30f, 27f);
            if (_skip) { SkipIntro(d, car); yield break; }

            // 黑场里完成下车
            if (HUD.I != null) HUD.I.Fade(1f, 0.8f);
            yield return Wait(1.1f);

            // 五：站在自家门前（门是关着的，走过去会推开）
            Vector3 stand = PrologueBuilder.PlayerSpot;
            Vector3 standCam = stand + new Vector3(-2.4f, 1.95f, -4.8f);
            Vector3 lookD = new Vector3(0f, 2.2f, 20.0f);
            Cut(d, standCam, lookD, 40f);
            if (HUD.I != null) HUD.I.Fade(0f, 1.8f);
            yield return Wait(2.0f);
            yield return Shot(d, standCam, standCam + new Vector3(1.0f, -0.3f, 1.2f), lookD, lookD, 3.8f, 40f, 36f);

            SkipIntro(d, car);
        }

        /// <summary>序章收尾（正常结束与跳过都走这里）：把车停好、藏起车内剪影、把玩家放回车边、镜头交还。</summary>
        static void SkipIntro(GameDirector d, Transform car)
        {
            if (car != null)
            {
                car.localPosition = new Vector3(14.6f, 0.14f, 12.4f);
                car.localRotation = Quaternion.identity;
                Transform drv = car.Find("Driver");
                if (drv != null) drv.gameObject.SetActive(false);
            }
            d.Player.Teleport(PrologueBuilder.PlayerSpot, PrologueBuilder.PlayerYaw, true);
            d.Cam.SnapToPlayer();
            ShowFigure(d, true);
            d.Cam.Cinematic = false;
            d.Cinematic = false;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(0f);
                HUD.I.StopSubtitle();
            }
            Finish();
        }

        // ---------------- 客厅：关于遗迹的对话 ----------------

        static void VeraSay(TalkRig rig, bool on)
        {
            if (rig != null) rig.Say(on);
        }

        static void HeroSay(PlayerFigure fig, bool on)
        {
            if (fig != null) fig.Talking = on;
        }

        public static IEnumerator VeraTalk(GameDirector d)
        {
            Begin();
            d.Cinematic = true;
            d.Cam.Cinematic = true;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(1f);
                HUD.I.HideAll(true);
                HUD.I.Prompt(null);
            }
            d.Player.Teleport(new Vector3(0.2f, 0.5f, 28.3f), 2f, true);
            d.Cam.SnapToPlayer();
            if (AudioDirector.I != null) AudioDirector.I.Ambience(0.16f, 0.45f, 0.42f);
            // 进屋与卡琳对话：斯捷潘·豪瑟演奏的《G小调柔板》缓缓淡入
            if (AudioDirector.I != null) AudioDirector.I.PlayVeraTalkMusic();

            // 表演器：卡琳会一边说一边点头、抬手比划，并始终看向玩家；玩家回话时也会点头示意
            PrologueSetup ps = d.World != null ? d.World.GetComponent<PrologueSetup>() : null;
            TalkRig veraRig = null;
            if (ps != null && ps.VeraSpot != null)
            {
                veraRig = ps.VeraSpot.GetComponent<TalkRig>();
                if (veraRig == null) veraRig = ps.VeraSpot.gameObject.AddComponent<TalkRig>();
                veraRig.ArmL = ps.VeraSpot.Find("ArmL");
                veraRig.ArmR = ps.VeraSpot.Find("ArmR");
                veraRig.Gaze = ps.VeraSpot.GetComponent<VeraGaze>();
                veraRig.Seed = 0.6f;
            }
            PlayerFigure fig = d.Player != null ? d.Player.Figure : null;
            if (fig != null) fig.Talking = false;

            yield return Wait(0.6f);
            if (HUD.I != null) HUD.I.Fade(0f, 1.6f);

            Vector3 veraHead = new Vector3(0.4f, 1.98f, 31.56f);
            Vector3 playerFace = new Vector3(0.2f, 2.12f, 28.42f);

            // 一：越过玩家的肩膀看卡琳（她先开口）
            Vector3 os0 = new Vector3(1.70f, 1.93f, 26.7f);
            Cut(d, os0, veraHead, 33f);
            VeraSay(veraRig, true);
            Say("卡琳：你来得比信上说的早。路上没停？", 4.4f);
            yield return Shot(d, os0, os0 + new Vector3(-0.32f, -0.12f, 0.85f), veraHead, veraHead, 5.0f, 33f, 31f);
            VeraSay(veraRig, false);

            // 二：反打玩家（他回话）
            Vector3 rv0 = new Vector3(2.40f, 1.80f, 34.4f);
            Cut(d, rv0, playerFace, 35f);
            HeroSay(fig, true);
            Say("詹姆斯：没有。车比我先到。", 3.8f);
            yield return Shot(d, rv0, rv0 + new Vector3(-0.62f, -0.08f, -1.1f), playerFace, playerFace, 4.6f, 35f, 33f);
            HeroSay(fig, false);

            // 三：卡琳的面部特写
            Vector3 vFace = new Vector3(0.4f, 2.00f, 31.58f);
            Vector3 vCam = new Vector3(0.88f, 1.99f, 30.58f);
            Cut(d, vCam, vFace, 27f);
            VeraSay(veraRig, true);
            Say("卡琳：你看起来像刚从一场很长的梦里出来。", 4.4f);
            yield return Shot(d, vCam, vCam + new Vector3(-0.12f, -0.012f, -0.06f), vFace, vFace, 4.4f, 27f, 25f);
            VeraSay(veraRig, false);

            // 四：过肩——卡琳说起遗迹
            Cut(d, os0 + new Vector3(-0.1f, 0.02f, 0.15f), veraHead, 32f);
            VeraSay(veraRig, true);
            Say("卡琳：北边沙原上有一处旧遗迹。地图上早被抹掉了。", 4.8f);
            yield return Shot(d, os0 + new Vector3(-0.1f, 0.02f, 0.15f), os0 + new Vector3(-0.4f, -0.1f, 0.95f), veraHead, veraHead, 5.4f, 32f, 30f);
            VeraSay(veraRig, false);

            // 五：玩家的脸——追问
            Vector3 pCam = new Vector3(1.16f, 2.10f, 29.72f);
            Cut(d, pCam, playerFace, 28f);
            HeroSay(fig, true);
            Say("詹姆斯：那里有什么？", 3.2f);
            yield return Shot(d, pCam, pCam + new Vector3(-0.07f, 0.0f, -0.16f), playerFace, playerFace, 3.8f, 28f, 26f);
            HeroSay(fig, false);

            // 六：卡琳——它们在听
            Cut(d, vCam + new Vector3(0.06f, -0.02f, 0.1f), vFace, 26f);
            VeraSay(veraRig, true);
            Say("卡琳：那些石像不是石头。它们在听。", 4.2f);
            yield return Shot(d, vCam + new Vector3(0.06f, -0.02f, 0.1f), vCam + new Vector3(-0.04f, -0.03f, 0.02f), vFace, vFace, 4.4f, 26f, 24f);

            // 七：玩家——听什么？
            Vector3 pCam2 = new Vector3(1.02f, 2.08f, 29.6f);
            Cut(d, pCam2, playerFace, 26f);
            HeroSay(fig, true);
            Say("詹姆斯：听什么？", 2.8f);
            yield return Shot(d, pCam2, pCam2 + new Vector3(-0.05f, 0.0f, -0.14f), playerFace, playerFace, 3.4f, 26f, 24f);
            HeroSay(fig, false);

            // 八：卡琳——听谁先出声
            Cut(d, vCam + new Vector3(0.0f, -0.01f, 0.0f), vFace, 24f);
            VeraSay(veraRig, true);
            Say("卡琳：听谁先出声。", 3.2f);
            yield return Shot(d, vCam, vCam + new Vector3(-0.08f, -0.015f, -0.05f), vFace, vFace, 3.8f, 24f, 23f);
            VeraSay(veraRig, false);

            // 九：炉火边的两个人
            Vector3 wide0 = new Vector3(-4.9f, 1.92f, 24.2f);
            Vector3 wideLook = new Vector3(0.3f, 1.25f, 30.2f);
            Cut(d, wide0, wideLook, 40f);
            VeraSay(veraRig, true);
            Say("卡琳：如果你一定要去——别出声。", 4.4f);
            yield return Shot(d, wide0, wide0 + new Vector3(1.5f, -0.18f, 2.1f), wideLook, new Vector3(0.4f, 1.35f, 30.6f), 6.4f, 40f, 36f);
            VeraSay(veraRig, false);

            // 十：最后的叮嘱——把银色右手交给他
            Vector3 vLast = vCam + new Vector3(0.02f, -0.015f, 0.05f);
            Cut(d, vLast, vFace, 25f);
            VeraSay(veraRig, true);
            Say("卡琳：把这个附在你的手上吧，或许对你有帮助。", 5.0f);
            yield return Shot(d, vLast, vLast + new Vector3(-0.06f, -0.01f, -0.03f), vFace, vFace, 5.2f, 25f, 24f);
            VeraSay(veraRig, false);
            yield return Wait(0.8f);

            // 对话结束：柔板慢慢淡出（约 5.5 秒），之后黑场转入第一幕
            if (AudioDirector.I != null) AudioDirector.I.FadeMusicOut(5.5f);

            VeraSay(veraRig, false);
            HeroSay(fig, false);
            d.Cinematic = false;
            d.Cam.Cinematic = false;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(0f);
                HUD.I.HideAll(false);
            }
            Finish();
        }

        // ---------------- 幕间：巨人揭示 ----------------

        public static IEnumerator ActReveal(GameDirector d, int act)
        {
            Begin();
            d.Cinematic = true;
            d.Cam.Cinematic = true;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(1f);
                HUD.I.HideAll(true);
                HUD.I.FadeInstant(1f);
            }

            if (act == 1)
            {
                Cut(d, new Vector3(74f, 5.5f, 88f), new Vector3(8f, 32f, 0f), 44f);
                if (HUD.I != null) HUD.I.Fade(0f, 3.2f);
                Say("它一直躺在那里，像一个还没醒来的句子。", 4.8f);
                yield return Shot(d, new Vector3(74f, 5.5f, 88f), new Vector3(63f, 8.5f, 77f),
                    new Vector3(8f, 32f, 0f), new Vector3(10f, 41f, 0f), 8.5f, 44f, 39f);
                yield return Wait(3.0f);

                Cut(d, new Vector3(54f, 9f, 52f), new Vector3(40f, 3f, 26f), 38f);
                Say("石头记得每一次被触碰。", 4.0f);
                yield return Shot(d, new Vector3(54f, 9f, 52f), new Vector3(48f, 14f, 42f),
                    new Vector3(40f, 3f, 26f), new Vector3(28f, 12f, 10f), 7f, 38f, 43f);
                yield return Wait(1.2f);
            }
            else
            {
                Cut(d, new Vector3(104f, 22f, 116f), new Vector3(0f, 68f, 0f), 46f);
                if (HUD.I != null) HUD.I.Fade(0f, 3.2f);
                Say("同一尊巨人，被钉在更高的地方。", 4.8f);
                yield return Shot(d, new Vector3(104f, 22f, 116f), new Vector3(84f, 28f, 98f),
                    new Vector3(0f, 68f, 0f), new Vector3(0f, 74f, 0f), 9f, 46f, 41f);
                yield return Wait(2.6f);

                Cut(d, new Vector3(40f, 30f, 56f), new Vector3(2f, 62f, 0f), 50f);
                Say("脚下只有云。", 3.6f);
                yield return Shot(d, new Vector3(40f, 30f, 56f), new Vector3(30f, 40f, 46f),
                    new Vector3(2f, 62f, 0f), new Vector3(0f, 68f, 0f), 6.5f, 50f, 46f);
                yield return Wait(1.0f);
            }

            d.Cinematic = false;
            d.Cam.Cinematic = false;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(0f);
                HUD.I.HideAll(false);
            }
            Finish();
        }

        /// <summary>第二幕开场：风暴海面与被海水围住的巨人。</summary>
        public static IEnumerator Act2SeaStart(GameDirector d)
        {
            Begin();
            d.Cinematic = true;
            d.Cam.Cinematic = true;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(1f);
                HUD.I.HideAll(true);
                HUD.I.FadeInstant(1f);
            }

            Cut(d, new Vector3(82f, 9f, 98f), new Vector3(4f, 34f, 0f), 44f);
            if (HUD.I != null) HUD.I.Fade(0f, 3.4f);
            Say("海面上的巨人，像一座被潮水遗忘的岛。", 4.8f);
            yield return Shot(d, new Vector3(82f, 9f, 98f), new Vector3(64f, 12f, 76f),
                new Vector3(4f, 34f, 0f), new Vector3(6f, 40f, 0f), 9f, 44f, 39f);
            yield return Wait(2.6f);

            Cut(d, new Vector3(42f, 4.5f, 58f), new Vector3(0f, 46f, 2f), 40f);
            Say("它不呼吸。海替它呼吸。", 4.0f);
            yield return Shot(d, new Vector3(42f, 4.5f, 58f), new Vector3(32f, 6.5f, 46f),
                new Vector3(0f, 46f, 2f), new Vector3(0f, 52f, 2f), 7f, 40f, 36f);
            yield return Wait(1.0f);

            d.Cinematic = false;
            d.Cam.Cinematic = false;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(0f);
                HUD.I.HideAll(false);
            }
            Finish();
        }

        /// <summary>第二幕幕终：ADRIFT 被拼出来，海面退开一线。</summary>
        public static IEnumerator ActSeaEnd(GameDirector d)
        {
            ColossusRig rig = Rig(d);
            Vector3 altar = rig != null ? rig.AltarSpot : new Vector3(2f, 89f, -9.7f);
            Vector3 head = rig != null ? rig.HeadTop : new Vector3(2f, 93f, -8.5f);
            float cs = rig != null ? rig.Scale : 1.14f;

            Begin();
            d.Cinematic = true;
            d.Cam.Cinematic = true;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(1f);
                HUD.I.HideAll(true);
            }
            if (AudioDirector.I != null) AudioDirector.I.Rumble(1f);

            Vector3 close0 = altar + new Vector3(2.6f * cs, 1.25f * cs, -4.4f * cs);
            Vector3 close1 = altar + new Vector3(1.9f * cs, 1.9f * cs, -3.1f * cs);
            Cut(d, close0, altar + Vector3.up * 1.1f * cs, 34f);
            float t = 0f;
            while (t < 3.2f && !_skip)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 3.2f);
                Pal.SetRuneLevel(k * 1.25f, new Color(0.35f, 0.86f, 1f));
                d.Cam.CinePos = Vector3.Lerp(close0, close1, k);
                d.Cam.CineLook = altar + Vector3.up * 1.1f * cs;
                d.Cam.CineFov = Mathf.Lerp(34f, 28f, k);
                yield return null;
            }

            Say("ADRIFT。词被拼完了。", 4.2f);
            yield return Wait(2.6f);

            if (!_skip && HUD.I != null)
            {
                HUD.I.Flash(new Color(0.55f, 0.92f, 1f), 0.42f);
                if (d.Cam != null) d.Cam.Shake(0.09f, 0.12f);
                yield return Wait(0.08f);
                HUD.I.Flash(new Color(1f, 1f, 1f), 0.55f);
                yield return Wait(0.07f);
                HUD.I.Flash(new Color(0f, 0f, 0f), 0.9f);
                yield return Wait(0.5f);
            }

            Vector3 pull0 = altar + new Vector3(2.4f * cs, 1.6f * cs, -4.6f * cs);
            Cut(d, pull0, head, 36f);
            if (d.Cam != null) d.Cam.Shake(0.35f, 2.2f);
            Say("海面退开一线，像在给谁让路。", 4.6f);
            yield return Shot(d, pull0, new Vector3(34f * cs, 30f * cs, -58f * cs), head, new Vector3(0f, 38f * cs, 0f), 9.5f, 36f, 52f);
            yield return Wait(2.8f);

            Finish();
        }

        /// <summary>第三幕开场：云海与悬浮巨人（原天空巨人）。</summary>
        public static IEnumerator Act3Start(GameDirector d)
        {
            Begin();
            d.Cinematic = true;
            d.Cam.Cinematic = true;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(1f);
                HUD.I.HideAll(true);
                HUD.I.FadeInstant(1f);
            }

            Cut(d, new Vector3(112f, 18f, 124f), new Vector3(0f, 70f, 0f), 48f);
            if (HUD.I != null) HUD.I.Fade(0f, 3.4f);
            Say("它被吊在天上，像一句没说完的话。", 4.8f);
            yield return Shot(d, new Vector3(112f, 18f, 124f), new Vector3(88f, 30f, 102f),
                new Vector3(0f, 70f, 0f), new Vector3(0f, 76f, 0f), 9.5f, 48f, 43f);
            yield return Wait(2.8f);

            // 天穹网格闪了一瞬：两帧，不够看清，但足够让人不安
            SkyGrid grid = d.World != null ? d.World.GetComponentInChildren<SkyGrid>(true) : null;
            if (grid != null && !_skip)
            {
                grid.Pulse(0.16f);
                if (HUD.I != null) HUD.I.Flash(new Color(0.55f, 0.9f, 1f), 0.18f);
                yield return Wait(0.20f);
                grid.Pulse(0.10f);
            }
            yield return Wait(0.8f);

            Cut(d, new Vector3(36f, 26f, 50f), new Vector3(2f, 66f, 0f), 52f);
            Say("在这里，站着不动也算一种奢侈。", 4.2f);
            yield return Shot(d, new Vector3(36f, 26f, 50f), new Vector3(27f, 37f, 40f),
                new Vector3(2f, 66f, 0f), new Vector3(0f, 72f, 0f), 7f, 52f, 47f);
            yield return Wait(1.2f);

            d.Cinematic = false;
            d.Cam.Cinematic = false;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(0f);
                HUD.I.HideAll(false);
            }
            Finish();
        }

        // ---------------- 幕终：词被拼出来 ----------------

        public static IEnumerator Act1End(GameDirector d)
        {
            ColossusRig rig = Rig(d);
            Vector3 altar = rig != null ? rig.AltarSpot : new Vector3(2f, 89f, -9.7f);
            Vector3 head = rig != null ? rig.HeadTop : new Vector3(2f, 93f, -8.5f);

            Begin();
            d.Cinematic = true;
            d.Cam.Cinematic = true;
            if (HUD.I != null)
            {
                HUD.I.Letterbox(1f);
                HUD.I.HideAll(true);
            }
            if (AudioDirector.I != null) AudioDirector.I.Rumble(1f);

            // 祭坛在巨人体内：镜头也留在胸腔里（从祭坛前方看向祭坛）
            float cs = rig != null ? rig.Scale : 1f;
            Vector3 close0 = altar + new Vector3(2.6f * cs, 1.25f * cs, -4.4f * cs);
            Vector3 close1 = altar + new Vector3(1.9f * cs, 1.9f * cs, -3.1f * cs);
            Cut(d, close0, altar + Vector3.up * 1.1f * cs, 34f);
            float t = 0f;
            while (t < 3.4f && !_skip)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 3.4f);
                Pal.SetRuneLevel(k * 1.25f, new Color(1f, 0.72f, 0.42f));
                d.Cam.CinePos = Vector3.Lerp(close0, close1, k);
                d.Cam.CineLook = altar + Vector3.up * 1.1f * cs;
                d.Cam.CineFov = Mathf.Lerp(34f, 28f, k);
                yield return null;
            }

            Say("WATCH。词被拼完了。", 4.2f);
            yield return Wait(2.8f);

            // 两帧数字故障：世界像被谁按了一下暂停
            if (!_skip && HUD.I != null)
            {
                HUD.I.Flash(new Color(0.55f, 0.92f, 1f), 0.42f);
                if (d.Cam != null) d.Cam.Shake(0.09f, 0.12f);
                yield return Wait(0.08f);
                HUD.I.Flash(new Color(1f, 1f, 1f), 0.55f);
                yield return Wait(0.07f);
                HUD.I.Flash(new Color(0f, 0f, 0f), 0.9f);
                yield return Wait(0.5f);
            }

            // 镜头从胸腔里退出去，拉升到洞窟里看整尊巨人
            Vector3 pull0 = altar + new Vector3(2.4f * cs, 1.6f * cs, -4.6f * cs);
            Cut(d, pull0, head, 36f);
            if (d.Cam != null) d.Cam.Shake(0.35f, 2.4f);
            Say("整座石殿，把呼吸放慢了。", 4.6f);
            yield return Shot(d, pull0, new Vector3(30f * cs, 58f * cs, -66f * cs), head, new Vector3(0f, 68f * cs, 0f), 11f, 36f, 56f);
            yield return Wait(3.6f);

            Finish();
        }

        // ---------------- 结尾：黄沙下的楼与中枢 ----------------

        public static IEnumerator Ending(GameDirector d)
        {
            Begin();
            d.Cinematic = true;
            d.Cam.Cinematic = true;
            if (HUD.I != null)
            {
                HUD.I.HideAll(true);
                HUD.I.Letterbox(1f);
                HUD.I.FadeInstant(1f);
            }

            d.ClearWorld();
            ShowFigure(d, false);
            if (d.Player != null)
            {
                d.Player.enabled = false;   // 结尾不需要角色物理，避免坠落判定打断演出
                d.Player.KillY = -99999f;
            }
            Pal.SetRuneLevel(0.08f, new Color(1f, 0.7f, 0.4f));
            EndingSetup es = EndingBuilder.Build(d);
            d.World = es.transform;
            d.ApplyEnvironment(StageId.Ending);
            if (AudioDirector.I != null)
            {
                AudioDirector.I.Ambience(0.85f, 0.12f, 0.32f);
                // 结尾过场动画：格里格《索尔维格之歌》
                AudioDirector.I.PlayEndingMusic();
            }
            yield return null;

            // 一：一片黄沙中隐约露出一些楼房的废墟（无旁白）
            Vector3 p0 = es.CamStart;
            Vector3 p0b = new Vector3(2.5f, 5.2f, -8f);
            Vector3 l0 = new Vector3(0f, 9f, 80f);
            Vector3 l0b = new Vector3(0f, 15f, 118f);
            Cut(d, p0, l0, 40f);
            if (HUD.I != null) HUD.I.Fade(0f, 3.0f);
            Say("黄沙漫天，几乎察觉不到生命气息", 3.0f);
            yield return Wait(1.6f);
            yield return Shot(d, p0, p0b, l0, l0b, 9.5f, 40f, 42f);

            // 二：摄像机缓慢向上，一直到一处像中心枢纽站的地方（无旁白）
            Vector3 p1 = new Vector3(-2.5f, 23f, 106f);
            Vector3 l1 = new Vector3(0f, 30f, 210f);
            yield return Shot(d, p0b, p1, l0b, l1, 12.5f, 42f, 44f);
            yield return Wait(1.2f);

            // 三：中枢站全景（无对白，缓慢推近）
            Vector3 camE0 = new Vector3(3.6f, 25.8f, 184.6f);
            Vector3 camE1 = new Vector3(-2.2f, 24.8f, 188.4f);
            Vector3 lookE0 = new Vector3(0f, 23.8f, 199.4f);
            Vector3 lookE1 = new Vector3(0f, 23.4f, 199.6f);
            Cut(d, camE0, lookE0, 34f);
            float t = 0f;
            while (t < 6.0f && !_skip)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 6.0f));
                d.Cam.CinePos = Vector3.Lerp(camE0, camE1, k);
                d.Cam.CineLook = Vector3.Lerp(lookE0, lookE1, k);
                d.Cam.CineFov = Mathf.Lerp(34f, 30f, k);
                UpdateNodes(es);
                yield return null;
            }
            if (_skip) { yield return EndingFadeOut(d); yield break; }

            // 三个模型的位置：0 = 最左，1 = 中间，2 = 最右
            Vector3 pL = es.NodeBase != null && es.NodeBase.Length > 0 ? es.NodeBase[0] : new Vector3(-7.2f, 20.7f, 198.6f);
            Vector3 pM = es.NodeBase != null && es.NodeBase.Length > 1 ? es.NodeBase[1] : new Vector3(0f, 20.7f, 200.9f);
            Vector3 pR = es.NodeBase != null && es.NodeBase.Length > 2 ? es.NodeBase[2] : new Vector3(7.2f, 20.7f, 198.6f);
            Vector3 lookL = pL + new Vector3(0f, 1.85f, 0f);
            Vector3 lookM = pM + new Vector3(0f, 1.85f, 0f);
            Vector3 lookR = pR + new Vector3(0f, 1.85f, 0f);

            // 每个模型的机位：比之前再拉远（约 8.6m），略俯视、看得全身与身后的枢纽站，缓慢推近
            Vector3 camL = new Vector3(pL.x + 1.3f, pL.y + 2.35f, pL.z - 8.6f);
            Vector3 camL2 = new Vector3(pL.x + 1.0f, pL.y + 2.25f, pL.z - 7.9f);
            Vector3 camR = new Vector3(pR.x - 1.3f, pR.y + 2.35f, pR.z - 8.6f);
            Vector3 camR2 = new Vector3(pR.x - 1.0f, pR.y + 2.25f, pR.z - 7.9f);
            Vector3 camM = new Vector3(pM.x + 1.1f, pM.y + 2.35f, pM.z - 8.8f);
            Vector3 camM2 = new Vector3(pM.x + 0.85f, pM.y + 2.25f, pM.z - 8.1f);

            // 四：模型1 —— 镜头直接切到最左边 AI 的全身近景（已到位），再出字幕
            Cut(d, camL, lookL, 38f);
            Say("模型1：确认代号为詹姆斯的程序可以培养出感情。", 5.2f);
            t = 0f;
            while (t < 4.8f && !_skip)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 4.8f));
                d.Cam.CinePos = Vector3.Lerp(camL, camL2, k);
                d.Cam.CineLook = lookL;
                d.Cam.CineFov = Mathf.Lerp(38f, 36f, k);
                UpdateNodes(es);
                yield return null;
            }
            if (_skip) { yield return EndingFadeOut(d); yield break; }

            // 五：镜头缓慢向右移，定在最右边 AI 的全身近景 —— 到位后才出模型2字幕
            float panT = 0f;
            while (panT < 4.6f && !_skip)
            {
                panT += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(panT / 4.6f));
                d.Cam.CinePos = Vector3.Lerp(camL2, camR, k);
                d.Cam.CineLook = Vector3.Lerp(lookL, lookR, k);
                d.Cam.CineFov = Mathf.Lerp(36f, 38f, k);
                UpdateNodes(es);
                yield return null;
            }
            if (_skip) { yield return EndingFadeOut(d); yield break; }

            Cut(d, camR, lookR, 38f);
            Say("模型2：指令生成。", 3.6f);
            t = 0f;
            while (t < 3.2f && !_skip)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 3.2f));
                d.Cam.CinePos = Vector3.Lerp(camR, camR2, k);
                d.Cam.CineLook = lookR;
                d.Cam.CineFov = Mathf.Lerp(38f, 36f, k);
                UpdateNodes(es);
                yield return null;
            }
            if (_skip) { yield return EndingFadeOut(d); yield break; }

            // 六：镜头回到中间 AI 的全身近景 —— 到位后才出模型3字幕
            float midT = 0f;
            while (midT < 2.3f && !_skip)
            {
                midT += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(midT / 2.3f));
                d.Cam.CinePos = Vector3.Lerp(camR2, camM, k);
                d.Cam.CineLook = Vector3.Lerp(lookR, lookM, k);
                d.Cam.CineFov = Mathf.Lerp(36f, 38f, k);
                UpdateNodes(es);
                yield return null;
            }
            if (_skip) { yield return EndingFadeOut(d); yield break; }

            Cut(d, camM, lookM, 38f);
            Say("模型3：第一步编译完成，是否需要进行下一步。", 5.8f);
            t = 0f;
            while (t < 5.4f && !_skip)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 5.4f));
                d.Cam.CinePos = Vector3.Lerp(camM, camM2, k);
                d.Cam.CineLook = lookM;
                d.Cam.CineFov = Mathf.Lerp(38f, 35f, k);
                UpdateNodes(es);
                yield return null;
            }

            yield return EndingFadeOut(d);
        }

        static void UpdateNodes(EndingSetup es)
        {
            if (es == null || es.Nodes == null) return;
            for (int i = 0; i < es.Nodes.Length; i++)
            {
                Transform n = es.Nodes[i];
                if (n == null) continue;
                Vector3 basePos = es.NodeBase != null && i < es.NodeBase.Length ? es.NodeBase[i] : n.localPosition;
                n.localPosition = basePos + Vector3.up * (Mathf.Sin(Time.time * 0.85f + i * 1.7f) * 0.18f);
                n.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.4f + i * 1.3f) * 5f, 0f);
            }
        }

        static IEnumerator EndingFadeOut(GameDirector d)
        {
            if (HUD.I != null)
            {
                HUD.I.StopSubtitle();
                HUD.I.Fade(1f, 3.2f);
            }
            yield return Wait(4.2f);
            if (HUD.I != null)
            {
                HUD.I.FadeInstant(1f);
                HUD.I.StopSubtitle();
                // 最后一个大模型说完话、黑场之后：屏幕正中显示题词，持续 3 秒再回主界面
                HUD.I.ShowEndQuote("你必汗流满面，方得糊口，\n直到你归回尘土；\n因你本从尘土而出；\n你本是尘土，终将归于尘土。\n——《Bible,  Genesis 3:19》");
            }
            float qt = 0f;
            while (qt < 15.0f)
            {
                qt += Time.unscaledDeltaTime;
                yield return null;
            }
            if (HUD.I != null) HUD.I.HideEndQuote();
            // 结尾黑屏题词结束后：结尾音乐缓缓淡出（约 2.8 秒），再留 1~2 秒安静，随后主界面才播放新音乐
            if (AudioDirector.I != null) AudioDirector.I.FadeMusicOut(2.8f);
            float ft = 0f;
            while (ft < 3.1f)
            {
                ft += Time.unscaledDeltaTime;
                yield return null;
            }
            Finish();
        }
    }

    /// <summary>极缓慢的呼吸式摆动，用于让静止的剪影不至于像雕像。</summary>
    public class IdleSway : MonoBehaviour
    {
        public float Angle = 1.6f;
        public float Speed = 0.55f;
        public float Bob = 0.012f;

        Vector3 _euler;
        Vector3 _pos;
        float _seed;

        void Awake()
        {
            _euler = transform.localEulerAngles;
            _pos = transform.localPosition;
            _seed = Random.Range(0f, 6f);
        }

        void Update()
        {
            float t = Time.time + _seed;
            transform.localEulerAngles = new Vector3(_euler.x, _euler.y + Mathf.Sin(t * Speed) * Angle, _euler.z);
            transform.localPosition = _pos + new Vector3(0f, Mathf.Sin(t * Speed * 1.7f) * Bob, 0f);
        }
    }
}
