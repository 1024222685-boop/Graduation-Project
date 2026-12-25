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

        public int Bells = 3;
        public int Stones = 4;
        public float BellTimer;
        public float BellCooldown;

        public bool BellActive { get { return BellTimer > 0f; } }

        void Awake()
        {
            I = this;
        }

        public void ResetForLevel()
        {
            Bells = 3;
            Stones = 4;
            BellTimer = 0f;
            BellCooldown = 0f;
            PushHud();
        }

        public void Refill()
        {
            Bells = 3;
            Stones = 4;
            if (AudioDirector.I != null) AudioDirector.I.Chime();
            if (HUD.I != null) HUD.I.Toast("静石重新填满了器具：铃 3 · 石子 4", 3.4f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (BellTimer > 0f) BellTimer = Mathf.Max(0f, BellTimer - dt);
            if (BellCooldown > 0f) BellCooldown = Mathf.Max(0f, BellCooldown - dt);

            if (GameDirector.I != null && GameDirector.I.AcceptsGameplayInput && !GameDirector.I.PuzzleOpen)
            {
                if (Input.GetKeyDown(KeyCode.F)) Ring();
                if (Input.GetKeyDown(KeyCode.G)) ThrowStone();
            }
            PushHud();
        }

        void PushHud()
        {
            if (HUD.I != null) HUD.I.SetTools(Bells, Stones, BellTimer);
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
            BellTimer = 10f;
            BellCooldown = 2.5f;
            if (AudioDirector.I != null) AudioDirector.I.Chime();
            if (HUD.I != null) HUD.I.Toast("铃声压得很低。十秒内，它听不清你的脚步。", 4.2f);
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

        /// <summary>铃与石子余响叠加后的感知增益系数（只作用于上涨部分）。</summary>
        public static float DampenAt(Vector3 worldPos)
        {
            float d = 1f;
            if (I != null && I.BellActive) d = 0.35f;
            return d * DecoyField.Factor(worldPos);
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

    /// <summary>静石：把手按上去补满铃与石子。</summary>
    public class QuietStone : Interactable
    {
        public override string Prompt { get { return "把手按在静石上 · 补满器具"; } }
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
}
