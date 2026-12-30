using UnityEngine;

namespace Silence
{
    public enum MoveMode { Idle, Walk, Sprint, CrouchWalk, CrouchIdle, Climb, Air }

    /// <summary>角色控制：行走、蹲伏、疾行、攀爬、坠落。</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController I;

        public float WalkSpeed = 3.2f;
        public float SprintSpeed = 5.9f;
        public float CrouchSpeed = 1.4f;
        public float ClimbSpeed = 2.7f;
        public float Gravity = -24f;
        public float JumpSpeed = 6.2f;
        public float KillY = -1000f;

        public bool InputEnabled = true;
        public bool Frozen;
        public bool HoldingBreath;

        public MoveMode Mode { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsClimbing { get; private set; }
        public bool JumpedThisFrame { get; private set; }
        public float HorizontalSpeed { get; private set; }

        CharacterController _cc;
        PlayerCamera _cam;
        PlayerFigure _figure;
        Vector3 _vel;
        Vector3 _push;
        float _yVel;
        bool _crouchHeld;
        float _stepAccum;
        float _climbSfx;
        float _standHeight = 1.78f;
        float _crouchHeight = 1.12f;
        ClimbVolume _climb;
        Vector3 _spawnPos;
        float _spawnYaw;
        float _landGrace;
        float _airPeak;
        bool _wasGrounded = true;
        bool _scriptedFall;
        Vector3 _scriptedVel;
        bool _swampSink;
        float _sinkT, _sinkDur, _sinkStartY, _sinkTargetY, _sinkYaw;
        bool _seaDrown;
        bool _drownSettled;
        float _drownT, _drownDur, _drownYaw, _drownWaterY, _drownStartY;
        Vector3 _drownStartPos, _drownDriftDir;

        public Transform FigureRoot { get { return _figure != null ? _figure.Root : transform; } }
        public PlayerFigure Figure { get { return _figure; } }
        public PlayerCamera Cam { get { return _cam; } }
        public bool Crouched { get { return _crouchHeld; } }

        /// <summary>持续外力（强风）。按帧叠加，内部会自行衰减。</summary>
        public void Push(Vector3 impulse)
        {
            _push += impulse;
        }

        void Awake()
        {
            I = this;
            _cc = GetComponent<CharacterController>();
            _cc.height = _standHeight;
            _cc.radius = 0.34f;
            _cc.center = new Vector3(0f, _standHeight * 0.5f, 0f);
            _cc.slopeLimit = 52f;
            _cc.stepOffset = 0.52f;
            _cc.skinWidth = 0.04f;
            _cc.minMoveDistance = 0f;
            gameObject.layer = 10;
        }

        public void Init(PlayerCamera cam, PlayerFigure fig)
        {
            _cam = cam;
            _figure = fig;
        }

        public void SetSpawn(Vector3 pos, float yaw)
        {
            _spawnPos = pos;
            _spawnYaw = yaw;
        }

        public void Teleport(Vector3 pos, float yaw, bool resetCamera)
        {
            _cc.enabled = false;
            _scriptedFall = false;
            _scriptedVel = Vector3.zero;
            _swampSink = false;
            _seaDrown = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _cc.enabled = true;
            _yVel = 0f;
            _vel = Vector3.zero;
            _push = Vector3.zero;
            IsClimbing = false;
            if (_figure != null && _figure.Root != null)
            {
                _figure.Root.position = pos;
                _figure.Root.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            if (_figure != null) _figure.SetDrownPose(false);   // 复位溺水姿势与贴地修正
            if (_cam != null) _cam.FocusOnWater = false;
            if (resetCamera && _cam != null) _cam.SetYaw(yaw);
        }

        /// <summary>关闭碰撞、进入纯重力自由落体（天空巨人坠落出体外时使用）。</summary>
        public void BeginFreeFall(Vector3 initialVelocity)
        {
            _cc.enabled = false;
            _scriptedFall = true;
            _scriptedVel = initialVelocity;
            _yVel = 0f;
            _vel = Vector3.zero;
            _push = Vector3.zero;
            IsClimbing = false;
            IsGrounded = false;
        }

        /// <summary>掉进沼泽：关掉碰撞与操作，身体缓慢下沉（GameDirector 等到泥水没过腰部时结算失败）。</summary>
        public void BeginSwampSink(float targetY, float duration)
        {
            _cc.enabled = false;
            _scriptedFall = false;
            _swampSink = true;
            _sinkT = 0f;
            _sinkDur = Mathf.Max(0.1f, duration);
            _sinkStartY = transform.position.y;
            _sinkTargetY = targetY;
            _sinkYaw = _figure != null ? _figure.Root.eulerAngles.y : transform.eulerAngles.y;
            _vel = Vector3.zero; _push = Vector3.zero; _yVel = 0f;
            IsClimbing = false; HoldingBreath = false;
        }

        /// <summary>掉进海水：关掉碰撞与操作，身体先没入水里，再翻成俯卧、脸朝下漂在水面上。</summary>
        public void BeginSeaDrown(float waterY, float duration)
        {
            _cc.enabled = false;
            _scriptedFall = false;
            _seaDrown = true;
            _drownSettled = false;
            _drownT = 0f;
            _drownDur = Mathf.Max(0.1f, duration);
            _drownWaterY = waterY;
            _drownStartY = transform.position.y;
            _drownYaw = _figure != null ? _figure.Root.eulerAngles.y : transform.eulerAngles.y;
            _vel = Vector3.zero; _push = Vector3.zero; _yVel = 0f;
            IsClimbing = false; HoldingBreath = false;
            _drownStartPos = transform.position;
            _drownDriftDir = Quaternion.Euler(0f, _drownYaw, 0f) * Vector3.forward;
            if (_figure != null) _figure.SetDrownPose(true);   // 身体缓缓翻成俯卧、双手双脚朝下漂稳
            // 镜头缓慢贴近漂浮的身体，不用从头顶直上直下看
            if (_cam != null)
            {
                _cam.FocusOnWater = true;
                _cam.FocusDistance = 3.8f;
                _cam.FocusPoint = transform.position + _drownDriftDir * 0.7f + Vector3.up * 0.4f;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            JumpedThisFrame = false;

            if (_scriptedFall)
            {
                _scriptedVel.y += Gravity * dt;
                transform.position += _scriptedVel * dt;
                HoldingBreath = false;
                HorizontalSpeed = 0f;
                IsGrounded = false;
                Mode = MoveMode.Air;
                UpdateFigure(Vector2.zero, 0f, false);
                return;
            }

            if (_swampSink)
            {
                _sinkT = Mathf.Min(1f, _sinkT + dt / _sinkDur);
                float y = Mathf.Lerp(_sinkStartY, _sinkTargetY, _sinkT);
                Vector3 sp = transform.position;
                sp.y = y;
                transform.position = sp;
                HoldingBreath = false;
                HorizontalSpeed = 0f;
                IsGrounded = true;
                Mode = MoveMode.Idle;
                if (_figure != null)
                {
                    _figure.Animate(transform.position, 0f, false, true, dt, 0f);
                    // 下陷时身体微倾、左右挣扎
                    float wiggle = Mathf.Sin(Time.time * 2.4f) * 5f;
                    _figure.Root.rotation = Quaternion.Euler(4f + Mathf.Abs(wiggle) * 0.35f, _sinkYaw, wiggle);
                }
                return;
            }

            if (_seaDrown)
            {
                // 掉进水里：带着下落惯性向前滑出一小段，入水时轻轻侧倾并沉一下，再顺着浮力缓缓
                // 翻成俯卧、脸朝下、双手双脚一并朝下浮到水面，最后所有动作衰减归零、静静漂着
                if (!_drownSettled)
                {
                    _drownT = Mathf.Min(1f, _drownT + dt / _drownDur);
                    float floatY = _drownWaterY + 0.04f;
                    // 入水下沉再被浮力托起（一次平滑的起伏）
                    float dip = Mathf.Sin(Mathf.Clamp01(_drownT / 0.9f) * Mathf.PI) * 0.34f;
                    // 惯性前滑逐渐衰减
                    float drift = 0.9f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_drownT / 0.85f));
                    // 快浮稳时残留的一点余波，随进度衰减到 0
                    float tail = Mathf.Max(0f, 1f - _drownT);
                    float settleBob = Mathf.Sin(Time.time * 2.1f) * 0.03f * tail * tail;
                    Vector3 fpos = _drownStartPos + _drownDriftDir * drift;
                    fpos.y = Mathf.Lerp(_drownStartY, floatY, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_drownT / 0.7f))) - dip + settleBob;
                    transform.position = fpos;
                    if (_figure != null && _figure.Root != null)
                    {
                        _figure.Root.position = fpos;
                        float pitch = Mathf.Lerp(0f, 86f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_drownT / 0.62f)));
                        float roll = Mathf.Sin(Mathf.Clamp01(_drownT / 0.7f) * Mathf.PI) * 10f * tail;   // 入水时轻微侧倾再回正
                        _figure.Root.rotation = Quaternion.Euler(pitch, _drownYaw, roll);
                    }
                    if (_drownT >= 1f) _drownSettled = true;
                }
                if (_cam != null)
                    _cam.FocusPoint = transform.position + _drownDriftDir * 0.78f + Vector3.up * 0.38f;
                HoldingBreath = false;
                HorizontalSpeed = 0f;
                IsGrounded = false;
                Mode = MoveMode.Air;
                return;
            }

            if (transform.position.y < KillY)
            {
                if (GameDirector.I != null) GameDirector.I.OnVoidFall();
                return;
            }

            bool canInput = InputEnabled && !Frozen && GameDirector.I != null && GameDirector.I.AcceptsGameplayInput;

            Vector2 axis = Vector2.zero;
            bool sprint = false;
            bool jumpBtn = false;
            bool crouchBtn = false;

            if (canInput)
            {
                axis = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                if (axis.sqrMagnitude > 1f) axis.Normalize();
                sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                jumpBtn = Input.GetKeyDown(KeyCode.Space);
                crouchBtn = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftAlt);
            }

            // 屏息：按住 Q 站定，感知不再上涨
            HoldingBreath = canInput && Input.GetKey(KeyCode.Q);
            if (HoldingBreath)
            {
                axis = Vector2.zero;
                jumpBtn = false;
                sprint = false;
            }

            // 身高过渡
            bool wantCrouch = crouchBtn || IsClimbing;            _crouchHeld = wantCrouch;
            float targetH = wantCrouch ? _crouchHeight : _standHeight;
            if (Mathf.Abs(_cc.height - targetH) > 0.001f)
            {
                float h = Mathf.MoveTowards(_cc.height, targetH, 4.2f * dt);
                if (h > targetH && !CanStand()) h = _cc.height;
                _cc.height = h;
                _cc.center = new Vector3(0f, h * 0.5f, 0f);
            }

            // 攀爬体积检测
            _climb = ClimbVolume.Find(transform.position + Vector3.up * 0.9f);
            bool climbingNow = false;

            if (_climb != null && jumpBtn && !IsClimbing)
            {
                IsClimbing = true;
            }
            if (IsClimbing && _climb == null) IsClimbing = false;

            if (IsClimbing && _climb != null)
            {
                climbingNow = true;
                _yVel = 0f;
                Vector3 right = _climb.WallRight;
                Vector3 up = Vector3.up;
                float vert = axis.y * ClimbSpeed * 0.85f;
                float lat = axis.x * ClimbSpeed * 0.7f;
                if (canInput && Input.GetKey(KeyCode.Space)) vert = ClimbSpeed;
                if (canInput && crouchBtn) vert = -ClimbSpeed * 0.8f;
                Vector3 move = (up * vert + right * lat) * dt;
                // 贴墙
                move += _climb.Inward * 0.35f * dt;
                _cc.Move(move);
                if (_cam != null) _cam.Yaw += axis.x * 0f;

                _climbSfx += dt;
                if (Mathf.Abs(vert) > 0.05f && _climbSfx > 0.42f)
                {
                    _climbSfx = 0f;
                    if (AudioDirector.I != null) AudioDirector.I.Climb();
                }

                if (transform.position.y >= _climb.MantleY - 0.15f)
                {
                    Vector3 target = _climb.MantlePoint;
                    _cc.enabled = false;
                    transform.position = target;
                    _cc.enabled = true;
                    IsClimbing = false;
                    _climb = null;
                    _yVel = 0f;
                }
                if (canInput && Input.GetKeyDown(KeyCode.S)) IsClimbing = false;

                Mode = MoveMode.Climb;
                HorizontalSpeed = 0f;
                IsGrounded = false;
                UpdateFigure(axis, 0f, true);
                return;
            }

            // 水平移动
            Vector3 wish = Vector3.zero;
            float speed = 0f;
            if (axis.sqrMagnitude > 0.01f)
            {
                float yaw = _cam != null ? _cam.Yaw : transform.eulerAngles.y;
                Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                wish = (fwd * axis.y + right * axis.x).normalized;
                if (_crouchHeld) speed = CrouchSpeed;
                else if (sprint) speed = SprintSpeed;
                else speed = WalkSpeed;
            }

            _push = Vector3.Lerp(_push, Vector3.zero, 1f - Mathf.Exp(-2.8f * dt));
            _vel = Vector3.Lerp(_vel, wish * speed, 1f - Mathf.Exp(-14f * dt));
            HorizontalSpeed = _vel.magnitude;

            IsGrounded = _cc.isGrounded;
            if (IsGrounded && _yVel < 0f) _yVel = -2f;

            if (jumpBtn && IsGrounded && !_crouchHeld && canInput)
            {
                _yVel = JumpSpeed;
                JumpedThisFrame = true;
                IsGrounded = false;
                if (AudioDirector.I != null) AudioDirector.I.Step(false, 0.22f);
            }

            _yVel += Gravity * dt;
            Vector3 motion = _vel + _push + Vector3.up * _yVel;
            _cc.Move(motion * dt);

            // 重落地：从高处掉下来直接回检查点
            if (!_cc.isGrounded)
            {
                if (_wasGrounded) _airPeak = transform.position.y;
                else _airPeak = Mathf.Max(_airPeak, transform.position.y);
                _wasGrounded = false;
            }
            else
            {
                if (!_wasGrounded && _airPeak - transform.position.y > 26f)
                {
                    _wasGrounded = true;
                    _airPeak = transform.position.y;
                    // 天空巨人 / 海之巨人的坠落都交给 AbyssGuard 的专属流程处理，不在这里按重落地结算
                    if (GameDirector.I != null && !GameDirector.I.SkyGiant && !GameDirector.I.SeaGiant) GameDirector.I.OnHeavyFall();
                    return;
                }
                _wasGrounded = true;
                _airPeak = transform.position.y;
            }

            if (_cc.isGrounded && _yVel < -6f)
            {
                if (AudioDirector.I != null && _landGrace <= 0f)
                {
                    AudioDirector.I.Land(Mathf.Clamp01(Mathf.Abs(_yVel) / 18f));
                    if (_cam != null) _cam.Shake(0.12f, 0.22f);
                    if (_figure != null) _figure.LandDip(Mathf.Clamp01(Mathf.Abs(_yVel) / 26f) * 0.11f);
                    _landGrace = 0.2f;
                }
            }
            _landGrace -= dt;

            // 朝向：沿移动方向平滑转身
            if (wish.sqrMagnitude > 0.01f && _figure != null)
            {
                Quaternion targetRot = Quaternion.LookRotation(wish, Vector3.up);
                _figure.Root.rotation = Quaternion.Slerp(_figure.Root.rotation, targetRot, 1f - Mathf.Exp(-11f * dt));
            }

            // 脚步
            float planar = new Vector2(_vel.x, _vel.z).magnitude;
            if (IsGrounded && planar > 0.2f)
            {
                _stepAccum += planar * dt;
                float interval = _crouchHeld ? 2.1f : (sprint ? 2.7f : 1.85f);
                if (_stepAccum > interval)
                {
                    _stepAccum = 0f;
                    if (AudioDirector.I != null) AudioDirector.I.Step(false, _crouchHeld ? 0.13f : 0.26f);
                }
            }
            else _stepAccum = Mathf.Max(0f, _stepAccum - dt * 0.6f);

            // 状态
            if (!IsGrounded) Mode = MoveMode.Air;
            else if (_crouchHeld) Mode = planar > 0.25f ? MoveMode.CrouchWalk : MoveMode.CrouchIdle;
            else if (planar > 5.0f) Mode = MoveMode.Sprint;
            else if (planar > 0.25f) Mode = MoveMode.Walk;
            else Mode = MoveMode.Idle;

            UpdateFigure(axis, planar, climbingNow);

            if (_cam != null)
            {
                _cam.FollowSpeed = sprint && planar > 4f ? 1f : 0f;
            }
        }

        bool CanStand()
        {
            Vector3 p = transform.position + Vector3.up * (_cc.height * 0.5f);
            return !Physics.CheckCapsule(p + Vector3.up * 0.1f, transform.position + Vector3.up * (_standHeight - 0.1f), _cc.radius * 0.95f, ~((1 << 10) | (1 << 8) | (1 << 9)));
        }

        void UpdateFigure(Vector2 axis, float planar, bool climbing)
        {
            if (_figure == null) return;
            float rate = climbing ? 0.7f : planar / 3.2f;
            float verticalSpeed = _scriptedFall ? _scriptedVel.y : _yVel;
            _figure.Animate(transform.position, rate, _crouchHeld, IsGrounded || climbing, Time.deltaTime, verticalSpeed);
        }

        public void RespawnAtCheckpoint()
        {
            Teleport(_spawnPos, _spawnYaw, true);
        }
    }
}
