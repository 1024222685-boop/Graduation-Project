using System.Collections;
using UnityEngine;

namespace Silence
{
    public static class ActOneBuilder
    {
        public static LevelSetup Build(GameDirector d) { return ActBuilder.Build(d, 1); }
    }

    /// <summary>第二幕 · 海之巨人（ADRIFT · 六关）</summary>
    public static class ActTwoBuilder
    {
        public static LevelSetup Build(GameDirector d) { return ActBuilder.Build(d, 2); }
    }

    /// <summary>第三幕 · 天空巨人（EXIGUOUS · 八关，沿用原天空巨人关卡）</summary>
    public static class ActThreeBuilder
    {
        public static LevelSetup Build(GameDirector d) { return ActBuilder.Build(d, 3); }
    }

    /// <summary>
    /// 两幕共用同一尊"空心"巨人，但关卡完全在巨人体内：
    /// 从掌心石门被送进胸腔下层的落脚石，沿贴着胸腔内壁盘旋向上的石阶走到额顶祭坛。
    /// 两幕的机关完全不同：
    ///   第一幕（声音与工具）：铃声门 → 压板门（留石子）→ 三灯图案门 → 双压板门 → 安静门
    ///   第二幕（光与影）：熄灯门 → 星序门（1→2→3）→ 双生交替门 → 蹲影门
    /// 石板字母顺序打乱，HUD 不显示目标单词，只有到额顶祭坛打开拼词界面时才揭晓。
    /// </summary>
    public static class ActBuilder
    {
        // 关卡数 = 单词字母数：第一幕 WATCH 五个字母 → 五关；第二幕 EXIGUOUS 八个字母 → 八关。
        // 每一关只放一块该关的石板，解开这一关出口的机关后通往下一关。
        static readonly string[][] StageNames =
        {
            new string[] { "手 掌", "下 腔", "中 腔", "上 腔", "腔 顶" },
            new string[] { "浅 滩", "罗 盘", "浮 标", "雾 息", "断 缆", "潮 闸" },
            new string[] { "云 隙", "星 阶", "灯 廊", "双 生", "影 门", "风 廊", "静 台", "穹 顶" }
        };

        static readonly string[][] StageLines =
        {
            new string[] {
                "它体内的风，比外面更静。",
                "石阶记得每一次被踩过的声响。",
                "在它的呼吸之间行走。",
                "越往上，越要像影子。",
                "它听见的不是声音，是躁动。" },
            new string[] {
                "海水就在脚下，光也沉在里头。",
                "三枚罗盘在潮雾里各自打转。",
                "四盏浮标沉在暗处，像还没睡醒的眼睛。",
                "雾门只认胸口那口气。",
                "三根缆绳把门拴在海底。",
                "三只水位钟，守着潮汐的旧规矩。" },
            new string[] {
                "这里没有大地，只有它的骨腔，和窗外的天空。",
                "星子落在石阶上，各自眨着不同数目的光。",
                "三盏灯，都在等一个只睁一只眼的夜。",
                "两扇门轮流呼吸，风又从侧面推人。",
                "它闭着眼，但仍在看。",
                "风从四面的大窗灌进来，吹得石阶发冷。",
                "它只追会动的东西。",
                "五颗星，一一点名；十拍之内，别让它们换了坐席。" }
        };

        // 每一关进入时弹出的碑文：全部写成谜语，只给意象与线索，绝不直说该扳哪个开关、该按什么步骤做
        static readonly string[][] Riddles =
        {
            new string[] {
                "碑文：它听得见每一步，却怕一声清响——钟声荡开时，它才肯闭眼片刻。",
                "碑文：门只为『留下来的重量』让路；你一抬脚，它便翻脸。",
                "碑文：三只眼里，只有中间那只睡去、两旁睁亮，才是它认得的那张旧脸。",
                "碑文：一个肩膀扛不动它；两处都沉下去，门才相信这是真的重量。",
                "碑文：你越急，它越醒；心静下来，它才肯把门让开。" },
            new string[] {
                "碑文：海每六拍低一次头，低头只有两拍——门只在它低头的那一瞬松口。",
                "碑文：三根指北的针各望一方；左边的手牵着前两根，右边的手牵着后两根，每扳一次只挪四分之一圈——等三针望见同一颗星，门便认得路。",
                "碑文：四盏潮灯装睡不亮，唯有扳动身旁那道旧闸，它们才依次睁眼又阖上，像在低语一个次序。记岔了，闸会自己弹回原位，梦也会重排。",
                "碑文：雾门只认胸膛里那一口气；气蓄到六成半，它才裂开一道缝；气散到一半，缝便重新合拢。",
                "碑文：三根缆绳把它拴在海底：一根在来路，一根在身侧，一根在门旁；绳断了，它才肯漂开。",
                "碑文：三只水位钟守着高、中、低，三座水闸各喂其中两只一格，圆盘转过三格便回头；等三只钟一齐涨到最满，潮门才开。" },
            new string[] {
                "碑文：四只眼要一齐睁亮；若哪只手让你眼前一黑，那便是它在骗你。",
                "碑文：五颗星各怀心事：光点最少的先醒，光点最多的后醒；不看大小，只看多少。",
                "碑文：三只眼里，只留中间一只睁开，两旁都要阖上，它才认出夜色。",
                "碑文：两扇门轮流呼吸，一开一合从不相对；风又从侧面推人——站着的人被吹散，伏低的人被当成石头；等两张嘴同时张开的那一瞬，穿过去。",
                "碑文：它只看得见站着的人；把自己折矮成一半，稳稳地待一会儿。",
                "碑文：风认得出站着的人；你伏低身子，它就当你是石阶。",
                "碑文：它只追会动的东西。让影子先走，你留在原地，久一点。",
                "碑文：五颗星，少者先醒，多者后明；第一颗醒后，只余十拍——拍尽，或点错了名，它们便彼此换了坐席，连先醒的那颗也装起陌生来。" }
        };

        // 每一关的“关卡落脚石”（这里有触发器与该关出口的机关闸门）
        static readonly int[] ZoneIdx1 = { 1, 5, 10, 15, 18 };
        static readonly int[] ZoneIdx2 = { 1, 5, 8, 12, 16, 19 };          // 第二幕·海之巨人 六关
        static readonly int[] ZoneIdx3 = { 1, 3, 5, 7, 9, 11, 13, 15 };    // 第三幕·天空巨人 八关
        // 每一关的符文石板所在落脚石：都在该关机关之后的下一块落脚石上（过关才能拿到）
        static readonly int[] TabletNodes1 = { 2, 6, 11, 16, 19 };
        static readonly int[] TabletNodes2 = { 2, 6, 9, 13, 17, 20 };
        static readonly int[] TabletNodes3 = { 2, 4, 6, 9, 10, 12, 14, 16 };

