using UnityEngine;

namespace Silence
{
    /// <summary>运行时入口：不修改场景文件，Play 即接管。</summary>
    public static class Bootstrap
    {
        static bool _started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_started) return;
            _started = true;

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            QualitySettings.shadowDistance = 260f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.antiAliasing = 4;
            QualitySettings.pixelLightCount = 6;
            QualitySettings.softParticles = true;
            QualitySettings.lodBias = 2f;

            // 关掉模板场景自带的相机与灯光，一切由 GameDirector 生成
            Camera[] cams = UnityEngine.Object.FindObjectsOfType<Camera>();
            for (int i = 0; i < cams.Length; i++)
                if (cams[i] != null) cams[i].gameObject.SetActive(false);

            Light[] lights = UnityEngine.Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
                if (lights[i] != null) lights[i].gameObject.SetActive(false);

            GameObject root = new GameObject("[Silence Outside]");
            UnityEngine.Object.DontDestroyOnLoad(root);
            root.AddComponent<GameDirector>();
        }
    }
}
