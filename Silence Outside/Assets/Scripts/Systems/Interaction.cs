using System.Collections.Generic;
using UnityEngine;

namespace Silence
{
    /// <summary>可交互物基类。</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        public abstract string Prompt { get; }
        public virtual bool Available { get { return true; } }
        public abstract void Use();
        public virtual Vector3 Focus { get { return transform.position; } }
    }

    /// <summary>玩家侧交互：就近取物、按 E 使用。</summary>
    public class Interactor : MonoBehaviour
    {
        public float Range = 3.2f;
        Interactable _current;
        float _promptCooldown;

        void Update()
        {
            if (GameDirector.I == null || !GameDirector.I.AcceptsGameplayInput)
            {
                _current = null;
                if (HUD.I != null) HUD.I.Prompt(null);
                return;
            }

            Vector3 p = transform.position + Vector3.up * 1.1f;
            Vector3 fwd = PlayerCamera.I != null
                ? Quaternion.Euler(0f, PlayerCamera.I.Yaw, 0f) * Vector3.forward
                : transform.forward;

            _current = null;
            float best = float.MaxValue;
            for (int i = 0; i < Interactable.All.Count; i++)
            {
                Interactable it = Interactable.All[i];
                if (it == null || !it.isActiveAndEnabled || !it.Available) continue;
                Vector3 d = it.Focus - p;
                float dist = d.magnitude;
                if (dist > Range) continue;
                float dot = Vector3.Dot(fwd, d.normalized);
                if (dist > 1.3f && dot < 0.25f) continue;
                if (dist < best)
                {
                    best = dist;
                    _current = it;
                }
            }

            if (HUD.I != null)
            {
                if (_current != null)
                {
                    HUD.I.Prompt("[E]  " + _current.Prompt);
                    _promptCooldown = 0.15f;
                }
                else if (_promptCooldown > 0f)
                {
                    _promptCooldown -= Time.deltaTime;
                    if (_promptCooldown <= 0f) HUD.I.Prompt(null);
                }
                else
                {
                    ClimbVolume cv = ClimbVolume.Find(transform.position + Vector3.up * 0.9f);
                    if (cv != null) HUD.I.Prompt("按住 [空格] 攀爬石壁");
                }
            }

            if (_current != null && Input.GetKeyDown(KeyCode.E))
            {
                if (AudioDirector.I != null) AudioDirector.I.Click();
                _current.Use();
            }
        }
    }

    /// <summary>符文石板的潜行屏障：用对应的潜行动作才能解开（都很简单，靠近时提示会写明做法）。</summary>
    public enum TabletLock
    {
        None,
        Breath,   // 按住 Q 屏息
        Bell,     // 按 F 摇响静默铃
        Crouch,   // 蹲下靠近
        Stone,    // 按 G 抛石子引开
        Still     // 站定不动
    }

    /// <summary>字母符文石板：被符文屏障包裹时，需要先完成对应的潜行动作才能拾取。</summary>
    public class LetterTablet : Interactable
    {
        public char Letter;
        public string TabletKey = "";
        public TabletLock Lock = TabletLock.None;
        bool _taken;
        bool _locked;
        float _calm;
        Transform _floatRoot;
        Transform _glyph;
        Transform _ward;
        Light _wardLight;
        float _seed;
        Light _light;

        public override string Prompt
        {
            get
            {
                if (_locked) return LockPrompt();
                return "拾取「" + Letter + "」符文石板";
            }
        }

        public override bool Available { get { return !_taken; } }

        public override Vector3 Focus
        {
            get { return transform.position + Vector3.up * 1.05f; }
        }

        string LockPrompt()
        {
            switch (Lock)
            {
                case TabletLock.Breath: return "符文屏障 · 靠近后 按住 Q 屏息，让它安静下来";
                case TabletLock.Bell: return "符文屏障 · 走近后 按 F 摇响静默铃，把它驱散";
                case TabletLock.Crouch: return "符文屏障 · 按住 Ctrl 蹲下，慢慢靠近它";
                case TabletLock.Stone: return "符文屏障 · 朝它 按 G 抛一块石子，把它引开";
                default: return "符文屏障 · 站在它旁边别动，等它睡去";
            }
        }

        public static LetterTablet Spawn(Transform parent, Vector3 localPos, float yaw, char c, TabletLock lockType = TabletLock.None)
        {
            GameObject root = new GameObject("Tablet_" + c);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // 底座
            Prim.Box(root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.78f, 0.24f, 0.62f), Pal.StoneGiantDark, "Base");
            Prim.Box(root.transform, new Vector3(0f, 0.26f, 0f), new Vector3(0.62f, 0.06f, 0.48f), Pal.StoneGiant, "BaseTop");

            GameObject fl = new GameObject("Float");
            fl.transform.SetParent(root.transform, false);
            fl.transform.localPosition = new Vector3(0f, 0.95f, 0f);

            GameObject slab = Prim.Box(fl.transform, Vector3.zero, new Vector3(0.46f, 0.66f, 0.10f), Pal.GlyphStone, "Slab");
            Prim.BoxRot(slab.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.50f, 0.06f, 0.12f), Quaternion.Euler(0f, 0f, 6f), Pal.GlyphStone, "Chip");

            // 字形（双面）
            GameObject g1 = Glyphs.Make(fl.transform, c, new Vector3(0f, 0f, 0.056f), 0.40f, Pal.GlyphLit, 0.02f, 0.028f);
            GameObject g2 = Glyphs.Make(fl.transform, c, new Vector3(0f, 0f, -0.056f), 0.40f, Pal.GlyphLit, 0.02f, 0.028f);
            g2.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            Prim.Glow(fl.transform, new Vector3(0f, 0f, 0.09f), new Vector2(1.10f, 1.10f), Quaternion.identity, Pal.GlowCyan);
            Prim.Glow(fl.transform, new Vector3(0f, 0f, -0.09f), new Vector2(1.10f, 1.10f), Quaternion.Euler(0f, 180f, 0f), Pal.GlowCyan);

            Light l = fl.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.55f, 0.86f, 1f);
            l.range = 6.5f;
            l.intensity = 1.5f;
            l.shadows = LightShadows.None;

            LetterTablet t = root.AddComponent<LetterTablet>();
            t.Letter = c;
            t.Lock = lockType;
            t._locked = lockType != TabletLock.None;
            t._floatRoot = fl.transform;
            t._glyph = g1.transform;
            t._light = l;
            t._seed = Random.Range(0f, 10f);
            root.layer = 0;
            Prim.NoShadows(g1);
            Prim.NoShadows(g2);

            if (t._locked)
            {
                // 符文屏障：两圈交叉的光环 + 点光，解开后散去
                GameObject ward = new GameObject("Ward");
                ward.transform.SetParent(root.transform, false);
                ward.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                Prim.Glow(ward.transform, Vector3.zero, new Vector2(1.7f, 1.7f), Quaternion.identity, Pal.RuneField);
                Prim.Glow(ward.transform, Vector3.zero, new Vector2(1.7f, 1.7f), Quaternion.Euler(0f, 90f, 0f), Pal.RuneField);
                Prim.Glow(ward.transform, Vector3.zero, new Vector2(1.7f, 1.7f), Quaternion.Euler(45f, 0f, 0f), Pal.RuneField);
                Light wl = ward.AddComponent<Light>();
                wl.type = LightType.Point;
                wl.color = new Color(0.56f, 0.86f, 1f);
                wl.range = 4.5f;
                wl.intensity = 1.3f;
                wl.shadows = LightShadows.None;
                t._ward = ward.transform;
                t._wardLight = wl;
            }
            return t;
        }

        void Update()
        {
            if (_taken || _floatRoot == null) return;
            float t = Time.time + _seed;
            _floatRoot.localPosition = new Vector3(0f, 0.95f + Mathf.Sin(t * 1.1f) * 0.055f, 0f);
            _floatRoot.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.42f) * 9f, Mathf.Sin(t * 0.7f) * 1.6f);
            if (_light != null)
                _light.intensity = 1.15f + Mathf.PerlinNoise(t * 0.8f, 0.2f) * 0.8f;

            if (_locked) TickLock();
        }

        static float FlatDist(Vector3 a, Vector3 b)
        {
            return Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
        }

        void TickLock()
        {
            if (_ward != null)
            {
                _ward.localRotation = Quaternion.Euler(0f, Time.time * 40f, 0f);
                if (_wardLight != null) _wardLight.intensity = 1.0f + Mathf.Sin(Time.time * 3f + _seed) * 0.35f;
            }

            GameDirector d = GameDirector.I;
            PlayerController pc = PlayerController.I;
            if (d == null || pc == null || d.Cinematic || d.Paused || d.InMenu) return;
            if (!GameState.InsideBody) return;

            Vector3 pp = pc.transform.position;
            float dist = FlatDist(pp, transform.position);
            float dy = Mathf.Abs(pp.y - transform.position.y);
            bool sameLevel = dy < 2.2f;
            bool act = false;

            switch (Lock)
            {
                case TabletLock.Breath:
                    act = sameLevel && dist < 3.4f && pc.HoldingBreath;
                    break;
                case TabletLock.Bell:
                    act = sameLevel && dist < 8.5f && Toolbelt.I != null && Toolbelt.I.BellActive;
                    break;
                case TabletLock.Crouch:
                    act = sameLevel && dist < 3.4f && pc.Crouched;
                    break;
                case TabletLock.Stone:
                    act = sameLevel && dist < 10f && DecoyField.Factor(transform.position + Vector3.up * 0.9f) < 0.999f;
                    break;
                case TabletLock.Still:
                    act = sameLevel && dist < 3.2f && pc.IsGrounded && (pc.Mode == MoveMode.Idle || pc.Mode == MoveMode.CrouchIdle);
                    break;
            }

            if (act) _calm += Time.deltaTime;
            else _calm = Mathf.Max(0f, _calm - Time.deltaTime * 0.6f);

            float need = Lock == TabletLock.Stone ? 0.35f : (Lock == TabletLock.Bell ? 0.4f : 1.1f);
            if (_calm >= need) Unlock();
        }

        void Unlock()
        {
            if (!_locked) return;
            _locked = false;
            _calm = 0f;
            if (_ward != null) _ward.gameObject.SetActive(false);
            if (_wardLight != null) _wardLight.enabled = false;
            if (AudioDirector.I != null) AudioDirector.I.Chime();
            if (HUD.I != null) HUD.I.Toast("符文屏障散去 · 可以拾取「" + Letter + "」了", 3.2f);
        }

        public override void Use()
        {
            if (_taken) return;
            if (_locked)
            {
                if (HUD.I != null) HUD.I.Toast(LockPrompt(), 3.0f);
                return;
            }
            // 这块石板已经被拾取过（例如旧世界残留/重建），直接消失，绝不重复计字母
            if (!string.IsNullOrEmpty(TabletKey) && GameState.HasTablet(TabletKey))
            {
                _taken = true;
                if (HUD.I != null) HUD.I.Prompt(null);
                Destroy(gameObject);
                return;
            }
            _taken = true;
            if (AudioDirector.I != null) AudioDirector.I.Pickup();
            if (HUD.I != null)
            {
                HUD.I.LetterStamp(Letter);
                HUD.I.Prompt(null);
            }
            if (GameDirector.I != null) GameDirector.I.OnLetterCollected(Letter, TabletKey);
            StartCoroutine(Vanish());
        }

        System.Collections.IEnumerator Vanish()
        {
            float t = 0f;
            Vector3 s0 = transform.localScale;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                float k = t / 0.7f;
                transform.localScale = s0 * (1f + k * 0.25f);
                if (_light != null) _light.intensity = Mathf.Lerp(3.5f, 0f, k);
                yield return null;
            }
            if (HUD.I != null) HUD.I.RefreshLetters(GameState.Letters, GameState.TargetWord);
            Destroy(gameObject);
        }
    }

    /// <summary>基于局部包围盒的可靠触发区（不依赖物理回调）。</summary>
    public class ZoneTrigger : MonoBehaviour
    {
        public Vector3 Size = new Vector3(4f, 4f, 4f);
        public string Key = "";
        public System.Action OnEnter;
        public System.Action OnExit;
        public bool Once = true;

        bool _inside;
        bool _fired;

        public bool Fired { get { return _fired; } }

        public static ZoneTrigger Create(Transform parent, Vector3 localPos, Vector3 size, string key)
        {
            GameObject go = new GameObject("Zone_" + key);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            ZoneTrigger z = go.AddComponent<ZoneTrigger>();
            z.Size = size;
            z.Key = key;
            return z;
        }

        void Update()
        {
            if (GameDirector.I == null) return;
            Transform p = GameDirector.I.PlayerTransform;
            if (p == null) return;

            Vector3 local = transform.InverseTransformPoint(p.position + Vector3.up * 0.9f);
            bool inside = Mathf.Abs(local.x) <= Size.x * 0.5f
                          && Mathf.Abs(local.y) <= Size.y * 0.5f
                          && Mathf.Abs(local.z) <= Size.z * 0.5f;

            if (inside && !_inside)
            {
                _inside = true;
                if (!_fired || !Once)
                {
                    _fired = true;
                    if (OnEnter != null) OnEnter();
                }
            }
            else if (!inside && _inside)
            {
                _inside = false;
                if (OnExit != null) OnExit();
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.25f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, Size);
        }
    }
}