        public static LevelSetup Build(GameDirector d, int act)
        {
            bool sea = act == 2;
            bool sky = act == 3;
            float s = sky ? 1.26f : (sea ? 1.14f : 1f);
            GameObject root = new GameObject(act == 1 ? "ActOne" : (sea ? "ActTwoSea" : "ActThreeSky"));
            LevelSetup setup = root.AddComponent<LevelSetup>();
            Transform t = root.transform;

            BuildEnvironment(t, act);
            ColossusRig rig = Colossus.Build(t, s, sky || sea, null, sky, sea);   // 冰晶只在天空巨人出现，海之巨人不要
            setup.Rig = rig;
            d.Player.KillY = sky ? -55f : (sea ? -60f : -400f);

            TrialStage.ResetFor(act);
            if (sky) SkyGrid.Build(t, new Vector3(0f, 96f, -330f), 430f, 260f, 15, 1f);

            BuildInteriorLights(t, s, act);
            BuildChains(t, sky, sea, s);
            BuildPerceptionZones(t, rig, act);

            string word = act == 1 ? "WATCH" : (sea ? "ADRIFT" : "EXIGUOUS");
            // 字母顺序打乱：收集顺序拼不出单词，只有到了额顶祭坛看到谜语才知道要拼什么
            char[] letters = act == 1 ? new char[] { 'T', 'W', 'H', 'A', 'C' }
                : (sea ? new char[] { 'D', 'F', 'A', 'R', 'I', 'T' } : new char[] { 'E', 'U', 'X', 'G', 'S', 'I', 'O', 'U' });
            int[] stageNodes = act == 1 ? ZoneIdx1 : (sea ? ZoneIdx2 : ZoneIdx3);
            int[] tabletNodes = act == 1 ? TabletNodes1 : (sea ? TabletNodes2 : TabletNodes3);
            int stageCount = letters.Length;   // 一关一个字母

            // 节碑：立在对应落脚石旁边 2.5m 处（纯装饰，无碰撞）
            for (int st = 0; st < stageCount; st++)
            {
                Vector3 bp = BeaconSpot(rig, stageNodes[st], st, s);
                StageBeacon bc = Trials.Beacon(t, bp, act, st + 1, 0.78f * s);
                if (bc != null) Prim.StripColliders(bc.gameObject);
            }

            // 关卡触发点：进入即报关名、设检查点、自动存档，并弹出本关出口的碑文
            StageId baseId = act == 1 ? StageId.Act1_1 : (sea ? StageId.Act2_1 : StageId.Act3_1);
            for (int st = 0; st < stageCount; st++)
            {
                int idx = stageNodes[st];
                Vector3 wp = rig.P[idx];
                Vector3 check = wp + Vector3.up * 0.15f;
                StageId sid = (StageId)((int)baseId + st);
                int captured = st;
                ZoneTrigger z = ZoneTrigger.Create(t, wp + Vector3.up * 1f, new Vector3(6.4f, 6.4f, 6.4f), "stage" + sid);
                z.OnEnter = delegate
                {
                    TrialStage.Set(captured + 1);
                    d.EnterStage(sid, check, rig.SpawnYaw, "第 " + Num(captured + 1) + " 关",
                        StageNames[act - 1][captured], StageLines[act - 1][captured],
                        Objective(act, word, captured));
                    MechanicToast(act, captured);
                    string rid = Riddles[act - 1][captured];
                    // 第一关先播"你在体内"的提示，再播本关的碑文，避免两条提示重叠
                    if (!string.IsNullOrEmpty(rid) && HUD.I != null) HUD.I.StartCoroutine(ToastLater(rid, captured == 0 ? 10.8f : 3.8f));
                };
            }

            // 石板：每一关恰好一块，放在本关机关之后的落脚石上（必须先解开本关机关才拿得到）
            // 已经拿到手的石板不再生成，避免读档/重建后在同一位置重复拾取
            for (int k = 0; k < stageCount; k++)
            {
                string key = GameState.TabletKey(act, k);
                if (GameState.HasTablet(key)) continue;
                PlaceTablet(t, rig, tabletNodes[k], letters[k], -0.8f, -0.5f, s, key);
            }

            // 额顶祭坛（只给谜语，不直接给单词）
            AltarPuzzle altar = AltarPuzzle.Build(t, rig.AltarSpot, 0f, word, act);
            altar.Riddle = sky
                ? "『微小到几乎看不见，却是它眼里最要紧的东西。』（八个字母的英文词）"
                : (sea ? "『被潮水推着走，既没有桨，也没有岸。』（六个字母的英文词）"
                       : "『它既是腕上的表，也是彻夜的守望。』（五个字母的英文词）");
            if (sky) altar.transform.localScale = Vector3.one * 1.1f;

            // 每节出口的符文闸门与机关
            if (act == 1) BuildActOnePuzzles(t, rig, s);
            else if (sea) BuildActTwoPuzzles(t, rig, s);
            else
            {
                BuildActThreePuzzles(t, rig, s);
                BuildSkySweep(t, rig, s);
            }

            // 每次踏上途经的落脚石都更新检查点（摔下去不用从头爬）
            for (int ni = 2; ni < rig.P.Length - 1; ni++)
            {
                int captured = ni;
                ZoneTrigger cp = ZoneTrigger.Create(t, rig.P[ni] + Vector3.up * 0.9f, new Vector3(2.6f, 2.6f, 2.6f), "cp" + ni);
                cp.OnEnter = delegate
                {
                    if (GameDirector.I == null || GameState.Stage == StageId.Prologue) return;
                    Vector3 p = rig.P[captured] + Vector3.up * 0.25f;
                    GameDirector.I.SetCheckpoint(p, GameDirector.I.Cam != null ? GameDirector.I.Cam.Yaw : 0f, GameState.Stage);
                };
            }

            // 掌心石门：从掌心穿过石门即被送进巨人体内（两幕共用）
            rig.Spawn = BuildPalmGate(t, rig, s);
            setup.Spawn = rig.Spawn;
            setup.SpawnYaw = rig.SpawnYaw;

            // 掉进体内底层：地面巨人陷进沼泽、海之巨人落进海水溺水、天空巨人直接镂空坠落。
            // 限制高度贴合各幕的水面/沼泽表面：脚一没进去就开始播下沉动画。
            AbyssGuard guard = new GameObject("AbyssGuard").AddComponent<AbyssGuard>();
            guard.transform.SetParent(t, false);
            guard.LimitY = (sea ? 57.16f : (sky ? 57.08f : 57.0f)) * s;

            // 镜头贴地限制：去掉看不见的避障地板后，保证镜头不会钻到沼泽 / 海水表面以下
            if (GameDirector.I != null && GameDirector.I.Cam != null)
                GameDirector.I.Cam.FloorY = sky ? -9999f : (sea ? 57.45f : 57.25f) * s;
            guard.Sky = sky;
            guard.Sea = sea;
            guard.WaterY = GameDirector.SeaWaterY;

            d.SetCheckpoint(rig.Spawn, rig.SpawnYaw, (StageId)((int)baseId));
            return setup;
        }

        // ---------------- 环境 ----------------

