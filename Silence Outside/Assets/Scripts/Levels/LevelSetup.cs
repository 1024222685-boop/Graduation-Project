using UnityEngine;

namespace Silence
{
    /// <summary>关卡公共数据：出生点与幕间卡。</summary>
    public class LevelSetup : MonoBehaviour
    {
        public Vector3 Spawn;
        public float SpawnYaw;
        public ColossusRig Rig;
    }

    public static class ActBreaker
    {
        public static void BreakCard(GameDirector d, int act)
        {
            if (act == 1)
                HUD.I.StartCoroutine(HUD.I.TitleCard("第 一 幕", "地 面 巨 人", "五块石板 · 一个词", 2.2f));
            else if (act == 2)
                HUD.I.StartCoroutine(HUD.I.TitleCard("第 二 幕", "海 之 巨 人", "六块石板 · 一个词", 2.2f));
            else
                HUD.I.StartCoroutine(HUD.I.TitleCard("第 三 幕", "天 空 巨 人", "八块石板 · 一个词", 2.2f));
        }
    }
}
