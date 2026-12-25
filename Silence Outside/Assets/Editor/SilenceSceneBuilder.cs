#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Silence.EditorTools
{
    /// <summary>
    /// 生成可直接打开的主场景。游戏内容仍然是运行时程序化搭建的，
    /// 这里只负责给出一个干净的入口场景并写入 Build Settings。
    /// </summary>
    public static class SilenceSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/SilenceOutside.scene";

        [MenuItem("Silence Outside/生成主场景并写入 Build Settings")]
        public static void BuildScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            UnityEngine.SceneManagement.Scene scene =
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject marker = new GameObject("[Silence Outside]");
            marker.transform.position = Vector3.zero;
            GameObject note = new GameObject("运行时世界由 Bootstrap 生成");
            note.transform.SetParent(marker.transform, false);

            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
            {
                Debug.LogError("[Silence Outside] 场景保存失败：" + ScenePath);
                return;
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            PlayerSettings.productName = "Silence Outside";
            PlayerSettings.companyName = "Silence Studio";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Silence Outside] 已生成场景并写入 Build Settings：" + ScenePath);
        }
    }
}
#endif
