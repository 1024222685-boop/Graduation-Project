using System.Collections.Generic;
using UnityEngine;

namespace Silence
{
    /// <summary>关卡进度：让节碑与 HUD 同步。总关卡数 = 该幕单词的字母数（第一幕 5，第二幕 8）。</summary>
    public static class TrialStage
    {
        public static int Act = 1;
        public static int Index;
        public static int Total = 5;

        static readonly List<StageBeacon> Beacons = new List<StageBeacon>();

        public static int TotalFor(int act) { return act == 3 ? 8 : (act == 2 ? 6 : 5); }

        public static void ResetFor(int act)
        {
            Act = act;
            Index = 0;
            Total = TotalFor(act);
            Beacons.Clear();
            if (HUD.I != null) HUD.I.SetStage(0, Total);
        }

        public static void Register(StageBeacon b)
        {
            if (b != null && !Beacons.Contains(b)) Beacons.Add(b);
        }

        public static void Set(int index)
        {
            Index = index;
            for (int i = 0; i < Beacons.Count; i++)
            {
                StageBeacon b = Beacons[i];
                if (b == null) continue;
                b.SetLit(b.Index <= index && b.Act == Act);
            }
            if (HUD.I != null) HUD.I.SetStage(index, Total);
        }
    }

    /// <summary>节碑：每进入一节，碑上的符文条自下而上亮起。</summary>
    public class StageBeacon : MonoBehaviour
    {
        public int Act = 1;
        public int Index = 1;

        Renderer[] _glow;
        Light _light;
        bool _lit;

        public static StageBeacon Build(Transform parent, Vector3 pos, int act, int index, float scale)
        {
            GameObject root = new GameObject("Beacon_" + act + "_" + index);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localScale = Vector3.one * scale;

            Prim.Box(root.transform, new Vector3(0f, 0.18f, 0f), new Vector3(1.7f, 0.36f, 1.7f), Pal.StoneGiantDark, "Foot");
            Prim.Box(root.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.92f, 2.15f, 0.92f), Pal.StoneGiant, "Shaft");
            Prim.Box(root.transform, new Vector3(0f, 2.45f, 0f), new Vector3(1.3f, 0.26f, 1.3f), Pal.StoneGiantDark, "Cap");
            Prim.Box(root.transform, new Vector3(0f, 2.62f, 0f), new Vector3(0.62f, 0.18f, 0.62f), Pal.StoneLight, "Crown");

            List<Renderer> rs = new List<Renderer>();
            for (int f = 0; f < 4; f++)
            {
                float a = f * 90f;
                Quaternion rot = Quaternion.Euler(0f, a, 0f);
                for (int i = 0; i < index; i++)
                {
                    GameObject g = Prim.Glow(root.transform,
                        rot * new Vector3(0f, 0.72f + i * 0.42f, 0.48f),
                        new Vector2(0.66f, 0.22f), rot, Pal.RuneField);
                    rs.Add(g.GetComponent<Renderer>());
                }
            }
            GameObject halo = Prim.Glow(root.transform, new Vector3(0f, 2.76f, 0f), new Vector2(1.4f, 0.4f),
                Quaternion.Euler(90f, 0f, 0f), Pal.GlowCyan);
            rs.Add(halo.GetComponent<Renderer>());

            GameObject lightGO = new GameObject("BeaconLight");
            lightGO.transform.SetParent(root.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Light l = lightGO.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.52f, 0.88f, 1f);
            l.range = 15f;
            l.intensity = 0f;
            l.shadows = LightShadows.None;

            StageBeacon b = root.AddComponent<StageBeacon>();
            b.Act = act;
            b.Index = index;
            b._glow = rs.ToArray();
            b._light = l;
            b.SetLit(false);
            TrialStage.Register(b);
            return b;
        }

        public void SetLit(bool on)
        {
            _lit = on;
            if (_glow != null)
            {
                for (int i = 0; i < _glow.Length; i++)
                    if (_glow[i] != null) _glow[i].enabled = on;
            }
            if (_light != null) _light.intensity = on ? 2.1f : 0f;
        }

