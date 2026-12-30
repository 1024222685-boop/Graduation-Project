using UnityEngine;

namespace Silence
{
    /// <summary>两幕机关共用的材质。</summary>
    public static class Puz
    {
        public static Material GateClosed, LampOn, LampOff, DotOn, PlateOn, PlateOff;

        public static void Init()
        {
            if (GateClosed != null) return;
            GateClosed = Pal.GlowMat(new Color(1f, 0.45f, 0.30f, 0.85f), 1.5f, true);
            LampOn = Pal.Emissive(new Color(1f, 0.84f, 0.52f), 2.8f, 0.6f);
            LampOff = Pal.Lit(new Color(0.17f, 0.19f, 0.23f), 0.3f, 0.2f);
            DotOn = Pal.Emissive(new Color(0.62f, 0.92f, 1f), 3.0f, 0.8f);
            PlateOn = Pal.GlowMat(new Color(0.55f, 0.92f, 1f, 0.80f), 1.4f, true);
            PlateOff = Pal.GlowMat(new Color(0.55f, 0.70f, 0.85f, 0.30f), 0.7f, true);
        }
    }

    /// <summary>符文闸门：关闭时是一道带碰撞的符文光幕；打开后光幕散去，可以通过。</summary>
    public class RuneGate : MonoBehaviour
    {
        public BoxCollider Blocker;
        public Renderer[] Curtain;
        public Light Lamp;
        public bool IsOpen { get; private set; }
        bool _init;

        public static RuneGate Create(Transform parent, Vector3 topCenter, Vector3 dir, float s)
        {
            Puz.Init();
            GameObject go = new GameObject("RuneGate");
            go.transform.SetParent(parent, false);
            go.transform.position = topCenter;
            go.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward, Vector3.up);
            RuneGate g = go.AddComponent<RuneGate>();

            Material dark = Pal.StoneGiantDark;
            Prim.Box(go.transform, new Vector3(-1.72f * s, 1.55f * s, 0f), new Vector3(0.22f * s, 3.1f * s, 0.5f * s), dark, "GatePostL");
            Prim.Box(go.transform, new Vector3(1.72f * s, 1.55f * s, 0f), new Vector3(0.22f * s, 3.1f * s, 0.5f * s), dark, "GatePostR");
            Prim.Box(go.transform, new Vector3(0f, 3.2f * s, 0f), new Vector3(3.8f * s, 0.28f * s, 0.62f * s), dark, "GateTop");

            GameObject ca = Prim.Glow(go.transform, new Vector3(0f, 1.5f * s, 0.02f), new Vector2(3.25f * s, 3.0f * s), Quaternion.identity, Puz.GateClosed);
            GameObject cb = Prim.Glow(go.transform, new Vector3(0f, 1.5f * s, -0.02f), new Vector2(3.25f * s, 3.0f * s), Quaternion.Euler(0f, 180f, 0f), Puz.GateClosed);
            g.Curtain = new Renderer[] { ca.GetComponent<Renderer>(), cb.GetComponent<Renderer>() };

            GameObject bar = new GameObject("Barrier");
            bar.transform.SetParent(go.transform, false);
            bar.transform.localPosition = new Vector3(0f, 1.5f * s, 0f);
            BoxCollider bc = bar.AddComponent<BoxCollider>();
            bc.size = new Vector3(3.3f * s, 3.0f * s, 0.35f * s);
            g.Blocker = bc;

            GameObject lg = new GameObject("GateLight");
            lg.transform.SetParent(go.transform, false);
            lg.transform.localPosition = new Vector3(0f, 1.6f * s, -0.4f * s);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.38f);
            l.range = 7f * s;
            l.intensity = 1.5f;
            l.shadows = LightShadows.None;
            g.Lamp = l;

