using System.Collections;
using UnityEngine;

namespace Silence
{
    /// <summary>总导演：主菜单、存档、搭世界、走流程、处理死亡与过场。</summary>
    public class GameDirector : MonoBehaviour
    {
        public static GameDirector I;

        public PlayerController Player;
        public PlayerCamera Cam;
        public Transform World;
        public LevelSetup Level;

        public Transform PlayerTransform { get { return Player != null ? Player.transform : null; } }

        public bool PuzzleOpen;
        public bool Cinematic;

        public Vector3 CheckpointPos;
        public float CheckpointYaw;
        public StageId CheckpointStage = StageId.None;

        public bool InMenu { get; private set; }
        public bool Paused { get; private set; }

        bool _busy;
        bool _dead;
        int _curAct = 1;
        float _menuT;
        string _lastZoneHint = "";
        float _zoneHintCd;

        public int CurrentAct { get { return _curAct; } }
        public bool SeaGiant { get { return _curAct == 2; } }
        public bool SkyGiant { get { return _curAct == 3; } }
        /// <summary>第二幕海面的高度：掉到这条线以下即溺水。</summary>
        public const float SeaWaterY = -2.15f;

        public static string ActLabel(int act)
        {
            return act == 1 ? "第一幕 · 地面巨人" : (act == 2 ? "第二幕 · 海之巨人" : "第三幕 · 天空巨人");
        }

        public bool AcceptsGameplayInput
        {
            get { return !Cinematic && !PuzzleOpen && !_busy && !_dead && Player != null && !Paused && !InMenu; }
        }

        void Awake()
        {
            I = this;
        }

        void Start()
        {
            Pal.Init();
            GameSettings.Load();
            GameState.ResetAll();
            BuildPersistent();
            GameSettings.Apply();
            StartCoroutine(ShowMainMenu());
        }

        // ---------------- 构建 ----------------

        void BuildPersistent()
        {
            // 音频
            GameObject audioGO = new GameObject("Audio");
            audioGO.transform.SetParent(transform, false);
            audioGO.AddComponent<AudioDirector>();

            // 相机
            GameObject camGO = new GameObject("GameCamera");
            camGO.transform.SetParent(transform, false);
            Camera c = camGO.AddComponent<Camera>();
            c.tag = "MainCamera";
            c.nearClipPlane = 0.08f;
            c.farClipPlane = 1200f;
            c.fieldOfView = 62f;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.01f, 0.012f, 0.016f);
            c.allowHDR = true;
            c.allowMSAA = true;
            camGO.AddComponent<AudioListener>();
            camGO.AddComponent<FilmGrade>();
            Cam = camGO.AddComponent<PlayerCamera>();
            Cam.Cam = c;

            // UI
            GameObject uiGO = new GameObject("UI");
            uiGO.transform.SetParent(transform, false);
            UIRoot ur = uiGO.AddComponent<UIRoot>();
            ur.Build();
            HUD hud = uiGO.AddComponent<HUD>();
            hud.Build();
            PuzzleUI pu = uiGO.AddComponent<PuzzleUI>();
            pu.Build();
            MenuUI menu = uiGO.AddComponent<MenuUI>();
            menu.Build();

            // 玩家
            GameObject p = new GameObject("Player");
            p.transform.SetParent(transform, false);
            CharacterController cc = p.AddComponent<CharacterController>();
            cc.height = 1.78f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.89f, 0f);
            PlayerController pc = p.AddComponent<PlayerController>();
            p.AddComponent<Interactor>();
            Perception perc = p.AddComponent<Perception>();
            p.AddComponent<Toolbelt>();
            p.AddComponent<Vitals>();
            Player = pc;
            PlayerFigure fig = PlayerFigure.Build(null, Vector3.zero);
            pc.Init(Cam, fig);
            Cam.Target = p.transform;
            perc.Init(pc);

            // 主菜单期间不跑角色物理，光标可见
            Player.enabled = false;
            Player.InputEnabled = false;
            perc.Paused = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ApplyEnvironment(StageId stage)
        {
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientIntensity = 1f;

            int v = (int)stage;
            if (v >= 41 && v <= 46)
            {
                // 第二幕·海之巨人：咸湿海雾与冷蓝环境光
                RenderSettings.fogColor = new Color(0.30f, 0.40f, 0.47f);
                RenderSettings.fogDensity = 0.0056f;
                RenderSettings.ambientLight = new Color(0.27f, 0.36f, 0.42f);
            }
            else if (v >= 21 && v <= 28)
            {
                RenderSettings.fogColor = new Color(0.48f, 0.54f, 0.62f);
                RenderSettings.fogDensity = 0.0050f;
                RenderSettings.ambientLight = new Color(0.34f, 0.39f, 0.46f);
            }
            else if (stage == StageId.Ending)
            {
                // 终章：黄沙与枢纽站整体压暗，只留下枢纽站自己的冷光作焦点
                RenderSettings.fogColor = new Color(0.33f, 0.27f, 0.20f);
                RenderSettings.fogDensity = 0.0066f;
                RenderSettings.ambientLight = new Color(0.25f, 0.22f, 0.19f);
            }
            else if (stage == StageId.Prologue)
            {
                // 秋日傍晚（16:00）：暖橙粉薄雾，偏紫的柔和环境光
                RenderSettings.fogColor = new Color(0.72f, 0.54f, 0.44f);
                RenderSettings.fogDensity = 0.0022f;
                RenderSettings.ambientLight = new Color(0.50f, 0.45f, 0.56f);
            }
            else
            {
                // 洞窟底部：环境光必须托住暗部，否则只剩提灯一个小光斑
                RenderSettings.fogColor = new Color(0.085f, 0.092f, 0.108f);
                RenderSettings.fogDensity = 0.0034f;
                RenderSettings.ambientLight = new Color(0.30f, 0.32f, 0.37f);
            }
        }

        // ---------------- 主菜单 / 存档 ----------------

        IEnumerator ShowMainMenu()
        {
            InMenu = true;
            Paused = false;
            Cinematic = false;
            _busy = false;
            _dead = false;
            Time.timeScale = 1f;
            if (MenuUI.I != null) MenuUI.I.HideAll();
            if (Player != null)
            {
                Player.enabled = false;
                Player.InputEnabled = false;
            }
            if (Perception.I != null) Perception.I.Paused = true;
            if (Cinematics.Active) Cinematics.Cancel();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (HUD.I != null)
            {
                HUD.I.ResetForMenu();
                HUD.I.FadeInstant(1f);
            }
            ClearWorld();
            yield return null;

            // 封面：清晨的美式住宅区，镜头在草坪上缓慢横移
            PrologueSetup ps = PrologueBuilder.Build(this);
            World = ps.transform;
            if (Cam != null) Cam.FloorY = -9999f;
            ApplyEnvironment(StageId.Prologue);
            Pal.SetRuneLevel(0.06f, new Color(1f, 0.42f, 0.28f));
            if (AudioDirector.I != null)
            {
                AudioDirector.I.Ambience(0.26f, 0.14f, 0.20f);
                // 主页面背景乐：Heart and Soul（从结尾黑屏回到主页时在这里切换）
                AudioDirector.I.PlayHeartAndSoul();
            }
            if (Player != null)
            {
                Player.KillY = -99999f;
                Player.Teleport(new Vector3(0f, -80f, 0f), 0f, true);
                if (Player.FigureRoot != null) Player.FigureRoot.gameObject.SetActive(false);
            }
            Vector3 look = new Vector3(0f, 3.4f, 24f);
            Cam.CineDamp = 3.5f;
            Cam.CineSnap(new Vector3(15.5f, 4.4f, -9f), look, 46f);
            _menuT = 0f;
            yield return null;
            if (HUD.I != null) HUD.I.Fade(0f, 1.8f);
            yield return new WaitForSecondsRealtime(0.35f);
            if (MenuUI.I != null) MenuUI.I.ShowMain();
        }

