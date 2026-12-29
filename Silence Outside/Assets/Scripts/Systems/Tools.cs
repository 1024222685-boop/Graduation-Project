using System.Collections.Generic;
using UnityEngine;

namespace Silence
{
    /// <summary>
    /// 随身器具。没有枪：只有一枚静默铃与几颗石子。
    /// 铃让巨人短暂听不清；石子落地的余响会替玩家吸走一部分注意。
    /// </summary>
    public class Toolbelt : MonoBehaviour
    {
        public static Toolbelt I;

        public int Bells = 2;
        public int Stones = 4;
        public int Heals = 2;          // 回血道具（药膏）：每个巨人只给 2 份，不随关卡推进补充、不可叠加
        public bool BellRefilled;      // 本幕内是否已经从静石补过一次铃（只能补一次、且只补一枚）
        public float BellTimer;
        public float BellCooldown;

        public bool BellActive { get { return BellTimer > 0f; } }

        void Awake()
        {
            I = this;
        }

        /// <summary>进入一尊新的巨人时重置：铃 2、石子 4、药膏 2（同一幕内的后续关卡不会重置）。</summary>
        public void ResetForLevel()
        {
            Bells = 2;
            Stones = 4;
            Heals = 2;
            BellRefilled = false;
            BellTimer = 0f;
            BellCooldown = 0f;
            PushHud();
        }

        public void Refill()
        {
            Stones = 4;   // 石子保持不变：静石照旧把石子补满
            bool bellAdded = false;
            bool bellFull = Bells >= 2;   // 铃最多只有 2 枚，不能叠加出第 3 枚
            if (!BellRefilled && Bells < 2)
            {
                BellRefilled = true;
                Bells++;
                bellAdded = true;
            }
            if (AudioDirector.I != null) AudioDirector.I.Chime();
            if (HUD.I != null)
            {
                if (bellAdded) HUD.I.Toast("静石补了一枚铃，石子也重新装满：铃 ×" + Bells + " · 石子 ×4", 3.6f);
                else if (bellFull) HUD.I.Toast("铃已经是满的（最多 2 枚）—— 静石只把石子装满：石子 ×4", 3.2f);
                else HUD.I.Toast("铃已经补过了 —— 静石只把石子装满：石子 ×4", 3.2f);
            }
            PushHud();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (BellTimer > 0f) BellTimer = Mathf.Max(0f, BellTimer - dt);
            if (BellCooldown > 0f) BellCooldown = Mathf.Max(0f, BellCooldown - dt);

            // 还没进入巨人体内（序章、封面、掌心外）不能使用器具：铃、石子、药膏都锁着
            if (GameDirector.I != null && GameDirector.I.AcceptsGameplayInput && !GameDirector.I.PuzzleOpen
                && GameState.InsideBody)
            {
                if (Input.GetKeyDown(KeyCode.F)) Ring();
                if (Input.GetKeyDown(KeyCode.G)) ThrowStone();
                if (Input.GetKeyDown(KeyCode.H)) UseHeal();
            }
            PushHud();
        }

        void PushHud()
        {
            if (HUD.I != null) HUD.I.SetTools(Bells, Stones, BellTimer, Heals, GameState.InsideBody);
        }

        void Ring()
        {
            if (BellCooldown > 0f) return;
            if (Bells <= 0)
            {
                if (HUD.I != null) HUD.I.Toast("铃已经哑了。找一块静石，把手按上去。", 3.6f);
                return;
            }
            Bells--;
            BellTimer = 2.5f;
            BellCooldown = 2.5f;
            if (AudioDirector.I != null) AudioDirector.I.Chime();
            if (HUD.I != null) HUD.I.Toast("铃声压得很低 —— 2.5 秒内警戒条不再上涨。", 4.0f);
        }

        void UseHeal()
        {
            if (Heals <= 0)
            {
                if (HUD.I != null) HUD.I.Toast("药膏已经用完了。", 2.4f);
                return;
            }
            if (GameState.Hp >= 99.5f)
            {
                if (HUD.I != null) HUD.I.Toast("你没有受伤，药膏留着吧。", 2.2f);
                return;
            }
            Heals--;
            GameState.Hp = Mathf.Min(100f, GameState.Hp + 35f);
            if (AudioDirector.I != null) AudioDirector.I.Chime();
            if (HUD.I != null) HUD.I.Toast("敷上药膏 —— 生命 +35%（还剩 " + Heals + " 份）", 3.0f);
            PushHud();
        }

