using UnityEngine;

namespace Silence
{
    /// <summary>第三人称相机：越肩、碰撞、过场接管、震屏。</summary>
    public class PlayerCamera : MonoBehaviour
    {
        public static PlayerCamera I;

        public Camera Cam;
        public Transform Target;
        public float Yaw;
        public float Pitch = 13f;
        public float Distance = 4.6f;
        public float BaseFov = 62f;
        public float FollowSpeed;

        public bool Cinematic;
        public Vector3 CinePos;
        public Vector3 CineLook;
        public float CineFov = 42f;
        public float CineDamp = 5f;
        public bool CineOrthoLook;

        public float LookSensitivity = 2.4f;
        /// <summary>镜头允许的最低高度（沼泽 / 海水表面以上）；天空巨人等无底场景为很小的值。</summary>
        public float FloorY = -9999f;
        /// <summary>溺水镜头：把焦点缓慢移到漂浮的身体上，距离收近一点，不再从头顶直上往下看。</summary>
        public bool FocusOnWater;
        public Vector3 FocusPoint;
        public float FocusDistance = 3.8f;

        Vector3 _pivot;
        bool _pivotInit;
        float _shakeAmp;
        float _shakeTime;
        float _shakeSeed;
        float _fovVel;
        Vector3 _camPos;
        Quaternion _camRot;
        float _cinematicBlend;
        float _curDist = 4.6f;
        float _lastDist = 4.6f;

        void Awake()
        {
            I = this;
        }

        public void SetYaw(float yaw)
        {
            Yaw = yaw;
            _pivotInit = false;
        }

        public void Shake(float amp, float time)
        {
            _shakeAmp = Mathf.Max(_shakeAmp, amp);
            _shakeTime = Mathf.Max(_shakeTime, time);
        }

        public void SnapToPlayer()
        {
            if (Target == null) return;
            FocusOnWater = false;
            _pivot = Target.position + Vector3.up * 1.62f;
            _pivotInit = true;
            _curDist = Distance;
            _lastDist = Distance;
            // 连相机位置一起瞬间对齐，避免从过场机位「飞」回来时穿进墙里
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            _camPos = _pivot + rot * Vector3.back * Distance + Vector3.up * 0.12f;
            _camRot = rot;
        }

        /// <summary>过场硬切：立即把相机放到指定位置，不做插值。</summary>
        public void CineSnap(Vector3 pos, Vector3 look, float fov)
        {
            Cinematic = true;
            CinePos = pos;
            CineLook = look;
            CineFov = fov;
            _camPos = pos;
            if ((look - pos).sqrMagnitude > 0.0001f)
                _camRot = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
            _cinematicBlend = 1f;
            _fovVel = 0f;
            Cam.fieldOfView = fov;
            Cam.transform.position = _camPos;
            Cam.transform.rotation = _camRot;
        }

