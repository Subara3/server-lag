using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PingGame
{
    [Serializable]
    public class AudienceRow
    {
        public int place;
        public string name = "";
        public int ping;
        public float seconds;
        public bool highlighted;
    }

    [Serializable]
    public class AudienceState
    {
        public string mode = "idle";
        public bool paused;
        public int ping;
        public float drink;
        public int seconds;
        public int deliveries;
        public string rankName = "";
        public int resultRank;
        public int runsToday;
        public string nextToBeat = "";
        public AudienceRow[] rows = Array.Empty<AudienceRow>();

        public static AudienceState Build(Leaderboard board, string today, GameState state, bool isDemo, bool paused,
            int ping, int clearedPing, float lastDeliveryTime, int crashes, float drink, float timeLeft, int deliveries,
            RunRecord lastRun, int rank)
        {
            List<RunRecord> todayRecords = new List<RunRecord>();
            if (board?.records != null)
            {
                foreach (RunRecord record in board.records)
                {
                    if (record != null && record.date == today) todayRecords.Add(record);
                }
            }
            todayRecords.Sort(Leaderboard.Compare);

            AudienceState view = new AudienceState { paused = paused, runsToday = todayRecords.Count };
            int count = Math.Min(8, todayRecords.Count);
            view.rows = new AudienceRow[count];
            for (int i = 0; i < count; i++)
            {
                RunRecord record = todayRecords[i];
                view.rows[i] = new AudienceRow
                {
                    place = i + 1,
                    name = DisplayName(record),
                    ping = record.ping,
                    seconds = record.seconds,
                    highlighted = lastRun != null && (record == lastRun || lastRun.number > 0 && record.number == lastRun.number)
                };
            }

            if (isDemo || state == GameState.Title) return view;
            if (state == GameState.Playing)
            {
                view.mode = "playing";
                view.ping = ping;
                view.drink = Mathf.Clamp(drink, 0f, 100f);
                view.seconds = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
                view.deliveries = deliveries;
                view.nextToBeat = NextToBeat(todayRecords, clearedPing, lastDeliveryTime, crashes);
            }
            else if (state == GameState.Over)
            {
                view.mode = "result";
                if (lastRun != null)
                {
                    view.ping = lastRun.ping;
                    view.rankName = Hud.RankName(lastRun.ping);
                    view.resultRank = rank;
                }
            }
            return view;
        }

        static string DisplayName(RunRecord record)
        {
            return string.IsNullOrEmpty(record.name) ? "#" + record.number.ToString(CultureInfo.InvariantCulture) : record.name;
        }

        static string NextToBeat(List<RunRecord> records, int clearedPing, float lastDeliveryTime, int crashes)
        {
            if (records.Count == 0) return "FIRST RUN OF THE DAY";
            RunRecord current = new RunRecord { ping = clearedPing, seconds = lastDeliveryTime, crashes = crashes };
            for (int i = records.Count - 1; i >= 0; i--)
            {
                RunRecord record = records[i];
                if (Leaderboard.Compare(current, record) >= 0)
                {
                    return "NEXT TO BEAT: " + DisplayName(record) + " - PING " + record.ping.ToString(CultureInfo.InvariantCulture);
                }
            }
            return "NEW BEST TODAY";
        }
    }
}