        static void BuildEnvironment(Transform t, int act)
        {
            bool sky = act == 3;
            bool sea = act == 2;
            if (act == 1)
            {
                Env.Ground(t, 380f, Pal.StoneFloor, 0f);
                Env.CaveShell(t, 165f, 140f, 24, Pal.StoneWall);
                Env.Key(t, new Vector3(-0.35f, -1f, -0.5f), new Color(0.62f, 0.72f, 0.92f), 2.2f, true);
                Env.Point(t, new Vector3(30f, 14f, 40f), new Color(1f, 0.72f, 0.45f), 220f, 5.0f);
                Env.Point(t, new Vector3(-20f, 10f, -30f), new Color(0.45f, 0.7f, 1f), 200f, 4.2f);
                Env.Point(t, new Vector3(0f, 24f, 0f), new Color(0.55f, 0.8f, 1f), 190f, 4.6f);
                Env.Dust(t, new Vector3(0f, 34f, 6f), new Vector3(230f, 90f, 230f), 80, 0.05f, 0.30f, new Color(0.72f, 0.82f, 1f, 0.30f));
                Env.Ruins(t, 130f, 18, Pal.StoneWall, 0f);
                for (int i = 0; i < 5; i++)
                    Env.Point(t, new Vector3(Mathf.Cos(i * 1.3f) * 90f, 6f, Mathf.Sin(i * 1.3f) * 90f), new Color(1f, 0.62f, 0.35f), 130f, 3.4f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 2f;
                    Vector3 p = new Vector3(Mathf.Cos(a) * 22f, 0f, Mathf.Sin(a) * 22f);
                    Prim.Cyl(t, p + Vector3.up * 0.7f, 0.55f, 1.4f, Pal.StoneGiantDark);
                    Prim.Glow(t, p + Vector3.up * 1.5f, new Vector2(1.4f, 1.4f), Quaternion.identity, Pal.GlowWarm);
                    Env.Point(t, p + Vector3.up * 1.7f, new Color(1f, 0.62f, 0.34f), 13f, 3.2f);
                    Env.Embers(t, p + Vector3.up * 1.5f, new Vector3(0.8f, 0.3f, 0.8f), 10, new Color(1f, 0.6f, 0.3f, 0.8f));
                }
            }
            else if (sea)
            {
                // 第二幕·海之巨人：风暴将息的海面，巨人站在齐腰深的海水里，四周是海蚀柱与浮浪
                Env.SkyDome(t, new Color(0.08f, 0.14f, 0.25f), new Color(0.40f, 0.48f, 0.54f));
                Env.Key(t, new Vector3(0.38f, -0.52f, -0.42f), new Color(0.86f, 0.93f, 1f), 1.08f, true);
                Env.Point(t, new Vector3(0f, 66f, 4f), new Color(0.56f, 0.78f, 0.92f), 280f, 1.0f);
                Env.Dust(t, new Vector3(0f, 42f, 0f), new Vector3(280f, 110f, 280f), 120, 0.03f, 0.2f, new Color(0.76f, 0.88f, 0.96f, 0.36f));

                // 海面
                Material seaMat = Pal.TransparentLit(new Color(0.030f, 0.130f, 0.185f), 0.84f, 0.90f, 0.12f);
                GameObject seaSurf = Prim.Box(t, new Vector3(0f, GameDirector.SeaWaterY - 0.9f, 0f), new Vector3(1100f, 1.8f, 1100f), seaMat, "SeaSurface");
                Prim.NoCollider(seaSurf);   // 海面不能承托玩家：掉下去要真的沉进海里溺水，而不是站在水面上
                // 起伏的浪纹
                GameObject waves = new GameObject("SeaWaves");
                waves.transform.SetParent(t, false);
                Material crest = Pal.Lit(new Color(0.20f, 0.38f, 0.46f), 0.18f, 0.65f);
                Material foam = Pal.Lit(new Color(0.62f, 0.76f, 0.82f), 0.08f, 0.55f);
                int stripCount = 30;
                Transform[] strips = new Transform[stripCount];
                Vector3[] bases = new Vector3[stripCount];
                float[] phases = new float[stripCount];
                float[] amps = new float[stripCount];
                float[] speeds = new float[stripCount];
                Random.State st = Random.state;
                Random.InitState(20262);
                for (int i = 0; i < stripCount; i++)
                {
                    float a = (i / (float)stripCount) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                    float rad = Random.Range(18f, 150f);
                    float len = Random.Range(7f, 26f);
                    float wid = Random.Range(0.5f, 1.5f);
                    Vector3 p = new Vector3(Mathf.Cos(a) * rad, GameDirector.SeaWaterY + 0.035f + (i % 3) * 0.012f, Mathf.Sin(a) * rad);
                    GameObject strip = Prim.Box(waves.transform, p, new Vector3(len, 0.05f, wid), i % 5 == 0 ? foam : crest, "WaveCrest");
                    Prim.NoCollider(strip);
                    Prim.StripColliders(strip);
                    strip.transform.localRotation = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f);
                    strips[i] = strip.transform;
                    bases[i] = p;
                    phases[i] = Random.Range(0f, 6.28f);
                    amps[i] = Random.Range(0.8f, 2.6f);
                    speeds[i] = Random.Range(0.35f, 0.85f);
                }
                Random.state = st;
                SeaWaves sw = waves.AddComponent<SeaWaves>();
                sw.Strips = strips; sw.Base = bases; sw.Phase = phases; sw.Amp = amps; sw.Speed = speeds;

                // 远处的海蚀柱与礁石
                Material rock = Pal.StoneGiantDark;
                Vector3[] rocks = new Vector3[]
                {
                    new Vector3(-56f, -2f, 42f), new Vector3(48f, -3f, 58f), new Vector3(-84f, -2f, -22f),
                    new Vector3(74f, -2f, -38f), new Vector3(-26f, -4f, 92f), new Vector3(58f, -4f, 104f),
                    new Vector3(-118f, -3f, 62f), new Vector3(112f, -3f, 18f), new Vector3(10f, -3f, -78f),
                    new Vector3(-42f, -3f, -72f), new Vector3(36f, -2f, -104f), new Vector3(-72f, -2f, 118f)
                };
                for (int i = 0; i < rocks.Length; i++)
                {
                    float h = 9f + (i % 4) * 4.5f;
                    Prim.Cyl(t, rocks[i] + Vector3.up * (h * 0.5f - 2.5f), 4.2f + (i % 3) * 1.4f, h + 5f, rock, "SeaStack");
                    Prim.Sph(t, rocks[i] + Vector3.up * (h - 1.5f), 5.4f + (i % 3) * 1.1f, i % 2 == 0 ? rock : Pal.StoneGiant, "SeaStackCap");
                }
            }
            else
            {
                // 第三幕：高空 —— 蓝天、云海在脚下和身边、日光照进巨人的窗（整体亮度压低了一点，别太刺眼）
                Env.SkyDome(t, new Color(0.18f, 0.31f, 0.56f), new Color(0.56f, 0.64f, 0.75f));
                Env.Key(t, new Vector3(0.45f, -0.62f, -0.35f), new Color(1f, 0.93f, 0.82f), 1.12f, true);
                Env.Point(t, new Vector3(0f, 60f, 0f), new Color(0.62f, 0.76f, 0.92f), 260f, 0.95f);
                Env.Dust(t, new Vector3(0f, 60f, 0f), new Vector3(300f, 140f, 300f), 130, 0.04f, 0.22f, new Color(0.78f, 0.86f, 0.96f, 0.40f));
                for (int i = 0; i < 7; i++)
                {
                    float a = i / 7f * Mathf.PI * 2f;
                    Env.CloudBank(t, new Vector3(Mathf.Cos(a) * 105f, -34f + Mathf.Sin(i * 2f) * 22f, Mathf.Sin(a) * 105f), 120f, 46f, 0.55f);
                }
                Env.CloudBank(t, new Vector3(0f, -46f, 0f), 260f, 60f, 0.75f);
                // 与巨人同高的云层：从胸腔的大窗和天窗望出去就能看到云在流动
                for (int i = 0; i < 10; i++)
                {
                    float a = (i / 10f) * Mathf.PI * 2f + 0.3f;
                    float rad = (i % 2 == 0) ? 46f : 76f;
                    float cy = (i % 2 == 0) ? 34f + (i % 3) * 15f : 42f + (i % 4) * 16f;
                    Env.CloudBank(t, new Vector3(Mathf.Cos(a) * rad, cy, Mathf.Sin(a) * rad), 48f, 18f, 0.52f);
                }
            }
        }

        /// <summary>胸腔内部照明：沿中轴上下布置几盏无阴影点光；天空幕偏冷白、海之幕偏青蓝。</summary>
        static void BuildInteriorLights(Transform t, float s, int act)
        {
            bool sky = act == 3;
            bool sea = act == 2;
            float[] ys = { 59.5f, 64.3f, 69.1f, 73.9f, 78.0f };
            for (int i = 0; i < ys.Length; i++)
            {
                Color c;
                if (sky) c = (i % 2 == 0) ? new Color(0.84f, 0.93f, 1f) : new Color(1f, 0.95f, 0.86f);
                else if (sea) c = (i % 2 == 0) ? new Color(0.56f, 0.84f, 0.96f) : new Color(0.86f, 0.94f, 1f);
                else c = (i % 2 == 0) ? new Color(1f, 0.84f, 0.66f) : new Color(0.72f, 0.84f, 1f);
                Env.Point(t, new Vector3(0f, ys[i] * s, 1.5f * s), c, 27f * s, sky ? 2.0f : 2.25f);
            }
            if (sky)
            {
                // 从天窗直落下来的日光（亮度收着点，别太亮）
                Env.Point(t, new Vector3(0f, 79.2f * s, -8.4f * s), new Color(0.86f, 0.92f, 1f), 30f * s, 2.1f);
                Env.Point(t, new Vector3(0f, 62f * s, -4f * s), new Color(0.82f, 0.88f, 1f), 24f * s, 1.2f);
            }
            else if (sea)
            {
                Env.Point(t, new Vector3(0f, 80f * s, -7f * s), new Color(0.62f, 0.86f, 1f), 32f * s, 1.8f);
                Env.Point(t, new Vector3(0f, 61f * s, -5f * s), new Color(0.52f, 0.80f, 0.96f), 24f * s, 1.0f);
            }
        }