            g.SetOpen(false);
            return g;
        }

        public void SetOpen(bool open)
        {
            if (_init && IsOpen == open) return;
            _init = true;
            IsOpen = open;
            if (Blocker != null) Blocker.enabled = !open;
            if (Curtain != null)
                for (int i = 0; i < Curtain.Length; i++)
                    if (Curtain[i] != null) Curtain[i].enabled = !open;
            if (Lamp != null) Lamp.enabled = !open;
        }
    }

    /// <summary>碑文石：按 E 重读当前闸门的提示。</summary>
    public class RiddleStone : Interactable
    {
        public string Text = "";

        public override string Prompt { get { return "读碑文"; } }
        public override Vector3 Focus { get { return transform.position + Vector3.up * 0.7f; } }

        public static RiddleStone Create(Transform parent, Vector3 pos, float yaw, string text)
        {
            GameObject go = new GameObject("RiddleStone");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Prim.Box(go.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.6f, 0.28f, 0.4f), Pal.StoneGiantDark, "Foot");
            GameObject slab = Prim.Box(go.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.5f, 0.7f, 0.12f), Pal.StoneLight, "Slab");
            slab.transform.localRotation = Quaternion.Euler(-10f, 0f, 2f);
            Prim.Glow(go.transform, new Vector3(0f, 0.6f, 0.075f), new Vector2(0.36f, 0.52f), Quaternion.identity, Pal.RuneField);
            RiddleStone r = go.AddComponent<RiddleStone>();
            r.Text = text;
            return r;
        }

        public override void Use()
        {
            if (AudioDirector.I != null) AudioDirector.I.Click();
            if (HUD.I != null) HUD.I.Toast(Text, 7f);
        }
    }

    // ================= 第一幕机关（声音 / 工具） =================

    /// <summary>铃声门：摇响静默铃期间，闸门打开（离开铃的范围或铃声结束会关上）。</summary>
    public class BellGate : MonoBehaviour
    {
        public RuneGate Gate;
        public float Range = 16f;
        bool _open;
        float _hold;

        void Update()
        {
            if (Gate == null) return;
            bool bell = Toolbelt.I != null && Toolbelt.I.BellActive;
            bool near = false;
            PlayerController pc = PlayerController.I;
            if (pc != null)
            {
                Vector3 d = pc.transform.position - Gate.transform.position;
                near = Mathf.Abs(d.y) < 4f && new Vector2(d.x, d.z).magnitude < Range;
            }
            if (bell && near) _hold = 1.6f;
            else _hold = Mathf.Max(0f, _hold - Time.deltaTime);
            bool want = (bell && near) || _hold > 0f;
            if (want != _open)
            {
                _open = want;
                Gate.SetOpen(want);
                if (want && HUD.I != null) HUD.I.Toast("铃声让它闭上了眼 —— 趁现在过去", 3.4f);
            }
        }
    }

    /// <summary>压板：玩家踩住，或有石子余响落在附近时处于压下状态。</summary>
    public class Plate : MonoBehaviour
    {
        public float Radius = 0.75f;
        public bool Pressed { get; private set; }
        Renderer _ring;
        Light _lamp;

        public static Plate Create(Transform parent, Vector3 pos, float s)
        {
            Puz.Init();
            GameObject go = new GameObject("Plate");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            GameObject ring = Prim.Glow(go.transform, new Vector3(0f, 0.05f, 0f), new Vector2(1.55f * s, 1.55f * s), Quaternion.Euler(90f, 0f, 0f), Puz.PlateOff);
            Prim.Cyl(go.transform, new Vector3(0f, 0.025f, 0f), 0.72f * s, 0.05f, Pal.BronzeDark, "Rim");
            Plate p = go.AddComponent<Plate>();
            p._ring = ring.GetComponent<Renderer>();
            GameObject lg = new GameObject("PlateLight");
            lg.transform.SetParent(go.transform, false);
            lg.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.6f, 0.9f, 1f);
            l.range = 4.5f;
            l.intensity = 0.3f;
            l.shadows = LightShadows.None;
            p._lamp = l;
            return p;
        }

        void Update()
        {
            bool down = false;
            PlayerController pc = PlayerController.I;
            if (pc != null && pc.IsGrounded)
            {
                Vector3 d = pc.transform.position - transform.position;
                if (Mathf.Abs(d.y) < 1.1f && new Vector2(d.x, d.z).magnitude < Radius) down = true;
            }
            if (!down && DecoyField.Factor(transform.position + Vector3.up * 0.3f) < 0.62f) down = true;   // 石子落在约 2.2m 内
            if (down != Pressed)
            {
                Pressed = down;
                if (_ring != null) _ring.sharedMaterial = down ? Puz.PlateOn : Puz.PlateOff;
                if (_lamp != null) _lamp.intensity = down ? 1.3f : 0.3f;
                if (down && AudioDirector.I != null) AudioDirector.I.Click();
            }
        }
    }

    /// <summary>压板门：Latch=true 时全部压板同时压下后永久打开；否则只在压着时打开。</summary>
    public class PlateGate : MonoBehaviour
    {
        public RuneGate Gate;
        public Plate[] Plates;
        public bool Latch = true;
        bool _open;

        void Update()
        {
            if (Latch && _open) return;
            if (Plates == null || Plates.Length == 0) return;
            bool all = true;
            for (int i = 0; i < Plates.Length; i++)
                if (Plates[i] == null || !Plates[i].Pressed) { all = false; break; }
            if (all == _open) return;
            _open = all;
            if (Gate != null) Gate.SetOpen(all);
            if (all && HUD.I != null) HUD.I.Toast(Plates.Length > 1 ? "两块压板都沉下去了 —— 闸门打开" : "压板沉下去了 —— 闸门打开", 3.2f);
        }
    }

    /// <summary>开关（可交互）。</summary>
    public class Lever : Interactable
    {
        public string Label = "扳动机关";
        public System.Action OnUse;
        Transform _stick;
        bool _down;

        public bool IsDown { get { return _down; } }
        public override string Prompt { get { return Label; } }
        public override Vector3 Focus { get { return transform.position + Vector3.up * 0.85f; } }

        public static Lever Create(Transform parent, Vector3 pos, float yaw, float s, string label)
        {
            GameObject go = new GameObject("Lever");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Prim.Box(go.transform, new Vector3(0f, 0.35f * s, 0f), new Vector3(0.34f * s, 0.7f * s, 0.30f * s), Pal.StoneGiantDark, "LeverBase");

            // 转轴在底座顶端：杆子和顶端的球都是转轴的子物体，一起绕轴摆动（不会出现杆走球留）
            GameObject pivot = new GameObject("LeverPivot");
            pivot.transform.SetParent(go.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0.68f * s, 0f);
            pivot.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);

            GameObject stick = Prim.Box(pivot.transform, new Vector3(0f, 0.29f * s, 0f), new Vector3(0.08f * s, 0.62f * s, 0.08f * s), Pal.Bronze, "LeverStick");
            Prim.StripColliders(stick);
            GameObject knob = Prim.Sph(pivot.transform, new Vector3(0f, 0.68f * s, 0f), 0.10f * s, Pal.GlyphLit, "LeverKnob");
            Prim.NoCollider(knob);

            Prim.Glow(go.transform, new Vector3(0f, 0.62f * s, -0.17f * s), new Vector2(0.34f * s, 0.3f * s), Quaternion.identity, Pal.RuneField);
            Lever l = go.AddComponent<Lever>();
            l.Label = label;
            l._stick = pivot.transform;
            return l;
        }

        public override void Use()
        {
            if (AudioDirector.I != null) AudioDirector.I.Click();
            _down = !_down;
            // 绕 X 轴摆动：-28° 向后（朝玩家），+28° 向前压下去
            if (_stick != null) _stick.localRotation = Quaternion.Euler(_down ? 30f : -28f, 0f, 0f);
            if (OnUse != null) OnUse();
        }

        /// <summary>把开关自己弹回原位（不触发 OnUse）。</summary>
        public void ResetUp()
        {
            if (!_down) return;
            _down = false;
            if (_stick != null) _stick.localRotation = Quaternion.Euler(-28f, 0f, 0f);
        }
    }

    /// <summary>灯机关：灯的状态与目标图案一致时，闸门打开。</summary>
    public class LampGate : MonoBehaviour
    {
        public RuneGate Gate;
        public bool[] Target;
        public Renderer[] Orbs;
        public Light[] Lights;
        public string DoneToast = "灯对了 —— 闸门打开";
        bool[] _state;
        bool _open;
        bool _blocked;

        public static LampGate Attach(RuneGate gate, bool[] init, bool[] target, string doneToast, float s)
        {
            Puz.Init();
            LampGate lg = gate.gameObject.AddComponent<LampGate>();
            lg.Gate = gate;
            lg.Target = target;
            lg.DoneToast = doneToast;
            int n = init.Length;
            lg.Orbs = new Renderer[n];
            lg.Lights = new Light[n];
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * 0.95f * s;
                GameObject orb = Prim.Sph(gate.transform, new Vector3(x, 3.52f * s, -0.36f * s), 0.15f * s, Puz.LampOff, "Lamp");
                Prim.NoCollider(orb);
                lg.Orbs[i] = orb.GetComponent<Renderer>();
                GameObject lgo = new GameObject("LampLight");
                lgo.transform.SetParent(gate.transform, false);
                lgo.transform.localPosition = new Vector3(x, 3.4f * s, -0.85f * s);
                Light l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.86f, 0.56f);
                l.range = 6f * s;
                l.intensity = 1.8f;
                l.shadows = LightShadows.None;
                lg.Lights[i] = l;
            }
            lg._state = (bool[])init.Clone();
            for (int i = 0; i < n; i++) lg.Refresh(i);
            return lg;
        }

        public bool StateOf(int i) { return _state != null && i >= 0 && i < _state.Length && _state[i]; }

        public void Toggle(int i)
        {
            if (_open || _state == null || i < 0 || i >= _state.Length) return;
            _state[i] = !_state[i];
            Refresh(i);
            Check();
        }

        /// <summary>同时切换两盏灯（用于“中间开关控制两盏灯”的关卡）。</summary>
        public void TogglePair(int a, int b)
        {
            if (_open || _state == null) return;
            if (a >= 0 && a < _state.Length) { _state[a] = !_state[a]; Refresh(a); }
            if (b >= 0 && b < _state.Length) { _state[b] = !_state[b]; Refresh(b); }
            Check();
        }

        /// <summary>把所有灯强制设成同一状态（用于“旧阀”陷阱：一按就把灯全点亮 / 全灭）。</summary>
        public void ForceAll(bool on)
        {
            if (_open || _state == null) return;
            for (int i = 0; i < _state.Length; i++)
            {
                _state[i] = on;
                Refresh(i);
            }
            Check();
        }

        void Refresh(int i)
        {
            bool lit = _state != null && i >= 0 && i < _state.Length && _state[i] && !_blocked;
            if (Orbs != null && i < Orbs.Length && Orbs[i] != null)
                Orbs[i].sharedMaterial = lit ? Puz.LampOn : Puz.LampOff;
            if (Lights != null && i < Lights.Length && Lights[i] != null)
                Lights[i].enabled = lit;
        }

        void Check()
        {
            if (_blocked) return;   // 旧阀被扳下时，无论开关怎么调，灯都不亮、门也不开
            if (Target == null || _state == null || Target.Length != _state.Length) return;
            for (int i = 0; i < _state.Length; i++)
                if (_state[i] != Target[i]) return;
            _open = true;
            if (Gate != null) Gate.SetOpen(true);
            if (HUD.I != null) HUD.I.Toast(DoneToast, 3.2f);
        }

        /// <summary>旧阀（总闸）：开着时四盏灯全部熄灭且不响应开关；拨回去后灯才重新按三个开关的状态亮。</summary>
        public void SetBlockAll(bool on)
        {
            _blocked = on;
            if (_state != null)
                for (int i = 0; i < _state.Length; i++) Refresh(i);
            Check();
        }
    }

    /// <summary>安静门：感知值降到 OpenBelow 以下时开门；涨到 CloseAbove 以上时重新关上。</summary>
    public class CalmGate : MonoBehaviour
    {
        public RuneGate Gate;
        public float OpenBelow = 45f;
        public float CloseAbove = 76f;
        bool _open;

        void Update()
        {
            if (Gate == null || Perception.I == null) return;
            float v = Perception.I.Value;
            if (!_open && v <= OpenBelow)
            {
                _open = true;
                Gate.SetOpen(true);
                if (HUD.I != null) HUD.I.Toast("它重新闭上了眼 —— 闸门打开", 3.2f);
            }
            else if (_open && v >= CloseAbove)
            {
                _open = false;
                Gate.SetOpen(false);
            }
        }
    }

    // ================= 第二幕机关（光 / 星序 / 节拍 / 潜行） =================

    /// <summary>星序门：按点数 1 → 2 → 3 的顺序触碰星桩，错则重置。</summary>
    public class StarGate : MonoBehaviour
    {
        public RuneGate Gate;
        public int Count = 3;
        public Renderer[] Lamps;
        /// <summary>大于 0 时：点亮第一盏灯后开始倒计时，倒计时结束会从第一盏灯重新开始。</summary>
        public float TimeLimit = 0f;
        int _next = 1;
        bool _open;
        bool _timing;
        float _left;

        // 五根星桩与它们的五个站位（重置时随机打乱站位，星桩本身和点数不变）
        StarPillar[] _pillars;
        Vector3[] _slots;
        int[] _slotOfPillar;

        public static StarGate Attach(RuneGate gate, int count, float s)
        {
            Puz.Init();
            StarGate sg = gate.gameObject.AddComponent<StarGate>();
            sg.Gate = gate;
            sg.Count = count;
            sg.Lamps = new Renderer[count];
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * 0.5f) * 0.75f * s;
                GameObject orb = Prim.Sph(gate.transform, new Vector3(x, 3.52f * s, -0.36f * s), 0.11f * s, Puz.LampOff, "StarLamp");
                Prim.NoCollider(orb);
                sg.Lamps[i] = orb.GetComponent<Renderer>();
            }
            return sg;
        }

        /// <summary>登记星桩与它们的站位，供重置时随机换位使用。</summary>
        public void SetPillars(StarPillar[] pillars, Vector3[] slots)
        {
            _pillars = pillars;
            _slots = slots;
            int n = pillars != null ? pillars.Length : 0;
            _slotOfPillar = new int[n];
            for (int i = 0; i < n; i++) _slotOfPillar[i] = i;
        }

        void Update()
        {
            if (!_timing || _open || TimeLimit <= 0f) return;
            GameDirector d = GameDirector.I;
            if (d != null && (d.Paused || d.InMenu || d.Cinematic)) return;
            _left -= Time.deltaTime;
            if (_left <= 0f)
            {
                ResetProgress();
                if (HUD.I != null) HUD.I.Toast("重置倒计时结束 —— 星柱换位，从第一颗星重新开始。", 2.8f);
                return;
            }
            if (HUD.I != null) HUD.I.SetCountdown(_left);
        }

        public void Press(int rank)
        {
            if (_open || Gate == null) return;
            if (rank == _next)
            {
                _next++;
                Refresh();
                if (_next > Count)
                {
                    _open = true;
                    _timing = false;
                    if (HUD.I != null) HUD.I.ShowCountdown(false);
                    Gate.SetOpen(true);
                    if (HUD.I != null) HUD.I.Toast("星序对上了 —— 闸门打开", 3.2f);
                }
                else
                {
                    if (AudioDirector.I != null) AudioDirector.I.Click();
                    // 点亮第一盏灯后，右上角开始倒计时
                    if (_next == 2 && TimeLimit > 0f)
                    {
                        _timing = true;
                        _left = TimeLimit;
                        if (HUD.I != null)
                        {
                            HUD.I.ShowCountdown(true);
                            HUD.I.SetCountdown(_left);
                        }
                    }
                }
            }
            else
            {
                ResetProgress();
                if (HUD.I != null) HUD.I.Toast("星序乱了 —— 星柱换位，从头再来。", 2.6f);
            }
        }

        /// <summary>回到初始状态：所有星灯熄灭、星柱随机换位，必须从第一盏灯重新开始。</summary>
        void ResetProgress()
        {
            _next = 1;
            _timing = false;
            _left = 0f;
            Refresh();
            ShufflePillars();
            if (HUD.I != null) HUD.I.ShowCountdown(false);
        }

        /// <summary>
        /// 把五根星桩随机重新分配到五个站位：只移动整根星桩，不改变它的点数，
        /// 因此始终是 1~5 点各一根；并保证和上一次的排布不同。
        /// </summary>
        void ShufflePillars()
        {
            if (_pillars == null || _slots == null || _pillars.Length != _slots.Length || _pillars.Length < 2) return;
            int n = _pillars.Length;
            int[] next = new int[n];
            bool changed = false;
            for (int attempt = 0; attempt < 12 && !changed; attempt++)
            {
                for (int i = 0; i < n; i++) next[i] = i;
                for (int i = n - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = next[i];
                    next[i] = next[j];
                    next[j] = tmp;
                }
                for (int i = 0; i < n; i++)
                    if (next[i] != _slotOfPillar[i]) { changed = true; break; }
            }
            if (!changed)
            {
                // 极端情况下也交换首尾两根星柱，保证位置确实发生变化
                for (int i = 0; i < n; i++) next[i] = _slotOfPillar[i];
                int tmp = next[0];
                next[0] = next[n - 1];
                next[n - 1] = tmp;
            }
            for (int i = 0; i < n; i++)
            {
                _slotOfPillar[i] = next[i];
                if (_pillars[i] != null) _pillars[i].transform.position = _slots[next[i]];
            }
        }

        void Refresh()
        {
            for (int i = 0; i < Count; i++)
                if (Lamps != null && i < Lamps.Length && Lamps[i] != null)
                    Lamps[i].sharedMaterial = (i < _next - 1) ? Puz.DotOn : Puz.LampOff;
        }
    }

    public class StarPillar : Interactable
    {
        public StarGate Owner;
        public int Rank = 1;

        public override string Prompt { get { return "触碰星桩"; } }
        public override Vector3 Focus { get { return transform.position + Vector3.up * 0.8f; } }

        public static StarPillar Create(Transform parent, Vector3 pos, StarGate owner, int rank, float s)
        {
            Puz.Init();
            GameObject go = new GameObject("StarPillar_" + rank);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Prim.Cyl(go.transform, new Vector3(0f, 0.45f * s, 0f), 0.16f * s, 0.9f * s, Pal.StoneGiantDark, "Post");
            Prim.Sph(go.transform, new Vector3(0f, 0.92f * s, 0f), 0.14f * s, Pal.StoneGiant, "Cap");
            for (int i = 0; i < rank; i++)
                Prim.Sph(go.transform, new Vector3((i - (rank - 1) * 0.5f) * 0.17f * s, 1.14f * s, 0f), 0.055f * s, Puz.DotOn, "Dot");
            Prim.Glow(go.transform, new Vector3(0f, 1.14f * s, 0.02f), new Vector2(0.7f * s, 0.5f * s), Quaternion.identity, Pal.RuneField);
            StarPillar p = go.AddComponent<StarPillar>();
            p.Owner = owner;
            p.Rank = rank;
            return p;
        }

        public override void Use()
        {
            if (Owner != null) Owner.Press(Rank);
        }
    }

    /// <summary>双生门：两扇闸门交替开合。</summary>
    public class OscGate : MonoBehaviour
    {
        public RuneGate A, B;
        public float Period = 3.0f;
        float _t;

        void Update()
        {
            if (A == null || B == null) return;
            _t += Time.deltaTime;
            bool aOpen = (Mathf.FloorToInt(_t / Period) % 2) == 0;
            A.SetOpen(aOpen);
            B.SetOpen(!aOpen);
        }
    }

    /// <summary>蹲影门：在闸门附近蹲下保持片刻，它会把你当成影子，闸门永久打开。</summary>
    public class CrouchGate : MonoBehaviour
    {
        public RuneGate Gate;
        public float Range = 3.8f;
        public float Hold = 2.0f;
        float _t;
        bool _open;

        void Update()
        {
            if (_open || Gate == null) return;
            PlayerController pc = PlayerController.I;
            if (pc == null) return;
            Vector3 d = pc.transform.position - Gate.transform.position;
            bool near = Mathf.Abs(d.y) < 3f && new Vector2(d.x, d.z).magnitude < Range;
            if (near && pc.Crouched) _t += Time.deltaTime;
            else _t = Mathf.Max(0f, _t - Time.deltaTime * 0.6f);
            if (_t >= Hold)
            {
                _open = true;
                Gate.SetOpen(true);
                if (HUD.I != null) HUD.I.Toast("它把你当成了影子 —— 闸门打开", 3.2f);
            }
        }
    }

    /// <summary>静候门：在闸门附近站定不动约 1.2 秒，它就把你当成静止的石头，闸门永久打开。</summary>
    public class StillGate : MonoBehaviour
    {
        public RuneGate Gate;
        public float Range = 3.8f;
        public float Hold = 2.4f;
        float _t;
        bool _open;
        Vector3 _lastPos;
        bool _hasPos;

        void Update()
        {
            if (_open || Gate == null) return;
            PlayerController pc = PlayerController.I;
            if (pc == null) return;
            Vector3 pp = pc.transform.position;
            float moved = _hasPos ? Vector2.Distance(new Vector2(pp.x, pp.z), new Vector2(_lastPos.x, _lastPos.z)) : 0f;
            _lastPos = pp;
            _hasPos = true;
            Vector3 d = pp - Gate.transform.position;
            bool near = Mathf.Abs(d.y) < 3f && new Vector2(d.x, d.z).magnitude < Range;
            if (near && moved < 0.02f) _t += Time.deltaTime;
            else _t = Mathf.Max(0f, _t - Time.deltaTime * 1.2f);
            if (_t >= Hold)
            {
                _open = true;
                Gate.SetOpen(true);
                if (HUD.I != null) HUD.I.Toast("它只追会动的东西 —— 你停下来，闸门就让开了", 3.2f);
            }
        }
    }

    /// <summary>
    /// 风隙走廊（第二幕中段）：平静 → 微风（3 秒）→ 紧接着强风 → 再平静，循环。
    /// 蹲下时完全不受风影响；站着会被风慢慢推向边缘。
    /// </summary>
    public class GustZone : MonoBehaviour
    {
        public Vector3 Size = new Vector3(14f, 8f, 14f);
        public Vector3 Direction = Vector3.right;
        public float CalmTime = 2.2f;
        public float LightTime = 3.0f;
        public float StrongTime = 2.2f;
        public float LightForce = 2.4f;
        public float StrongForce = 6.0f;
        // 可选提示文本（为空则用默认的风廊提示）
        public string HintLight;
        public string HintStrong;
        public string HintCalm;

        /// <summary>蓝色风纹（WindMotes）：只在起风时显示，平静时隐藏。</summary>
        public WindMotes Motes;

        int _phase;   // 0 平静 · 1 微风 · 2 强风
        float _t;

        public int Phase { get { return _phase; } }

        void Start()
        {
            ShowMotes(false, false);   // 风没起时不显示蓝色风纹
        }

        void ShowMotes(bool on, bool strong)
        {
            if (Motes == null) return;
            if (Motes.gameObject.activeSelf != on) Motes.gameObject.SetActive(on);
            if (on) Motes.Speed = strong ? 24f : 12f;
        }

        void Update()
        {
            GameDirector d = GameDirector.I;
            PlayerController pc = PlayerController.I;
            if (d == null || pc == null || d.Paused || d.InMenu || d.Cinematic) return;

            Vector3 local = transform.InverseTransformPoint(pc.transform.position + Vector3.up * 0.9f);
            bool inside = Mathf.Abs(local.x) <= Size.x * 0.5f
                          && Mathf.Abs(local.y) <= Size.y * 0.5f
                          && Mathf.Abs(local.z) <= Size.z * 0.5f;
            if (!inside)
            {
                // 离开走廊就重置到"平静"起点，蓝色风纹也隐藏
                _phase = 0;
                _t = 0f;
                ShowMotes(false, false);
                return;
            }

            _t += Time.deltaTime;
            int old = _phase;
            if (_phase == 0 && _t >= CalmTime) { _phase = 1; _t = 0f; }
            else if (_phase == 1 && _t >= LightTime) { _phase = 2; _t = 0f; }     // 微风 3 秒后立刻接强风（0 间隔）
            else if (_phase == 2 && _t >= StrongTime) { _phase = 0; _t = 0f; }

            if (_phase != old)
            {
                if (_phase == 1 && HUD.I != null)
                    HUD.I.Toast(string.IsNullOrEmpty(HintLight) ? "微风起了 —— 按住 Ctrl 蹲下，等它过去（约 3 秒）" : HintLight, 3.0f);
                else if (_phase == 2 && HUD.I != null)
                    HUD.I.Toast(string.IsNullOrEmpty(HintStrong) ? "强风来了 —— 蹲稳别动！" : HintStrong, 2.2f);
                else if (_phase == 0 && HUD.I != null)
                    HUD.I.Toast(string.IsNullOrEmpty(HintCalm) ? "风停了 —— 站起来快走！" : HintCalm, 2.0f);
                if (_phase >= 1 && AudioDirector.I != null) AudioDirector.I.Rumble(_phase == 2 ? 0.34f : 0.15f);
                // 有风才显示蓝色风纹：微风/强风显示，平静隐藏
                ShowMotes(_phase >= 1, _phase == 2);
            }

            // 蹲下完全不受风影响；站着会被慢慢推向边缘
            if (_phase >= 1 && !pc.Crouched)
            {
                float force = _phase == 2 ? StrongForce : LightForce;
                Vector3 dir = transform.TransformDirection(Direction);
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f) pc.Push(dir.normalized * force * Time.deltaTime);
            }
        }
    }

    /// <summary>石臼压板：只有掷出的石子落在附近（DecoyField 余响）才会触发，玩家站上去无效；触发一次后锁存。</summary>
    public class StonePlate : MonoBehaviour
    {
        public System.Action OnPressed;
        public bool Pressed { get; private set; }
        Renderer _ring;
        Light _lamp;

        public static StonePlate Create(Transform parent, Vector3 pos, float s)
        {
            Puz.Init();
            GameObject go = new GameObject("StonePlate");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Prim.Cyl(go.transform, new Vector3(0f, 0.10f * s, 0f), 0.66f * s, 0.20f * s, Pal.StoneGiantDark, "Bowl");
            Prim.Cyl(go.transform, new Vector3(0f, 0.21f * s, 0f), 0.46f * s, 0.08f * s, Pal.BronzeDark, "Dish");
            GameObject ring = Prim.Glow(go.transform, new Vector3(0f, 0.255f * s, 0f), new Vector2(1.5f * s, 1.5f * s),
                Quaternion.Euler(90f, 0f, 0f), Puz.PlateOff);
            StonePlate p = go.AddComponent<StonePlate>();
            p._ring = ring.GetComponent<Renderer>();
            GameObject lgo = new GameObject("PlateLight");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = new Vector3(0f, 0.45f * s, 0f);
            Light l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.5f, 0.86f, 1f);
            l.range = 4.5f * s;
            l.intensity = 0.35f;
            l.shadows = LightShadows.None;
            p._lamp = l;
            return p;
        }

        void Update()
        {
            if (Pressed) return;
            if (DecoyField.Factor(transform.position + Vector3.up * 0.35f) < 0.62f)
            {
                Pressed = true;
                if (_ring != null) _ring.sharedMaterial = Puz.PlateOn;
                if (_lamp != null) _lamp.intensity = 1.5f;
                if (AudioDirector.I != null) AudioDirector.I.Click();
                if (HUD.I != null) HUD.I.Toast("石子落进石臼 —— 青色闸门散开了", 3.2f);
                if (OnPressed != null) OnPressed();
            }
        }
    }

    /// <summary>青蓝色石闸：被石臼锁住，必须用石子砸中石臼才会打开（打开后永久保持）。</summary>
    public class StoneGate : MonoBehaviour
    {
        public RuneGate Gate;
        bool _open;
        float _hintT;

        public void Open()
        {
            if (_open) return;
            _open = true;
            if (Gate != null) Gate.SetOpen(true);
        }

        void Update()
        {
            if (_open || Gate == null) return;
            PlayerController pc = PlayerController.I;
            if (pc == null) return;
            Vector3 d = pc.transform.position - Gate.transform.position;
            bool near = Mathf.Abs(d.y) < 4f && new Vector2(d.x, d.z).magnitude < 9f;
            if (!near) { _hintT = 0.8f; return; }
            _hintT -= Time.deltaTime;
            if (_hintT <= 0f)
            {
                _hintT = 6.5f;
                if (HUD.I != null) HUD.I.Toast("青色的闸门被石臼锁着 —— 按 G 掷一颗石子砸进旁边的石臼", 4.2f);
            }
        }
    }

    /// <summary>
    /// 第三幕（天空巨人）全局警戒红光：一束红色光幕绕胸腔中轴环形扫射。
    /// 被照到且没蹲下 → 警戒值成倍上涨；蹲下完全不触发；光束快扫到玩家时警戒条闪烁提醒（不弹文字提示）；
    /// 穿过最后一关（第八关）的闸门之后红光自动消失，不再出现。
    /// </summary>
    public class SkySweepLight : MonoBehaviour
    {
        public static SkySweepLight I;

        public float AngularSpeed = 46f;       // 度/秒，绕中轴一圈约 7.8 秒
        public float LitHalfAngle = 12f;       // 被照到的半角（度）
        public float ApproachAngle = 46f;      // 光束接近时的预警角度范围（度）
        public float LitMultiplier = 2.4f;     // 被照到时警戒上涨倍率

        Vector3 _center;
        Vector3 _gatePos;
        Vector3 _gateDir;
        float _gateRadius = 5f;
        Transform _pivot;
        Light _lamp;
        float _angDeg = 205f;
        bool _done;

        public bool Active { get { return !_done && _pivot != null && _pivot.gameObject.activeSelf; } }

        /// <summary>在胸腔中部建起可旋转的红光光幕（由 ActBuilder 在第三幕调用）。</summary>
        public void Configure(Transform parent, float scale, Vector3 gatePos, Vector3 gateDir)
        {
            I = this;
            _gatePos = gatePos;
            _gateDir = gateDir;
            _gateRadius = 4.6f * scale;
            _center = transform.position;

            GameObject pv = new GameObject("SweepBeam");
            pv.transform.SetParent(transform, false);
            pv.transform.localPosition = Vector3.zero;
            pv.transform.localRotation = Quaternion.Euler(0f, _angDeg, 0f);
            _pivot = pv.transform;

            float radius = 9.2f * scale;                                        // 贴着环形石阶
            float height = (Colossus.CeilBottom - Colossus.FloorTop + 0.8f) * scale;
            float width = 4.2f * scale;
            Material mat = Pal.GlowMat(new Color(1f, 0.12f, 0.08f, 0.34f), 1.55f, true);
            Material core = Pal.GlowMat(new Color(1f, 0.22f, 0.12f, 0.55f), 2.0f, true);

            // 两片背靠背的红色光幕（正反两面都看得见），从地面一直贯通到顶部；中间再叠一道更亮的芯
            Prim.Glow(pv.transform, new Vector3(0f, 0f, radius), new Vector2(width, height), Quaternion.identity, mat);
            Prim.Glow(pv.transform, new Vector3(0f, 0f, radius), new Vector2(width, height), Quaternion.Euler(0f, 180f, 0f), mat);
            Prim.Glow(pv.transform, new Vector3(0f, 0f, radius), new Vector2(width * 0.28f, height), Quaternion.identity, core);
            Prim.Glow(pv.transform, new Vector3(0f, 0f, radius), new Vector2(width * 0.28f, height), Quaternion.Euler(0f, 180f, 0f), core);

            GameObject lg = new GameObject("SweepLamp");
            lg.transform.SetParent(pv.transform, false);
            lg.transform.localPosition = new Vector3(0f, 0f, radius * 0.82f);
            _lamp = lg.AddComponent<Light>();
            _lamp.type = LightType.Point;
            _lamp.color = new Color(1f, 0.14f, 0.09f);
            _lamp.range = 18f * scale;
            _lamp.intensity = 3.0f;
            _lamp.shadows = LightShadows.None;
        }

        void DisableForever()
        {
            _done = true;
            if (_pivot != null) _pivot.gameObject.SetActive(false);
        }

        float DeltaTo(Vector3 pos)
        {
            float pa = Mathf.Atan2(pos.x - _center.x, pos.z - _center.z) * Mathf.Rad2Deg;
            return Mathf.DeltaAngle(_angDeg, pa);
        }

        /// <summary>玩家正处在红光里（站立状态才会计入警戒）。</summary>
        public bool IsLit(Vector3 pos)
        {
            if (!Active) return false;
            return Mathf.Abs(DeltaTo(pos)) <= LitHalfAngle;
        }

        /// <summary>光束正在逼近玩家（旋转方向前方一段角度内）。</summary>
        public bool IsApproaching(Vector3 pos)
        {
            if (!Active) return false;
            float dl = DeltaTo(pos);
            return dl > LitHalfAngle && dl <= LitHalfAngle + ApproachAngle;
        }

        void Update()
        {
            if (_done) return;
            GameDirector d = GameDirector.I;
            if (d == null || d.InMenu) { if (_pivot != null && _pivot.gameObject.activeSelf) _pivot.gameObject.SetActive(false); return; }

            // 过了最后一关：必须同时满足「就在第八关闸门附近（三维距离，含高度）」且「已越过闸门平面」
            // 才算通过。螺旋石阶下层绕圈的位置在同一平面方位上会重合（如第二关石阶就在闸门正下方），
            // 所以必须把竖直高度算进距离里，否则下层一过就误判。
            if (d.PlayerTransform != null && _gateDir.sqrMagnitude > 0.01f)
            {
                Vector3 pp = d.PlayerTransform.position;
                Vector3 diff = pp - _gatePos;
                if (diff.sqrMagnitude < _gateRadius * _gateRadius
                    && diff.x * _gateDir.x + diff.z * _gateDir.z > 0.30f)
                {
                    DisableForever();
                    return;
                }
            }

            bool active = GameState.InsideBody && GameState.Act == 3;
            if (_pivot.gameObject.activeSelf != active) _pivot.gameObject.SetActive(active);
            if (!active) return;

            _angDeg = Mathf.Repeat(_angDeg + AngularSpeed * Time.deltaTime, 360f);
            _pivot.localRotation = Quaternion.Euler(0f, _angDeg, 0f);
        }
    }
}
