using System.IO;
using UnityEngine;

namespace Silence
{
    /// <summary>存档数据：进度、位置、已拾取石板。</summary>
    [System.Serializable]
    public class SaveData
    {
        public int version = 1;
        public int stage = 1;
        public int checkpoint = 1;
        public float px, py, pz;
        public float yaw;
        public string letters = "";
        public string tablets = "";
        public bool word1, word2, word3;
        public bool insideBody;
        public int deaths;
        public float playSeconds;
        public string savedAt = "";
        public string label = "";
        public bool manual;
    }

    /// <summary>
    /// 本地存档：写入 Application.persistentDataPath。
    /// 编辑器里结束 Play 再开始也会保留，因此不会每次都从头开始。
    /// </summary>
    public static class SaveSystem
    {
        const string FileName = "silence_save.json";

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        public static bool HasSave
        {
            get { return File.Exists(FilePath); }
        }

        public static void Save(SaveData d)
        {
            if (d == null) return;
            try
            {
                d.savedAt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                File.WriteAllText(FilePath, JsonUtility.ToJson(d, true));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Silence] 存档写入失败: " + e.Message);
            }
        }

        public static SaveData Load()
        {
            if (!File.Exists(FilePath)) return null;
            try
            {
                SaveData d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (d == null || d.version <= 0) return null;
                return d;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Silence] 存档读取失败: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch { }
        }

        public static string Describe(SaveData d)
        {
            if (d == null) return "没有可用的存档";
            string where;
            int v = d.stage;
            if (v >= 41 && v <= 46) where = "第二幕 · 海之巨人 · 第 " + (v - 40) + " 关";
            else if (v >= 21 && v <= 28) where = "第三幕 · 天空巨人 · 第 " + (v - 20) + " 关";
            else if (v >= 11 && v <= 16) where = "第一幕 · 地面巨人 · 第 " + (v - 10) + " 节";
            else if (v == (int)StageId.Ending || v == (int)StageId.Complete) where = "终章";
            else where = "序章 · 埃德加宅";
            string tail = string.IsNullOrEmpty(d.savedAt) ? "" : "    " + d.savedAt;
            return where + tail;
        }
    }

    /// <summary>设置项（PlayerPrefs 持久化）：灵敏度、主音量、视野。</summary>
    public static class GameSettings
    {
        public static float Sensitivity = 2.4f;
        public static float Volume = 1f;
        public static float Fov = 62f;

        public static void Load()
        {
            Sensitivity = PlayerPrefs.GetFloat("so_sens", 2.4f);
            Volume = PlayerPrefs.GetFloat("so_vol", 1f);
            Fov = PlayerPrefs.GetFloat("so_fov", 62f);
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("so_sens", Sensitivity);
            PlayerPrefs.SetFloat("so_vol", Volume);
            PlayerPrefs.SetFloat("so_fov", Fov);
            PlayerPrefs.Save();
        }

        public static void ResetDefaults()
        {
            Sensitivity = 2.4f;
            Volume = 1f;
            Fov = 62f;
        }

        public static void Apply()
        {
            if (PlayerCamera.I != null)
            {
                PlayerCamera.I.LookSensitivity = Sensitivity;
                PlayerCamera.I.BaseFov = Fov;
            }
            if (AudioDirector.I != null) AudioDirector.I.Master = Volume;
        }
    }
}
