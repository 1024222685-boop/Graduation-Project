using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Silence
{
    /// <summary>拼词界面：点击字母进槽，点击槽位退回，确认判定。</summary>
    public class PuzzleUI : MonoBehaviour
    {
        public static PuzzleUI I;

        public bool IsOpen;

        GameObject _panel;
        RectTransform _slotRow;
        RectTransform _poolRow;
        Text _msg;
        Text _title;
        Text _hint;
        AltarPuzzle _altar;
        List<char> _pool = new List<char>();
        char[] _slots;
        float _msgTimer;

        public void Build()
        {
            I = this;
            Transform r = UIRoot.I.Root;

            RectTransform p = UIRoot.Rect(r, "PuzzlePanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            p.anchorMin = Vector2.zero;
            p.anchorMax = Vector2.one;
            p.offsetMin = Vector2.zero;
            p.offsetMax = Vector2.zero;
            Image dim = p.gameObject.AddComponent<Image>();
            dim.color = new Color(0.01f, 0.02f, 0.03f, 0.86f);
            dim.raycastTarget = true;
            _panel = p.gameObject;

            UIRoot.Panel(p, new Color(0.55f, 0.9f, 1f, 0.20f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 128f), new Vector2(880f, 1.4f));

            _title = UIRoot.Label(p, "祭  坛", 34, UIRoot.Accent, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(900f, 60f));

            _hint = UIRoot.Label(p, "", 22, new Color(0.78f, 0.86f, 0.94f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 252f), new Vector2(1100f, 38f));

            _slotRow = UIRoot.Rect(p, "Slots", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 96f), new Vector2(900f, 150f));
            _poolRow = UIRoot.Rect(p, "Pool", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -96f), new Vector2(900f, 130f));

            _msg = UIRoot.Label(p, "", 24, UIRoot.Warn, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -0f), new Vector2(900f, 40f));

            MakeButton(p, "确认拼写", new Vector2(-210f, -246f), new Vector2(240f, 62f), UIRoot.Accent, OnConfirm);
            MakeButton(p, "清空", new Vector2(60f, -246f), new Vector2(160f, 62f), new Color(0.7f, 0.74f, 0.78f), OnClear);
            MakeButton(p, "离开", new Vector2(280f, -246f), new Vector2(160f, 62f), new Color(0.7f, 0.74f, 0.78f), Close);

            _panel.SetActive(false);
        }

        Button MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, Color tint, UnityEngine.Events.UnityAction cb)
        {
            RectTransform rt = UIRoot.Rect(parent, "Btn_" + label, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0.05f, 0.07f, 0.09f, 0.9f);
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb2 = b.colors;
            cb2.normalColor = new Color(1f, 1f, 1f, 1f);
            cb2.highlightedColor = new Color(1.5f, 1.6f, 1.7f, 1f);
            cb2.pressedColor = new Color(0.7f, 0.75f, 0.8f, 1f);
            cb2.fadeDuration = 0.08f;
            b.colors = cb2;
            b.onClick.AddListener(cb);
            b.onClick.AddListener(delegate { if (AudioDirector.I != null) AudioDirector.I.Click(); });

            UIRoot.Panel(rt, new Color(tint.r, tint.g, tint.b, 0.35f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 2f));
            Text t = UIRoot.Label(rt, label, 22, tint, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return b;
        }

        public void Open(AltarPuzzle altar)
        {
            if (IsOpen) return;
            _altar = altar;
            IsOpen = true;
            _pool.Clear();
            for (int i = 0; i < GameState.Letters.Count; i++) _pool.Add(GameState.Letters[i]);
            _slots = new char[altar.Word.Length];
            for (int i = 0; i < _slots.Length; i++) _slots[i] = '\0';
            _panel.SetActive(true);
            _title.text = UIRoot.Spaced("祭 坛");
            // 不直接给出单词：只给一段谜语暗示要拼的词，由玩家自己想出来并排好序
            if (_hint != null)
            {
                _hint.text = string.IsNullOrEmpty(altar.Riddle)
                    ? "把拾得的石板按顺序嵌进凹槽"
                    : "石壁刻着一行谜语：" + altar.Riddle;
            }
            SetMsg("", 0f);
            Rebuild();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (GameDirector.I != null) GameDirector.I.PuzzleOpen = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _panel.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            if (GameDirector.I != null) GameDirector.I.PuzzleOpen = false;
        }

        void SetMsg(string s, float time)
        {
            _msg.text = s;
            _msgTimer = time;
            Color c = _msg.color;
            c.a = string.IsNullOrEmpty(s) ? 0f : 1f;
            _msg.color = c;
        }

        void OnClear()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != '\0') _pool.Add(_slots[i]);
                _slots[i] = '\0';
            }
            Rebuild();
        }

        void OnConfirm()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < _slots.Length; i++) sb.Append(_slots[i] == '\0' ? '_' : _slots[i]);
            string s = sb.ToString();
            if (s.IndexOf('_') >= 0)
            {
                SetMsg("凹槽还没有填满", 2.4f);
                return;
            }
            if (s == _altar.Word)
            {
                SetMsg("……", 1.2f);
                AltarPuzzle a = _altar;
                Close();
                a.Solve();
                if (GameDirector.I != null) GameDirector.I.OnAltarSolved(a);
            }
            else
            {
                SetMsg("词序不对。巨人内部的符文随之闪烁。", 3.2f);
                if (AudioDirector.I != null) AudioDirector.I.Alarm();
                if (Perception.I != null) Perception.I.Value = Mathf.Min(99f, Perception.I.Value + 14f);
                OnClear();
            }
        }

        void Rebuild()
        {
            for (int i = _slotRow.childCount - 1; i >= 0; i--) Destroy(_slotRow.GetChild(i).gameObject);
            for (int i = _poolRow.childCount - 1; i >= 0; i--) Destroy(_poolRow.GetChild(i).gameObject);

            int n = _slots.Length;
            float cw = 108f, gap = 20f;
            float total = n * cw + (n - 1) * gap;
            float x0 = -total * 0.5f + cw * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                RectTransform rt = UIRoot.Rect(_slotRow, "Slot" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x0 + i * (cw + gap), 0f), new Vector2(cw, 126f));
                Image bg = rt.gameObject.AddComponent<Image>();
                bg.color = new Color(0.06f, 0.09f, 0.11f, 0.92f);
                Button b = rt.gameObject.AddComponent<Button>();
                b.targetGraphic = bg;
                b.onClick.AddListener(delegate { OnSlotClicked(idx); });
                UIRoot.Panel(rt, new Color(0.55f, 0.88f, 1f, 0.22f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, -4f));
                if (_slots[i] != '\0')
                {
                    UIRoot.Panel(rt, new Color(0.5f, 0.86f, 1f, 0.30f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, -4f));
                    Text tl = UIRoot.Label(rt, _slots[i].ToString(), 56, new Color(0.76f, 0.95f, 1f, 1f), TextAnchor.MiddleCenter,
                        Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    tl.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                else
                {
                    UIRoot.Label(rt, "·", 40, new Color(1f, 1f, 1f, 0.16f), TextAnchor.MiddleCenter,
                        Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                }
            }

            int m = _pool.Count;
            if (m > 0)
            {
                float pw = 84f, pgap = 16f;
                float ptotal = m * pw + (m - 1) * pgap;
                float px0 = -ptotal * 0.5f + pw * 0.5f;
                for (int i = 0; i < m; i++)
                {
                    int idx = i;
                    RectTransform rt = UIRoot.Rect(_poolRow, "Pool" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(px0 + i * (pw + pgap), 0f), new Vector2(pw, 100f));
                    Image bg = rt.gameObject.AddComponent<Image>();
                    bg.color = new Color(0.10f, 0.13f, 0.16f, 0.95f);
                    Button b = rt.gameObject.AddComponent<Button>();
                    b.targetGraphic = bg;
                    b.onClick.AddListener(delegate { OnPoolClicked(idx); });
                    UIRoot.Panel(rt, new Color(0.7f, 0.9f, 1f, 0.28f), new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-3f, -3f));
                    Text tl = UIRoot.Label(rt, _pool[i].ToString(), 44, UIRoot.Accent, TextAnchor.MiddleCenter,
                        Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    tl.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
            }
            else
            {
                UIRoot.Label(_poolRow, "没有可用的符文石板", 22, new Color(0.55f, 0.6f, 0.65f, 1f), TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            }
        }

        void OnSlotClicked(int i)
        {
            if (_slots[i] == '\0') return;
            _pool.Add(_slots[i]);
            _slots[i] = '\0';
            Rebuild();
        }

        void OnPoolClicked(int i)
        {
            int target = -1;
            for (int k = 0; k < _slots.Length; k++)
            {
                if (_slots[k] == '\0') { target = k; break; }
            }
            if (target < 0) return;
            _slots[target] = _pool[i];
            _pool.RemoveAt(i);
            Rebuild();
        }

        void Update()
        {
            if (!IsOpen) return;
            if (_msgTimer > 0f)
            {
                _msgTimer -= Time.unscaledDeltaTime;
                if (_msgTimer <= 0f) SetMsg("", 0f);
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
        }
    }
}