        void ThrowStone()
        {
            if (Stones <= 0)
            {
                if (HUD.I != null) HUD.I.Toast("袋子里没有石子了。", 2.8f);
                return;
            }
            if (PlayerCamera.I == null || PlayerCamera.I.Cam == null) return;

            Stones--;
            Transform cam = PlayerCamera.I.Cam.transform;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ThrownStone";
            go.transform.position = cam.position + cam.forward * 0.9f + Vector3.down * 0.08f;
            go.transform.localScale = Vector3.one * 0.22f;
            go.GetComponent<MeshRenderer>().sharedMaterial = Pal.StoneGiantDark;

            SphereCollider col = go.GetComponent<SphereCollider>();
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = 2.2f;
            rb.drag = 0.02f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.velocity = cam.forward * 15.5f + Vector3.up * 3.0f + cam.right * 0.5f;

            if (GameDirector.I != null && GameDirector.I.Player != null)
            {
                Collider pc = GameDirector.I.Player.GetComponent<Collider>();
                if (pc != null) Physics.IgnoreCollision(col, pc);
            }
            go.AddComponent<StoneDecoy>();
            if (AudioDirector.I != null) AudioDirector.I.Step(false, 0.25f);
        }

        /// <summary>铃与石子余响叠加后的感知增益系数（只作用于上涨部分）。铃响的 2.5 秒内警戒条完全不再上涨。</summary>
        public static float DampenAt(Vector3 worldPos)
        {
            if (I != null && I.BellActive) return 0f;
            return DecoyField.Factor(worldPos);
        }
    }

    /// <summary>抛出的石子：落地后留下一个安静的区域。</summary>
    public class StoneDecoy : MonoBehaviour
    {
        float _t;
        bool _landed;

        void Update()
        {
            _t += Time.deltaTime;
            if (!_landed && _t > 6f) Land();
        }

        void OnCollisionEnter(Collision c)
        {
            if (_landed) return;
            Land();
        }

        void Land()
        {
            _landed = true;
            DecoyField.Spawn(transform.position);
            Destroy(gameObject);
        }
    }

    /// <summary>石子余响区域：降低范围内感知上涨速度，十二秒后散去。</summary>
    public class DecoyField : MonoBehaviour
    {
        static readonly List<DecoyField> All = new List<DecoyField>();

        public float Radius = 9f;
        public float Life = 12f;

        float _t;
        Transform _ring;
        Light _light;

        public static float Factor(Vector3 p)
        {
            float f = 1f;
            for (int i = 0; i < All.Count; i++)
            {
                DecoyField d = All[i];
                if (d == null) continue;
                float dist = Vector3.Distance(p, d.transform.position);
                if (dist < d.Radius)
                    f = Mathf.Min(f, Mathf.Lerp(0.5f, 1f, dist / d.Radius));
            }
            return f;
        }

        public static void Spawn(Vector3 p)
        {
            GameObject go = new GameObject("DecoyField");
            go.transform.position = p + Vector3.up * 0.09f;
            DecoyField f = go.AddComponent<DecoyField>();

            GameObject ring = Prim.Glow(go.transform, Vector3.zero, new Vector2(16f, 16f),
                Quaternion.Euler(90f, 0f, 0f), Pal.RuneField);
            f._ring = ring.transform;

            GameObject lightGO = new GameObject("FieldLight");
            lightGO.transform.SetParent(go.transform, false);
            lightGO.transform.localPosition = Vector3.up * 0.45f;
            Light l = lightGO.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.55f, 0.9f, 1f);
            l.range = 8.5f;
            l.intensity = 1.4f;
            l.shadows = LightShadows.None;
            f._light = l;

