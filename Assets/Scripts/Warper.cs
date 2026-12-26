using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// pingが高くなると、人が別の場所へ飛ぶ（ラグで位置が飛ぶ様子）。
    /// 飛ぶ前には必ず予告を出す：その場で止まって点滅し、行き先の床に円が出て、円が人の大きさまで縮んだ瞬間に飛ぶ。
    /// 予告の長さには、そのときのping分を上乗せする（操作が遅れても、見てから避ける時間が残るように）。
    /// </summary>
    [RequireComponent(typeof(Knockable))]
    public class Warper : MonoBehaviour
    {
        const float BodyDiameter = 0.9f;
        const float RingStartDiameter = 2.6f;

        public bool IsTelegraphing => marker != null;
        public Vector3 Destination { get; private set; }

        Game game;
        Arena arena;
        Knockable knockable;
        Rigidbody body;
        Renderer[] renderers;
        float wait;
        float telegraphLeft, telegraphTotal;
        GameObject marker;
        Transform ring;

        public void Setup(Game owner, Arena owningArena)
        {
            game = owner;
            arena = owningArena;
            knockable = GetComponent<Knockable>();
            body = GetComponent<Rigidbody>();
            renderers = GetComponentsInChildren<Renderer>();
            // 全員が同時に飛ばないよう、最初の待ち時間をばらす
            wait = game.WarpInterval * Random.Range(0.3f, 1.2f);
        }

        void Update()
        {
            if (game == null) return;

            if (IsTelegraphing)
            {
                // 予告中に倒されたら、飛ぶのは取りやめる
                if (knockable.IsDown || game.State != GameState.Playing)
                {
                    Cancel();
                    return;
                }

                telegraphLeft -= Time.deltaTime;
                float progress = 1f - Mathf.Clamp01(telegraphLeft / telegraphTotal);
                float diameter = Mathf.Lerp(RingStartDiameter, BodyDiameter, progress);
                ring.localScale = new Vector3(diameter, ring.localScale.y, diameter);
                // 点滅中も当たり判定は残るので、見えている時間を長めにする
                SetVisible(Mathf.Repeat(Time.time * 10f, 1f) < 0.65f);

                if (telegraphLeft <= 0f) Land();
                return;
            }

            if (!game.WarpActive || knockable.IsDown) return;
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            wait = game.WarpInterval * Random.Range(0.6f, 1.4f);
            TryStartWarp();
        }

        /// <summary>行き先を決めて予告を始める。空いている場所が無ければ何もしない。</summary>
        public bool TryStartWarp()
        {
            if (IsTelegraphing || knockable.IsDown) return false;
            if (!arena.TryFindWarpSpot(gameObject, game.Player.transform.position, out Vector3 spot)) return false;

            Destination = new Vector3(spot.x, transform.position.y, spot.z);
            telegraphTotal = game.tuning.warpTelegraph + game.PingSeconds;
            telegraphLeft = telegraphTotal;

            // 歩いている人は、その場で止まる
            Walker walker = GetComponent<Walker>();
            if (walker != null) walker.enabled = false;

            marker = new GameObject("Warp Telegraph");
            marker.transform.SetParent(arena.transform, false);
            ring = GrayBox.Cylinder("Ring", marker.transform, new Vector3(spot.x, 0.02f, spot.z),
                new Vector3(RingStartDiameter, 0.03f, RingStartDiameter), Look.Glow(Look.WarpPurple, 1f), false).transform;

            // だれがどこへ飛ぶのか分かるよう、床に線を引く
            Vector3 from = new Vector3(transform.position.x, 0.02f, transform.position.z);
            Vector3 to = new Vector3(spot.x, 0.02f, spot.z);
            Transform line = GrayBox.Box("Line", marker.transform, (from + to) * 0.5f,
                new Vector3(0.12f, 0.02f, Vector3.Distance(from, to)), Look.Glow(Look.WarpPurple, 1f), false).transform;
            line.rotation = Quaternion.LookRotation(to - from);

            game.Sfx.PlayWarn();
            return true;
        }

        void Land()
        {
            ClearMarker();
            SetVisible(true);
            transform.position = Destination;
            body.position = Destination;
            Walker walker = GetComponent<Walker>();
            if (walker != null) walker.enabled = true;
            game.Sfx.PlayWarp();

            // 飛んできた場所にプレイヤーがいたら、はじき飛ばす
            Vector3 push = game.Player.transform.position - Destination;
            push.y = 0f;
            if (push.magnitude < BodyDiameter)
            {
                push = push.sqrMagnitude > 0.0001f ? push.normalized : Vector3.forward;
                game.Player.Knock(push, BumpKind.Obstacle);
            }
        }

        void Cancel()
        {
            ClearMarker();
            SetVisible(true);
            // 倒れている間はKnockableが歩きを止めている。起き上がるときにKnockableが歩きを戻す。
            if (!knockable.IsDown)
            {
                Walker walker = GetComponent<Walker>();
                if (walker != null) walker.enabled = true;
            }
        }

        void ClearMarker()
        {
            if (marker != null) Destroy(marker);
            marker = null;
            ring = null;
        }

        void SetVisible(bool visible)
        {
            foreach (Renderer r in renderers) r.enabled = visible;
        }

        void OnDestroy()
        {
            if (marker != null) Destroy(marker);
        }
    }
}
