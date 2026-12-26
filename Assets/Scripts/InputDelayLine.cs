using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 入力を時刻つきで記録し、ping分だけ古い入力を返す。
    /// 先頭の要素が「いま体に反映されている入力」で、それより後ろはまだ届いていない入力。
    /// </summary>
    public sealed class InputDelayLine
    {
        public readonly struct Entry
        {
            public readonly float Time;
            public readonly Vector2 Dir;

            public Entry(float time, Vector2 dir)
            {
                Time = time;
                Dir = dir;
            }
        }

        readonly List<Entry> log = new List<Entry>();

        public InputDelayLine()
        {
            Reset();
        }

        public int Count => log.Count;
        public Entry this[int index] => log[index];

        public void Reset()
        {
            log.Clear();
            log.Add(new Entry(float.NegativeInfinity, Vector2.zero));
        }

        /// <summary>入力が前回から変わったときだけ記録する。</summary>
        public void Record(float now, Vector2 dir)
        {
            if ((log[log.Count - 1].Dir - dir).sqrMagnitude < 1e-6f) return;
            log.Add(new Entry(now, dir));
        }

        /// <summary>
        /// delaySeconds前の時点で押されていた入力を返す。届き終わった古い入力は捨てる。
        /// pingが急に増えて該当する記録が無いときは、直前に反映していた入力を続ける。
        /// </summary>
        public Vector2 Sample(float now, float delaySeconds)
        {
            float at = now - delaySeconds;
            while (log.Count > 1 && log[1].Time <= at) log.RemoveAt(0);
            return log[0].Dir;
        }

        /// <summary>
        /// まだ届いていない入力がすべて反映されたときの移動量（速さ1あたり）。
        /// 「手元の位置」を出すのに使う。
        /// </summary>
        public Vector2 Pending(float now, float delaySeconds)
        {
            float at = now - delaySeconds;
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < log.Count; i++)
            {
                float from = i == 0 ? at : Mathf.Max(log[i].Time, at);
                float to = i + 1 < log.Count ? log[i + 1].Time : now;
                if (to > from) sum += log[i].Dir * (to - from);
            }
            return sum;
        }
    }
}