        public void NewGame()
        {
            if (!InMenu) return;
            if (MenuUI.I != null) MenuUI.I.HideAll();
            StopAllCoroutines();
            SaveSystem.Delete();
            GameState.ResetAll();
            // 点击“新游戏”：背景音乐从头播放，不接主页面已经播到的位置
            if (AudioDirector.I != null) AudioDirector.I.RestartHeartAndSoul();
            StartCoroutine(StartGameRoutine(null));
        }

        public void ContinueGame()
        {
            if (!InMenu) return;
            SaveData d = SaveSystem.Load();
            if (d == null)
            {
                if (MenuUI.I != null) MenuUI.I.Toast("还没有存档", 2.6f);
                return;
            }
            if (MenuUI.I != null) MenuUI.I.HideAll();
            StopAllCoroutines();
            StartCoroutine(StartGameRoutine(d));
        }

        public void LoadGame()
        {
            if (!InMenu && !Paused) return;
            SaveData d = SaveSystem.Load();
            if (d == null)
            {
                if (MenuUI.I != null) MenuUI.I.Toast("还没有存档 · 进入关卡后会自动保存", 2.8f);
                return;
            }
            Paused = false;
            Time.timeScale = 1f;
            if (MenuUI.I != null) MenuUI.I.HideAll();
            StopAllCoroutines();
            StartCoroutine(StartGameRoutine(d));
        }

        IEnumerator StartGameRoutine(SaveData d)
        {
            InMenu = false;
            Paused = false;
            Time.timeScale = 1f;
            _dead = false;
            _busy = true;
            Cinematic = true;
            if (Perception.I != null) Perception.I.Paused = false;
            if (Player != null)
            {
                Player.enabled = true;
                Player.InputEnabled = false;
                Player.Frozen = true;
                if (Player.FigureRoot != null) Player.FigureRoot.gameObject.SetActive(true);
            }
            if (HUD.I != null)
            {
                HUD.I.ResetForMenu();
                HUD.I.FadeInstant(1f);
                HUD.I.Letterbox(1f);
            }
            yield return new WaitForSecondsRealtime(0.3f);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (d == null || d.stage <= (int)StageId.Prologue)
            {
                GameState.ResetAll();
                StartCoroutine(RunGame());
                yield break;
            }
            yield return RestoreFromSave(d);
        }

        IEnumerator RestoreFromSave(SaveData d)
        {
            // 读档直接回到遗迹内：主菜单的 Heart and Soul 在这里淡出，不再跟到关卡里
            if (AudioDirector.I != null) AudioDirector.I.FadeMusicOut(0.9f);
            ClearWorld();
            yield return null;

            GameState.ResetAll();
            GameState.Stage = (StageId)d.stage;
            GameState.Checkpoint = (StageId)d.checkpoint;
            GameState.InsideBody = d.insideBody;
            GameState.WordSolved1 = d.word1;
            GameState.WordSolved2 = d.word2;
            GameState.WordSolved3 = d.word3;
            GameState.PerceptionDeaths = d.deaths;
            GameState.PlaySeconds = d.playSeconds;

            Vector3 pos = new Vector3(d.px, d.py, d.pz);
            float yaw = d.yaw;
            int v = d.stage;

            // 兼容旧存档：旧版天空巨人石板前缀为 "2:"；现在天空巨人是第三幕，对应 "3:"
            string tabletData = d.tablets;
            if (v >= 21 && v <= 28 && !string.IsNullOrEmpty(tabletData) && tabletData.Contains("2:"))
            {
                string[] parts = tabletData.Split(',');
                for (int i = 0; i < parts.Length; i++)
                    if (parts[i].StartsWith("2:")) parts[i] = "3:" + parts[i].Substring(2);
                tabletData = string.Join(",", parts);
            }

            if (v >= 11 && v <= 16)
            {
                _curAct = 1;
                SpawnAct1(true);
                TrialStage.Set(Mathf.Clamp(v - 10, 1, 5));
            }
            else if (v >= 41 && v <= 46)
            {
                _curAct = 2;
                SpawnAct2(true);
                TrialStage.Set(Mathf.Clamp(v - 40, 1, 6));
            }
            else
            {
                _curAct = 3;
                SpawnAct3(true);
                TrialStage.Set(Mathf.Clamp(v - 20, 1, 8));
            }

            // 恢复已收集石板：新存档按石板编号恢复；旧存档只有字母串，则反推并清理重复字母
            if (!string.IsNullOrEmpty(tabletData)) GameState.LoadTablets(tabletData);
            else GameState.RebuildTabletsFromLetters(d.letters);
            GameState.RebuildLettersFromTablets();

            // 校验存档坐标：旧版本存档（旧路线坐标）或异常位置不在任何落脚石/石阶上时，回到最近的落脚石
            pos = ValidateLoadPos(pos);

            Player.KillY = _curAct == 3 ? -55f : (_curAct == 2 ? -60f : -400f);
            Player.enabled = true;
            // 关键：主菜单封面用的是"过场镜头"，读档后必须把相机交还给玩家，
            // 否则相机会一直停在封面机位（正对着洞壁），看起来像卡死
            if (Cam != null)
            {
                Cam.Cinematic = false;
                Cam.FollowSpeed = 0f;
            }
            Player.Teleport(pos, yaw, true);
            Cam.SnapToPlayer();
            SetCheckpoint(pos, yaw, d.checkpoint > 0 ? (StageId)d.checkpoint : (StageId)d.stage);
            // 读取遗迹内的存档时，银色右手已经是既成事实
            if (Player.Figure != null) Player.Figure.SetSilverHand(true);

            if (Perception.I != null)
            {
                Perception.I.Paused = false;
                Perception.I.ResetTo(GameState.InsideBody ? 16f : 8f);
            }
            GameState.Hp = 100f;
            GameState.Suffocation = 0f;
            if (Vitals.I != null) Vitals.I.ResetState();
            if (Toolbelt.I != null) Toolbelt.I.ResetForLevel();

            if (HUD.I != null)
            {
                HUD.I.ResetLetters();
                HUD.I.RefreshLetters(GameState.Letters, GameState.TargetWord);
                HUD.I.ShowMeter(GameState.InsideBody);
                int need = GameState.TargetWord.Length;
                int have = Mathf.Min(GameState.MatchCount(GameState.TargetWord), need);
                HUD.I.SetObjective(ActLabel(_curAct),
                    _curAct == 1 ? "石板 " + have + " / " + need : "石板 " + have + " / " + need);
                HUD.I.HideAll(false);
                HUD.I.Letterbox(0f);
                HUD.I.Fade(0f, 1.6f);
                HUD.I.ShowControls(10f);
                HUD.I.Toast("已回到上一存档点", 3.2f);
            }

            Cinematic = false;
            _busy = false;
            Player.InputEnabled = true;
            Player.Frozen = false;
            yield return null;
        }

