using System.Collections;
using UnityEngine;

namespace Silence
{
    /// <summary>第二幕·海之巨人专用机关材质与共用外观。</summary>
    public static class SeaLook
    {
        public static Material TideOn, TideOff, DialBg, Rope, FogOn, FogOff;

        public static void Init()
        {
            if (TideOn != null) return;
            Puz.Init();
            TideOn = Pal.Emissive(new Color(0.34f, 0.86f, 1f), 2.5f, 0.45f);
            TideOff = Pal.Lit(new Color(0.10f, 0.17f, 0.21f), 0.28f, 0.15f);
            DialBg = Pal.GlowMat(new Color(0.35f, 0.78f, 0.92f, 0.35f), 0.9f, true);
            Rope = Pal.Lit(new Color(0.52f, 0.43f, 0.30f), 0.12f, 0f);
            FogOn = Pal.Emissive(new Color(0.55f, 0.92f, 1f), 2.2f, 0.4f);
            FogOff = Pal.Lit(new Color(0.22f, 0.28f, 0.30f), 0.2f, 0.1f);
        }
    }

    // ---------------- 第 1 关：潮汐门 ----------------

    /// <summary>潮汐门：潮水每 6 拍退一次，只退两拍；退潮时闸门短暂打开，涨潮时关闭。</summary>
    public class TideGate : MonoBehaviour
    {
        public RuneGate Gate;
        public float HighTime = 3.4f;
        public float LowTime = 2.4f;
        Renderer[] _bands;
        float _t;
        bool _open;
        bool _init;

        public static TideGate Attach(RuneGate gate, float s, float high, float low)
        {
            SeaLook.Init();
            TideGate tg = gate.gameObject.AddComponent<TideGate>();
            tg.Gate = gate;
            tg.HighTime = high;
            tg.LowTime = low;
            int count = 8;
            tg._bands = new Renderer[count];
            int idx = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.15f * s;
                Prim.Box(gate.transform, new Vector3(x, 0.35f * s, 0f), new Vector3(0.44f * s, 0.7f * s, 0.44f * s), Pal.StoneGiantDark, "TidePost");
                for (int j = 0; j < 4; j++)
                {
                    GameObject band = Prim.Glow(gate.transform, new Vector3(x, (0.72f + j * 0.34f) * s, -0.22f * s),
                        new Vector2(0.32f * s, 0.18f * s), Quaternion.identity, SeaLook.TideOff);
                    band.name = "TideBand";
                    tg._bands[idx++] = band.GetComponent<Renderer>();
                }
            }
            return tg;
        }