            All.Add(f);
            if (AudioDirector.I != null) AudioDirector.I.Click();
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / Life);
            if (_ring != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 2.2f) * 0.04f;
                _ring.localScale = new Vector3(16f * pulse, 16f * pulse, 1f);
            }
            if (_light != null) _light.intensity = Mathf.Lerp(1.4f, 0f, k);
            if (_t >= Life) Destroy(gameObject);
        }

        void OnDestroy()
        {
            All.Remove(this);
        }
    }

    /// <summary>静石：把手按上去补满石子，并在本幕内补充一次铃（只补一枚，整幕仅一次）。</summary>
    public class QuietStone : Interactable
    {
        public override string Prompt { get { return "把手按在静石上 · 补充器具"; } }
        public override Vector3 Focus { get { return transform.position + Vector3.up * 0.85f; } }

        public override void Use()
        {
            if (Toolbelt.I != null) Toolbelt.I.Refill();
            else if (HUD.I != null) HUD.I.Toast("静石没有回应。", 2.4f);
        }

        public static QuietStone Build(Transform parent, Vector3 localPos, float yaw)
        {
            GameObject root = new GameObject("QuietStone");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Prim.Box(root.transform, new Vector3(0f, 0.16f, 0f), new Vector3(1.2f, 0.32f, 1.0f), Pal.StoneGiantDark, "Base");
            GameObject slab = Prim.Box(root.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.72f, 0.92f, 0.30f), Pal.StoneLight, "Slab");
            slab.transform.localRotation = Quaternion.Euler(-8f, 0f, 3f);
            Prim.Glow(root.transform, new Vector3(0f, 0.66f, 0.19f), new Vector2(0.5f, 0.62f),
                Quaternion.identity, Pal.GlowCyan);
            Prim.Glow(root.transform, new Vector3(0f, 0.66f, -0.19f), new Vector2(0.5f, 0.62f),
                Quaternion.Euler(0f, 180f, 0f), Pal.GlowCyan);

            Light l = root.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.52f, 0.86f, 1f);
            l.range = 5.5f;
            l.intensity = 1.1f;
            l.shadows = LightShadows.None;

            return root.AddComponent<QuietStone>();
        }
    }

    /// <summary>落水涟漪：三圈在水面上由小到大扩散、淡出的水环（纯视觉）。</summary>
    public class WaterRipple : MonoBehaviour
    {
        static Texture2D _ringTex;
        Renderer[] _rings;
        Material[] _mats;
        float[] _delay;
        float _t;
        float _size = 1f;
        const float Life = 1.8f;
        const int Count = 3;

        public static void Spawn(Vector3 pos, float size)
        {
            if (_ringTex == null) _ringTex = ProcTex.Ring(64, 0.62f, 0.98f);
            GameObject go = new GameObject("WaterRipple");
            go.transform.position = pos + Vector3.up * 0.025f;
            WaterRipple r = go.AddComponent<WaterRipple>();
            r._size = size;
            r._rings = new Renderer[Count];
            r._mats = new Material[Count];
            r._delay = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                r._delay[i] = i * 0.34f;
                Material m = Pal.GlowMat(new Color(0.62f, 0.86f, 0.95f, 0f), 0.6f, true);
                m.mainTexture = _ringTex;
                r._mats[i] = m;
                GameObject g = Prim.Glow(go.transform, Vector3.zero, Vector2.one, Quaternion.Euler(90f, 0f, 0f), m);
                r._rings[i] = g.GetComponent<Renderer>();
                if (r._rings[i] != null) r._rings[i].enabled = false;
            }
        }

        void Update()
        {
            _t += Time.deltaTime;
            bool any = false;
            for (int i = 0; i < _rings.Length; i++)
            {
                float age = _t - _delay[i];
                bool on = age >= 0f && age <= Life;
                if (_rings[i] != null) _rings[i].enabled = on;
                if (!on) continue;
                any = true;
                float k = Mathf.Clamp01(age / Life);
                float rad = Mathf.Lerp(0.7f * _size, 4.6f * _size, Mathf.Sqrt(k));
                if (_rings[i] != null) _rings[i].transform.localScale = new Vector3(rad, rad, 1f);
                float a = Mathf.Sin(k * Mathf.PI) * 0.55f;
                if (_mats[i] != null)
                {
                    _mats[i].SetColor("_Color", new Color(0.62f, 0.86f, 0.95f, a));
                    _mats[i].SetFloat("_Intensity", Mathf.Lerp(0.9f, 0.1f, k));
                }
            }
            if (!any && _t > Life + 1.2f) Destroy(gameObject);
        }
    }
}