        void Update()
        {
            if (!_lit || _light == null) return;
            _light.intensity = 1.75f + Mathf.Sin(Time.time * 1.8f + Index * 1.3f) * 0.35f;
        }
    }

    /// <summary>强风体积：把玩家往一个方向推，靠蹲低与走位抵抗。</summary>
    public class WindZone : MonoBehaviour
    {
        public Vector3 Size = new Vector3(8f, 4f, 8f);
        public Vector3 Direction = Vector3.right;
        public float Force = 8f;
        public string Label = "强风";

        float _soundCd;

        public static WindZone Create(Transform parent, Vector3 center, Vector3 size, Vector3 dir, float force, string label)
        {
            GameObject go = new GameObject("WindZone_" + label);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            WindZone w = go.AddComponent<WindZone>();
            w.Size = size;
            w.Direction = dir.normalized;
            w.Force = force;
            w.Label = label;
            return w;
        }

        void Update()
        {
            if (GameDirector.I == null || GameDirector.I.PlayerTransform == null) return;
            if (!GameDirector.I.AcceptsGameplayInput) return;

            Vector3 local = transform.InverseTransformPoint(GameDirector.I.PlayerTransform.position + Vector3.up * 0.9f);
            bool inside = Mathf.Abs(local.x) <= Size.x * 0.5f
                          && Mathf.Abs(local.y) <= Size.y * 0.5f
                          && Mathf.Abs(local.z) <= Size.z * 0.5f;
            if (!inside) return;

            PlayerController p = PlayerController.I;
            if (p == null) return;
            Vector3 dir = transform.TransformDirection(Direction);
            float k = p.Crouched ? 0.5f : 1f;   // 蹲低身体能挡掉一半风力
            if (p.IsClimbing) k *= 0.45f;
            p.Push(dir * Force * k * Time.deltaTime);

            if (p.Cam != null) p.Cam.Shake(0.012f, 0.06f);

            _soundCd -= Time.deltaTime;
            if (_soundCd <= 0f)
            {
                _soundCd = Random.Range(3.2f, 6.5f);
                if (AudioDirector.I != null) AudioDirector.I.Rumble(0.16f);
            }
        }
    }

    /// <summary>停滞的空气：只要不屏息，感知就持续上涨。OnlyWhenMoving 用于碎石地。</summary>
    public class BreathField : MonoBehaviour
    {
        public Vector3 Size = new Vector3(8f, 4f, 8f);
        public float Rate = 24f;
        public string Label = "停滞的空气";
        public bool OnlyWhenMoving;

        float _hintCd;
        Light _light;

        public static BreathField Create(Transform parent, Vector3 center, Vector3 size, float rate, string label, bool onlyWhenMoving)
        {
            GameObject go = new GameObject("BreathField_" + label);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            BreathField b = go.AddComponent<BreathField>();
            b.Size = size;
            b.Rate = rate;
            b.Label = label;
            b.OnlyWhenMoving = onlyWhenMoving;

            GameObject lg = new GameObject("FieldLight");
            lg.transform.SetParent(go.transform, false);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.46f, 0.78f, 1f);
            l.range = Mathf.Max(size.x, size.z) * 0.55f;
            l.intensity = 0.28f;
            l.shadows = LightShadows.None;
            b._light = l;
            return b;
        }

        void Update()
        {
            if (GameDirector.I == null || GameDirector.I.PlayerTransform == null) return;
            if (Perception.I == null || Perception.I.Paused) return;
            if (GameDirector.I.Cinematic) return;

            Vector3 local = transform.InverseTransformPoint(GameDirector.I.PlayerTransform.position + Vector3.up * 0.9f);
            bool inside = Mathf.Abs(local.x) <= Size.x * 0.5f
                          && Mathf.Abs(local.y) <= Size.y * 0.5f
                          && Mathf.Abs(local.z) <= Size.z * 0.5f;
            if (!inside)
            {
                _hintCd = 0f;
                return;
            }

            PlayerController p = PlayerController.I;
            if (p == null) return;
            if (p.HoldingBreath) return;
            if (OnlyWhenMoving && (p.Mode == MoveMode.Idle || p.Mode == MoveMode.CrouchIdle || p.Mode == MoveMode.Climb)) return;

            Perception.I.Value = Mathf.Clamp(Perception.I.Value + Rate * Time.deltaTime, 0f, 100f);
            if (_light != null)
                _light.intensity = 0.55f + Mathf.Sin(Time.time * 3.2f) * 0.22f;

            if (_hintCd <= 0f)
            {
                _hintCd = 14f;
                if (HUD.I != null)
                    HUD.I.Toast(OnlyWhenMoving
                        ? (Label == "松动的碎石"
                            ? "脚下的碎石在替你说话。蹲下来，把脚步放轻。"
                            : "停下，按住 Q 屏息。脚步一响，它就听见了。")
                        : "这里的空气是旧的。按住 Q 屏息，或者离开这片区域。", 5f);
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.18f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, Size);
        }
    }

    /// <summary>踩上去会塌的石板，塌落后数秒复位。</summary>
    public class CollapseSlab : MonoBehaviour
    {
        public float Delay = 0.9f;
        public float ResetAfter = 8f;

        Vector3 _restPos;
        Quaternion _restRot;
        float _t;
        int _phase;
        Rigidbody _rb;
        float _seed;

        void Awake()
        {
            _restPos = transform.localPosition;
            _restRot = transform.localRotation;
            _seed = Random.Range(0f, 10f);
        }

        void Update()
        {
            if (GameDirector.I == null || !GameDirector.I.AcceptsGameplayInput) return;
            PlayerController p = PlayerController.I;
            if (p == null) return;

            if (_phase == 1)
            {
                _t += Time.deltaTime;
                if (_t >= ResetAfter) ResetSlab();
                return;
            }

            if (_phase == 2) return;

            Renderer r = GetComponent<Renderer>();
            if (r == null) return;
            Bounds b = r.bounds;
            Vector3 pp = p.transform.position;
            bool on = p.IsGrounded
                      && pp.x >= b.min.x - 0.25f && pp.x <= b.max.x + 0.25f
                      && pp.z >= b.min.z - 0.25f && pp.z <= b.max.z + 0.25f
                      && pp.y >= b.max.y - 0.35f && pp.y <= b.max.y + 1.8f;
            if (!on)
            {
                if (_t > 0f && _phase == 0)
                {
                    _t = Mathf.Max(0f, _t - Time.deltaTime * 2f);
                    if (_t <= 0.001f) transform.localPosition = _restPos;
                }
                return;
            }

            _t += Time.deltaTime;
            float sh = Mathf.Clamp01(_t / Delay) * 0.055f;
            transform.localPosition = _restPos + new Vector3(
                Mathf.PerlinNoise(Time.time * 24f, _seed) - 0.5f,
                0f,
                Mathf.PerlinNoise(_seed, Time.time * 22f) - 0.5f) * sh;

            if (_t >= Delay) Fall();
        }

        void Fall()
        {
            _phase = 1;
            _t = 0f;
            transform.localPosition = _restPos;
            transform.localRotation = _restRot;
            if (AudioDirector.I != null) AudioDirector.I.Rumble(0.45f);

            _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = 80f;
            _rb.drag = 0.02f;
            _rb.useGravity = true;
            _rb.AddForce(Vector3.down * 1.5f, ForceMode.VelocityChange);
            _rb.AddTorque(new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.4f, 0.4f), Random.Range(-0.4f, 0.4f)),
                ForceMode.VelocityChange);
        }

        void ResetSlab()
        {
            if (_rb != null)
            {
                _rb.velocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                Destroy(_rb);
                _rb = null;
            }
            transform.localPosition = _restPos;
            transform.localRotation = _restRot;
            _phase = 0;
            _t = 0f;
        }
    }

    /// <summary>风的可见轨迹：细光条在体积内循环漂移。</summary>
    public class WindMotes : MonoBehaviour
    {
        public Vector3 Size = new Vector3(12f, 5f, 12f);
        public Vector3 Dir = Vector3.right;
        public float Speed = 9f;

        Transform[] _bits;
        Vector3[] _start;

        public static WindMotes Build(Transform parent, Vector3 center, Vector3 size, Vector3 dir, int count, float scale)
        {
            GameObject root = new GameObject("WindMotes");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = center;
            WindMotes w = root.AddComponent<WindMotes>();
            w.Size = size;
            w.Dir = dir.normalized;
            w._bits = new Transform[count];
            w._start = new Vector3[count];

            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            for (int i = 0; i < count; i++)
            {
                Vector3 p = new Vector3(
                    Random.Range(-0.5f, 0.5f) * size.x,
                    Random.Range(-0.5f, 0.5f) * size.y,
                    Random.Range(-0.5f, 0.5f) * size.z);
                GameObject g = Prim.BoxRot(root.transform, p,
                    new Vector3(1.6f * scale, 0.035f * scale, 0.035f * scale), rot, Pal.GlowCyan, "Mote");
                Prim.NoCollider(g);
                g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                w._bits[i] = g.transform;
                w._start[i] = p;
            }
            return w;
        }

        void Update()
        {
            if (_bits == null) return;
            float dt = Time.deltaTime;
            Vector3 half = Size * 0.5f;
            for (int i = 0; i < _bits.Length; i++)
            {
                Transform b = _bits[i];
                if (b == null) continue;
                Vector3 p = b.localPosition + Dir * Speed * dt;
                if (p.x > half.x) p.x -= Size.x;
                if (p.x < -half.x) p.x += Size.x;
                if (p.z > half.z) p.z -= Size.z;
                if (p.z < -half.z) p.z += Size.z;
                if (p.y > half.y) p.y -= Size.y;
                if (p.y < -half.y) p.y += Size.y;
                b.localPosition = p;
            }
        }
    }

    /// <summary>天穹网格：只在两幕转场里闪一下，暗示这不是天空。</summary>
    public class SkyGrid : MonoBehaviour
    {
        Renderer[] _rs;
        float _pulse;

        public static SkyGrid Build(Transform parent, Vector3 pos, float w, float h, int lines, float scale)
        {
            GameObject root = new GameObject("SkyGrid");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            List<Renderer> rs = new List<Renderer>();
            for (int i = 0; i < lines; i++)
            {
                float x = -w * 0.5f + w * i / (lines - 1);
                GameObject g = Prim.Glow(root.transform, new Vector3(x, 0f, 0f), new Vector2(0.5f, h),
                    Quaternion.identity, Pal.GlowCyan);
                rs.Add(g.GetComponent<Renderer>());
            }
            int rows = Mathf.Max(2, lines / 2);
            for (int i = 0; i < rows; i++)
            {
                float y = -h * 0.5f + h * i / (rows - 1);
                GameObject g = Prim.Glow(root.transform, new Vector3(0f, y, 0f), new Vector2(w, 0.5f),
                    Quaternion.identity, Pal.GlowCyan);
                rs.Add(g.GetComponent<Renderer>());
            }

            SkyGrid sg = root.AddComponent<SkyGrid>();
            sg._rs = rs.ToArray();
            sg.Set(false);
            root.transform.localScale = Vector3.one * scale;
            return sg;
        }

        public void Pulse(float seconds)
        {
            _pulse = Mathf.Max(_pulse, seconds);
            Set(true);
        }

        void Set(bool on)
        {
            if (_rs == null) return;
            for (int i = 0; i < _rs.Length; i++)
                if (_rs[i] != null) _rs[i].enabled = on;
        }

        void Update()
        {
            if (_pulse <= 0f) return;
            _pulse -= Time.unscaledDeltaTime;
            if (_pulse <= 0f) Set(false);
        }
    }

    /// <summary>关卡的可见构件：断桥、浮石、低梁、锁链桥、节碑、静石。</summary>
    public static class Trials
    {
        public static void Stairs(Transform p, Vector3 a, Vector3 b, float width, float s, Material m)
        {
            Vector3 d = b - a;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            float len = flat.magnitude;
            if (len < 0.4f) len = 0.4f;
            int steps = Mathf.Clamp(Mathf.Max(Mathf.CeilToInt(len / 0.85f), Mathf.CeilToInt(Mathf.Abs(d.y) / 0.19f)), 2, 90);
            float rise = d.y / steps;
            float run = len / steps;
            float depth = Mathf.Max(run * 1.5f, 0.85f * s);
            Vector3 dir = flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps;
                Vector3 pos = new Vector3(a.x + d.x * t, a.y + rise * (i + 1) - rise * 0.5f, a.z + d.z * t);
                float h = Mathf.Abs(rise) + 0.5f * s;
                Prim.BoxRot(p, pos + Vector3.down * (h * 0.5f), new Vector3(width, h, depth), rot, m, "Step");
            }
        }

        public static GameObject Slab(Transform p, Vector3 topCenter, Vector3 size, Quaternion rot, Material m)
        {
            return Prim.BoxRot(p, topCenter + Vector3.down * (size.y * 0.5f), size, rot, m, "Slab");
        }

        /// <summary>
        /// 断桥：陡阶 → 两块断板（中间必须起跳，第二块略高）→ 陡阶。
        /// 全部结构都落在两块落脚石的边缘之间，绝不会伸进落脚石里被挡住。
        /// </summary>
        public static GameObject BrokenSpan(Transform p, Vector3 a, Vector3 b, float halfA, float halfB, float width, float s, Material m, bool collapse)
        {
            Vector3 d = b - a;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            float len = flat.magnitude;
            if (len < 1f) len = 1f;
            Vector3 dir = flat.sqrMagnitude > 0.001f ? flat.normalized : Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            float maxc = Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.z));
            float padA = Mathf.Min(halfA / maxc, len * 0.36f);
            float padB = Mathf.Min(halfB / maxc, len * 0.36f);
            float interior = Mathf.Max(1.2f * s, len - padA - padB);
            float thick = 0.9f * s;

            float gap = Mathf.Clamp(interior * 0.26f, 0.8f * s, 1.0f * s);
            float slabLen = Mathf.Max(0.55f * s, (interior * 0.42f - gap) * 0.5f);
            float stairTotal = Mathf.Max(0.8f * s, interior - (2f * slabLen + gap));
            float s1 = stairTotal * 0.55f;

            // 第一段陡阶：从 a 沿直线抬升到断板高度
            float x1 = padA + s1;
            float y1 = a.y + d.y * (x1 / len);
            Vector3 p1 = new Vector3(a.x + dir.x * x1, y1, a.z + dir.z * x1);
            Stairs(p, a, p1, width, s, m);

            // 第一块断板
            Vector3 slab1 = p1 + dir * (slabLen * 0.5f);
            Slab(p, slab1, new Vector3(width * 0.88f, thick, slabLen), rot, m);

            // 第二块断板：略高一点，必须跳过去
            float y2 = y1 + 0.28f * s;
            Vector3 slab2 = p1 + dir * (slabLen + gap + slabLen * 0.5f);
            GameObject landing = Slab(p, new Vector3(slab2.x, y2, slab2.z), new Vector3(width * 0.88f, thick, slabLen), rot, Pal.StoneGiantDark);
            if (collapse)
            {
                CollapseSlab cs = landing.AddComponent<CollapseSlab>();
                cs.Delay = 0.9f;
                cs.ResetAfter = 8f;
            }

            // 第二段陡阶：从断板末端抬到 b 落脚石的边缘
            Vector3 post = new Vector3(slab2.x, y2, slab2.z) + dir * (slabLen * 0.5f);
            Vector3 end = new Vector3(b.x - dir.x * padB, b.y, b.z - dir.z * padB);
            Stairs(p, post, end, width * 0.92f, s, m);

            // 断口边光
            Prim.Glow(p, slab1 + Vector3.up * 0.06f, new Vector2(width * 0.78f, slabLen * 0.45f), Quaternion.Euler(90f, 0f, 0f), Pal.RuneField);
            Prim.Glow(p, new Vector3(slab2.x, y2 + 0.06f, slab2.z), new Vector2(width * 0.78f, slabLen * 0.45f), Quaternion.Euler(90f, 0f, 0f), Pal.RuneField);
            return landing;
        }

        /// <summary>锁链桥：窄石板一块接一块，其中一块会塌。石阶只铺到落脚石的边缘。</summary>
        public static void ChainBridge(Transform p, Vector3 a, Vector3 b, float halfA, float halfB, float width, float s)
        {
            Vector3 d = b - a;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            float len = flat.magnitude;
            if (len < 1f) len = 1f;
            Vector3 dir = flat.sqrMagnitude > 0.001f ? flat.normalized : Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            float maxc = Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.z));
            float padA = Mathf.Min(halfA / maxc, len * 0.36f);
            float padB = Mathf.Min(halfB / maxc, len * 0.36f);
            float startX = Mathf.Max(padA, len * 0.26f);
            float endX = Mathf.Min(len - padB, len * 0.84f);
            if (endX - startX < 1.5f * s) { startX = padA; endX = len - padB; }

            Vector3 preTop = new Vector3(a.x + dir.x * startX, a.y + d.y * (startX / len), a.z + dir.z * startX);
            Stairs(p, a, preTop, width, s, Pal.StoneGiant);

            int count = 9;
            float span = endX - startX;
            float plank = Mathf.Max(0.16f * s, span / count - 0.14f * s);
            for (int i = 0; i < count; i++)
            {
                float x = startX + span * (i + 0.5f) / count;
                float t = x / len;
                Vector3 pos = new Vector3(a.x + dir.x * x, Mathf.Lerp(a.y, b.y, t), a.z + dir.z * x);
                Vector3 wob = new Vector3(Mathf.Sin(i * 1.7f) * 0.06f, 0f, Mathf.Cos(i * 1.3f) * 0.06f);
                GameObject slab = Slab(p, pos + wob, new Vector3(width * 0.82f, 0.65f * s, plank), rot,
                    i % 2 == 0 ? Pal.StoneGiant : Pal.StoneGiantDark);
                if (i == 2)
                {
                    CollapseSlab cs = slab.AddComponent<CollapseSlab>();
                    cs.Delay = 0.8f;
                    cs.ResetAfter = 7f;
                }
            }

            // 两侧铁链
            Vector3 side = rot * Vector3.right * (width * 0.46f);
            Env.Chain(p, a + side + Vector3.up * 0.5f, b + side + Vector3.up * 0.5f, 0.16f * s, 22);
            Env.Chain(p, a - side + Vector3.up * 0.5f, b - side + Vector3.up * 0.5f, 0.16f * s, 22);

            Vector3 post = new Vector3(a.x + dir.x * endX, a.y + d.y * (endX / len), a.z + dir.z * endX);
            Vector3 end = new Vector3(b.x - dir.x * padB, b.y, b.z - dir.z * padB);
            Stairs(p, post, end, width * 0.92f, s, Pal.StoneGiant);
        }

        /// <summary>浮石：在两点之间铺一串高低错落的石块，块间留出需要起跳、但很宽容的缺口。</summary>
        public static void FloatingStones(Transform p, Vector3 a, Vector3 b, int count, float size, float s)
        {
            Vector3 d = b - a;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            Vector3 dir = flat.sqrMagnitude > 0.001f ? flat.normalized : Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            for (int i = 0; i < count; i++)
            {
                float t = 0.16f + 0.68f * (i + 0.5f) / count;
                Vector3 pos = new Vector3(a.x + d.x * t, Mathf.Lerp(a.y, b.y, t), a.z + d.z * t);
                pos += rot * Vector3.right * Mathf.Sin(i * 1.9f) * 0.45f * s;   // 横向错位收小，方便落脚
                pos.y += Mathf.Cos(i * 2.2f) * 0.18f;
                GameObject slab = Slab(p, pos, new Vector3(size, 0.75f * s, size), rot,
                    i % 2 == 0 ? Pal.StoneGiantDark : Pal.StoneGiant);
                Prim.Glow(p, pos + Vector3.down * 0.55f, new Vector2(size * 1.2f, 0.22f), rot, Pal.RuneField);
                Prim.NoShadows(slab);
            }
        }

        /// <summary>低梁：站立过不去，必须蹲行。</summary>
        public static void Lintel(Transform p, Vector3 feet, Quaternion rot, float width, float clearance, float depth, string hint)
        {
            Prim.BoxRot(p, feet + Vector3.up * (clearance + 0.55f), new Vector3(width, 1.1f, depth), rot,
                Pal.StoneGiantDark, "Lintel");
            Prim.BoxRot(p, feet + rot * new Vector3(-width * 0.44f, 0.9f, 0f), new Vector3(0.9f, 1.8f, depth * 1.05f),
                rot, Pal.StoneGiant, "LintelPierL");
            Prim.BoxRot(p, feet + rot * new Vector3(width * 0.44f, 0.9f, 0f), new Vector3(0.9f, 1.8f, depth * 1.05f),
                rot, Pal.StoneGiant, "LintelPierR");

            // 底面符文：提示这里要低头
            Quaternion faceDown = rot * Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 5; i++)
            {
                float off = (i - 2f) * (width / 6f);
                Prim.Glow(p, feet + rot * new Vector3(off, clearance + 0.015f, 0f),
                    new Vector2(width / 8f, 0.20f), faceDown, Pal.RuneField);
            }

            ZoneTrigger z = ZoneTrigger.Create(p, feet + rot * new Vector3(0f, 1.1f, -depth * 1.9f),
                new Vector3(width * 0.8f, 2.4f, depth * 2.4f), "lintel");
            z.Once = true;
            z.OnEnter = delegate
            {
                if (HUD.I != null && !string.IsNullOrEmpty(hint)) HUD.I.Toast(hint, 5f);
            };
        }

        /// <summary>窄斜梁：强风段的落脚面，比平台窄，走偏就下去。</summary>
        public static void Slope(Transform p, Vector3 a, Vector3 b, float width, Material m)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 0.05f) return;
            Vector3 dir = d.normalized;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            Prim.Ramp(p, a, b, width, 0.55f, m);
            int count = Mathf.Clamp(Mathf.RoundToInt(d.magnitude), 3, 14);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                Vector3 pos = Vector3.Lerp(a, b, t) + Vector3.up * 0.30f;
                Vector3 side = rot * Vector3.right * (width * 0.44f);
                GameObject e1 = Prim.BoxRot(p, pos + side, new Vector3(0.12f, 0.05f, 0.9f), rot, Pal.GlowCyan, "Edge");
                GameObject e2 = Prim.BoxRot(p, pos - side, new Vector3(0.12f, 0.05f, 0.9f), rot, Pal.GlowCyan, "Edge");
                Prim.NoCollider(e1);   // 边缘灯带只是提示，不能有碰撞（否则像小坎一样硌脚）
                Prim.NoCollider(e2);
            }
        }

        /// <summary>窄梁：强风段的落脚面，比平台窄，走偏就下去。</summary>
        public static void NarrowBeam(Transform p, Vector3 a, Vector3 b, float width, Material m)
        {
            Vector3 d = b - a;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            float len = flat.magnitude;
            if (len < 0.5f) return;
            Vector3 dir = flat.normalized;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 mid = (a + b) * 0.5f;
            Prim.BoxRot(p, mid + Vector3.down * 0.45f, new Vector3(width, 0.9f, len * 0.98f), rot, m, "Beam");
            for (int i = 0; i < 7; i++)
            {
                float t = (i + 0.5f) / 7f;
                Prim.Glow(p, Vector3.Lerp(a, b, t) + Vector3.up * 0.06f, new Vector2(width * 0.55f, 0.12f),
                    rot, Pal.RuneField);
            }
        }

        public static WindMotes WindStreaks(Transform p, Vector3 center, Vector3 size, Vector3 dir, int count, float scale)
        {
            return WindMotes.Build(p, center, size, dir, count, scale);
        }

        public static StageBeacon Beacon(Transform p, Vector3 pos, int act, int index, float scale)
        {
            return StageBeacon.Build(p, pos, act, index, scale);
        }

        public static QuietStone Restock(Transform p, Vector3 pos, float yaw, float scale)
        {
            QuietStone q = QuietStone.Build(p, pos, yaw);
            q.transform.localScale = Vector3.one * scale;
            return q;
        }

        /// <summary>眼睑：巨大的悬垂石块，纯装饰、不参与碰撞（绝不会挡住路线）。</summary>
        public static void Eyelid(Transform p, Vector3 a, Vector3 b, float width, float s)
        {
            Vector3 d = b - a;
            Vector3 flat = new Vector3(d.x, 0f, d.z);
            Quaternion rot = Quaternion.LookRotation(flat.sqrMagnitude > 0.001f ? flat.normalized : Vector3.forward, Vector3.up);
            Vector3 mid = (a + b) * 0.5f + Vector3.up * 10f * s;
            GameObject l = Prim.BoxRot(p, mid + rot * new Vector3(-width * 0.6f, 7f, 0f), new Vector3(width, 3.2f, 2.2f), rot, Pal.StoneGiant, "LidL");
            GameObject r = Prim.BoxRot(p, mid + rot * new Vector3(width * 0.6f, 7f, 0f), new Vector3(width, 3.2f, 2.2f), rot, Pal.StoneGiant, "LidR");
            GameObject b0 = Prim.BoxRot(p, mid + rot * new Vector3(0f, 8.6f, 0f), new Vector3(width * 2.1f, 0.6f, 3.4f), rot, Pal.StoneGiantDark, "LidBrow");
            Prim.NoCollider(l);
            Prim.NoCollider(r);
            Prim.NoCollider(b0);
        }
    }
}
