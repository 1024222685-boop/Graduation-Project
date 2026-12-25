using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Silence
{
    /// <summary>主菜单（封面／新游戏／加载游戏／设置）、暂停菜单与设置面板。全部运行时生成。</summary>
    public class MenuUI : MonoBehaviour
    {
        public static MenuUI I;

        public bool MainOpen { get; private set; }
        public bool PauseOpen { get; private set; }
        public bool SettingsOpen { get; private set; }
        public bool AnyOpen { get { return MainOpen || PauseOpen || SettingsOpen; } }

        GameObject _mainRoot;
        GameObject _pauseRoot;
        GameObject _settingsRoot;
        RectTransform _mainButtons;
        RectTransform _pauseButtons;
        Text _mainSaveInfo;
        Text _pauseInfo;
        Text _menuToast;
        float _toastTimer;

        Slider _sensSlider;
        Slider _volSlider;
        Slider _fovSlider;
        Text _sensVal;
        Text _volVal;
        Text _fovVal;
        bool _settingsFromMain;

        static readonly Color InkCol = new Color(0.88f, 0.92f, 0.96f, 1f);
        static readonly Color DimCol = new Color(0.62f, 0.70f, 0.78f, 0.95f);
        static readonly Color AccentCol = new Color(0.58f, 0.88f, 1f, 1f);

        public void Build()
        {
            I = this;
            Transform r = UIRoot.I.Root;

            BuildMain(r);
            BuildPause(r);
            BuildSettings(r);
            if (_menuToast != null) _menuToast.transform.SetAsLastSibling();
        }

        // ---------------- 主菜单 ----------------

        void BuildMain(Transform parent)
        {
            RectTransform root = UIRoot.Rect(parent, "MainMenu", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _mainRoot = root.gameObject;
            Stretch(root);

            // 左侧压暗：明亮的清晨街景上也能看清标题与菜单
            Image shade = UIRoot.Panel(root, new Color(0.02f, 0.035f, 0.06f, 0.62f),
                new Vector2(0f, 0f), new Vector2(0.44f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(shade.rectTransform);
            Image foot = UIRoot.Panel(root, new Color(0.01f, 0.015f, 0.025f, 0.58f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 86f));

            Text title = UIRoot.Label(root, UIRoot.Spaced("SILENCE OUTSIDE"), 76, new Color(0.95f, 0.97f, 0.98f, 1f),
                TextAnchor.LowerLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(86f, -112f), new Vector2(880f, 92f));
            title.horizontalOverflow = HorizontalWrapMode.Overflow;

            Text sub = UIRoot.Label(root, "沉  默  之  外", 34, AccentCol,
                TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -212f), new Vector2(700f, 46f));

            UIRoot.Label(root, "第 41 号观测样本  ·  清晨  ·  埃德加宅", 19, DimCol,
                TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, -264f), new Vector2(760f, 28f));

            _mainButtons = UIRoot.Rect(root, "Buttons", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(88f, -330f), new Vector2(440f, 420f));

            _mainSaveInfo = UIRoot.Label(root, "", 18, new Color(0.66f, 0.74f, 0.82f, 0.9f), TextAnchor.LowerLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(94f, 42f), new Vector2(1000f, 26f));

            UIRoot.Label(root, "WASD 移动  ·  E 交互  ·  Esc 菜单  ·  过场中按 空格 跳过", 17, new Color(0.62f, 0.68f, 0.74f, 0.8f),
                TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-46f, 40f), new Vector2(760f, 24f));

            // 提示条挂在画布根部（不属于主菜单），暂停菜单 / 设置里也能看到
            _menuToast = UIRoot.Label(parent, "", 24, new Color(0.95f, 0.85f, 0.6f, 0f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(900f, 36f));

            _mainRoot.SetActive(false);
        }

        public void ShowMain()
        {
            SaveData d = SaveSystem.Load();
            MainOpen = true;
            PauseOpen = false;
            SettingsOpen = false;
            _mainRoot.SetActive(true);
            _pauseRoot.SetActive(false);
            _settingsRoot.SetActive(false);
            RefreshMain(d);
        }

        void RefreshMain(SaveData d)
        {
            Clear(_mainButtons);
            int row = 0;
            if (d != null)
            {
                AddButton(_mainButtons, "继续游戏", row++, delegate { if (AudioDirector.I != null) AudioDirector.I.Click(); GameDirector.I.ContinueGame(); });
            }
            AddButton(_mainButtons, "新游戏", row++, delegate { if (AudioDirector.I != null) AudioDirector.I.Click(); GameDirector.I.NewGame(); });
            AddButton(_mainButtons, "加载游戏", row++, delegate
            {
                if (AudioDirector.I != null) AudioDirector.I.Click();
                if (SaveSystem.HasSave) GameDirector.I.LoadGame();
                else Toast("还没有存档 · 进入关卡后会自动保存", 3f);
            });
            AddButton(_mainButtons, "设  置", row++, delegate { if (AudioDirector.I != null) AudioDirector.I.Click(); OpenSettings(); });
            AddButton(_mainButtons, "退出游戏", row++, delegate { Application.Quit(); });

            _mainSaveInfo.text = d != null ? "上次存档：" + SaveSystem.Describe(d) : "尚无存档 · 进入关卡后会自动保存";
        }

        // ---------------- 暂停菜单 ----------------

        void BuildPause(Transform parent)
        {
            RectTransform root = UIRoot.Rect(parent, "PauseMenu", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _pauseRoot = root.gameObject;
            Stretch(root);

            Image dim = UIRoot.Panel(root, new Color(0.015f, 0.025f, 0.04f, 0.72f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            Image shade = UIRoot.Panel(root, new Color(0.02f, 0.035f, 0.06f, 0.65f),
                new Vector2(0f, 0f), new Vector2(0.42f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(shade.rectTransform);

            UIRoot.Label(root, "暂      停", 56, new Color(0.95f, 0.97f, 0.98f, 1f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -120f), new Vector2(700f, 72f));
            UIRoot.Panel(root, new Color(0.55f, 0.88f, 1f, 0.55f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -204f), new Vector2(260f, 1.6f));

            _pauseInfo = UIRoot.Label(root, "", 20, DimCol, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96f, -224f), new Vector2(760f, 30f));

            _pauseButtons = UIRoot.Rect(root, "Buttons", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(88f, -300f), new Vector2(440f, 420f));

            _pauseRoot.SetActive(false);
        }

        public void ShowPause()
        {
            PauseOpen = true;
            MainOpen = false;
            SettingsOpen = false;
            _pauseRoot.SetActive(true);
            _mainRoot.SetActive(false);
            _settingsRoot.SetActive(false);
            RefreshPause();
        }

        void RefreshPause()
        {
            Clear(_pauseButtons);
            int row = 0;
            AddButton(_pauseButtons, "继续游戏", row++, delegate { if (AudioDirector.I != null) AudioDirector.I.Click(); GameDirector.I.ResumeGame(); });
            AddButton(_pauseButtons, "保存游戏（当前进度）", row++, delegate
            {
                if (AudioDirector.I != null) AudioDirector.I.Click();
                GameDirector.I.ManualSave();
                RefreshPause();
                Toast("已保存当前进度", 2.4f);
            });
            AddButton(_pauseButtons, "加载上一存档点", row++, delegate
            {
                if (AudioDirector.I != null) AudioDirector.I.Click();
                GameDirector.I.LoadGame();
            });
            AddButton(_pauseButtons, "设  置", row++, delegate { if (AudioDirector.I != null) AudioDirector.I.Click(); OpenSettings(); });
            AddButton(_pauseButtons, "返回主菜单", row++, delegate { if (AudioDirector.I != null) AudioDirector.I.Click(); GameDirector.I.ReturnToMainMenu(); });

            SaveData d = SaveSystem.Load();
            _pauseInfo.text = d != null ? "当前存档：" + SaveSystem.Describe(d) : "尚无存档 · 按「保存游戏」可保存当前位置";
        }

        // ---------------- 设置 ----------------

        void BuildSettings(Transform parent)
        {
            RectTransform root = UIRoot.Rect(parent, "Settings", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _settingsRoot = root.gameObject;
            Stretch(root);

            Image dim = UIRoot.Panel(root, new Color(0.01f, 0.02f, 0.03f, 0.86f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            Image card = UIRoot.Panel(root, new Color(0.05f, 0.075f, 0.10f, 0.94f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 600f));
            UIRoot.Panel(card.transform, new Color(0.55f, 0.88f, 1f, 0.35f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 1.6f));

            UIRoot.Label(card.transform, "设      置", 44, InkCol, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -46f), new Vector2(400f, 60f));

            _sensSlider = AddSlider(card.transform, "鼠标灵敏度", 0.6f, 4.0f, GameSettings.Sensitivity, -160f, out _sensVal, delegate (float v)
            {
                GameSettings.Sensitivity = v;
                GameSettings.Apply();
                if (_sensVal != null) _sensVal.text = v.ToString("0.0");
            });
            _volSlider = AddSlider(card.transform, "主音量", 0f, 1f, GameSettings.Volume, -250f, out _volVal, delegate (float v)
            {
                GameSettings.Volume = v;
                GameSettings.Apply();
                if (_volVal != null) _volVal.text = Mathf.RoundToInt(v * 100f) + "%";
            });
            _fovSlider = AddSlider(card.transform, "视野（FOV）", 50f, 80f, GameSettings.Fov, -340f, out _fovVal, delegate (float v)
            {
                GameSettings.Fov = v;
                GameSettings.Apply();
                if (_fovVal != null) _fovVal.text = Mathf.RoundToInt(v) + "°";
            });

            UIRoot.Label(card.transform, "设置会自动保存，下次进入游戏继续生效。", 18, DimCol, TextAnchor.LowerLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(66f, 132f), new Vector2(700f, 26f));

            AddButton(card.transform, "完  成", 0, delegate
            {
                if (AudioDirector.I != null) AudioDirector.I.Click();
                CloseSettings();
            }, new Vector2(60f, -484f), new Vector2(240f, 58f), false);

            AddButton(card.transform, "恢复默认", 0, delegate
            {
                if (AudioDirector.I != null) AudioDirector.I.Click();
                GameSettings.ResetDefaults();
                GameSettings.Save();
                GameSettings.Apply();
                SyncSettings();
            }, new Vector2(322f, -484f), new Vector2(240f, 58f), false);

            _settingsRoot.SetActive(false);
        }

        public void OpenSettings()
        {
            _settingsFromMain = MainOpen;
            SettingsOpen = true;
            MainOpen = false;
            _mainRoot.SetActive(false);
            _pauseRoot.SetActive(false);
            _settingsRoot.SetActive(true);
            SyncSettings();
        }

        void SyncSettings()
        {
            if (_sensSlider != null) _sensSlider.value = GameSettings.Sensitivity;
            if (_volSlider != null) _volSlider.value = GameSettings.Volume;
            if (_fovSlider != null) _fovSlider.value = GameSettings.Fov;
            if (_sensVal != null) _sensVal.text = GameSettings.Sensitivity.ToString("0.0");
            if (_volVal != null) _volVal.text = Mathf.RoundToInt(GameSettings.Volume * 100f) + "%";
            if (_fovVal != null) _fovVal.text = Mathf.RoundToInt(GameSettings.Fov) + "°";
        }

        public void CloseSettings()
        {
            if (!SettingsOpen) return;
            GameSettings.Save();
            GameSettings.Apply();
            SettingsOpen = false;
            _settingsRoot.SetActive(false);
            if (_settingsFromMain) ShowMain();
            else ShowPause();
        }

        /// <summary>菜单层级按 Esc 返回上一层；返回 true 表示已经消费掉这次按键。</summary>
        public bool Back()
        {
            if (SettingsOpen)
            {
                CloseSettings();
                return true;
            }
            if (PauseOpen)
            {
                GameDirector.I.ResumeGame();
                return true;
            }
            return false;
        }

        public void HideAll()
        {
            MainOpen = false;
            PauseOpen = false;
            SettingsOpen = false;
            if (_mainRoot != null) _mainRoot.SetActive(false);
            if (_pauseRoot != null) _pauseRoot.SetActive(false);
            if (_settingsRoot != null) _settingsRoot.SetActive(false);
        }

        public void Toast(string s, float seconds)
        {
            if (_menuToast == null) return;
            _menuToast.text = s;
            _toastTimer = seconds;
            Color c = _menuToast.color;
            c.a = 1f;
            _menuToast.color = c;
        }

        void Update()
        {
            if (_menuToast != null)
            {
                if (_toastTimer > 0f)
                {
                    _toastTimer -= Time.unscaledDeltaTime;
                }
                else if (_menuToast.color.a > 0f)
                {
                    Color c = _menuToast.color;
                    c.a = Mathf.MoveTowards(c.a, 0f, 2f * Time.unscaledDeltaTime);
                    _menuToast.color = c;
                }
            }
        }

        // ---------------- 控件工厂 ----------------

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void Clear(RectTransform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
                Destroy(container.GetChild(i).gameObject);
        }

        void AddButton(Transform parent, string label, int row, UnityAction cb)
        {
            AddButton(parent, label, row, cb, new Vector2(0f, -row * 68f), new Vector2(400f, 56f), true);
        }

        Button AddButton(Transform parent, string label, int row, UnityAction cb, Vector2 pos, Vector2 size, bool leftBar)
        {
            RectTransform rt = UIRoot.Rect(parent, "Btn_" + label, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.045f, 0.065f, 0.09f, 0.84f);
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cbk = b.colors;
            cbk.normalColor = new Color(1f, 1f, 1f, 1f);
            cbk.highlightedColor = new Color(1.55f, 1.7f, 1.9f, 1f);
            cbk.pressedColor = new Color(0.72f, 0.78f, 0.86f, 1f);
            cbk.selectedColor = new Color(1f, 1f, 1f, 1f);
            cbk.fadeDuration = 0.08f;
            b.colors = cbk;
            b.onClick.AddListener(cb);

            if (leftBar)
                UIRoot.Panel(rt, new Color(0.55f, 0.88f, 1f, 0.82f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4f, 0f));

            Text t = UIRoot.Label(rt, label, 23, InkCol, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(size.x - 36f, size.y));
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return b;
        }

        Slider AddSlider(Transform parent, string label, float min, float max, float value, float y, out Text valueText, UnityAction<float> onChange)
        {
            UIRoot.Label(parent, label, 23, InkCol, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, y), new Vector2(220f, 36f));

            RectTransform rt = UIRoot.Rect(parent, "Slider_" + label, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(300f, y - 5f), new Vector2(400f, 26f));
            Slider s = rt.gameObject.AddComponent<Slider>();

            Image bg = UIRoot.Panel(rt, new Color(1f, 1f, 1f, 0.16f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 6f));
            bg.rectTransform.anchoredPosition = Vector2.zero;

            RectTransform fa = UIRoot.Rect(rt, "FillArea", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 6f));
            RectTransform fill = UIRoot.Rect(fa, "Fill", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Image fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = new Color(0.55f, 0.88f, 1f, 0.95f);

            RectTransform ha = UIRoot.Rect(rt, "HandleArea", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform handle = UIRoot.Rect(ha, "Handle", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 0f));
            Image handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = new Color(0.92f, 0.96f, 1f, 1f);

            s.fillRect = fill;
            s.handleRect = handle;
            s.targetGraphic = handleImg;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = min;
            s.maxValue = max;
            s.wholeNumbers = false;
            s.value = Mathf.Clamp(value, min, max);
            s.onValueChanged.AddListener(onChange);

            valueText = UIRoot.Label(parent, "", 22, AccentCol, TextAnchor.MiddleRight,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(724f, y), new Vector2(100f, 36f));
            return s;
        }
    }
}