        static void BuildChains(Transform t, bool sky, bool sea, float s)
        {
            if (sky || sea)
            {
                Vector3 a = new Vector3(21f * s, 82f * s, -6f * s);
                Env.Chain(t, a, a + new Vector3(0f, 180f * s, 0f), 2.4f * s, 24);
                Vector3 b = new Vector3(-21f * s, 82f * s, -2f * s);
                Env.Chain(t, b, b + new Vector3(0f, 170f * s, 0f), 2.0f * s, 22);
            }
            else
            {
                Vector3 a = new Vector3(0f, 84f * s, 0f);
                Env.Chain(t, a, a + Vector3.up * 48f * s, 1.8f * s, 16);
            }
        }

        static void BuildPerceptionZones(Transform t, ColossusRig rig, int act)
        {
            float m = act == 3 ? 1.5f : (act == 2 ? 1.22f : 1f);   // 越往后的巨人越敏感
            Zone(t, rig, 1, 4, 0.72f * m, "入口腔");
            Zone(t, rig, 5, 9, 0.82f * m, "下层腔");
            Zone(t, rig, 10, 14, 0.95f * m, "中层腔");
            Zone(t, rig, 15, 17, 1.05f * m, "上层腔");
            Zone(t, rig, 18, 20, 1.15f * m, "腔顶");
            Zone(t, rig, 21, 22, 0.65f * m, "额顶");
        }

        // ---------------- 机关（第一幕：声音与工具） ----------------

        static void BuildActOnePuzzles(Transform t, ColossusRig rig, float s)
        {
            // 第一节出口：铃声门（摇响静默铃时开门）
            {
                RuneGate g = GateAt(t, rig, 1, s, out Vector3 dir, out Vector3 lat);
                BellGate bg = g.gameObject.AddComponent<BellGate>();
                bg.Gate = g;
                // 门楣上挂一只"听者之眼"
                Prim.Sph(g.transform, new Vector3(0f, 3.55f * s, -0.38f * s), 0.2f * s, Pal.StoneLight, "Listener");
                Prim.Glow(g.transform, new Vector3(0f, 3.55f * s, -0.6f * s), new Vector2(0.6f * s, 0.26f * s), Quaternion.identity, Pal.GlowCyan);
                // 起点静石：补满铃与石子（放在石板对侧）
                RestockAt(t, rig, 1, 0.85f, -0.4f, s);
            }

            // 第二节出口：单压板门（踩上去会开门，但一离开就关 —— 要把石子留在板上）
            {
                RuneGate g = GateAt(t, rig, 5, s, out Vector3 dir, out Vector3 lat);
                Plate pl = Plate.Create(t, rig.P[5] + dir * (-0.12f * s) + lat * (0.68f * s) + Vector3.up * 0.02f, s);
                PlateGate pg = g.gameObject.AddComponent<PlateGate>();
                pg.Gate = g;
                pg.Plates = new Plate[] { pl };
                pg.Latch = false;
                RiddleAt(t, rig, 4, Riddles[0][1], s);
                RestockAt(t, rig, 13, -0.8f, -0.4f, s);
            }

            // 第三节出口：三灯图案门（门楣三盏灯要调成 明·暗·明）
            {
                RuneGate g = GateAt(t, rig, 10, s, out Vector3 dir, out Vector3 lat);
                LampGate lg = LampGate.Attach(g, new bool[] { true, true, true }, new bool[] { true, false, true },
                    "三盏灯与门楣的印子一致 —— 闸门打开", s);
                float yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                // 灯从右往左依次是第一盏、第二盏、第三盏
                for (int k = 0; k < 3; k++)
                {
                    int idx = k;
                    Lever lv = Lever.Create(t, rig.P[10] + dir * (-0.9f * s) + lat * ((k - 1) * 0.78f * s),
                        yaw, s, "扳动第 " + Num(3 - k) + " 盏灯的开关");
                    lv.OnUse = delegate { lg.Toggle(idx); };
                }
                RiddleAt(t, rig, 9, Riddles[0][2], s);
            }

            // 第四节出口：双压板门（两块都压下才开，且开一次就锁住）
            {
                RuneGate g = GateAt(t, rig, 15, s, out Vector3 dir, out Vector3 lat);
                Plate pa = Plate.Create(t, rig.P[15] + dir * (-0.55f * s) + lat * (-0.9f * s) + Vector3.up * 0.02f, s);
                Plate pb = Plate.Create(t, rig.P[15] + dir * (-0.55f * s) + lat * (0.9f * s) + Vector3.up * 0.02f, s);
                PlateGate pg = g.gameObject.AddComponent<PlateGate>();
                pg.Gate = g;
                pg.Plates = new Plate[] { pa, pb };
                pg.Latch = true;
                RiddleAt(t, rig, 14, Riddles[0][3], s);
            }

            // 第五节出口：安静门（感知降到 45 以下才开，涨到 76 以上又关）
            {
                RuneGate g = GateAt(t, rig, 18, s, out Vector3 dir, out Vector3 lat);
                CalmGate cg = g.gameObject.AddComponent<CalmGate>();
                cg.Gate = g;
                RiddleAt(t, rig, 17, Riddles[0][4], s);
                RestockAt(t, rig, 20, -0.8f, -0.4f, s);
            }
        }

        // ---------------- 机关（第二幕·海之巨人：潮汐、罗盘、记忆、屏息、断缆、水位） ----------------