        void LateUpdate()
        {
            if (Cam == null) return;

            bool canLook = !Cinematic && Cursor.lockState == CursorLockMode.Locked
                && GameDirector.I != null && GameDirector.I.AcceptsGameplayInput;

            if (canLook)
            {
                Yaw += Input.GetAxisRaw("Mouse X") * LookSensitivity;
                Pitch -= Input.GetAxisRaw("Mouse Y") * LookSensitivity;
                Pitch = Mathf.Clamp(Pitch, -32f, 68f);
            }

            float dt = Time.unscaledDeltaTime;

            if (FocusOnWater && !Cinematic)
                Pitch = Mathf.MoveTowards(Pitch, Mathf.Clamp(Pitch, 10f, 30f), dt * 26f);

            if (Cinematic)
            {
                _cinematicBlend = Mathf.MoveTowards(_cinematicBlend, 1f, dt * 6f);
                float k = 1f - Mathf.Exp(-CineDamp * dt);
                Vector3 wantPos = CinePos;
                Quaternion wantRot = CineLook.sqrMagnitude > 0.0001f
                    ? Quaternion.LookRotation((CineLook - wantPos).normalized, Vector3.up)
                    : _camRot;

                if (_cinematicBlend < 0.999f && _camPos != Vector3.zero)
                {
                    _camPos = Vector3.Lerp(_camPos, wantPos, k);
                    _camRot = Quaternion.Slerp(_camRot, wantRot, k);
                }
                else
                {
                    _camPos = wantPos;
                    _camRot = wantRot;
                }
                Cam.transform.position = _camPos;
                Cam.transform.rotation = _camRot;
                Cam.fieldOfView = Mathf.SmoothDamp(Cam.fieldOfView, CineFov, ref _fovVel, 0.35f, Mathf.Infinity, dt);
                return;
            }

            _cinematicBlend = 0f;

            if (Target == null) return;

            Vector3 pivotTarget = FocusOnWater
                ? FocusPoint
                : Target.position + Vector3.up * (1.62f - (PlayerController.I != null && PlayerController.I.Mode == MoveMode.CrouchWalk ? 0.35f : 0f));
            if (!_pivotInit)
            {
                _pivot = pivotTarget;
                _pivotInit = true;
            }
            else
            {
                float follow = 1f - Mathf.Exp(-16f * dt);
                _pivot = Vector3.Lerp(_pivot, pivotTarget, follow);
            }

            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 back = rot * Vector3.back;
            int mask = ~((1 << 10) | (1 << 8) | (1 << 9) | (1 << 2));

            // 相机避障：
            // 1) 从头部沿后退方向打球形射线，撞到墙/顶/地板就把距离收短；
            // 2) 收紧要快（绝不穿墙一帧），离开遮挡后再慢慢拉回原距离；
            // 3) 若目标位置仍与墙体相交，再向枢轴收一点兜底。
            float maxDist = FocusOnWater ? FocusDistance : Distance;
            float want = maxDist;
            RaycastHit hit;
            if (Physics.SphereCast(_pivot, 0.30f, back, out hit, maxDist, mask, QueryTriggerInteraction.Ignore))
                want = Mathf.Clamp(hit.distance - 0.06f, 0.8f, maxDist);

            bool shrinking = want < _curDist;
            if (shrinking) _curDist = Mathf.MoveTowards(_curDist, want, 60f * dt);
            else _curDist = Mathf.MoveTowards(_curDist, want, 2.8f * dt);

            Vector3 desired = _pivot + back * _curDist + Vector3.up * 0.12f;
            // 只有进入巨人体内后才限制贴地（掌心外的出生平台高度比体内水面低得多）
            if (GameState.InsideBody && desired.y < FloorY) desired.y = FloorY;
            for (int i = 0; i < 2; i++)
            {
                if (!Physics.CheckSphere(desired, 0.24f, mask, QueryTriggerInteraction.Ignore)) break;
                _curDist = Mathf.Max(0.7f, _curDist * 0.62f);
                desired = _pivot + back * _curDist + Vector3.up * 0.10f;
            }

            float posK = 1f - Mathf.Exp(-26f * dt);
            if (shrinking || _curDist < _lastDist - 0.001f) posK = 1f;   // 收紧时立刻跟上，避免慢半拍穿过墙体
            _lastDist = _curDist;
            _camPos = Vector3.Lerp(_camPos, desired, posK);
            if (GameState.InsideBody && _camPos.y < FloorY) _camPos.y = FloorY;
            _camRot = rot;

            // 震屏
            if (_shakeTime > 0f)
            {
                _shakeTime -= dt;
                float a = _shakeAmp * Mathf.Clamp01(_shakeTime * 3.2f);
                _shakeSeed += dt * 47f;
                Vector3 off = new Vector3(
                    Mathf.PerlinNoise(_shakeSeed, 0.3f) - 0.5f,
                    Mathf.PerlinNoise(0.7f, _shakeSeed) - 0.5f,
                    0f) * a;
                _camPos += _camRot * off;
                if (_shakeTime <= 0f) _shakeAmp = 0f;
            }

            Cam.transform.position = _camPos;
            Cam.transform.rotation = _camRot;

            float targetFov = BaseFov + FollowSpeed * 5f;
            Cam.fieldOfView = Mathf.SmoothDamp(Cam.fieldOfView, targetFov, ref _fovVel, 0.25f, Mathf.Infinity, dt);
        }
    }
}
