using UnityEngine;

namespace Silence
{
    /// <summary>
    /// 窒息条：在巨人体内持续按住 Q 屏息会让窒息条上涨，涨满即窒息失败（扣 20% 生命）；
    /// 松开后很快回落。
    /// </summary>
    public class Vitals : MonoBehaviour
    {
        public static Vitals I;

        public const float FillSeconds = 6f;    // 连续屏息 6 秒窒息条涨满
        public const float RecoverRate = 38f;   // 每秒回落

        bool _failing;

        void Awake()
        {
            I = this;
        }

        public void ResetState()
        {
            _failing = false;
            GameState.Suffocation = 0f;
        }

        void Update()
        {
            GameDirector d = GameDirector.I;
            PlayerController p = PlayerController.I;
            if (d == null || p == null) return;

            if (!d.AcceptsGameplayInput || !GameState.InsideBody)
            {
                GameState.Suffocation = Mathf.Max(0f, GameState.Suffocation - RecoverRate * Time.deltaTime);
                _failing = false;
                return;
            }

            if (p.HoldingBreath) GameState.Suffocation += Time.deltaTime * (100f / FillSeconds);
            else GameState.Suffocation -= RecoverRate * Time.deltaTime;
            GameState.Suffocation = Mathf.Clamp(GameState.Suffocation, 0f, 100f);

            if (GameState.Suffocation >= 100f && !_failing)
            {
                _failing = true;
                d.OnSuffocate();
            }
            if (GameState.Suffocation <= 5f) _failing = false;
        }
    }
}
