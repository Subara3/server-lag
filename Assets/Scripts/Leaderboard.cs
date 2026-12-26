using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace PingGame
{
    /// <summary>1回遊んだ結果。</summary>
    [Serializable]
    public class RunRecord
    {
        /// <summary>通し番号（成績カードに「run #17」と出す）。</summary>
        public int number;
        /// <summary>順位表に入った人が入れた名前（英大文字と数字、6文字まで）。入れていなければ空。</summary>
        public string name = "";
        /// <summary>最後に届けたときのping。1杯も届けていなければ0。</summary>
        public int ping;
        /// <summary>最後に届けたのが開始から何秒後か。</summary>
        public float seconds;
        public int crashes;
        public int knocked;
        /// <summary>始めてから終わるまでの秒数（ブースの回転を見るのに使う）。古い記録では0。</summary>
        public float duration;
        /// <summary>遊んだ日（yyyy-MM-dd）。順位は同じ日の中でつける。</summary>
        public string date;
    }

    /// <summary>
    /// この機械に残す順位表。届けたpingが高いほど上、同じpingなら早く届けたほうが上。
    /// 全部届けた人どうしでも、速さで順位がつく。
    /// </summary>
    [Serializable]
    public class Leaderboard
    {
        const int Limit = 500;

        /// <summary>false にすると、ファイルの読み書きをしない（自動テスト用）。</summary>
        public static bool Persist = true;

        public List<RunRecord> records = new List<RunRecord>();
        public int lastNumber;

        public static string Today => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        static string FilePath => Path.Combine(Application.persistentDataPath, "ranking.json");

        /// <summary>a が上なら負、b が上なら正。</summary>
        public static int Compare(RunRecord a, RunRecord b)
        {
            if (a.ping != b.ping) return b.ping.CompareTo(a.ping);
            if (Math.Abs(a.seconds - b.seconds) > 0.0005f) return a.seconds.CompareTo(b.seconds);
            return a.crashes.CompareTo(b.crashes);
        }

        /// <summary>結果を足して通し番号をつけ、その日の中での順位（1が1位）を返す。</summary>
        public int Add(RunRecord record)
        {
            record.number = ++lastNumber;
            records.Add(record);
            records.Sort(Compare);
            if (records.Count > Limit) records.RemoveRange(Limit, records.Count - Limit);
            return RankOf(record);
        }

        public int RankOf(RunRecord record)
        {
            int rank = 1;
            foreach (RunRecord other in records)
            {
                if (other != record && other.date == record.date && Compare(other, record) < 0) rank++;
            }
            return rank;
        }

        public int CountOn(string date)
        {
            int count = 0;
            foreach (RunRecord record in records)
            {
                if (record.date == date) count++;
            }
            return count;
        }

        /// <summary>その日の上位。</summary>
        public List<RunRecord> Top(string date, int count)
        {
            List<RunRecord> top = new List<RunRecord>();
            foreach (RunRecord record in records)
            {
                if (record.date != date) continue;
                top.Add(record);
                if (top.Count >= count) break;
            }
            return top;
        }

        /// <summary>その日のまとめ（ブースの担当者向け）。</summary>
        public class DayStats
        {
            public int runs;
            /// <summary>1回の平均の長さ（秒）。長さの分かる記録が無ければ0。</summary>
            public float averageDuration;
            /// <summary>届けたpingの段階ごとの回数。0番目は「1杯も届けていない」。</summary>
            public int[] byLevel;
            /// <summary>いちばん多い段階の回数（棒の長さをそろえるのに使う）。</summary>
            public int peak;
        }

        /// <param name="date">集計する日（Today と同じ yyyy-MM-dd の形）。</param>
        /// <param name="pings">pingの段階（GameTuning.pings）。</param>
        public DayStats StatsOn(string date, int[] pings)
        {
            DayStats stats = new DayStats { byLevel = new int[pings.Length + 1] };
            float total = 0f;
            int timed = 0;
            foreach (RunRecord record in records)
            {
                if (record.date != date) continue;
                stats.runs++;
                if (record.duration > 0f)
                {
                    total += record.duration;
                    timed++;
                }
                int level = 0;
                for (int i = 0; i < pings.Length; i++)
                {
                    if (record.ping >= pings[i]) level = i + 1;
                }
                stats.byLevel[level]++;
            }
            stats.averageDuration = timed > 0 ? total / timed : 0f;
            foreach (int count in stats.byLevel) stats.peak = Math.Max(stats.peak, count);
            return stats;
        }

        public static Leaderboard Load()
        {
            if (Persist)
            {
                try
                {
                    if (File.Exists(FilePath))
                    {
                        Leaderboard loaded = JsonUtility.FromJson<Leaderboard>(File.ReadAllText(FilePath));
                        if (loaded != null && loaded.records != null)
                        {
                            loaded.records.Sort(Compare);
                            return loaded;
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Ranking file could not be read: " + e.Message);
                }
            }
            return new Leaderboard();
        }

        public void Save()
        {
            if (!Persist) return;
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(this));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Ranking file could not be written: " + e.Message);
            }
        }
    }
}