        void Update()
        {
            if (Gate == null) return;
            _t += Time.deltaTime;
            float cyc = Mathf.Max(0.5f, HighTime + LowTime);
            float m = _t % cyc;
            bool low = m >= HighTime;
            if (!_init || low != _open)
            {
                _init = true;
                _open = low;
                Gate.SetOpen(low);
                if (_bands != null)
                {
                    Material mat = low ? SeaLook.TideOn : SeaLook.TideOff;
                    for (int i = 0; i < _bands.Length; i++)
                        if (_bands[i] != null) _bands[i].sharedMaterial = mat;
                }
                // 只在海之巨人第一关、人还没过门时提示；过完第一关后潮汐照旧，但不再刷提示
                bool showHint = false;
                PlayerController pc = PlayerController.I;
                if (pc != null && GameState.InsideBody && GameState.Stage == StageId.Act2_1)
                {
                    Vector3 lp = Gate.transform.InverseTransformPoint(pc.transform.position);
                    showHint = lp.z < 0.5f && lp.sqrMagnitude < 16f * 16f;
                }
                if (showHint && HUD.I != null)
                {
                    if (low) HUD.I.Toast("退潮了 —— 快穿过去！", 2.2f);
                    else if (_t > 0.5f) HUD.I.Toast("涨潮了 —— 等下一次退潮", 2.2f);
                }
            }
        }
    }

    // ---------------- 第 2 关：罗盘门 ----------------

    /// <summary>罗盘门：三枚罗盘指针各指一个方向；左扳手转前两枚，右扳手转后两枚，每次 90°；三针指向一致才开门。</summary>
    public class CompassGate : MonoBehaviour
    {
        public RuneGate Gate;
        readonly int[] _state = new int[] { 2, 1, 3 };
        Transform[] _arrows;
        bool _open;

        public static CompassGate Attach(RuneGate gate, float s)
        {
            SeaLook.Init();
            CompassGate cg = gate.gameObject.AddComponent<CompassGate>();
            cg.Gate = gate;
            cg._arrows = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 1.15f * s;
                GameObject dial = new GameObject("CompassDial" + i);
                dial.transform.SetParent(gate.transform, false);
                dial.transform.localPosition = new Vector3(x, 3.68f * s, -0.1f * s);
                GameObject disc = Prim.Cyl(dial.transform, Vector3.zero, 0.44f * s, 0.12f * s, Pal.StoneLight, "Dial");
                disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Prim.Glow(dial.transform, new Vector3(0f, 0f, -0.09f * s), new Vector2(0.68f * s, 0.68f * s), Quaternion.identity, SeaLook.DialBg);
                GameObject arrow = new GameObject("Arrow");
                arrow.transform.SetParent(dial.transform, false);
                arrow.transform.localPosition = new Vector3(0f, 0f, -0.13f * s);
                Prim.Box(arrow.transform, new Vector3(0f, 0.10f * s, 0f), new Vector3(0.07f * s, 0.30f * s, 0.035f * s), SeaLook.TideOn, "Needle");
                Prim.Box(arrow.transform, new Vector3(0f, 0.235f * s, 0f), new Vector3(0.20f * s, 0.085f * s, 0.035f * s), SeaLook.TideOn, "NeedleTip");
                cg._arrows[i] = arrow.transform;
            }
            cg.Refresh();
            return cg;
        }

        void Refresh()
        {
            for (int i = 0; i < 3; i++)
                if (_arrows[i] != null) _arrows[i].localRotation = Quaternion.Euler(0f, 0f, -_state[i] * 90f);
        }

        public void TurnA()
        {
            if (_open || Gate == null || Gate.IsOpen) return;
            _state[0] = (_state[0] + 1) % 4;
            _state[1] = (_state[1] + 1) % 4;
            Refresh();
            Check();
        }

        public void TurnB()
        {
            if (_open || Gate == null || Gate.IsOpen) return;
            _state[1] = (_state[1] + 1) % 4;
            _state[2] = (_state[2] + 1) % 4;
            Refresh();
            Check();
        }

        void Check()
        {
            if (_state[0] == _state[1] && _state[1] == _state[2])
            {
                _open = true;
                Gate.SetOpen(true);
                if (HUD.I != null) HUD.I.Toast("三枚罗盘的针指向了同一处 —— 闸门打开", 3.4f);
            }
        }
    }

    // ---------------- 第 3 关：潮音浮标（开关唤醒 · 记忆序列） ----------------

    public class SimonBuoy : Interactable
    {
        public SimonGate Gate;
        public int Index;
        public override string Prompt { get { return "触碰第 " + (Index + 1) + " 只潮音浮标"; } }
        public override Vector3 Focus { get { return transform.position + Vector3.up * 1.1f; } }
        public override void Use()
        {
            if (Gate != null) Gate.Press(Index);
        }
    }

    /// <summary>
    /// 潮音浮标：起初四只浮标全暗；扳动旁边的开关（Lever）后，浮标按随机次序依次亮起又熄灭；
    /// 玩家照着亮灯次序逐个触碰浮标。碰错了 → 开关自动弹回原位、亮灯次序重新洗牌，
    /// 必须再拉一次开关才能重看新次序。全部按对后闸门打开。
    /// </summary>
    public class SimonGate : MonoBehaviour
    {
        public RuneGate Gate;
        public Lever Switch;
        public Renderer[] Orbs;
        public Light[] Lights;
        readonly int[] _seq = new int[] { 2, 0, 3, 1 };
        int _step;
        bool _open;
        bool _playing;
        bool _armed;    // 开关已扳下：处于亮灯展示 / 等待重按阶段
        Coroutine _replay;

        public static SimonGate Attach(RuneGate gate, Vector3[] slots, float s)
        {
            SeaLook.Init();
            SimonGate sg = gate.gameObject.AddComponent<SimonGate>();
            sg.Gate = gate;
            int n = slots.Length;
            sg.Orbs = new Renderer[n];
            sg.Lights = new Light[n];
            for (int i = 0; i < n; i++)
            {
                GameObject root = new GameObject("Buoy" + (i + 1));
                root.transform.SetParent(gate.transform.parent, false);
                root.transform.position = slots[i];
                Prim.Cyl(root.transform, new Vector3(0f, 0.35f * s, 0f), 0.26f * s, 0.7f * s, Pal.StoneGiantDark, "BuoyPost");
                GameObject orb = Prim.Sph(root.transform, new Vector3(0f, 1.05f * s, 0f), 0.23f * s, SeaLook.TideOff, "BuoyOrb");
                Prim.NoCollider(orb);
                sg.Orbs[i] = orb.GetComponent<Renderer>();
                GameObject lgo = new GameObject("BuoyLight");
                lgo.transform.SetParent(root.transform, false);
                lgo.transform.localPosition = new Vector3(0f, 1.25f * s, 0f);
                Light l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.45f, 0.88f, 1f);
                l.range = 5f * s;
                l.intensity = 2.0f;
                l.enabled = false;
                sg.Lights[i] = l;
                SimonBuoy pad = root.AddComponent<SimonBuoy>();
                pad.Gate = sg;
                pad.Index = i;
            }
            return sg;
        }

        void Start()
        {
            // 初始：浮标全暗，等待玩家去扳旁边的开关
            _armed = false;
            _playing = false;
            _step = 0;
            for (int i = 0; i < _seq.Length; i++) SetLit(i, false);
        }

        /// <summary>开关被扳动：扳下 → 洗牌并亮起新的次序；扳回 → 终止本次序列、浮标熄灭。</summary>
        public void OnLever(Lever lv)
        {
            if (_open) return;
            _armed = lv != null && lv.IsDown;
            if (!_armed)
            {
                if (_replay != null) StopCoroutine(_replay);
                _playing = false;
                _step = 0;
                for (int i = 0; i < _seq.Length; i++) SetLit(i, false);
                return;
            }
            ShuffleSequence();
            PlaySequence(0.55f);
        }

        void ShuffleSequence()
        {
            int[] old = (int[])_seq.Clone();
            for (int attempt = 0; attempt < 12; attempt++)
            {
                for (int i = 0; i < _seq.Length; i++) _seq[i] = i;
                for (int i = _seq.Length - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = _seq[i];
                    _seq[i] = _seq[j];
                    _seq[j] = tmp;
                }
                bool same = true;
                for (int i = 0; i < _seq.Length; i++)
                    if (_seq[i] != old[i]) { same = false; break; }
                if (!same) break;
            }
        }

        void PlaySequence(float delay)
        {
            if (_replay != null) StopCoroutine(_replay);
            _replay = StartCoroutine(SeqRoutine(delay));
        }

        void SetLit(int i, bool on)
        {
            if (Orbs == null || i < 0 || i >= Orbs.Length) return;
            if (Orbs[i] != null) Orbs[i].sharedMaterial = on ? SeaLook.TideOn : SeaLook.TideOff;
            if (Lights != null && i < Lights.Length && Lights[i] != null) Lights[i].enabled = on;
        }

        IEnumerator SeqRoutine(float delay)
        {
            _playing = true;
            _step = 0;
            for (int i = 0; i < _seq.Length; i++) SetLit(i, false);
            yield return new WaitForSeconds(delay);
            for (int i = 0; i < _seq.Length; i++)
            {
                int idx = _seq[i];
                SetLit(idx, true);
                if (AudioDirector.I != null) AudioDirector.I.Click();
                yield return new WaitForSeconds(0.48f);
                SetLit(idx, false);
                yield return new WaitForSeconds(0.30f);
            }
            _playing = false;
        }

        public void Press(int index)
        {
            if (_open || _playing || !_armed) return;
            if (index == _seq[_step])
            {
                _step++;
                SetLit(index, true);
                if (AudioDirector.I != null) AudioDirector.I.Click();
                StartCoroutine(BlipOff(index));
                if (_step >= _seq.Length)
                {
                    _open = true;
                    if (Gate != null) Gate.SetOpen(true);
                    if (HUD.I != null) HUD.I.Toast("四只浮标都按对了 —— 闸门打开", 3.4f);
                }
            }
            else
            {
                // 点错：开关自己弹回原位、重新洗牌，必须再拉一次开关重看新次序
                if (AudioDirector.I != null) AudioDirector.I.Rumble(0.25f);
                if (_replay != null) StopCoroutine(_replay);
                _playing = false;
                _armed = false;
                _step = 0;
                for (int i = 0; i < _seq.Length; i++) SetLit(i, false);
                if (Switch != null) Switch.ResetUp();
                ShuffleSequence();
                if (HUD.I != null) HUD.I.Toast("碰错了 —— 开关回到原位，次序也变了", 2.8f);
            }
        }

        IEnumerator BlipOff(int i)
        {
            yield return new WaitForSeconds(0.35f);
            if (!_open) SetLit(i, false);
        }
    }

    // ---------------- 第 4 关：雾息门（憋气冲门） ----------------

    /// <summary>
    /// 雾息门：屏息值（憋气条）涨到 OpenThreshold（65%）以上，雾门被气息顶开；
    /// 气息回落到 KeepThreshold（50%）以下时雾门立刻重新合上，趁气息还足时穿过闸门。
    /// </summary>
    public class BreathGate : MonoBehaviour
    {
        public RuneGate Gate;
        public float OpenThreshold = 65f;
        public float KeepThreshold = 50f;
        public float PassedZ = 0.65f;
        bool _latched;
        bool _wasOpen;
        bool _firstOpen;
        Renderer[] _bands;

        public static BreathGate Attach(RuneGate gate, float s)
        {
            SeaLook.Init();
            BreathGate bg = gate.gameObject.AddComponent<BreathGate>();
            bg.Gate = gate;
            bg._bands = new Renderer[5];
            for (int i = 0; i < 5; i++)
            {
                GameObject band = Prim.Glow(gate.transform, new Vector3(0f, (0.75f + i * 0.52f) * s, -0.22f * s),
                    new Vector2(0.5f * s, 0.28f * s), Quaternion.identity, SeaLook.FogOff);
                band.name = "BreathBand";
                bg._bands[i] = band.GetComponent<Renderer>();
            }
            return bg;
        }

        void Update()
        {
            if (Gate == null || _latched) return;
            PlayerController pc = PlayerController.I;
            if (pc == null) return;
            float suf = GameState.Suffocation;
            if (!_wasOpen)
            {
                if (suf >= OpenThreshold)
                {
                    _wasOpen = true;
                    Gate.SetOpen(true);
                    if (!_firstOpen)
                    {
                        _firstOpen = true;
                        if (HUD.I != null) HUD.I.Toast("雾门被你的气息顶开了 —— 趁气息还足，快穿过去！", 3.2f);
                    }
                }
            }
            else if (suf < KeepThreshold)
            {
                _wasOpen = false;
                Gate.SetOpen(false);
                if (HUD.I != null) HUD.I.Toast("气息落到一半 —— 雾门又合上了，再憋回去！", 2.2f);
            }
            if (_bands != null)
            {
                for (int i = 0; i < _bands.Length; i++)
                    if (_bands[i] != null) _bands[i].sharedMaterial = (_wasOpen || suf >= OpenThreshold) ? SeaLook.FogOn : SeaLook.FogOff;
            }
            Vector3 lp = Gate.transform.InverseTransformPoint(pc.transform.position);
            if (_wasOpen && lp.z > PassedZ)
            {
                _latched = true;
                Gate.SetOpen(true);
                if (HUD.I != null) HUD.I.Toast("你屏着的那口气撑过了雾门", 2.8f);
            }
        }
    }

    // ---------------- 第 5 关：断缆门 ----------------

    public class RopeAnchor : Interactable
    {
        public RopeCutGate Gate;
        public Transform RopeVisual;
        public Renderer Glow;
        bool _cut;

        public override string Prompt { get { return "割断缆绳"; } }
        public override bool Available { get { return !_cut; } }
        public override Vector3 Focus { get { return transform.position + Vector3.up * 0.85f; } }

        public override void Use()
        {
            if (_cut) return;
            _cut = true;
            if (RopeVisual != null) RopeVisual.gameObject.SetActive(false);
            if (Glow != null) Glow.enabled = false;
            if (AudioDirector.I != null) AudioDirector.I.Click();
            if (Gate != null) Gate.CutOne();
        }
    }

    /// <summary>断缆门：三根缆绳把闸门拴住，找齐并割断三根后闸门打开。</summary>
    public class RopeCutGate : MonoBehaviour
    {
        public RuneGate Gate;
        public int Remaining = 3;

        public void CutOne()
        {
            Remaining = Mathf.Max(0, Remaining - 1);
            if (HUD.I != null)
            {
                if (Remaining > 0) HUD.I.Toast("缆绳还剩 " + Remaining + " 根", 2.4f);
                else HUD.I.Toast("三根缆绳都断了 —— 闸门随潮漂开", 3.4f);
            }
            if (Remaining == 0 && Gate != null) Gate.SetOpen(true);
        }
    }

    // ---------------- 第 6 关：潮位水闸 ----------------

    /// <summary>
    /// 潮位水闸：三只水位钟（0~2 格），三只水闸各给相邻两只水位钟 +1（模 3）。
    /// 左闸：一、二；中闸：二、三；右闸：三、一。三只水位钟全满（2）时开门。
    /// 初始（0,1,0）：左闸扳两下、中闸扳两下即可（右闸是干扰项）。
    /// </summary>
    public class SluiceGate : MonoBehaviour
    {
        public RuneGate Gate;
        readonly int[] _state = new int[] { 0, 1, 0 };
        readonly int[] _target = new int[] { 2, 2, 2 };
        Renderer[][] _pips;
        bool _open;

        public static SluiceGate Attach(RuneGate gate, float s)
        {
            SeaLook.Init();
            SluiceGate sg = gate.gameObject.AddComponent<SluiceGate>();
            sg.Gate = gate;
            sg._pips = new Renderer[3][];
            for (int g = 0; g < 3; g++)
            {
                sg._pips[g] = new Renderer[3];
                float x = (g - 1) * 0.95f * s;
                for (int p = 0; p < 3; p++)
                {
                    GameObject pip = Prim.Sph(gate.transform, new Vector3(x, (3.48f + p * 0.30f) * s, -0.34f * s),
                        0.105f * s, SeaLook.TideOff, "GaugePip");
                    Prim.NoCollider(pip);
                    sg._pips[g][p] = pip.GetComponent<Renderer>();
                }
            }
            sg.Refresh();
            return sg;
        }

        void Refresh()
        {
            if (_pips == null) return;
            for (int g = 0; g < 3; g++)
                for (int p = 0; p < 3; p++)
                    if (_pips[g][p] != null)
                        _pips[g][p].sharedMaterial = p < _state[g] ? SeaLook.TideOn : SeaLook.TideOff;
        }

        public void Turn(int lever)
        {
            if (_open || Gate == null || Gate.IsOpen) return;
            int a = ((lever % 3) + 3) % 3;
            int b = (a + 1) % 3;
            _state[a] = (_state[a] + 1) % 3;
            _state[b] = (_state[b] + 1) % 3;
            Refresh();
            bool ok = true;
            for (int i = 0; i < 3; i++) if (_state[i] != _target[i]) { ok = false; break; }
            if (ok)
            {
                _open = true;
                Gate.SetOpen(true);
                if (HUD.I != null) HUD.I.Toast("三只水位钟都涨满了 —— 水闸开启", 3.4f);
            }
        }
    }
}
