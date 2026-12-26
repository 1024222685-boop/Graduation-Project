using System.Collections.Generic;
using UnityEngine;

namespace Silence
{
    public enum StageId
    {
        None = 0,
        Prologue = 1,
        Act1_1 = 11, Act1_2 = 12, Act1_3 = 13, Act1_4 = 14, Act1_5 = 15, Act1_6 = 16,
        // 第二幕·海之巨人（ADRIFT 六关）
        Act2_1 = 41, Act2_2 = 42, Act2_3 = 43, Act2_4 = 44, Act2_5 = 45, Act2_6 = 46,
        // 第三幕·天空巨人（沿用原天空巨人的数值，旧存档仍可读取）
        Act3_1 = 21, Act3_2 = 22, Act3_3 = 23, Act3_4 = 24, Act3_5 = 25, Act3_6 = 26, Act3_7 = 27, Act3_8 = 28,
        Ending = 3,
        Complete = 4
    }

    /// <summary>全局进度：字母、检查点、门锁状态。</summary>
    public static class GameState
    {
        public static bool HasSave;
        public static StageId Stage = StageId.None;
        public static StageId Checkpoint = StageId.None;

        /// <summary>是否已经进入巨人体内：只有进入之后警戒（感知）才开始累积、警戒条才显示。</summary>
        public static bool InsideBody;

        public static readonly List<char> Letters = new List<char>();
        /// <summary>已经拾取过的石板编号（如 "1:0" = 第一幕第 1 块），避免同一块石板被重复生成/重复计数。</summary>
        public static readonly HashSet<string> CollectedTablets = new HashSet<string>();
        public const string Act1Letters = "TWHAC";
        public const string Act2Letters = "DFARIT";
        public const string Act3Letters = "EUXGSIOU";
        public static bool WordSolved1;
        public static bool WordSolved2;
        public static bool WordSolved3;

        public static int PerceptionDeaths;
        public static float PlaySeconds;

        /// <summary>生命值（0~100）：窒息失败 -20%，摔落失败 -25%，警戒条满失败 -30%；扣光则从当前巨人的第一关重来。</summary>
        public static float Hp = 100f;
        /// <summary>窒息值（0~100）：持续按住 Q 屏息时上涨，涨满即窒息失败。</summary>
        public static float Suffocation;

        public static int Act
        {
            get
            {
                int v = (int)Stage;
                if (v >= 41 && v <= 46) return 2;
                if (v >= 21 && v <= 28) return 3;
                return 1;
            }
        }

        public static string StageLettersFor(int act)
        {
            return act == 2 ? Act2Letters : (act == 3 ? Act3Letters : Act1Letters);
        }

        public static string TargetWord
        {
            get
            {
                int a = Act;
                return a == 2 ? "ADRIFT" : (a == 3 ? "EXIGUOUS" : "WATCH");
            }
        }

        public static void ResetAll()
        {
            Stage = StageId.Prologue;
            Checkpoint = StageId.Prologue;
            InsideBody = false;
            Letters.Clear();
            CollectedTablets.Clear();
            WordSolved1 = false;
            WordSolved2 = false;
            WordSolved3 = false;
            PerceptionDeaths = 0;
            PlaySeconds = 0f;
            Hp = 100f;
            Suffocation = 0f;
            HasSave = false;
        }

        public static bool Has(char c)
        {
            for (int i = 0; i < Letters.Count; i++)
                if (Letters[i] == c) return true;
            return false;
        }

        /// <summary>允许重复字母（例如 EXIGUOUS 里的两个 U）。</summary>
        public static bool AddLetter(char c)
        {
            Letters.Add(c);
            return true;
        }

        /// <summary>已收集的石板能拼出目标词里的多少个字母（按重数匹配）。</summary>
        public static int MatchCount(string word)
        {
            List<char> pool = new List<char>(Letters);
            int n = 0;
            for (int i = 0; i < word.Length; i++)
            {
                for (int k = 0; k < pool.Count; k++)
                {
                    if (pool[k] == word[i])
                    {
                        pool.RemoveAt(k);
                        n++;
                        break;
                    }
                }
            }
            return n;
        }

        public static void ClearLetters()
        {
            Letters.Clear();
            CollectedTablets.Clear();
        }

        // ---------- 石板（按关卡编号唯一） ----------

        public static string TabletKey(int act, int stage) { return act + ":" + stage; }

        public static bool HasTablet(string key)
        {
            return !string.IsNullOrEmpty(key) && CollectedTablets.Contains(key);
        }

        public static bool MarkTablet(string key)
        {
            return !string.IsNullOrEmpty(key) && CollectedTablets.Add(key);
        }

        public static string TabletsToSave()
        {
            if (CollectedTablets.Count == 0) return "";
            List<string> list = new List<string>(CollectedTablets);
            list.Sort();
            return string.Join(",", list.ToArray());
        }

        public static void LoadTablets(string data)
        {
            CollectedTablets.Clear();
            if (string.IsNullOrEmpty(data)) return;
            string[] parts = data.Split(',');
            for (int i = 0; i < parts.Length; i++)
                if (!string.IsNullOrEmpty(parts[i])) CollectedTablets.Add(parts[i]);
        }

        /// <summary>兼容旧存档（只有字母串）：把字母按顺序分配到对应关卡的石板上，并丢掉多余的重复字母。</summary>
        public static void RebuildTabletsFromLetters(string letters)
        {
            CollectedTablets.Clear();
            if (string.IsNullOrEmpty(letters)) return;
            int act = Act;
            string stageLetters = StageLettersFor(act);
            for (int i = 0; i < letters.Length; i++)
            {
                char c = letters[i];
                for (int k = 0; k < stageLetters.Length; k++)
                {
                    if (stageLetters[k] == c && !CollectedTablets.Contains(TabletKey(act, k)))
                    {
                        CollectedTablets.Add(TabletKey(act, k));
                        break;
                    }
                }
            }
        }

        /// <summary>由已拾取石板反推当前幕的字母列表（去掉重复字母，保持关卡顺序）。</summary>
        public static void RebuildLettersFromTablets()
        {
            Letters.Clear();
            int act = Act;
            string stageLetters = StageLettersFor(act);
            for (int k = 0; k < stageLetters.Length; k++)
                if (CollectedTablets.Contains(TabletKey(act, k))) Letters.Add(stageLetters[k]);
        }

        public static int LetterCountFor(string word, List<char> pool)
        {
            int n = 0;
            for (int i = 0; i < pool.Count; i++)
                if (word.IndexOf(pool[i]) >= 0) n++;
            return n;
        }
    }
}
