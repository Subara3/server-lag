using JetBrains.Annotations;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 自動で操作する係。難しさを数字で確かめるテストと、紹介用の映像づくりに使う（遊ぶ人の代わりにはならない）。
    /// 届け先へまっすぐ向かい、近くの人や箱をよける。
    /// foresight が 0 のときは「いま体がある場所」から舵を切る（遅れを考えない人）。
    /// 1 のときは「送った入力が全部届いたときの場所」から舵を切る（遅れを読める人）。
    /// </summary>
    // The knobs are public for callers outside the solution: the video capture test in Tools/video sets them.
    [PublicAPI]
    public class Bot
    {
        public float foresight = 1f;
        /// <summary>よけ始める距離（メートル）。</summary>
        public float lookAhead = 3.5f;
        /// <summary>この幅より近くを通りそうな物をよける（メートル）。</summary>
        public float clearance = 1.4f;
        /// <summary>舵を切り直す間隔（秒）。人が見てから手が動くまでの遅れにあたる。0なら毎フレーム。</summary>
        public float reaction;

        readonly Game game;
        Vector2 held;
        float nextDecision;

        public Bot(Game owner)
        {
            game = owner;
        }

        /// <summary>進みたい向き（世界の向き、長さ1まで）。Game.Autopilot に渡す。</summary>
        public Vector2 Steer()
        {
            if (game.State != GameState.Playing) return Vector2.zero;
            if (reaction <= 0f) return Decide();
            if (Time.time >= nextDecision)
            {
                held = Decide();
                nextDecision = Time.time + reaction;
            }
            return held;
        }

        Vector2 Decide()
        {
            Vector3 body = game.Player.transform.position;
            Vector2 pending = game.Delay.Pending(Time.time, game.PingSeconds) * game.tuning.moveSpeed;
            Vector3 from = body + new Vector3(pending.x, 0f, pending.y) * foresight;

            Vector3 to = game.TargetPoint - from;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance < 0.4f) return Vector2.zero;
            Vector3 direction = to / distance;

            Vector3 steer = direction;
            foreach (GameObject obstacle in game.Arena.Obstacles)
            {
                if (obstacle == null) continue;
                steer += Avoid(from, direction, obstacle.transform.position, distance);
                // ワープの予告が出ている人は、行き先もよける
                Warper warper = obstacle.GetComponent<Warper>();
                if (warper != null && warper.IsTelegraphing) steer += Avoid(from, direction, warper.Destination, distance);
            }
            steer.y = 0f;
            if (steer.sqrMagnitude < 0.0001f) steer = direction;
            steer.Normalize();
            return new Vector2(steer.x, steer.z);
        }

        Vector3 Avoid(Vector3 from, Vector3 direction, Vector3 thing, float distanceToTarget)
        {
            Vector3 offset = thing - from;
            offset.y = 0f;
            float ahead = Vector3.Dot(offset, direction);
            // 後ろにある物、遠い物、届け先より向こうにある物は気にしない
            if (ahead < -0.5f || ahead > lookAhead || ahead > distanceToTarget + 0.5f) return Vector3.zero;
            Vector3 side = offset - direction * ahead;
            float gap = side.magnitude;
            if (gap > clearance) return Vector3.zero;
            // 真正面にあるときは、決まった側（右）へよける
            Vector3 away = gap > 0.05f ? -side / gap : Vector3.Cross(Vector3.up, direction);
            float urgency = (1f - gap / clearance) * (1.3f - Mathf.Clamp01(ahead / lookAhead));
            return away * (urgency * 2.2f);
        }
    }
}
