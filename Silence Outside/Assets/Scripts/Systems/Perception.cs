using UnityEngine;

namespace Silence
{
    /// <summary>感知区域：区域倍率，四肢低、胸腔/脊柱高。</summary>
    public class PerceptionZone : MonoBehaviour
    {
        static readonly Collider[] _buf = new Collider[12];

        public float Multiplier = 1f;
        public string Label = "";
        public string Hint = "";

        public static PerceptionZone Sample(Vector3 pos, out float mult, out PerceptionZone found)
        {
            int n = Physics.OverlapSphereNonAlloc(pos, 0.6f, _buf, 1 << 8, QueryTriggerInteraction.Collide);
            mult = 1f;
            found = null;
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                PerceptionZone z = _buf[i].GetComponent<PerceptionZone>();
                if (z == null) continue;
                if (!any || z.Multiplier > mult)
                {
                    mult = z.Multiplier;
                    found = z;
                    any = true;
                }
            }
            return found;
        }

        public static PerceptionZone Create(Transform parent, Vector3 localPos, Vector3 size, float mult, string label, string hint)
        {
            GameObject go = new GameObject("Zone_" + label);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            go.layer = 8;
            PerceptionZone z = go.AddComponent<PerceptionZone>();
            z.Multiplier = mult;
            z.Label = label;
            z.Hint = hint;
            return z;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.3f, 0.12f);
            Gizmos.matrix = transform.localToWorldMatrix;
            BoxCollider bc = GetComponent<BoxCollider>();
            Gizmos.DrawCube(Vector3.zero, bc != null ? bc.size : Vector3.one);
        }
    }

    /// <summary>感知核心：数值累积、状态、符文响应。</summary>
    public class Perception : MonoBehaviour
    {
        public static Perception I;

        public float Value;
        public int State; // 0 平静 1 预警 2 暴露
        public float ZoneMult = 1f;
        public bool Paused;
        public string ZoneLabel = "";
        public float WarnFlash;
        public float ExternalDampen = 1f;
        public float LastDampen = 1f;

        PlayerController _p;
        bool _dead;
        float _heartTimer;
        float _lastState = -1;
        float _flashTimer;

        public float Normalized { get { return Mathf.Clamp01(Value / 100f); } }

        void Awake()
        {
            I = this;
        }

        public void Init(PlayerController p)
        {
            _p = p;
            Value = 22f;
            State = 0;
        }

        public void ResetTo(float v)
        {
            Value = v;
            _dead = false;
            State = 0;
            _lastState = -1;
        }

        void Update()
        {
            if (_p == null) return;
            float dt = Time.deltaTime;
            if (Paused || _dead || dt <= 0f) return;

            // 进入巨人体内之前不累积任何警戒：在掌心 / 手臂外侧怎么跑跳都不会触发预警
            if (!GameState.InsideBody)
            {
                Value = Mathf.MoveTowards(Value, 8f, 40f * dt);
                State = 0;
                ZoneMult = 1f;
                ZoneLabel = "";
                _dead = false;
                if (HUD.I != null) HUD.I.UpdatePerception(Value, 0);
                if (Pal.Ready) Pal.SetRuneLevel(0.08f, new Color(1f, 0.42f, 0.28f));
                return;
            }

            float mult;
            PerceptionZone z;
            PerceptionZone.Sample(_p.transform.position + Vector3.up * 0.9f, out mult, out z);
            ZoneMult = mult;
            ZoneLabel = z != null ? z.Label : "";

            float source = 0f;
            float recovery = 0f;
            switch (_p.Mode)
            {
                case MoveMode.Idle: recovery = 12f; break;
                case MoveMode.CrouchIdle: recovery = 14f; break;
                case MoveMode.Walk: source = 8f; break;
                case MoveMode.CrouchWalk: source = 2f; recovery = 6f; break;
                // 天空巨人（第二幕）更敏感：一疾跑警戒值涨得更快
                case MoveMode.Sprint: source = GameState.Act == 2 ? 32f : 22f; break;
                case MoveMode.Climb: source = 5f; break;
                case MoveMode.Air: source = 3f; break;
            }

            if (State == 1) recovery *= 0.5f;

            if (_p.HoldingBreath)
            {
                source = 0f;
                recovery = 18f;
            }

            // 器具与石子余响只削弱「上涨」，不削弱恢复
            float dampen = Mathf.Clamp01(ExternalDampen) * Toolbelt.DampenAt(_p.transform.position + Vector3.up * 0.9f);
            LastDampen = dampen;
            float delta = source * ZoneMult * dampen - recovery;
            Value = Mathf.Clamp(Value + delta * dt, 0f, 100f);

            // 铃响的 2.5 秒内警戒条完全不涨（连跳跃的惊扰也不计入）
            bool bellFreeze = Toolbelt.I != null && Toolbelt.I.BellActive;
            if (_p.JumpedThisFrame && !bellFreeze) Value = Mathf.Clamp(Value + 15f, 0f, 100f);

            int st = Value >= 100f ? 2 : (Value >= 70f ? 1 : 0);
            if (st != _lastState)
            {
                if (st > _lastState && AudioDirector.I != null && st == 1) AudioDirector.I.Alarm();
                _lastState = st;
            }
            State = st;

            // 符文响应
            if (Pal.Ready) Pal.SetRuneLevel(Normalized, new Color(1f, 0.42f, 0.28f));

            // 心跳
            if (State >= 1)
            {
                _heartTimer -= dt;
                float interval = State == 1 ? 1.05f - Normalized * 0.35f : 0.42f;
                if (_heartTimer <= 0f)
                {
                    _heartTimer = interval;
                    if (AudioDirector.I != null) AudioDirector.I.Heart();
                }
            }
            else _heartTimer = 0.4f;

            if (HUD.I != null)
            {
                HUD.I.UpdatePerception(Value, State);
            }

            if (Value >= 100f && !_dead)
            {
                _dead = true;
                if (GameDirector.I != null) GameDirector.I.OnExposed();
            }
        }
    }
}
