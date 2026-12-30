using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Silence
{
    /// <summary>HUD：遮幅、感知刻度、字母盘、字幕、标题卡、淡入淡出。</summary>
    public class HUD : MonoBehaviour
    {
        public static HUD I;

        // 覆盖层
        Image _fade;
        Image _flash;
        Image _barTop;
        Image _barBottom;
        Image _barLeft;
        Image _barRight;
        RawImage _grain;
        Image _vignette;
        Text _endQuote;
        /// <summary>天空巨人红光快扫到时：让警戒条一闪一闪。</summary>
        public bool AlertBlink;
        RectTransform _meter;
        bool _meterEnabled;

        // 生命条 / 窒息条
        RectTransform _vitals;
        Image _hpFill;
        Image _breathFill;
        Text _hpText;
        const float VitalW = 220f;

        // 信息
        Text _objective;
        Text _objectiveSub;
        Text _subtitle;
        Text _prompt;
        Text _toast;
        Text _stateText;
        Text _controls;
        Text _skipHint;
        bool _skipOn;
        Text _stage;
        Text _tools;
        Text _countdown;
        bool _countdownOn;
        // 获得提示（屏幕上方，独立于字幕 / 提示条，避免互相覆盖）
        Text _acquire;
        float _acquireT;
        float _acquireDelay;
        float _acquireIn = 0.9f;
        float _acquireHold = 2.6f;
        float _acquireOut = 3.2f;
        bool _acquireActive;
        Image[] _ticks;
        Image _tickBG;
        Image _stateDot;

        // 字母盘
        RectTransform _tray;
        readonly List<Text> _trayLetters = new List<Text>();
        readonly List<Image> _trayCells = new List<Image>();

        // 标题卡
        RectTransform _titleGroup;
        Text _titleMain;
        Text _titleSub;
        Text _titleLine;
        Image _titleRule;

        // 拾取回响
        RectTransform _stamp;
        Text _stampText;

        float _fadeTarget = 1f;
        float _fadeSpeed = 1.6f;
        float _subTimer;
        float _toastTimer;
        float _promptTimer;
        float _letterbox = 1f;
        float _letterboxTarget = 0f;
        float _grainScroll;
        float _flashAmount;
        Color _flashColor = Color.white;
        int _lastW, _lastH;
        bool _titleVisible;
        bool _hudVisible = true;
        float _controlsTimer;
        Color _lastStateColor = Color.white;

        public void Build()
        {
            I = this;
            Transform r = UIRoot.I.Root;

            // 背景层：暗角只做轻微压边，不能挖出一个椭圆黑洞
            _vignette = UIRoot.Sprite(r, ProcTex.Vignette(256, 1.05f, 2.10f), new Color(0f, 0f, 0f, 0.42f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            Stretch(_vignette.rectTransform);

            RawImage grain = AddRaw(r, ProcTex.Grain(128, 3), new Color(1f, 1f, 1f, 0.016f));
            Stretch(grain.rectTransform);
            grain.uvRect = new UnityEngine.Rect(0f, 0f, 12f, 7f);
            _grain = grain;

            _barTop = UIRoot.Panel(r, Color.black, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 0f));
            _barBottom = UIRoot.Panel(r, Color.black, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 0f));
            _barLeft = UIRoot.Panel(r, Color.black, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 0f));
            _barRight = UIRoot.Panel(r, Color.black, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 0f));

            // 左上目标
            _objective = UIRoot.Label(r, "", 21, UIRoot.Dim, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(54f, -46f), new Vector2(560f, 30f));
            _objectiveSub = UIRoot.Label(r, "", 27, new Color(0.82f, 0.86f, 0.89f, 1f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(54f, -74f), new Vector2(720f, 40f));

            // 小节进度
            _stage = UIRoot.Label(r, "", 18, new Color(0.54f, 0.82f, 1f, 1f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(54f, -108f), new Vector2(520f, 26f));

            // 感知刻度（左下）
            RectTransform meterRoot = UIRoot.Rect(r, "Meter", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(56f, 52f), new Vector2(320f, 54f));
            _meter = meterRoot;
            meterRoot.gameObject.SetActive(false);
            UIRoot.Label(meterRoot, "感 知", 15, new Color(0.5f, 0.56f, 0.62f, 1f), TextAnchor.LowerLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 4f), new Vector2(120f, 22f));

            _tickBG = UIRoot.Panel(meterRoot, new Color(1f, 1f, 1f, 0.10f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(300f, 2f));
            _ticks = new Image[40];
            for (int i = 0; i < _ticks.Length; i++)
            {
                Image t = UIRoot.Panel(meterRoot, new Color(1f, 1f, 1f, 0.18f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(i * 7.5f, 8f), new Vector2(3.2f, i % 5 == 0 ? 16f : 10f));
                _ticks[i] = t;
            }
            _stateDot = UIRoot.Panel(meterRoot, new Color(1f, 1f, 1f, 0.2f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(310f, 8f), new Vector2(6f, 16f));
            _stateText = UIRoot.Label(meterRoot, "", 17, UIRoot.Dim, TextAnchor.LowerLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 26f), new Vector2(320f, 24f));

            // 生命条 / 窒息条（左下，感知刻度上方）
            _vitals = UIRoot.Rect(r, "Vitals", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(56f, 114f), new Vector2(340f, 62f));
            UIRoot.Label(_vitals, "生 命", 15, new Color(0.66f, 0.70f, 0.76f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -4f), new Vector2(54f, 22f));
            UIRoot.Panel(_vitals, new Color(1f, 1f, 1f, 0.12f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -9f), new Vector2(VitalW, 12f));
            _hpFill = UIRoot.Panel(_vitals, new Color(0.85f, 0.30f, 0.26f, 0.95f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -9f), new Vector2(VitalW, 12f));
            _hpText = UIRoot.Label(_vitals, "100%", 15, new Color(0.86f, 0.9f, 0.94f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(286f, -4f), new Vector2(54f, 22f));

            UIRoot.Label(_vitals, "窒 息", 15, new Color(0.66f, 0.70f, 0.76f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -30f), new Vector2(54f, 22f));
            UIRoot.Panel(_vitals, new Color(1f, 1f, 1f, 0.12f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -35f), new Vector2(VitalW, 8f));
            _breathFill = UIRoot.Panel(_vitals, new Color(0.55f, 0.86f, 1f, 0.90f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -35f), new Vector2(0f, 8f));

            // 字母盘（底部居中）
            _tray = UIRoot.Rect(r, "Tray", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(600f, 64f));

            // 字幕
            _subtitle = UIRoot.Label(r, "", 30, new Color(0.94f, 0.95f, 0.96f, 1f), TextAnchor.LowerCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1180f, 90f));
            _subtitle.color = new Color(1f, 1f, 1f, 0f);

            // 交互提示
            _prompt = UIRoot.Label(r, "", 26, new Color(0.95f, 0.97f, 1f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(900f, 40f));
            FadeText(_prompt, 0f);

            // 提示条
            _toast = UIRoot.Label(r, "", 24, new Color(0.8f, 0.88f, 0.94f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(1100f, 40f));
            FadeText(_toast, 0f);

            // 获得物品提示（屏幕上方居中，独立文本，不占用字幕 / 提示条通道）
            _acquire = UIRoot.Label(r, "", 28, new Color(0.88f, 0.93f, 0.98f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(900f, 44f));
            _acquire.horizontalOverflow = HorizontalWrapMode.Overflow;
            _acquire.verticalOverflow = VerticalWrapMode.Overflow;
            FadeText(_acquire, 0f);
            _acquire.gameObject.SetActive(false);

            // 拾取回响
            _stamp = UIRoot.Rect(r, "Stamp", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(300f, 220f));
            _stampText = UIRoot.Label(_stamp, "", 150, new Color(0.75f, 0.95f, 1f, 0f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _stampText.horizontalOverflow = HorizontalWrapMode.Overflow;
            FadeText(_stampText, 0f);

            // 标题卡
            _titleGroup = UIRoot.Rect(r, "Title", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1400f, 320f));
            _titleMain = UIRoot.Label(_titleGroup, "", 82, new Color(0.93f, 0.95f, 0.96f, 0f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 34f), new Vector2(1400f, 120f));
            _titleMain.horizontalOverflow = HorizontalWrapMode.Overflow;
            _titleSub = UIRoot.Label(_titleGroup, "", 30, new Color(0.62f, 0.86f, 0.98f, 0f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -32f), new Vector2(1400f, 50f));
            _titleSub.horizontalOverflow = HorizontalWrapMode.Overflow;
            _titleRule = null;   // 标题卡中间那条蓝色横线已去掉
            _titleLine = UIRoot.Label(_titleGroup, "", 22, new Color(0.72f, 0.76f, 0.8f, 0f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(1200f, 40f));
            _titleLine.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 操作说明
            _controls = UIRoot.Label(r, ControlsText(), 20, new Color(0.72f, 0.78f, 0.84f, 0f), TextAnchor.LowerRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-46f, 48f), new Vector2(520f, 240f));

            // 器具（右下，位于操作说明之上）
            _tools = UIRoot.Label(r, "", 19, new Color(0.66f, 0.86f, 1f, 0f), TextAnchor.LowerRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-46f, 296f), new Vector2(520f, 26f));

            // 重置倒计时（右上角，默认隐藏）
            _countdown = UIRoot.Label(r, "", 26, new Color(0.95f, 0.90f, 0.78f, 1f), TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-54f, -46f), new Vector2(420f, 40f));
            _countdown.gameObject.SetActive(false);

            // 过场跳过提示（右下角）
            _skipHint = UIRoot.Label(r, "空格 / 回车   跳过过场", 20, new Color(0.86f, 0.90f, 0.94f, 0f), TextAnchor.LowerRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 26f), new Vector2(420f, 28f));

            // 闪白 / 淡入淡出
            _flash = UIRoot.Panel(r, new Color(1f, 1f, 1f, 0f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(_flash.rectTransform);
            _fade = UIRoot.Panel(r, new Color(0f, 0f, 0f, 1f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(_fade.rectTransform);

            // 结尾黑屏题词：居中显示在黑色淡出层之上
            _endQuote = UIRoot.Label(r, "", 34, new Color(0.94f, 0.91f, 0.85f, 0f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1500f, 520f));
            _endQuote.lineSpacing = 1.35f;
            _endQuote.gameObject.SetActive(false);

            ApplyLetterbox(1f);
            ShowTray(false);

            // 标题卡 / 结尾题词要盖在淡入淡出层之上：正是要在黑场上出现
            if (_endQuote != null) _endQuote.transform.SetAsLastSibling();
            if (_titleGroup != null) _titleGroup.SetAsLastSibling();
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        RawImage AddRaw(Transform p, Texture2D tex, Color c)
        {
            GameObject go = new GameObject("Raw", typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(p, false);
            RawImage ri = go.AddComponent<RawImage>();
            ri.texture = tex;
            ri.color = c;
            ri.raycastTarget = false;
            return ri;
        }

        static string ControlsText()
        {
            return "WASD 移动     Shift 疾行\nCtrl / C 蹲伏    空格 跳跃 / 攀爬\nE 拾取 · 交互     Q 屏息\nF 静默铃（警戒停滞 2.5 秒）     G 投石     H 药膏回血\nR 回到检查点     F5 快速保存\nEsc 菜单     F1 说明";
        }

        /// <summary>过场进行中显示「空格 跳过」提示。</summary>
        public void SetSkipHint(bool on)
        {
            _skipOn = on;
        }

        public void SetStage(int index, int total)
        {
            if (_stage == null) return;
            if (index <= 0)
            {
                _stage.text = "";
                return;
            }
            _stage.text = "第 " + CnNum(index) + " 关 · 共 " + CnNum(total) + " 关";
        }

        static string CnNum(int n)
        {
            switch (n)
            {
                case 1: return "一";
                case 2: return "二";
                case 3: return "三";
                case 4: return "四";
                case 5: return "五";
                case 6: return "六";
                case 7: return "七";
                case 8: return "八";
                default: return n.ToString();
            }
        }

        public void SetTools(int bells, int stones, float bellTimer, int heals, bool show = true)
        {
            if (_tools == null) return;
            if (!show)
            {
                if (_tools.text.Length > 0) _tools.text = "";
                return;
            }
            string s = "铃 ×" + bells + "    石子 ×" + stones + "    药膏 ×" + heals;
            if (bellTimer > 0f) s += "    静默 " + bellTimer.ToString("0.0") + "s";
            _tools.text = s;
            Color c = _tools.color;
            c.a = Mathf.MoveTowards(c.a, 0.82f, 2f * Time.unscaledDeltaTime);
            _tools.color = c;
        }

        // ---------- 倒计时（右上角） ----------

        public void ShowCountdown(bool on)
        {
            _countdownOn = on;
            if (_countdown == null) return;
            _countdown.gameObject.SetActive(on && _hudVisible);
            if (!on) _countdown.text = "";
        }

        public void SetCountdown(float seconds)
        {
            if (_countdown == null || !_countdownOn) return;
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            _countdown.text = "重 置 倒 计 时    " + s + " s";
            _countdown.color = s <= 5 ? new Color(1f, 0.42f, 0.34f, 1f) : new Color(0.95f, 0.90f, 0.78f, 1f);
            if (_hudVisible && !_countdown.gameObject.activeSelf) _countdown.gameObject.SetActive(true);
        }

        void FadeText(Text t, float a)
        {
            if (t == null) return;
            Color c = t.color;
            c.a = a;
            t.color = c;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // 淡入淡出
            Color fc = _fade.color;
            if (Mathf.Abs(fc.a - _fadeTarget) > 0.001f)
            {
                fc.a = Mathf.MoveTowards(fc.a, _fadeTarget, _fadeSpeed * dt);
                _fade.color = fc;
            }

            // 闪白
            if (_flashAmount > 0.001f)
            {
                _flashAmount = Mathf.MoveTowards(_flashAmount, 0f, 2.6f * dt);
                Color c = _flashColor;
                c.a = _flashAmount;
                _flash.color = c;
            }

            // 遮幅
            if (Mathf.Abs(_letterbox - _letterboxTarget) > 0.001f)
            {
                _letterbox = Mathf.MoveTowards(_letterbox, _letterboxTarget, 2.4f * dt);
                ApplyLetterbox(_letterbox);
            }
            else if (_letterbox > 0.001f && (Screen.width != _lastW || Screen.height != _lastH))
            {
                _lastW = Screen.width;
                _lastH = Screen.height;
                ApplyLetterbox(_letterbox);
            }

            // 颗粒
            _grainScroll += dt * 0.7f;
            if (_grain != null)
                _grain.uvRect = new UnityEngine.Rect(_grainScroll * 0.37f, _grainScroll, 11f, 6.2f);

            // 字幕计时
            if (_subTimer > 0f)
            {
                _subTimer -= dt;
                if (_subTimer <= 0f) StopSubtitle();
            }
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f) FadeText(_toast, 0f);
            }
            if (_promptTimer > 0f)
            {
                _promptTimer -= dt;
                if (_promptTimer <= 0f) FadeText(_prompt, 0f);
            }
            // 获得提示：先在屏幕上方浮现，停留片刻，再缓慢淡出
            if (_acquireActive && _acquire != null)
            {
                if (_acquireDelay > 0f)
                {
                    _acquireDelay -= dt;
                }
                else
                {
                    _acquireT += dt;
                    float a;
                    if (_acquireT < _acquireIn)
                    {
                        float k = Mathf.Clamp01(_acquireT / Mathf.Max(0.01f, _acquireIn));
                        a = Mathf.SmoothStep(0f, 1f, k);
                        _acquire.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-86f, -78f, k));
                    }
                    else if (_acquireT < _acquireIn + _acquireHold)
                    {
                        a = 1f;
                        _acquire.rectTransform.anchoredPosition = new Vector2(0f, -78f);
                    }
                    else if (_acquireT < _acquireIn + _acquireHold + _acquireOut)
                    {
                        float k = (_acquireT - _acquireIn - _acquireHold) / Mathf.Max(0.01f, _acquireOut);
                        // 缓慢淡出，并轻微上移
                        a = 1f - Mathf.SmoothStep(0f, 1f, k);
                        _acquire.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-78f, -66f, k));
                    }
                    else
                    {
                        a = 0f;
                        _acquireActive = false;
                        _acquire.gameObject.SetActive(false);
                    }
                    Color ac = _acquire.color;
                    ac.a = a;
                    _acquire.color = ac;
                }
            }
            if (_controlsTimer > 0f)
            {
                _controlsTimer -= dt;
                Color c = _controls.color;
                c.a = Mathf.MoveTowards(c.a, _controlsTimer > 1f ? 0.62f : 0f, 2f * dt);
                _controls.color = c;
            }
            else if (_controls != null && _controls.color.a > 0f)
            {
                Color c = _controls.color;
                c.a = Mathf.MoveTowards(c.a, 0f, 2f * dt);
                _controls.color = c;
            }
            if (_skipHint != null)
            {
                Color sc = _skipHint.color;
                sc.a = Mathf.MoveTowards(sc.a, _skipOn ? 0.72f : 0f, 3f * dt);
                _skipHint.color = sc;
            }

            // 生命条 / 窒息条
            if (_hpFill != null)
            {
                float hp = Mathf.Clamp01(GameState.Hp / 100f);
                _hpFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, VitalW * hp), 12f);
                _hpFill.color = hp > 0.5f ? Color.Lerp(new Color(0.92f, 0.72f, 0.26f, 0.95f), new Color(0.42f, 0.82f, 0.42f, 0.95f), (hp - 0.5f) * 2f)
                                          : Color.Lerp(new Color(0.88f, 0.26f, 0.22f, 0.96f), new Color(0.92f, 0.72f, 0.26f, 0.95f), hp * 2f);
                if (_hpText != null) _hpText.text = Mathf.CeilToInt(GameState.Hp) + "%";
            }
            if (_breathFill != null)
            {
                float sof = Mathf.Clamp01(GameState.Suffocation / 100f);
                _breathFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, VitalW * sof), 8f);
                _breathFill.color = sof < 0.5f ? Color.Lerp(new Color(0.55f, 0.86f, 1f, 0.9f), new Color(1f, 0.76f, 0.36f, 0.95f), sof * 2f)
                                               : Color.Lerp(new Color(1f, 0.76f, 0.36f, 0.95f), new Color(1f, 0.26f, 0.2f, 1f), (sof - 0.5f) * 2f);
            }

            // 感知压力染色
            float n = Perception.I != null ? Perception.I.Normalized : 0f;
            int st = Perception.I != null ? Perception.I.State : 0;
            if (_vignette != null)
            {
                float k = Mathf.Clamp01((n - 0.5f) / 0.5f);
                _vignette.color = Color.Lerp(new Color(0f, 0f, 0f, 0.42f), new Color(0.58f, 0.05f, 0.03f, 0.66f), k * 0.9f);
                _grain.color = new Color(1f, 0.92f, 0.92f, 0.016f + k * 0.05f + (st == 2 ? 0.05f : 0f));
            }
        }

        /// <summary>过场画幅：2.35:1 宽银幕。画面左右铺满，上下压边；游戏内 Letterbox(0) 即完全铺满。</summary>
        const float CinemaAspect = 2.35f;

        void ApplyLetterbox(float k)
        {
            if (_barTop == null) return;
            float w = 1920f, h = 1080f;
            if (UIRoot.I != null && UIRoot.I.Root != null)
            {
                w = Mathf.Max(1f, UIRoot.I.Root.rect.width);
                h = Mathf.Max(1f, UIRoot.I.Root.rect.height);
            }

            // 可见画面高度 = 宽 / 2.35，多出来的部分上下各压一半（超宽屏时为 0）
            float barY = Mathf.Max(0f, (h - w / CinemaAspect) * 0.5f) * k;

            _barTop.rectTransform.sizeDelta = new Vector2(0f, barY);
            _barBottom.rectTransform.sizeDelta = new Vector2(0f, barY);
            if (_barLeft != null) _barLeft.rectTransform.sizeDelta = new Vector2(0f, 0f);
            if (_barRight != null) _barRight.rectTransform.sizeDelta = new Vector2(0f, 0f);
        }

        public void Letterbox(float target)
        {
            _letterboxTarget = Mathf.Clamp01(target);
        }

        /// <summary>淡入淡出：第二个参数是这次过渡的时长（秒）。</summary>
        public void Fade(float target, float duration)
        {
            _fadeTarget = Mathf.Clamp01(target);
            float d = Mathf.Max(0.05f, duration);
            float dist = Mathf.Abs(_fadeTarget - (_fade != null ? _fade.color.a : 1f));
            _fadeSpeed = Mathf.Max(0.02f, dist / d);
        }

        public void FadeInstant(float a)
        {
            _fadeTarget = a;
            Color c = _fade.color;
            c.a = a;
            _fade.color = c;
        }

        public void Flash(Color c, float amount)
        {
            _flashColor = c;
            _flashAmount = amount;
            Color fc = c;
            fc.a = amount;
            _flash.color = fc;
        }

        public void ShowControls(float seconds)
        {
            _controlsTimer = seconds;
        }

        public void SetObjective(string title, string sub)
        {
            if (_objective != null) _objective.text = title;
            if (_objectiveSub != null) _objectiveSub.text = sub;
        }

        public void Toast(string s, float seconds)
        {
            if (_toast == null) return;
            _toast.text = s;
            FadeText(_toast, 1f);
            _toastTimer = seconds;
        }

        /// <summary>
        /// 屏幕上方居中的“已获得……”提示。使用独立文本，不会覆盖字幕/提示条；
        /// 默认延迟 delay 秒后浮现，停留停留后缓慢淡出。
        /// </summary>
        public void ShowAcquire(string s, float delay = 0.9f, float hold = 2.6f, float fadeOut = 3.2f)
        {
            if (_acquire == null) return;
            _acquire.text = s;
            _acquireT = 0f;
            _acquireDelay = Mathf.Max(0f, delay);
            _acquireHold = Mathf.Max(0f, hold);
            _acquireOut = Mathf.Max(0.1f, fadeOut);
            _acquireActive = true;
            _acquire.gameObject.SetActive(true);
            _acquire.rectTransform.anchoredPosition = new Vector2(0f, -86f);
            FadeText(_acquire, 0f);
        }

        // ---------- 字幕 ----------

        Coroutine _subRoutine;

        public void Subtitle(string s, float seconds)
        {
            if (_subtitle == null) return;
            _subtitle.text = s;
            _subTimer = seconds;
            if (_subRoutine != null) StopCoroutine(_subRoutine);
            _subRoutine = StartCoroutine(SubFade(1f, 0.4f));
        }

        IEnumerator SubFade(float target, float dur)
        {
            Color c = _subtitle.color;
            float start = c.a;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                c.a = Mathf.Lerp(start, target, t / dur);
                _subtitle.color = c;
                yield return null;
            }
        }

        public void StopSubtitle()
        {
            if (_subtitle == null) return;
            _subTimer = 0f;
            if (_subRoutine != null) StopCoroutine(_subRoutine);
            _subRoutine = StartCoroutine(SubFade(0f, 0.5f));
        }

        public void SubtitleInstant(string s)
        {
            if (_subtitle == null) return;
            _subtitle.text = s;
            _subTimer = 9999f;
            Color c = _subtitle.color;
            c.a = 1f;
            _subtitle.color = c;
        }

        // ---------- 提示 ----------

        public void Prompt(string s)
        {
            if (_prompt == null) return;
            if (string.IsNullOrEmpty(s))
            {
                FadeText(_prompt, 0f);
                _promptTimer = 0f;
                return;
            }
            _prompt.text = s;
            FadeText(_prompt, 0.95f);
            _promptTimer = 0.2f;
        }

        // ---------- 感知 ----------

        public void UpdatePerception(float value, int state)
        {
            if (_ticks == null) return;
            float n = Mathf.Clamp01(value / 100f);
            int lit = Mathf.RoundToInt(n * _ticks.Length);

            Color calm = new Color(0.62f, 0.92f, 1f, 0.85f);
            Color warn = new Color(1f, 0.74f, 0.36f, 0.95f);
            Color danger = new Color(1f, 0.30f, 0.24f, 1f);
            Color baseCol = state == 0 ? calm : (state == 1 ? warn : danger);

            for (int i = 0; i < _ticks.Length; i++)
            {
                bool on = i < lit;
                float local = i / (float)_ticks.Length;
                Color c = Color.Lerp(baseCol, danger, Mathf.Clamp01((local - 0.62f) * 1.9f));
                if (on)
                {
                    float pulse = state > 0 ? 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * (state == 1 ? 9f : 22f)) : 1f;
                    c.a = 0.95f * pulse;
                }
                else c = new Color(1f, 1f, 1f, 0.076f);
                _ticks[i].color = c;
            }

            // 红光快扫到玩家：整条警戒条闪红提醒（不弹任何文字提示）
            if (AlertBlink)
            {
                float bl = 0.30f + 0.70f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 10f));
                for (int i = 0; i < _ticks.Length; i++)
                {
                    float local = i / (float)_ticks.Length;
                    Color rc = Color.Lerp(new Color(1f, 0.34f, 0.24f, 1f), new Color(1f, 0.10f, 0.07f, 1f), local);
                    rc.a = (i < lit ? 0.95f : 0.32f) * bl;
                    _ticks[i].color = rc;
                }
            }

            Color sc = state == 0 ? UIRoot.Dim : (state == 1 ? UIRoot.Warn : UIRoot.Danger);
            if (state != 2 && state != 1) sc = new Color(0.6f, 0.66f, 0.7f, 1f);
            _stateText.color = sc;
            _stateText.text = state == 0 ? "平 静" : (state == 1 ? "预 警" : "暴 露");

            Color dot = state == 0 ? new Color(0.5f, 0.8f, 1f, 0.55f) : (state == 1 ? new Color(1f, 0.7f, 0.3f, 0.9f) : new Color(1f, 0.25f, 0.2f, 1f));
            if (state > 0) dot.a *= 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * (state == 1 ? 8f : 20f));
            _stateDot.color = dot;
            _lastStateColor = dot;
        }

        public Color StateColor { get { return _lastStateColor; } }

        // ---------- 字母盘 ----------

        void ShowTray(bool v)
        {
            if (_tray != null) _tray.gameObject.SetActive(v);
        }

        public void ResetLetters()
        {
            for (int i = 0; i < _trayLetters.Count; i++)
            {
                if (_trayCells[i] != null) Destroy(_trayCells[i].gameObject);
            }
            _trayLetters.Clear();
            _trayCells.Clear();
            ShowTray(false);
        }

        public void RefreshLetters(List<char> letters, string word)
        {
            if (_tray == null) return;
            int n = letters.Count;
            ShowTray(n > 0);
            float cell = n > 6 ? 50f : 62f, gap = n > 6 ? 12f : 18f;   // 8 个字母（EXIGUOUS）时自动收窄
            float total = n * cell + (n - 1) * gap;
            float x0 = -total * 0.5f + cell * 0.5f;

            while (_trayCells.Count < n)
            {
                int idx = _trayCells.Count;
                Image bg = UIRoot.Panel(_tray, new Color(0.06f, 0.08f, 0.1f, 0.55f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(cell, cell));
                Text t = UIRoot.Label(bg.transform, "", 34, new Color(0.78f, 0.95f, 1f, 1f), TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                Image edge = UIRoot.Panel(bg.transform, new Color(0.55f, 0.88f, 1f, 0.32f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1.6f));
                _trayCells.Add(bg);
                _trayLetters.Add(t);
            }
            for (int i = 0; i < _trayCells.Count; i++)
            {
                bool use = i < n;
                _trayCells[i].gameObject.SetActive(use);
                if (!use) continue;
                _trayCells[i].rectTransform.anchoredPosition = new Vector2(x0 + i * (cell + gap), 0f);
                _trayLetters[i].text = letters[i].ToString();
            }
        }

        public void LetterStamp(char c)
        {
            if (_stampText == null) return;
            _stampText.text = c.ToString();
            StartCoroutine(StampRoutine());
        }

        IEnumerator StampRoutine()
        {
            float t = 0f;
            while (t < 1.9f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.35f);
                float a = Mathf.Clamp01(1f - (t - 0.9f) / 0.9f);
                Color c = _stampText.color;
                c.a = a * 0.95f;
                _stampText.color = c;
                _stampText.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(120f, 168f, k) + t * 16f);
                _stampText.fontSize = Mathf.RoundToInt(Mathf.Lerp(190f, 150f, k));
                yield return null;
            }
            Color cc = _stampText.color;
            cc.a = 0f;
            _stampText.color = cc;
        }

        // ---------- 标题卡 ----------

        public IEnumerator TitleCard(string main, string sub, string line, float hold)
        {
            _titleMain.text = UIRoot.Spaced(main);
            _titleSub.text = UIRoot.Spaced(sub);
            _titleLine.text = line;

            float t = 0f;
            float inDur = 0.9f;
            while (t < inDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / inDur);
                SetTitleAlpha(k);
                _titleMain.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(6f, 34f, k));
                yield return null;
            }
            yield return new WaitForSecondsRealtime(hold);
            t = 0f;
            float outDur = 1.1f;
            while (t < outDur)
            {
                t += Time.unscaledDeltaTime;
                SetTitleAlpha(1f - t / outDur);
                yield return null;
            }
            SetTitleAlpha(0f);
        }

        void SetTitleAlpha(float a)
        {
            Color m = _titleMain.color; m.a = a; _titleMain.color = m;
            Color s = _titleSub.color; s.a = a * 0.9f; _titleSub.color = s;
            Color l = _titleLine.color; l.a = a * 0.55f; _titleLine.color = l;
            if (_titleRule != null) { Color r = _titleRule.color; r.a = a * 0.5f; _titleRule.color = r; }
        }

        public bool TitleVisible { get { return _titleVisible; } }

        /// <summary>警戒条开关：进入巨人身体之前不显示。</summary>
        public void ShowMeter(bool on)
        {
            _meterEnabled = on;
            if (_meter != null) _meter.gameObject.SetActive(on && _hudVisible);
        }

        /// <summary>回到主菜单 / 重新开局前清空所有临时文字与状态。</summary>
        /// <summary>结尾黑屏题词（居中，显示在黑场之上）。</summary>
        public void ShowEndQuote(string text)
        {
            if (_endQuote == null) return;
            _endQuote.text = text;
            _endQuote.gameObject.SetActive(true);
            _endQuote.transform.SetAsLastSibling();
            Color c = _endQuote.color;
            c.a = 1f;
            _endQuote.color = c;
        }

        public void HideEndQuote()
        {
            if (_endQuote == null) return;
            _endQuote.gameObject.SetActive(false);
        }

        public void ResetForMenu()
        {
            StopAllCoroutines();
            AlertBlink = false;
            HideEndQuote();
            _subRoutine = null;
            _subTimer = 0f;
            _toastTimer = 0f;
            _promptTimer = 0f;
            _controlsTimer = 0f;
            _skipOn = false;
            if (_subtitle != null) { _subtitle.text = ""; FadeText(_subtitle, 0f); }
            if (_toast != null) { _toast.text = ""; FadeText(_toast, 0f); }
            if (_prompt != null) { _prompt.text = ""; FadeText(_prompt, 0f); }
            if (_controls != null) FadeText(_controls, 0f);
            if (_skipHint != null) FadeText(_skipHint, 0f);
            if (_stampText != null) FadeText(_stampText, 0f);
            _acquireActive = false;
            _acquireDelay = 0f;
            _acquireT = 0f;
            if (_acquire != null) { _acquire.text = ""; FadeText(_acquire, 0f); _acquire.gameObject.SetActive(false); }
            _countdownOn = false;
            if (_countdown != null) { _countdown.text = ""; _countdown.gameObject.SetActive(false); }
            if (_titleGroup != null) SetTitleAlpha(0f);
            _meterEnabled = false;
            if (_meter != null) _meter.gameObject.SetActive(false);
            _letterbox = 0f;
            _letterboxTarget = 0f;
            ApplyLetterbox(0f);
            ResetLetters();
            HideAll(true);
        }

        public void HideAll(bool hide)
        {
            _hudVisible = !hide;
            if (_tray != null) _tray.gameObject.SetActive(!hide && _trayLetters.Count > 0);
            if (_objective != null) _objective.gameObject.SetActive(!hide);
            if (_objectiveSub != null) _objectiveSub.gameObject.SetActive(!hide);
            if (_stage != null) _stage.gameObject.SetActive(!hide);
            if (_tools != null) _tools.gameObject.SetActive(!hide);
            if (_countdown != null) _countdown.gameObject.SetActive(!hide && _countdownOn);
            if (_stateText != null) _stateText.gameObject.SetActive(!hide);
            if (_meter != null) _meter.gameObject.SetActive(!hide && _meterEnabled);
            if (_vitals != null) _vitals.gameObject.SetActive(!hide);
            if (_prompt != null) _prompt.gameObject.SetActive(!hide);
            if (_toast != null) _toast.gameObject.SetActive(!hide);
            if (_acquire != null) _acquire.gameObject.SetActive(!hide && _acquireActive);
        }
    }
}