        static void BuildActTwoPuzzles(Transform t, ColossusRig rig, float s)
        {
            SeaLook.Init();
            for (int k = 0; k < 6; k++)
                RiddleAt(t, rig, Mathf.Max(2, ZoneIdx2[k] - 1), Riddles[1][k], s);

            float yaw;

            // 第 1 关（P1 出口）：潮汐门 —— 潮水每六拍退一次，只退两拍；退潮时门短暂打开。
            {
                RuneGate g = GateAt(t, rig, 1, s, out Vector3 dir, out Vector3 lat);
                TideGate.Attach(g, s, 3.4f, 2.4f);
            }

            // 第 2 关（P5 出口）：罗盘门 —— 三枚罗盘指针；左扳手转前两枚，右扳手转后两枚；三针同向开门。
            {
                RuneGate g = GateAt(t, rig, 5, s, out Vector3 dir, out Vector3 lat);
                CompassGate cg = CompassGate.Attach(g, s);
                yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                Lever la = Lever.Create(t, rig.P[5] + dir * (-1.0f * s) + lat * (-0.85f * s), yaw, s, "左罗盘扳手");
                la.OnUse = delegate { cg.TurnA(); };
                Lever lb = Lever.Create(t, rig.P[5] + dir * (-1.0f * s) + lat * (0.85f * s), yaw, s, "右罗盘扳手");
                lb.OnUse = delegate { cg.TurnB(); };
            }

            // 第 3 关（P8 出口）：潮音浮标 —— 起初全暗；扳下旁边开关后四只浮标才依次亮起，
            // 记住次序再逐个触碰；碰错了开关弹回原位、次序重排，要重新拉闸。
            {
                RuneGate g = GateAt(t, rig, 8, s, out Vector3 dir, out Vector3 lat);
                Vector3[] slots = new Vector3[4];
                for (int k = 0; k < 4; k++)
                    slots[k] = rig.P[8] + dir * (-0.45f * s) + lat * ((k - 1.5f) * 0.82f * s) + Vector3.up * 0.02f;
                SimonGate sg = SimonGate.Attach(g, slots, s);
                // 潮音开关放在本关最近的石碑旁（石碑在 P7 上），与石碑左右相对、相隔约 1.7 倍缩放距离，
                // 既在附近又保持一点距离，不会贴在石碑上，也不挡在浮标与闸门之间
                Vector3 sdir = rig.P[8] - rig.P[7];
                sdir.y = 0f;
                if (sdir.sqrMagnitude < 0.0001f) sdir = dir;
                sdir.Normalize();
                Vector3 slat = new Vector3(sdir.z, 0f, -sdir.x);
                yaw = Mathf.Atan2(-sdir.x, -sdir.z) * Mathf.Rad2Deg;
                Lever sw = Lever.Create(t, rig.P[7] + sdir * (-0.35f * s) + slat * (-0.85f * s), yaw, s, "潮音开关");
                sg.Switch = sw;
                sw.OnUse = delegate { sg.OnLever(sw); };
            }

            // 第 4 关（P12 出口）：雾息门 —— 屏息值憋到 65% 以上顶开雾门，降到 50% 立刻合上，趁气息还足时穿门。
            {
                RuneGate g = GateAt(t, rig, 12, s, out Vector3 dir, out Vector3 lat);
                BreathGate.Attach(g, s);
            }

            // 第 5 关（P16 出口）：断缆门 —— 三根缆绳分别拴在来路、身侧与门旁，找齐割断后闸门漂开。
            {
                RuneGate g = GateAt(t, rig, 16, s, out Vector3 dir, out Vector3 lat);
                RopeCutGate rg = g.gameObject.AddComponent<RopeCutGate>();
                rg.Gate = g;
                rg.Remaining = 3;
                MakeRopeAnchor(t, rig, 14, -0.95f, 0.1f, s, rg);
                MakeRopeAnchor(t, rig, 15, 0.95f, -0.1f, s, rg);
                MakeRopeAnchor(t, rig, 16, -0.85f, -0.35f, s, rg);
            }

            // 第 6 关（P19 出口）：潮位水闸 —— 三只水位钟各 0~2 格；左/中/右三闸各给相邻两只 +1（模 3），全满开门。
            {
                RuneGate g = GateAt(t, rig, 19, s, out Vector3 dir, out Vector3 lat);
                SluiceGate sg = SluiceGate.Attach(g, s);
                yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                string[] names = new string[] { "左水闸", "中水闸", "右水闸" };
                for (int k = 0; k < 3; k++)
                {
                    int idx = k;
                    Lever lv = Lever.Create(t, rig.P[19] + dir * (-1.0f * s) + lat * ((k - 1) * 0.78f * s), yaw, s, names[k]);
                    lv.OnUse = delegate { SwitchToast(lv, names[idx]); sg.Turn(idx); };
                }
            }

            // 石子机关：P3 出口的青蓝石闸 —— 必须用石子砸进 P3 上的石臼（旁边有静石可补石子）
            StoneGateAt(t, rig, 3, -0.55f, -0.62f, 3, 0.72f, -0.45f, s);

            RestockAt(t, rig, 20, 0.0f, 0.85f, s);
        }

        /// <summary>
        /// 青蓝色石闸：装在 idx 节点的出口，必须把石子掷进同一块落脚石上的石臼才会打开。
        /// 附近再放一块静石（restockNode 节点），保证石子不会用尽而卡关。
        /// </summary>
        static void StoneGateAt(Transform t, ColossusRig rig, int idx, float latOff, float dirOff,
            int restockNode, float restockLat, float restockDir, float s)
        {
            Vector3 dir, lat;
            RuneGate g = GateAt(t, rig, idx, s, out dir, out lat);
            // 青蓝色光幕，和关卡出口的橙色闸门区分开
            Material curtainMat = Pal.GlowMat(new Color(0.42f, 0.82f, 1f, 0.86f), 1.3f, true);
            if (g.Curtain != null)
                for (int i = 0; i < g.Curtain.Length; i++)
                    if (g.Curtain[i] != null) g.Curtain[i].sharedMaterial = curtainMat;
            if (g.Lamp != null) g.Lamp.color = new Color(0.45f, 0.82f, 1f);

            StoneGate sg = g.gameObject.AddComponent<StoneGate>();
            sg.Gate = g;

            Vector3 ppos = rig.P[idx] + dir * (dirOff * s) + lat * (latOff * s) + Vector3.up * 0.02f;
            StonePlate plate = StonePlate.Create(t, ppos, s);
            plate.OnPressed = delegate { sg.Open(); };

            RestockAt(t, rig, restockNode, restockLat, restockDir, s);
        }

        static void MakeRopeAnchor(Transform t, ColossusRig rig, int nodeIdx, float latOff, float dirOff, float s, RopeCutGate gate)
        {
            Vector3 dir, lat;
            Frame(rig, nodeIdx, out dir, out lat);
            Vector3 pos = rig.P[nodeIdx] + dir * (dirOff * s) + lat * (latOff * s) + Vector3.up * 0.02f;
            GameObject root = new GameObject("RopeAnchor");
            root.transform.SetParent(t, false);
            root.transform.position = pos;
            Prim.Box(root.transform, new Vector3(0f, 0.42f * s, 0f), new Vector3(0.42f * s, 0.84f * s, 0.42f * s), Pal.StoneGiantDark, "AnchorPost");
            Prim.Sph(root.transform, new Vector3(0f, 0.92f * s, 0f), 0.14f * s, Pal.Bronze, "AnchorRing");
            GameObject rope = Prim.Cyl(root.transform, new Vector3(0f, 1.12f * s, 0f), 0.045f * s, 1.9f * s, SeaLook.Rope, "Rope");
            rope.transform.localRotation = Quaternion.Euler(26f, 24f, 8f);
            Prim.StripColliders(rope);
            GameObject glow = Prim.Glow(root.transform, new Vector3(0f, 1.10f * s, -0.22f * s), new Vector2(0.46f * s, 0.46f * s), Quaternion.identity, SeaLook.TideOn);
            RopeAnchor ra = root.AddComponent<RopeAnchor>();
            ra.Gate = gate;
            ra.RopeVisual = rope.transform;
            ra.Glow = glow.GetComponent<Renderer>();
        }

        // ---------------- 机关（第三幕·天空巨人：光、星序、节拍、潜行） ----------------