        /// <summary>读档坐标是否在当前的落脚石 / 石阶上；不是则返回最近的落脚石顶面（避免读旧档后一直往下掉）。</summary>
        Vector3 ValidateLoadPos(Vector3 pos)
        {
            if (Level == null) return pos;
            ColossusRig rig = Level.Rig;
            if (rig == null || rig.P == null || rig.P.Length == 0)
                return Level.Spawn != Vector3.zero ? Level.Spawn : pos;

            Vector3[] P = rig.P;
            for (int i = 0; i < P.Length; i++)
            {
                float half = rig.Half != null && i < rig.Half.Length ? rig.Half[i] : 1.8f;
                float dh = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(P[i].x, P[i].z));
                if (dh <= half + 0.6f && Mathf.Abs(pos.y - P[i].y) <= 1.2f) return pos;
            }
            for (int i = 0; i < P.Length - 1; i++)
            {
                Vector3 a = P[i], b = P[i + 1];
                Vector2 ab = new Vector2(b.x - a.x, b.z - a.z);
                float L2 = ab.sqrMagnitude;
                if (L2 < 0.01f) continue;
                Vector2 ap = new Vector2(pos.x - a.x, pos.z - a.z);
                float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / L2);
                Vector2 closest = new Vector2(a.x, a.z) + ab * t;
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), closest);
                float y = Mathf.Lerp(a.y, b.y, t);
                if (d <= 1.9f && Mathf.Abs(pos.y - y) <= 1.4f) return pos;
            }

            float best = float.MaxValue;
            Vector3 snap = P[0] + Vector3.up * 0.3f;
            for (int i = 0; i < P.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(P[i].x, P[i].z));
                if (d < best) { best = d; snap = P[i] + Vector3.up * 0.3f; }
            }
            if (snap.y < 0.4f && Level.Spawn != Vector3.zero) snap = Level.Spawn + Vector3.up * 0.2f;
            return snap;
        }

        /// <summary>写存档：manual=true 保存玩家当前所在位置；false 保存关卡检查点（进入关卡 / 小节时自动调用）。</summary>
        public void SaveNow(bool manual)
        {
            if (InMenu) return;
            int st = (int)GameState.Stage;
            if (st == (int)StageId.Ending || st == (int)StageId.Complete) return;

            SaveData d = new SaveData();
            d.stage = st;
            d.checkpoint = (int)CheckpointStage;
            Vector3 pos = CheckpointPos;
            float yaw = CheckpointYaw;
            if (st == (int)StageId.Prologue)
            {
                pos = PrologueBuilder.PlayerSpot;
                yaw = PrologueBuilder.PlayerYaw;
            }
            else if (manual && PlayerTransform != null && !_dead)
            {
                pos = PlayerTransform.position;
                yaw = Cam != null ? Cam.Yaw : CheckpointYaw;
            }
            d.px = pos.x; d.py = pos.y; d.pz = pos.z; d.yaw = yaw;
            d.letters = new string(GameState.Letters.ToArray());
            d.tablets = GameState.TabletsToSave();
            d.word1 = GameState.WordSolved1;
            d.word2 = GameState.WordSolved2;
            d.word3 = GameState.WordSolved3;
            d.insideBody = GameState.InsideBody;
            d.deaths = GameState.PerceptionDeaths;
            d.playSeconds = GameState.PlaySeconds;
            d.manual = manual;
            SaveSystem.Save(d);
        }

        /// <summary>手动保存当前游玩位置（暂停菜单按钮 / F5）。</summary>
        public void ManualSave()
        {
            if (InMenu) return;
            if (GameState.Stage == StageId.Ending || GameState.Stage == StageId.Complete) return;
            SaveNow(true);
            if (HUD.I != null) HUD.I.Toast("已保存当前进度 · 可在菜单「加载上一存档点」回到这里", 3.4f);
        }

        public void EnterBody()
        {
            if (GameState.InsideBody) return;
            GameState.InsideBody = true;
            if (Perception.I != null) Perception.I.ResetTo(12f);
            if (HUD.I != null) HUD.I.ShowMeter(true);
        }

        public void PauseGame()
        {
            if (Paused || InMenu || PuzzleOpen) return;
            Paused = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (HUD.I != null) HUD.I.Prompt(null);
            if (MenuUI.I != null) MenuUI.I.ShowPause();
        }

        public void ResumeGame()
        {
            if (!Paused) return;
            Paused = false;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (MenuUI.I != null) MenuUI.I.HideAll();
        }

        public void ReturnToMainMenu()
        {
            if (InMenu) return;
            StopAllCoroutines();
            _dead = false;
            _busy = false;
            Cinematic = false;
            Paused = false;
            PuzzleOpen = false;
            Time.timeScale = 1f;
            if (PuzzleUI.I != null && PuzzleUI.I.IsOpen) PuzzleUI.I.Close();
            StartCoroutine(ShowMainMenu());
        }

        // ---------------- 主流程 ----------------

        IEnumerator RunGame()
        {
            HUD.I.ResetForMenu();
            HUD.I.FadeInstant(1f);
            HUD.I.HideAll(true);
            HUD.I.Letterbox(1f);
            ClearWorld();
            yield return new WaitForSeconds(0.6f);
            yield return null;

            // 序章
            _curAct = 0;
            GameState.Stage = StageId.Prologue;
            GameState.InsideBody = false;
            GameState.ClearLetters();
            // 新游戏开场：双手都是肉色，直到卡琳把银手交给他
            if (Player != null && Player.Figure != null) Player.Figure.SetSilverHand(false);
            PrologueSetup ps = PrologueBuilder.Build(this);
            World = ps.transform;
            if (Cam != null) Cam.FloorY = -9999f;
            Player.KillY = -400f;
            Player.enabled = true;
            Player.Teleport(PrologueBuilder.PlayerSpot, PrologueBuilder.PlayerYaw, true);
            Cam.SnapToPlayer();
            ApplyEnvironment(StageId.Prologue);
            if (AudioDirector.I != null)
            {
                AudioDirector.I.Ambience(0.34f, 0.16f, 0.28f);
                // 从主菜单一路带过来的 Heart and Soul 不重播、不中断（已在播则保持原进度）
                AudioDirector.I.PlayHeartAndSoul(false);
            }
            SetCheckpoint(PrologueBuilder.PlayerSpot, PrologueBuilder.PlayerYaw, StageId.Prologue);
            SaveNow(false);   // 进入关卡即自动保存

            Player.Frozen = true;
            Player.InputEnabled = false;
            yield return Cinematics.PrologueIntro(this);

            // ---- 交给玩家：这一段之后必须能走动、能进屋 ----
            HUD.I.Fade(0f, 1.2f);
            HUD.I.HideAll(false);
            HUD.I.SetObjective("傍晚 · 卡琳宅", "沿石径走到门廊，开门进屋");
            HUD.I.ShowControls(13f);
            HUD.I.Toast("WASD 移动    E 交互", 7f);
            Cinematic = false;
            _busy = false;
            Cam.Cinematic = false;
            Player.InputEnabled = true;
            Player.Frozen = false;
            Player.Teleport(PrologueBuilder.PlayerSpot, PrologueBuilder.PlayerYaw, true);
            Cam.SnapToPlayer();

            bool entered = false;
            if (ps.Door != null) ps.Door.OnEnter = delegate { entered = true; };

            // 三条进门的路：走进门廊 / 门口按 E / 兜底超时。任何一条都能保证关卡开始。
            float wait = 0f;
            bool promptShown = false;
            Vector3 doorSpot = new Vector3(0f, 0f, 21.2f);
            while (!entered)
            {
                wait += Time.unscaledDeltaTime;
                Vector3 pp = PlayerTransform.position;
                float dist = Vector3.Distance(new Vector3(pp.x, 0f, pp.z), doorSpot);
                bool near = dist < 7.5f;
                if (near)
                {
                    HUD.I.Prompt("E   开门");   // 每帧重申，提示条才不会被 0.2 秒计时淡出
                    if (!promptShown)
                    {
                        HUD.I.SetObjective("傍晚 · 卡琳宅", "打开门，她在等你");
                        promptShown = true;
                    }
                }
                else if (!near && promptShown)
                {
                    HUD.I.Prompt(null);
                    HUD.I.SetObjective("傍晚 · 卡琳宅", "沿石径走到门廊，开门进屋");
                    promptShown = false;
                }

                if (near && (dist < 3.4f || Input.GetKeyDown(KeyCode.E))) entered = true;
                if (wait > 120f) entered = true;   // 安全阀：不允许任何情况停在院子里
                yield return null;
            }

            HUD.I.Prompt(null);
            HUD.I.HideAll(true);
            HUD.I.Letterbox(1f);
            HUD.I.SetObjective("", "");

            // 开门进屋过场开始：Heart and Soul 在此淡出，切到客厅对话前正好停住，随后由对话背景乐《G小调柔板》接上
            if (AudioDirector.I != null) AudioDirector.I.FadeMusicOut(0.5f);

            // 大门平时是关着的：走到门口后把它向内推开
            if (ps != null && ps.DoorHinge != null) StartCoroutine(SwingDoor(ps.DoorHinge));
            yield return new WaitForSeconds(0.5f);

            yield return Cinematics.VeraTalk(this);

            HUD.I.Fade(1f, 2.4f);
            yield return new WaitForSeconds(2.6f);
            // 黑屏期间：卡琳留下的银色右手附到詹姆斯手上，再次亮起时已在遗迹前
            if (Player != null && Player.Figure != null) Player.Figure.SetSilverHand(true);
            yield return ActTransition(1);
        }

        IEnumerator SwingDoor(Transform hinge)
        {
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.55f));
                hinge.localRotation = Quaternion.Euler(0f, 104f * k, 0f);
                yield return null;
            }
            hinge.localRotation = Quaternion.Euler(0f, 104f, 0f);
        }

        IEnumerator ActTransition(int act)
        {
            Cinematic = true;
            _busy = true;
            HUD.I.HideAll(true);
            HUD.I.Letterbox(1f);
            HUD.I.FadeInstant(1f);
            yield return new WaitForSeconds(0.5f);

            ClearWorld();
            yield return null;

            ActBreaker.BreakCard(this, act);
            float cardT = 0f;
            while (cardT < 4.7f)
            {
                cardT += Time.unscaledDeltaTime;
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) break;
                yield return null;
            }

            if (act == 1)
            {
                _curAct = 1;
                SpawnAct1();
            }
            else if (act == 2)
            {
                _curAct = 2;
                SpawnAct2();
            }
            else
            {
                _curAct = 3;
                SpawnAct3();
            }
            yield return new WaitForSeconds(0.35f);

            if (act == 1) yield return Cinematics.ActReveal(this, 1);
            else if (act == 2) yield return Cinematics.Act2SeaStart(this);
            else yield return Cinematics.Act3Start(this);

            HUD.I.SetObjective(ActLabel(act),
                act == 1 ? "穿过掌心石门 · 进入巨人体内" : "石板 0 / " + GameState.TargetWord.Length);
            HUD.I.Letterbox(0f);
            HUD.I.HideAll(false);
            HUD.I.Fade(0f, 2.4f);
            HUD.I.ShowControls(14f);
            HUD.I.Toast(act == 1 ? "它不会追你。它只是听得见。" : (act == 2 ? "掉下去就是海。看清脚下的每一块石头。" : "全身都在听。大部分地方，走一步就够了"), 7f);
            // 进入遗迹后：屏幕上方浮现“已获得 Silence Hand”，停留后缓慢淡出（独立于字幕，不会冲突）
            if (act == 1) HUD.I.ShowAcquire("已获得  Silence Hand", 0.9f, 2.6f, 3.4f);
            Cinematic = false;
            _busy = false;
        }

        public LevelSetup SpawnAct1(bool restore = false)
        {
            ClearWorld();
            Pal.SetRuneLevel(0.10f, new Color(1f, 0.42f, 0.28f));
            LevelSetup ls = ActOneBuilder.Build(this);
            Level = ls;
            World = ls.transform;
            ApplyEnvironment(StageId.Act1_1);
            if (AudioDirector.I != null)
            {
                AudioDirector.I.Ambience(0.28f, 0.90f, 0.62f);
                // 第一幕背景乐：贝多芬第一交响曲（卡拉扬）
                AudioDirector.I.PlayActMusic(1);
            }
            if (!restore)
            {
                GameState.Stage = StageId.Act1_1;
                GameState.InsideBody = false;
                GameState.Hp = 100f;
                GameState.Suffocation = 0f;
                if (Vitals.I != null) Vitals.I.ResetState();
                Player.KillY = -400f;
                Player.enabled = true;
                Player.Teleport(ls.Spawn, ls.SpawnYaw, true);
                Cam.SnapToPlayer();
                if (Perception.I != null) Perception.I.ResetTo(8f);
                if (Toolbelt.I != null) Toolbelt.I.ResetForLevel();
                HUD.I.ShowMeter(false);   // 还没进入巨人体内，先不显示警戒条
                SetCheckpoint(ls.Spawn, ls.SpawnYaw, StageId.Act1_1);
                SaveNow(false);           // 进入关卡后自动保存
            }
            return ls;
        }

        /// <summary>第二幕 · 海之巨人：脚下是翻涌的大海，掉下去会溺水。</summary>
        public LevelSetup SpawnAct2(bool restore = false)
        {
            ClearWorld();
            Pal.SetRuneLevel(0.14f, new Color(0.30f, 0.82f, 1f));
            LevelSetup ls = ActTwoBuilder.Build(this);
            Level = ls;
            World = ls.transform;
            ApplyEnvironment(StageId.Act2_1);
            if (AudioDirector.I != null)
            {
                AudioDirector.I.Ambience(0.78f, 0.52f, 0.34f);
                // 第二幕背景乐：斯美塔那《沃尔塔瓦河》（卡拉扬）
                AudioDirector.I.PlayActMusic(2);
            }
            if (!restore)
            {
                GameState.Stage = StageId.Act2_1;
                GameState.InsideBody = false;
                GameState.Hp = 100f;
                GameState.Suffocation = 0f;
                if (Vitals.I != null) Vitals.I.ResetState();
                Player.KillY = -60f;
                Player.enabled = true;
                Player.Teleport(ls.Spawn, ls.SpawnYaw, true);
                Cam.SnapToPlayer();
                if (Perception.I != null) Perception.I.ResetTo(8f);
                if (Toolbelt.I != null) Toolbelt.I.ResetForLevel();
                HUD.I.ShowMeter(false);   // 还没进入巨人体内，先不显示警戒条
                SetCheckpoint(ls.Spawn, ls.SpawnYaw, StageId.Act2_1);
                SaveNow(false);           // 进入关卡后自动保存
            }
            return ls;
        }

        /// <summary>第三幕 · 天空巨人（原第二幕关卡）。</summary>
        public LevelSetup SpawnAct3(bool restore = false)
        {
            ClearWorld();
            Pal.SetRuneLevel(0.14f, new Color(1f, 0.42f, 0.28f));
            LevelSetup ls = ActThreeBuilder.Build(this);
            Level = ls;
            World = ls.transform;
            ApplyEnvironment(StageId.Act3_1);
            if (AudioDirector.I != null)
            {
                AudioDirector.I.Ambience(0.92f, 0.32f, 0.48f);
                // 第三幕背景乐：理查·施特劳斯《死与净化》（卡拉扬）
                AudioDirector.I.PlayActMusic(3);
            }
            if (!restore)
            {
                GameState.Stage = StageId.Act3_1;
                GameState.InsideBody = false;
                GameState.Hp = 100f;
                GameState.Suffocation = 0f;
                if (Vitals.I != null) Vitals.I.ResetState();
                Player.KillY = -55f;
                Player.enabled = true;
                Player.Teleport(ls.Spawn, ls.SpawnYaw, true);
                Cam.SnapToPlayer();
                if (Perception.I != null) Perception.I.ResetTo(8f);
                if (Toolbelt.I != null) Toolbelt.I.ResetForLevel();
                HUD.I.ShowMeter(false);   // 还没进入巨人体内，先不显示警戒条
                SetCheckpoint(ls.Spawn, ls.SpawnYaw, StageId.Act3_1);
                SaveNow(false);           // 进入关卡后自动保存
            }
            return ls;
        }

        public void ClearWorld()
        {
            if (World != null)
            {
                Destroy(World.gameObject);
                World = null;
            }
            Level = null;
        }

        // ---------------- 关卡事件 ----------------

        public void SetCheckpoint(Vector3 pos, float yaw, StageId stage)
        {
            CheckpointPos = pos;
            CheckpointYaw = yaw;
            CheckpointStage = stage;
            GameState.Checkpoint = stage;
        }

        public void EnterStage(StageId stage, Vector3 checkpoint, float yaw, string title, string sub, string line, string objective)
        {
            int cur = (int)GameState.Stage;
            int st = (int)stage;
            if (st == cur)
            {
                // 读档后重新踏入当前小节：不重复播标题卡、不写盘，但重生点仍要更新到这块落脚石
                SetCheckpoint(checkpoint, yaw, stage);
                HUD.I.SetObjective(objective, "");
                return;
            }
            // 只向前推进进度：读档后走回旧区域不会把存档倒退
            if (st > cur)
            {
                GameState.Stage = stage;
                SetCheckpoint(checkpoint, yaw, stage);
                SaveNow(false);   // 每进入一节自动保存
            }
            HUD.I.SetObjective(objective, "");
            StartCoroutine(StageCard(title, sub, line));
        }

        IEnumerator StageCard(string title, string sub, string line)
        {
            yield return new WaitForSeconds(0.3f);
            yield return HUD.I.TitleCard(title, sub, line, 1.7f);
        }

        public void OnLetterCollected(char c, string tabletKey = "")
        {
            // 同一块石板只记录一次；已经集齐时也忽略任何多余的字母
            if (!string.IsNullOrEmpty(tabletKey) && !GameState.MarkTablet(tabletKey)) return;
            if (GameState.MatchCount(GameState.TargetWord) >= GameState.TargetWord.Length) return;
            if (!GameState.AddLetter(c)) return;
            HUD.I.RefreshLetters(GameState.Letters, GameState.TargetWord);
            int need = GameState.TargetWord.Length;
            int have = Mathf.Min(GameState.MatchCount(GameState.TargetWord), need);
            string obj = ActLabel(_curAct);
            HUD.I.SetObjective(obj, "石板 " + have + " / " + need);
            if (have < need)
                HUD.I.Toast("石板收进拓印匣 · 还差 " + (need - have) + " 块", 3.4f);
            else
                HUD.I.Toast("全部石板已集齐 · 带到巨人额顶的祭坛", 5.5f);
            SaveNow(false);
        }

        public void OnAltarSolved(AltarPuzzle altar)
        {
            StartCoroutine(AltarSolvedRoutine(altar));
        }

        IEnumerator AltarSolvedRoutine(AltarPuzzle altar)
        {
            Cinematic = true;
            _busy = true;
            HUD.I.Letterbox(1f);
            HUD.I.HideAll(true);
            if (AudioDirector.I != null) AudioDirector.I.Rumble(1f);
            // 祭坛解谜完成：当前这尊巨人的背景乐淡出，幕终过场不再有音乐；下一幕生成时由 PlayActMusic 淡入新曲
            if (AudioDirector.I != null) AudioDirector.I.FadeMusicOut(2.2f);
            Cam.Shake(0.6f, 3.4f);
            yield return new WaitForSeconds(2.2f);

            if (_curAct == 1)
            {
                GameState.WordSolved1 = true;
                yield return Cinematics.Act1End(this);

                HUD.I.FadeInstant(1f);
                yield return new WaitForSeconds(0.5f);

                _curAct = 2;
                GameState.ClearLetters();
                HUD.I.ResetLetters();
                // 第二幕：海之巨人（六块石板 · ADRIFT）
                ActBreaker.BreakCard(this, 2);
                yield return new WaitForSeconds(4.4f);
                SpawnAct2();
                yield return new WaitForSeconds(0.4f);
                yield return Cinematics.Act2SeaStart(this);

                HUD.I.SetObjective(ActLabel(2), "石板 0 / " + GameState.TargetWord.Length);
                HUD.I.Letterbox(0f);
                HUD.I.HideAll(false);
                HUD.I.Fade(0f, 2.6f);
                HUD.I.ShowControls(14f);
                HUD.I.Toast("掉下去就是海。看清脚下的每一块石头。", 6f);
                Cinematic = false;
                _busy = false;
            }
            else if (_curAct == 2)
            {
                GameState.WordSolved2 = true;
                yield return Cinematics.ActSeaEnd(this);

                HUD.I.FadeInstant(1f);
                yield return new WaitForSeconds(0.5f);

                _curAct = 3;
                GameState.ClearLetters();
                HUD.I.ResetLetters();
                // 第三幕：天空巨人（原第二幕，八块石板 · EXIGUOUS）
                ActBreaker.BreakCard(this, 3);
                yield return new WaitForSeconds(4.4f);
                SpawnAct3();
                yield return new WaitForSeconds(0.4f);
                yield return Cinematics.Act3Start(this);

                HUD.I.SetObjective(ActLabel(3), "石板 0 / " + GameState.TargetWord.Length);
                HUD.I.Letterbox(0f);
                HUD.I.HideAll(false);
                HUD.I.Fade(0f, 2.6f);
                HUD.I.ShowControls(14f);
                HUD.I.Toast("脚踩空就是结束。看清再走。", 6f);
                Cinematic = false;
                _busy = false;
            }
            else
            {
                GameState.WordSolved3 = true;
                HUD.I.Fade(1f, 2.4f);
                yield return new WaitForSeconds(2.8f);
                yield return Cinematics.Ending(this);
                HUD.I.Fade(1f, 1.6f);
                yield return new WaitForSeconds(1.4f);
                GameState.Stage = StageId.Complete;
                SaveSystem.Delete();   // 通关：清掉旧档，回到主菜单
                ReturnToMainMenu();
            }
        }

        // ---------------- 死亡 / 失败（扣生命值） ----------------
        // 窒息失败 -20%，摔落/溺水失败 -25%，警戒条满失败 -30%；
        // 无论哪种失败，生命扣光 → 一律从当前这尊巨人的第一关重来（生命回满、石板清空）；
        // 没扣光 → 回到上一存档点，已通过的关卡与石板都保留。

        const int LoseSuffocate = 20;
        const int LoseFall = 25;
        const int LoseExposed = 30;

        bool ApplyFail(int penaltyPercent, out bool restarted)
        {
            restarted = false;
            GameState.Hp = Mathf.Max(0f, GameState.Hp - penaltyPercent);
            if (GameState.Hp <= 0.01f)
            {
                GameState.Hp = 100f;
                restarted = true;
                StartCoroutine(RestartActRoutine());
                return true;
            }
            return false;
        }

        /// <summary>生命耗尽：从当前这尊巨人的第一关重新开始（生命回满、石板清空）。</summary>
        IEnumerator RestartActRoutine()
        {
            _busy = true;
            Cinematic = true;
            if (Perception.I != null) Perception.I.Paused = false;
            if (HUD.I != null)
            {
                HUD.I.FadeInstant(1f);
                HUD.I.HideAll(true);
                HUD.I.Letterbox(1f);
            }
            GameState.Suffocation = 0f;
            if (Vitals.I != null) Vitals.I.ResetState();
            GameState.ClearLetters();
            yield return new WaitForSecondsRealtime(0.3f);

            if (_curAct == 3) SpawnAct3();
            else if (_curAct == 2) SpawnAct2();
            else SpawnAct1();
            yield return null;

            if (HUD.I != null)
            {
                HUD.I.ResetLetters();
                HUD.I.SetObjective(ActLabel(_curAct), "穿过掌心石门 · 进入巨人体内");
                HUD.I.SetStage(0, TrialStage.TotalFor(_curAct));
                HUD.I.Letterbox(0f);
                HUD.I.HideAll(false);
                HUD.I.Fade(0f, 2.0f);
                HUD.I.Toast("生命耗尽 —— 从这尊巨人的第一关重新开始", 5.5f);
            }
            Cinematic = false;
            _dead = false;
            _busy = false;
            Player.InputEnabled = true;
            Player.Frozen = false;
        }

        public void OnExposed()
        {
            if (_dead || Paused) return;
            StartCoroutine(ExposedRoutine());
        }

        IEnumerator ExposedRoutine()
        {
            _dead = true;
            GameState.PerceptionDeaths++;
            // 若是在祭坛拼写时警戒涨满：先关掉拼词界面，再走失败流程回到上一存档点
            if (PuzzleUI.I != null && PuzzleUI.I.IsOpen) PuzzleUI.I.Close();
            if (Perception.I != null) Perception.I.Paused = true;
            if (AudioDirector.I != null)
            {
                AudioDirector.I.Death();
                AudioDirector.I.Alarm();
            }
            Cam.Shake(0.75f, 1.3f);
            HUD.I.Flash(new Color(1f, 0.97f, 0.92f), 0.95f);
            HUD.I.Subtitle("失败：警戒满了，符文能量穿过了你。", 2.6f);
            HUD.I.Letterbox(0.7f);
            yield return new WaitForSeconds(1.1f);
            HUD.I.Fade(1f, 3.6f);
            yield return new WaitForSeconds(1.5f);
            HUD.I.StopSubtitle();
            bool restarted;
            if (ApplyFail(LoseExposed, out restarted)) yield break;
            DoRespawn();
            yield return new WaitForSeconds(0.5f);
            HUD.I.Fade(0f, 1.4f);
            HUD.I.Letterbox(0f);
            HUD.I.Toast("失败：警戒过载 · 生命 -" + LoseExposed + "%", 3.2f);
            _dead = false;
            if (Perception.I != null) Perception.I.Paused = false;
        }

        public void OnVoidFall()
        {
            if (_dead || Paused) return;
            if (GameState.InsideBody) { OnFallFail(); return; }
            StartCoroutine(VoidRoutine());
        }

        IEnumerator VoidRoutine()
        {
            _dead = true;
            if (Perception.I != null) Perception.I.Paused = true;
            if (AudioDirector.I != null) AudioDirector.I.Rumble(0.7f);
            HUD.I.Flash(new Color(0.9f, 0.94f, 1f), 0.55f);
            HUD.I.Subtitle("失败：脚下没有东西。", 2.4f);
            yield return new WaitForSeconds(0.5f);
            HUD.I.Fade(1f, 4.5f);
            yield return new WaitForSeconds(1.2f);
            HUD.I.StopSubtitle();
            bool restarted;
            if (ApplyFail(LoseFall, out restarted)) yield break;
            DoRespawn();
            yield return new WaitForSeconds(0.4f);
            HUD.I.Fade(0f, 1.2f);
            HUD.I.Toast("失败：摔落 · 生命 -" + LoseFall + "%", 3.2f);
            _dead = false;
            if (Perception.I != null) Perception.I.Paused = false;
        }

        /// <summary>从高处直接摔落：按摔落失败处理（扣 25% 生命）。</summary>
        public void OnHeavyFall()
        {
            if (_dead || Paused) return;
            StartCoroutine(HeavyFallRoutine());
        }

        IEnumerator HeavyFallRoutine()
        {
            _dead = true;
            if (Perception.I != null) Perception.I.Paused = true;
            if (AudioDirector.I != null)
            {
                AudioDirector.I.Land(1f);
                AudioDirector.I.Death();
            }
            Cam.Shake(0.9f, 0.9f);
            HUD.I.Flash(new Color(0.04f, 0.04f, 0.05f), 0.85f);
            HUD.I.Subtitle("失败：这一下摔得太重了。", 2.6f);
            yield return new WaitForSeconds(1.6f);
            HUD.I.Fade(1f, 2.4f);
            yield return new WaitForSeconds(1.2f);
            HUD.I.StopSubtitle();
            bool restarted;
            if (ApplyFail(LoseFall, out restarted)) yield break;
            DoRespawn();
            yield return new WaitForSeconds(0.4f);
            HUD.I.Fade(0f, 1.2f);
            HUD.I.Toast("失败：摔落 · 生命 -" + LoseFall + "%", 3.2f);
            _dead = false;
            if (Perception.I != null) Perception.I.Paused = false;
        }

        /// <summary>在巨人体内摔到地上：显示"失败"、扣 25% 生命，回到上一存档点（最近踏过的落脚石）。</summary>
        public void OnFallFail()
        {
            if (_dead || Paused) return;
            StartCoroutine(FallFailRoutine());
        }

        /// <summary>天空巨人坠落：不落在体内地板上，直接穿过躯体坠出巨人体外后再结算失败。</summary>
        public void OnSkyFall()
        {
            if (_dead || Paused) return;
            StartCoroutine(SkyFallRoutine());
        }

        /// <summary>海之巨人：掉进海里（体内海水或外面的海面）→ 沉入水中、面朝下溺亡，扣 25% 生命。</summary>
        public void OnSeaFall()
        {
            OnSeaDrown();
        }

        public void OnSeaDrown()
        {
            if (_dead || Paused) return;
            float wy = SeaWaterY;
            if (GameState.InsideBody && Level != null && Level.Rig != null)
                wy = 57.2f * Level.Rig.Scale;   // 巨人体内那层海水的表面高度
            StartCoroutine(SeaDrownRoutine(wy));
        }

        IEnumerator SeaDrownRoutine(float waterY)
        {
            _dead = true;
            if (Perception.I != null) Perception.I.Paused = true;
            if (AudioDirector.I != null) AudioDirector.I.Rumble(0.7f);

            // 落水点溅起一圈涟漪
            Vector3 entry = PlayerTransform != null ? PlayerTransform.position : Vector3.zero;
            WaterRipple.Spawn(new Vector3(entry.x, waterY + 0.01f, entry.z), 1.0f);

            // 带着惯性滑出一点、沉一下再缓缓翻成俯卧、双手双脚朝下浮稳（约 1.7 秒）
            const float animTime = 1.7f;
            if (Player != null) Player.BeginSeaDrown(waterY, animTime);
            yield return new WaitForSeconds(0.5f);
            if (AudioDirector.I != null) AudioDirector.I.Death();
            if (Cam != null) Cam.Shake(0.22f, 0.45f);
            if (HUD.I != null) HUD.I.Flash(new Color(0.30f, 0.58f, 0.78f), 0.32f);
            yield return new WaitForSeconds(animTime - 0.5f + 0.45f);

            // 人已面朝下静静地漂在水面上 —— 再停留片刻才宣告失败，避免一落水就弹字幕
            Vector3 fp = PlayerTransform != null ? PlayerTransform.position : entry;
            WaterRipple.Spawn(new Vector3(fp.x, waterY + 0.01f, fp.z), 1.35f);
            if (HUD.I != null) HUD.I.Subtitle("失败：你掉进了海里，被淹死了。", 2.6f);
            yield return new WaitForSeconds(1.6f);
            if (HUD.I != null) HUD.I.StopSubtitle();
            if (HUD.I != null) HUD.I.Fade(1f, 1.4f);
            yield return new WaitForSeconds(1.35f);
            bool restarted;
            if (ApplyFail(LoseFall, out restarted)) yield break;
            DoRespawn();
            yield return new WaitForSeconds(0.4f);
            if (HUD.I != null)
            {
                HUD.I.Fade(0f, 1.3f);
                HUD.I.Toast("失败：溺水 · 生命 -" + LoseFall + "%", 3.2f);
            }
            _dead = false;
            if (Perception.I != null) Perception.I.Paused = false;
        }

        IEnumerator SkyFallRoutine()
        {
            _dead = true;
            if (Perception.I != null) Perception.I.Paused = true;
            if (AudioDirector.I != null) AudioDirector.I.Rumble(0.55f);
            // 关掉碰撞：让角色穿过胸腔地板与躯体，从巨人脚底坠出去
            if (Player != null) Player.BeginFreeFall(Vector3.down * 3f);
            float t = 0f;
            while (PlayerTransform != null && PlayerTransform.position.y > 0f && t < 6f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Cam.Shake(0.6f, 0.5f);
            if (AudioDirector.I != null) AudioDirector.I.Rumble(0.5f);
            if (HUD.I != null)
            {
                HUD.I.Flash(new Color(0.05f, 0.05f, 0.06f), 0.8f);
                HUD.I.Subtitle("失败：你从巨人身上摔了下去。", 2.8f);
            }
            yield return new WaitForSeconds(1.6f);
            HUD.I.Fade(1f, 1.8f);
            yield return new WaitForSeconds(1.1f);
            HUD.I.StopSubtitle();
            bool restarted;
            if (ApplyFail(LoseFall, out restarted)) yield break;
            DoRespawn();
            yield return new WaitForSeconds(0.4f);
            HUD.I.Fade(0f, 1.2f);
            HUD.I.Toast("失败：摔落 · 生命 -" + LoseFall + "%", 3.2f);
            _dead = false;
            if (Perception.I != null) Perception.I.Paused = false;
        }

        /// <summary>地面巨人：掉进沼泽后身体缓慢下陷，泥水没过腰部时结算失败并扣 25% 生命。</summary>
        IEnumerator FallFailRoutine()
        {
            _dead = true;
            if (Perception.I != null) Perception.I.Paused = true;
            if (AudioDirector.I != null) AudioDirector.I.Rumble(0.45f);
            if (HUD.I != null) HUD.I.Subtitle("脚下的泥在把你往下拽……", 2.2f);

            const float animTime = 2.6f;
            float surfaceY = 57.035f * (Level != null && Level.Rig != null ? Level.Rig.Scale : 1f);
            float waistDepth = 1.02f;   // 泥水没过腰部（约 1 米）时死亡
            if (Player != null) Player.BeginSwampSink(surfaceY - waistDepth, animTime);
            yield return new WaitForSeconds(animTime);

            if (AudioDirector.I != null) AudioDirector.I.Death();
            if (Cam != null) Cam.Shake(0.35f, 0.5f);
            if (HUD.I != null)
            {
                HUD.I.Flash(new Color(0.05f, 0.05f, 0.06f), 0.8f);
                HUD.I.Subtitle("失败：泥水没过了你的腰。", 2.6f);
            }
            yield return new WaitForSeconds(1.4f);
            if (HUD.I != null) HUD.I.StopSubtitle();
            if (HUD.I != null) HUD.I.Fade(1f, 1.1f);
            yield return new WaitForSeconds(1.05f);
            bool restarted;
            if (ApplyFail(LoseFall, out restarted)) yield break;
            DoRespawn();
            yield return new WaitForSeconds(0.35f);
            if (HUD.I != null)
            {
                HUD.I.Fade(0f, 1.1f);
                HUD.I.Toast("失败：陷进沼泽 · 生命 -" + LoseFall + "%", 3.2f);
            }
            _dead = false;
            if (Perception.I != null) Perception.I.Paused = false;
        }

        /// <summary>窒息失败：一直按住 Q 屏息把窒息条憋满 → 扣 20% 生命，回到上一存档点。</summary>
        public void OnSuffocate()
        {
            if (_dead || Paused) return;
            StartCoroutine(SuffocateRoutine());
        }

        IEnumerator SuffocateRoutine()
        {
            _dead = true;
            if (Perception.I != null) Perception.I.Paused = true;
            if (AudioDirector.I != null) AudioDirector.I.Death();
            Cam.Shake(0.5f, 1.2f);
            HUD.I.Flash(new Color(0.5f, 0.3f, 0.5f), 0.75f);
            HUD.I.Subtitle("失败：你憋得太久，窒息了。", 2.6f);
            yield return new WaitForSeconds(1.5f);
            HUD.I.Fade(1f, 1.8f);
            yield return new WaitForSeconds(1.1f);
            HUD.I.StopSubtitle();
            bool restarted;
            if (ApplyFail(LoseSuffocate, out restarted)) yield break;
            DoRespawn();
            yield return new WaitForSeconds(0.4f);
            HUD.I.Fade(0f, 1.2f);
            HUD.I.Toast("失败：窒息 · 生命 -" + LoseSuffocate + "%", 3.2f);
            _dead = false;
            if (Perception.I != null) Perception.I.Paused = false;
        }

        void DoRespawn()
        {
            GameState.Suffocation = 0f;
            if (Vitals.I != null) Vitals.I.ResetState();
            // 安全兜底：已经在巨人体内时，重生点绝不允许留在掌心门外（否则进不去会卡死）
            if (GameState.InsideBody && Level != null && Level.Rig != null && Level.Rig.P != null && Level.Rig.P.Length > 2)
            {
                float floorY = 57f * Level.Rig.Scale;
                if (CheckpointPos.y < floorY + 0.4f)
                {
                    Vector3 p1 = Level.Rig.P[1] + Vector3.up * 0.25f;
                    Vector3 d = Level.Rig.P[2] - Level.Rig.P[1];
                    CheckpointPos = p1;
                    CheckpointYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                }
            }
            Player.Teleport(CheckpointPos, CheckpointYaw, true);
            Physics.SyncTransforms();
            Cam.Cinematic = false;   // 复原时不要让残留的过场机位带走镜头
            Cam.SnapToPlayer();
            Perception.I.ResetTo(GameState.InsideBody ? 16f : 8f);
            HUD.I.ShowMeter(GameState.InsideBody);
            if (_curAct == 2) Pal.SetRuneLevel(0.14f, new Color(0.30f, 0.82f, 1f));
            else Pal.SetRuneLevel(0.10f, new Color(1f, 0.42f, 0.28f));
            if (CheckpointStage != StageId.None) GameState.Stage = CheckpointStage;
        }

        // ---------------- 杂项 ----------------

        void Update()
        {
            Cinematics.Tick();

            if (InMenu)
            {
                // 封面镜头：清晨的院子里缓慢横移
                if (Cam != null && World != null)
                {
                    _menuT += Time.unscaledDeltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(_menuT * 0.032f, 1f));
                    Vector3 look = new Vector3(0f, 3.4f, 24f);
                    Vector3 a = new Vector3(15.5f, 4.4f, -9f);
                    Vector3 b = new Vector3(-10.5f, 3.1f, 2.5f);
                    Cam.CineDamp = 3.5f;
                    Cam.CinePos = Vector3.Lerp(a, b, k);
                    Cam.CineLook = look;
                    Cam.CineFov = Mathf.Lerp(46f, 42f, k * 0.6f);
                }
                if (Input.GetKeyDown(KeyCode.Escape) && MenuUI.I != null && MenuUI.I.SettingsOpen)
                    MenuUI.I.Back();
                return;
            }

            GameState.PlaySeconds += Time.unscaledDeltaTime;

            if (Input.GetKeyDown(KeyCode.F1) && HUD.I != null) HUD.I.ShowControls(9f);

            if (Input.GetKeyDown(KeyCode.Escape) && !PuzzleOpen)
            {
                if (Paused)
                {
                    if (MenuUI.I != null) MenuUI.I.Back();
                }
                else if (!Cinematic && !_busy && !_dead)
                {
                    PauseGame();
                }
            }

            if (Input.GetMouseButtonDown(0) && !PuzzleOpen && !Paused && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // 手动存档：F5 随时可存（拼词界面打开时也可以），暂停菜单里也有「保存游戏」按钮；
            // 自动存档逻辑（进关 / 进节 / 检查点）保持不变
            if (Input.GetKeyDown(KeyCode.F5) && !Cinematic && !_busy && !_dead && !Paused && !InMenu)
            {
                ManualSave();
            }

            if (Input.GetKeyDown(KeyCode.R) && AcceptsGameplayInput
                && (_curAct == 1 || _curAct == 2 || _curAct == 3) && CheckpointStage != StageId.None)
            {
                StartCoroutine(ManualRespawn());
            }

            ZoneHint();
        }

        /// <summary>首次踩进高敏感区时提醒玩家蹲伏 / 屏息。</summary>
        void ZoneHint()
        {
            if (!AcceptsGameplayInput || Perception.I == null) return;
            if (_zoneHintCd > 0f)
            {
                _zoneHintCd -= Time.unscaledDeltaTime;
                return;
            }
            string label = Perception.I.ZoneLabel;
            if (string.IsNullOrEmpty(label) || Perception.I.ZoneMult < 1.3f) return;
            if (label == _lastZoneHint) return;
            _lastZoneHint = label;
            _zoneHintCd = 8f;
            HUD.I.Toast("「" + label + "」——这里连呼吸都算动静。蹲伏移动，必要时按住 Q 屏息", 7f);
        }

        IEnumerator ManualRespawn()
        {
            _busy = true;
            Cinematic = true;
            HUD.I.Fade(1f, 4f);
            yield return new WaitForSeconds(1.2f);
            DoRespawn();
            yield return new WaitForSeconds(0.4f);
            HUD.I.Fade(0f, 1.4f);
            Cinematic = false;
            _busy = false;
        }
    }
}
