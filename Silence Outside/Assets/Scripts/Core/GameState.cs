using System.Collections.Generic;
using UnityEngine;

namespace Silence
{
    public enum StageId
    {
        None = 0,
        Prologue = 1,
        Act1_1 = 11, Act1_2 = 12, Act1_3 = 13, Act1_4 = 14, Act1_5 = 15, Act1_6 = 16,
        Act2_1 = 21, Act2_2 = 22, Act2_3 = 23, Act2_4 = 24, Act2_5 = 25, Act2_6 = 26, Act2_7 = 27, Act2_8 = 28,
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
        public static bool WordSolved1;
        public static bool WordSolved2;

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
                if (v >= 21 && v <= 28) return 2;
                return 1;
            }
        }

        public static string TargetWord { get { return Act == 2 ? "EXIGUOUS" : "WATCH"; } }

        public static void ResetAll()
        {
            Stage = StageId.Prologue;
            Checkpoint = StageId.Prologue;
            InsideBody = false;
            Letters.Clear();
            WordSolved1 = false;
            WordSolved2 = false;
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