        static void BuildActThreePuzzles(Transform t, ColossusRig rig, float s)
        {
            // 八关八道机关：闸门都设在奇数落脚石（1,3,5,7,9,11,13,15）的出口，
            // 符文石板放在机关之后的下一块落脚石（2,4,6,9,10,12,14,16）——必须先过关才能拿到本关符文。
            for (int k = 0; k < 8; k++)
                RiddleAt(t, rig, ZoneIdx3[k], Riddles[2][k], s);

            float yaw;

            // 第 1 关（P1 出口）：四灯全亮 —— 一共四盏灯（初始全灭）；
            // 四个开关从左往右依次是 1 号、2 号、3 号，旁边的旧阀作为 4 号开关；
            // 右开关管第一盏、中间开关管第二、三盏、左开关管第四盏（灯从右往左数）。
            // 1~3 号各扳一次 → 四盏全亮才算过关；4 号是误导：一扳四盏灯全灭。
            {
                RuneGate g = GateAt(t, rig, 1, s, out Vector3 dir, out Vector3 lat);
                LampGate lg = LampGate.Attach(g, new bool[] { false, false, false, false }, new bool[] { true, true, true, true },
                    "四只眼都亮了 —— 闸门打开", s);
                yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                Lever lv1 = Lever.Create(t, rig.P[1] + dir * (-0.9f * s) + lat * (-0.62f * s), yaw, s, "1号开关");
                lv1.OnUse = delegate { SwitchToast(lv1, "1号开关"); lg.Toggle(0); };
                Lever lv2 = Lever.Create(t, rig.P[1] + dir * (-0.9f * s), yaw, s, "2号开关");
                lv2.OnUse = delegate { SwitchToast(lv2, "2号开关"); lg.TogglePair(1, 2); };
                Lever lv3 = Lever.Create(t, rig.P[1] + dir * (-0.9f * s) + lat * (0.62f * s), yaw, s, "3号开关");
                lv3.OnUse = delegate { SwitchToast(lv3, "3号开关"); lg.Toggle(3); };
                bool valveDown = false;   // 4号开关（旧阀）：扳下时四盏灯全灭、开关失效；拨回去灯才重新听其他开关的话
                Lever trap = Lever.Create(t, rig.P[1] + dir * (0.15f * s) + lat * (-1.0f * s), yaw, s, "4号开关");
                trap.OnUse = delegate
                {
                    valveDown = !valveDown;
                    SwitchToast(trap, "4号开关");
                    lg.SetBlockAll(valveDown);
                };
            }

            // 第 2 关（P3 出口）：星序门·五 —— 五根星桩（4 / 2 / 5 / 1 / 3 个光点），按 1→2→3→4→5 触碰，错一次重来
            {
                RuneGate g = GateAt(t, rig, 3, s, out Vector3 dir, out Vector3 lat);
                StarGate sg = StarGate.Attach(g, 5, s);
                int[] ranks = new int[] { 4, 2, 5, 1, 3 };
                for (int k = 0; k < 5; k++)
                    StarPillar.Create(t, rig.P[3] + dir * (-1.0f * s) + lat * ((k - 2) * 0.55f * s), sg, ranks[k], s);
            }

            // 第 3 关（P5 出口）：三灯留中间 —— 初始 亮·灭·亮，只留中间那盏（左右要关、中间要开，三个开关都要动）
            {
                RuneGate g = GateAt(t, rig, 5, s, out Vector3 dir, out Vector3 lat);
                LampGate lg = LampGate.Attach(g, new bool[] { true, false, true }, new bool[] { false, true, false },
                    "只留中间那盏 —— 闸门打开", s);
                yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                // 灯从右往左依次是第一盏、第二盏、第三盏
                string[] names = new string[] { "第三盏灯的开关", "第二盏灯的开关", "第一盏灯的开关" };
                for (int k = 0; k < 3; k++)
                {
                    int idx = k;
                    Lever lv = Lever.Create(t, rig.P[5] + dir * (-1.0f * s) + lat * ((k - 1) * 0.6f * s), yaw, s, names[k]);
                    lv.OnUse = delegate { lg.Toggle(idx); };
                }
            }

            // 第 4 关（P7 出口与 P8 出口）：双生门 + 侧向强风 —— 两扇闸门轮流呼吸（周期更短），
            // 同时整段走廊不断刮来侧风/强风，站着会被吹偏推向边缘，必须蹲稳或抓准间隙冲过去。
            {
                RuneGate ga = GateAt(t, rig, 7, s, out Vector3 dir, out Vector3 lat);
                RuneGate gb = GateAt(t, rig, 8, s, out Vector3 dir2, out Vector3 lat2);
                OscGate og = ga.gameObject.AddComponent<OscGate>();
                og.A = ga;
                og.B = gb;
                og.Period = 1.9f;

                Vector3 min = rig.P[7], max = rig.P[7];
                for (int i = 7; i <= 8; i++)
                {
                    min = Vector3.Min(min, rig.P[i]);
                    max = Vector3.Max(max, rig.P[i]);
                }
                Vector3 center = (min + max) * 0.5f + Vector3.up * 0.9f * s;
                Vector3 size = (max - min) + new Vector3(4.8f, 5.5f, 4.8f) * s;
                Vector3 wdir, wlat;
                Frame(rig, 7, out wdir, out wlat);
                // 侧风：垂直于前进方向，把站着的人往石阶边缘推
                Vector3 side = wlat.sqrMagnitude > 0.01f ? wlat.normalized : Vector3.right;

                GameObject gz = new GameObject("TwinGateGust");
                gz.transform.SetParent(t, false);
                gz.transform.localPosition = center;
                GustZone gust = gz.AddComponent<GustZone>();
                gust.Size = size;
                gust.Direction = side;
                gust.CalmTime = 0.9f;
                gust.LightTime = 0.9f;
                gust.StrongTime = 3.4f;     // 强风占大头，只留很短的间隙
                gust.LightForce = 6.0f;
                gust.StrongForce = 13.0f;
                gust.HintLight = "风起了 —— 蹲下稳住，盯紧两扇门";
                gust.HintStrong = "强风来了 —— 蹲低别被吹下石阶，等门开的一瞬再冲";
                gust.HintCalm = "风势一缓 —— 站起来，抓住门的间隙！";
                gust.Motes = Trials.WindStreaks(t, center, size, side, 46, 1.35f);
            }

            // 第 5 关（P9 出口）：蹲影门 —— 在门前蹲下保持片刻，它就把你当影子
            {
                RuneGate g = GateAt(t, rig, 9, s, out Vector3 dir, out Vector3 lat);
                CrouchGate cg = g.gameObject.AddComponent<CrouchGate>();
                cg.Gate = g;
            }

            // 第 6 关（P11 之后）：风隙走廊（P12~P13）—— 微风 3 秒后立刻接强风；蹲下不受风，站着被慢慢吹向边缘
            {
                Vector3 min = rig.P[12], max = rig.P[12];
                for (int i = 12; i <= 13; i++)
                {
                    min = Vector3.Min(min, rig.P[i]);
                    max = Vector3.Max(max, rig.P[i]);
                }
                Vector3 center = (min + max) * 0.5f + Vector3.up * 0.9f * s;
                Vector3 size = (max - min) + new Vector3(4.6f, 5.5f, 4.6f) * s;
                Vector3 radial = new Vector3(center.x, 0f, center.z - 1.5f * s);
                if (radial.sqrMagnitude < 0.01f) radial = Vector3.right;
                radial.Normalize();

                GameObject gz = new GameObject("GustZone");
                gz.transform.SetParent(t, false);
                gz.transform.localPosition = center;
                GustZone gust = gz.AddComponent<GustZone>();
                gust.Size = size;
                gust.Direction = radial;
                gust.CalmTime = 1.7f;
                gust.LightTime = 3.0f;
                gust.StrongTime = 2.6f;
                gust.LightForce = 6.0f;
                gust.StrongForce = 15.0f;
                gust.Motes = Trials.WindStreaks(t, center, size, radial, 48, 1.35f);   // 蓝色风纹：只在起风时显示
            }

            // 第 7 关（P13 出口）：静候门 —— 站定不动约 1 秒，它就把你当成石头
            {
                RuneGate g = GateAt(t, rig, 13, s, out Vector3 dir, out Vector3 lat);
                StillGate st = g.gameObject.AddComponent<StillGate>();
                st.Gate = g;
            }

            // 第 8 关（P15 出口）：星序门·五 —— 五根星桩（2 / 5 / 1 / 3 / 4 个光点），按 1→2→3→4→5 触碰；
            // 点亮第一颗星后右上角出现 10 秒“重置倒计时”，超时或碰错都会让五根星桩随机换位并从第一颗重来。
            {
                RuneGate g = GateAt(t, rig, 15, s, out Vector3 dir, out Vector3 lat);
                StarGate sg = StarGate.Attach(g, 5, s);
                sg.TimeLimit = 10f;   // 点亮第一盏灯后右上角出现 10 秒重置倒计时
                int[] ranks = new int[] { 2, 5, 1, 3, 4 };
                StarPillar[] pillars = new StarPillar[5];
                Vector3[] slots = new Vector3[5];
                for (int k = 0; k < 5; k++)
                {
                    slots[k] = rig.P[15] + dir * (-1.0f * s) + lat * ((k - 2) * 0.55f * s);
                    pillars[k] = StarPillar.Create(t, slots[k], sg, ranks[k], s);
                }
                sg.SetPillars(pillars, slots);
            }

            // 石子机关：P4 出口与 P8 出口各一道青蓝石闸 —— 掷石子砸进石臼才会打开
            StoneGateAt(t, rig, 4, 0.62f, -0.72f, 3, -0.72f, -0.10f, s);
            StoneGateAt(t, rig, 8, 0.65f, -0.65f, 8, -0.72f, -0.45f, s);

            RestockAt(t, rig, 16, 0.0f, 0.85f, s);
        }

        /// <summary>第三幕全局警戒红光：绕胸腔中轴环形扫射，第八关闸门之后自动消失。</summary>
        static void BuildSkySweep(Transform t, ColossusRig rig, float s)
        {
            GameObject go = new GameObject("SkySweepLight");
            go.transform.SetParent(t, false);
            go.transform.localPosition = new Vector3(0f, (Colossus.FloorTop + Colossus.CeilBottom) * 0.5f * s, 1.5f * s);
            SkySweepLight sw = go.AddComponent<SkySweepLight>();

            // 第八关（P15 出口）闸门平面：穿过它即视为过了最后一关，红光不再出现
            Vector3 d = rig.P[16] - rig.P[15];
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) d = Vector3.forward;
            Vector3 dir = d.normalized;
            float maxc = Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.z));
            float pad = (rig.Half != null ? rig.Half[15] : 1.3f * s) / maxc;
            Vector3 gatePos = rig.P[15] + dir * pad;

            sw.Configure(t, s, gatePos, dir);
        }

        // ---------------- 入口石门 ----------------

        /// <summary>
        /// 掌心石门：立在掌心起点前面 1.3m（避开手掌石板），穿过去就被送进巨人体内（P[1]）。
        /// 返回的是玩家在掌心的出生点。
        /// </summary>
        static Vector3 BuildPalmGate(Transform t, ColossusRig rig, float s)
        {
            Vector3 palm = rig.P[0];
            Vector3 flat = new Vector3(36f - 44f, 0f, 18f - 30f);
            flat.Normalize();
            Vector3 gate = palm + flat * (1.3f * s);
            gate.y = palm.y + 0.02f;
            Quaternion rot = Quaternion.LookRotation(flat, Vector3.up);

            GameObject g = new GameObject("PalmGate");
            g.transform.SetParent(t, false);
            g.transform.position = gate;
            g.transform.rotation = rot;

            float W = 3.4f * s, H = 5.6f * s;
            for (int i = -1; i <= 1; i += 2)
            {
                Prim.Box(g.transform, new Vector3(i * W, 0.3f * s, 0f), new Vector3(1.4f * s, 2.4f * s, 1.4f * s), Pal.BronzeDark, "GateBase");
                Prim.Box(g.transform, new Vector3(i * W, H * 0.5f, 0f), new Vector3(1.0f * s, H, 1.0f * s), Pal.StoneGiantDark, "GatePost");
                Prim.Glow(g.transform, new Vector3(i * W, H * 0.55f, -0.52f * s), new Vector2(1.1f * s, 1.1f * s), Quaternion.identity, Pal.GlowWarm);
                Env.Point(g.transform, new Vector3(i * W, H * 0.55f, -0.7f * s), new Color(1f, 0.68f, 0.38f), 15f * s, 3.6f);
            }
            Prim.Box(g.transform, new Vector3(0f, H + 0.5f * s, 0f), new Vector3(W * 2f + 1.6f * s, 1.0f * s, 1.2f * s), Pal.StoneGiantDark, "GateLintel");
            Prim.Glow(g.transform, new Vector3(0f, H + 0.5f * s, -0.62f * s), new Vector2(W * 1.5f, 0.4f * s), Quaternion.identity, Pal.RuneField);
            Prim.Glow(g.transform, new Vector3(0f, 0.025f * s, 0f), new Vector2(2.4f * s, 0.9f * s), Quaternion.Euler(90f, 0f, 0f), Pal.RuneField);

            GameObject trig = new GameObject("PalmGateTrigger");
            trig.transform.SetParent(g.transform, false);
            trig.transform.localPosition = new Vector3(0f, 0.9f * s, 0f);
            BoxCollider bc = trig.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(4.2f * s, 3.6f * s, 1.6f * s);
            PalmGateTrigger pgt = trig.AddComponent<PalmGateTrigger>();
            pgt.Inside = rig.P[1] + Vector3.up * 0.35f;
            Vector3 toNext = rig.P[2] - rig.P[1];
            pgt.Yaw = Mathf.Atan2(toNext.x, toNext.z) * Mathf.Rad2Deg;

            rig.SpawnYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            return palm - flat * (0.8f * s) + Vector3.up * 0.4f;
        }

        // ---------------- 工具 ----------------

        /// <summary>落脚石坐标系：dir = 沿路前进方向，lat = 关卡右手方向。</summary>
        static void Frame(ColossusRig rig, int idx, out Vector3 dir, out Vector3 lat)
        {
            int i1 = Mathf.Min(idx + 1, rig.P.Length - 1);
            int i0 = Mathf.Min(idx, rig.P.Length - 2);
            Vector3 d = rig.P[i1] - rig.P[i0];
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) d = Vector3.forward;
            dir = d.normalized;
            lat = new Vector3(dir.z, 0f, -dir.x);
        }

        /// <summary>在节点 idx 的出口边缘生成一道符文闸门。</summary>
        static RuneGate GateAt(Transform t, ColossusRig rig, int idx, float s, out Vector3 dir, out Vector3 lat)
        {
            Vector3 d = rig.P[idx + 1] - rig.P[idx];
            d.y = 0f;
            dir = d.normalized;
            lat = new Vector3(dir.z, 0f, -dir.x);
            float maxc = Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.z));
            float pad = (rig.Half != null ? rig.Half[idx] : 1.3f * s) / maxc;
            Vector3 pos = rig.P[idx] + dir * pad;
            return RuneGate.Create(t, pos, dir, s);
        }

        static void PlaceTablet(Transform t, ColossusRig rig, int nodeIdx, char c, float latOff, float dirOff, float s, string tabletKey)
        {
            Vector3 d = rig.P[nodeIdx + 1] - rig.P[nodeIdx];
            d.y = 0f;
            Vector3 dir = d.normalized;
            Vector3 lat = new Vector3(dir.z, 0f, -dir.x);
            Vector3 pos = rig.P[nodeIdx] + dir * (dirOff * s) + lat * (latOff * s) + Vector3.up * 0.03f;
            LetterTablet tab = LetterTablet.Spawn(t, pos, 0f, c);
            tab.TabletKey = tabletKey;
            tab.name = "Tablet_" + c;
        }

        static void RiddleAt(Transform t, ColossusRig rig, int nodeIdx, string text, float s)
        {
            if (string.IsNullOrEmpty(text)) return;
            Vector3 d = rig.P[nodeIdx + 1] - rig.P[nodeIdx];
            d.y = 0f;
            Vector3 dir = d.normalized;
            Vector3 lat = new Vector3(dir.z, 0f, -dir.x);
            Vector3 pos = rig.P[nodeIdx] + dir * (-0.4f * s) + lat * (0.82f * s);
            float yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
            RiddleStone r = RiddleStone.Create(t, pos, yaw, text);
            r.name = "Riddle_" + nodeIdx;
        }

        static void RestockAt(Transform t, ColossusRig rig, int nodeIdx, float latOff, float dirOff, float s)
        {
            Vector3 d = rig.P[nodeIdx + 1] - rig.P[nodeIdx];
            d.y = 0f;
            Vector3 dir = d.normalized;
            Vector3 lat = new Vector3(dir.z, 0f, -dir.x);
            Vector3 pos = rig.P[nodeIdx] + dir * (dirOff * s) + lat * (latOff * s) + Vector3.up * 0.02f;
            Trials.Restock(t, pos, 210f, 1f);
        }

        static string ActTitle(int act)
        {
            return act == 1 ? "第一幕 · 地面巨人" : (act == 2 ? "第二幕 · 海之巨人" : "第三幕 · 天空巨人");
        }

        static string Objective(int act, string word, int stage)
        {
            int have = Mathf.Min(GameState.MatchCount(word), word.Length);
            string head = ActTitle(act);
            if (have >= word.Length) return head + "   石板已集齐 · 带到额顶祭坛";
            return head + "   石板 " + have + " / " + word.Length;
        }

        static void MechanicToast(int act, int st)
        {
            if (st != 0) return;   // 其余各节由碑文给出提示
            string s;
            if (act == 1) s = "你已在巨人体内。每节出口都有一道符文闸门 —— 读碑文，想办法把它打开。";
            else if (act == 2) s = "海之巨人的体内。潮汐、罗盘、浮标、雾息、缆绳与水闸 —— 读碑文，想办法开门。";
            else s = "云上的巨人体内。这里的门认光、认星序、认节拍。读碑文，想办法开门。";
            if (HUD.I != null) HUD.I.StartCoroutine(ToastLater(s, 3.4f));
        }

        static IEnumerator ToastLater(string s, float delay)
        {
            float t = 0f;
            while (t < delay)
            {
                t += Time.deltaTime;
                yield return null;
            }
            if (HUD.I != null) HUD.I.Toast(s, 7f);
        }

        static string Num(int n)
        {
            switch (n)
            {
                case 1: return "一";
                case 2: return "二";
                case 3: return "三";
                case 4: return "四";
                case 5: return "五";
                case 6: return "六";
                default: return n.ToString();
            }
        }

        /// <summary>扳动 1~4 号开关时只报开关自己的名字与动作，不再附带灯的说明。</summary>
        static void SwitchToast(Lever lv, string name)
        {
            if (HUD.I == null) return;
            HUD.I.Toast(name + (lv != null && lv.IsDown ? "被扳下了" : "扳回去了"), 2.2f);
        }

        /// <summary>节碑站位：放在该节点落脚石旁边 2.7m（纯装饰）。</summary>
        static Vector3 BeaconSpot(ColossusRig rig, int idx, int k, float s)
        {
            Vector3 dir, lat;
            Frame(rig, idx, out dir, out lat);
            float side = (k % 2 == 0) ? 1f : -1f;
            return rig.P[idx] + lat * side * (2.5f * s) + Vector3.up * (0.12f * s);
        }

        static void Zone(Transform t, ColossusRig rig, int i0, int i1, float mult, string label)
        {
            Vector3 min = rig.P[i0], max = rig.P[i0];
            for (int i = i0; i <= i1; i++)
            {
                min = Vector3.Min(min, rig.P[i]);
                max = Vector3.Max(max, rig.P[i]);
            }
            Vector3 c = (min + max) * 0.5f;
            Vector3 size = max - min + new Vector3(5f, 5f, 5f);
            PerceptionZone.Create(t, c, size, mult, label, "");
        }
    }

    /// <summary>
    /// 掉到胸腔地板（或更低）时按"坠落"处理，回到最近落脚石的检查点。
    /// Sky=true（天空巨人）：不落在体内地板上，而是穿过躯体坠出巨人体外后再失败。
    /// </summary>
    public class AbyssGuard : MonoBehaviour
    {
        public float LimitY = 57.45f;
        public bool Sky;
        public bool Sea;
        public float WaterY = -2.15f;

        void Update()
        {
            GameDirector d = GameDirector.I;
            if (d == null || d.PlayerTransform == null || d.Cinematic || d.Paused || d.InMenu) return;
            // 海之巨人：无论是否已进入体内，掉进海里都会溺水
            if (Sea && d.PlayerTransform.position.y < WaterY)
            {
                d.OnSeaDrown();
                return;
            }
            if (!GameState.InsideBody) return;
            if (d.PlayerTransform.position.y < LimitY)
            {
                // 海之巨人体内底部就是海水：一踩进去直接溺水；天空巨人镂空坠落；地面巨人陷进沼泽
                if (Sea) d.OnSeaDrown();
                else if (Sky) d.OnSkyFall();
                else d.OnFallFail();
            }
        }
    }

    /// <summary>海面浪纹轻微漂移与起伏（纯视觉）。</summary>
    public class SeaWaves : MonoBehaviour
    {
        public Transform[] Strips;
        public Vector3[] Base;
        public float[] Phase;
        public float[] Amp;
        public float[] Speed;

        void Update()
        {
            if (Strips == null) return;
            float t = Time.time;
            for (int i = 0; i < Strips.Length; i++)
            {
                Transform tr = Strips[i];
                if (tr == null) continue;
                Vector3 p = Base[i];
                float ph = Phase != null ? Phase[i] : 0f;
                float amp = Amp != null ? Amp[i] : 1f;
                float sp = Speed != null ? Speed[i] : 0.5f;
                p.x += Mathf.Sin(t * sp + ph) * amp;
                p.z += Mathf.Cos(t * sp * 0.7f + ph) * amp * 0.45f;
                p.y += Mathf.Sin(t * 1.25f + ph) * 0.05f;
                tr.localPosition = p;
            }
        }
    }

    /// <summary>掌心石门：走近按 E 或直接穿过门洞，都会被送进巨人体内。</summary>
    public class PalmGateTrigger : MonoBehaviour
    {
        public Vector3 Inside;
        public float Yaw;

        bool _done;

        void Update()
        {
            if (_done) return;
            GameDirector d = GameDirector.I;
            if (d == null || d.PlayerTransform == null || d.Cinematic || d.InMenu) return;

            Vector3 a = d.PlayerTransform.position;
            Vector3 b = transform.position;
            float dist = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
            bool near = dist < 2.6f;
            if (near && d.AcceptsGameplayInput)
            {
                if (HUD.I != null) HUD.I.Prompt("E   穿过石门 · 进入巨人体内");
                if (Input.GetKeyDown(KeyCode.E)) Enter();
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (_done) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            Enter();
        }

        void Enter()
        {
            if (_done) return;
            _done = true;
            StartCoroutine(Go());
        }

        IEnumerator Go()
        {
            if (HUD.I != null)
            {
                HUD.I.Prompt(null);
                HUD.I.Fade(1f, 0.35f);
            }
            yield return new WaitForSeconds(0.5f);

            GameDirector d = GameDirector.I;
            if (d != null && d.Player != null)
            {
                d.Player.Teleport(Inside, Yaw, true);
                if (d.Cam != null) d.Cam.SnapToPlayer();
            }
            yield return null;

            // 真正进入巨人体内之后，警戒（感知）才开始工作、左下角才出现警戒条；
            // 同时把重生点立刻移到体内的落脚石上（否则摔倒后会被送回掌心门外、进不来）
            if (d != null)
            {
                d.EnterBody();
                d.SetCheckpoint(Inside, Yaw, GameState.Stage);
            }
            if (HUD.I != null)
            {
                HUD.I.Toast("你已在巨人体内 · 别惊动它", 5f);
                HUD.I.Fade(0f, 0.7f);
            }
        }
    }
}
