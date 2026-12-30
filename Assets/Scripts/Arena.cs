using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 会場の、遊びに関わる部分（床、壁、選手の席、障害物）を組み立てる。
    /// 客席や大型スクリーンなどの飾りは StageSet が作る。
    /// </summary>
    public class Arena : MonoBehaviour
    {
        public class Seat
        {
            /// <summary>ここに近づくと届けたことになる（机の手前の床）。</summary>
            public Vector3 point;
            public GameObject beacon;
            public Transform ring;
            public Character athlete;
            public Transform desk;
            public readonly List<GameObject> Cups = new List<GameObject>();
        }

        const int CupsPerDesk = 5;

        public readonly List<Seat> Seats = new List<Seat>();
        public int ObstacleCount => obstacles.Count;
        public IReadOnlyList<GameObject> Obstacles => obstacles;
        public StageSet Stage { get; private set; }
        /// <summary>人が倒されたとき。</summary>
        public event System.Action PersonKnocked;

        readonly List<GameObject> obstacles = new List<GameObject>();
        Game game;
        GameTuning tuning;
        Transform obstacleRoot;
        float halfX, halfZ;
        int targetSeat = -1;

        public void Build(Game owner)
        {
            game = owner;
            tuning = owner.tuning;
            halfX = tuning.arenaSize.x * 0.5f;
            halfZ = tuning.arenaSize.y * 0.5f;

            // つやのある暗い床。光る線は StageSet が上に置く。
            GrayBox.Box("Floor", transform, new Vector3(0f, -0.5f, 0f), new Vector3(halfX * 2f + 1f, 1f, halfZ * 2f + 1f),
                Look.Lit(Look.FloorColor, 0.5f, 0.1f));

            BuildWall("Wall North", new Vector3(0f, 0.5f, halfZ + 0.25f), new Vector3(halfX * 2f + 1f, 1f, 0.5f));
            BuildWall("Wall South", new Vector3(0f, 0.5f, -halfZ - 0.25f), new Vector3(halfX * 2f + 1f, 1f, 0.5f));
            BuildWall("Wall East", new Vector3(halfX + 0.25f, 0.5f, 0f), new Vector3(0.5f, 1f, halfZ * 2f));
            BuildWall("Wall West", new Vector3(-halfX - 0.25f, 0.5f, 0f), new Vector3(0.5f, 1f, halfZ * 2f));

            // 席は長い辺に3つずつ。2D試作と同じ並び。
            float seatX = halfX - 4f;
            for (int side = -1; side <= 1; side += 2)
            {
                BuildSeat(-seatX, side);
                BuildSeat(0f, side);
                BuildSeat(seatX, side);
            }

            obstacleRoot = new GameObject("Obstacles").transform;
            obstacleRoot.SetParent(transform, false);

            Stage = new GameObject("Stage Set").AddComponent<StageSet>();
            Stage.transform.SetParent(transform, false);
            Stage.Build(owner, halfX, halfZ);
        }

        void Update()
        {
            // 届け先の輪を、呼吸するように伸び縮みさせる
            if (targetSeat < 0) return;
            float r = tuning.deliveryRadius * (0.94f + 0.06f * Mathf.Sin(Time.unscaledTime * 5f));
            Seats[targetSeat].ring.localScale = new Vector3(r, 1f, r);
        }

        // 見た目は低い壁、当たり判定だけ高くして、転んだ体が外へ飛び出さないようにする。
        void BuildWall(string wallName, Vector3 position, Vector3 size)
        {
            GameObject wall = GrayBox.Box(wallName, transform, position, size, Look.Lit(Look.WallColor, 0.6f, 0.2f));
            BoxCollider box = wall.GetComponent<BoxCollider>();
            box.size = new Vector3(1f, 8f, 1f);
            box.center = new Vector3(0f, 3.5f, 0f);
            wall.AddComponent<Bumpable>().kind = BumpKind.Wall;
        }

        void BuildSeat(float x, int side)
        {
            Color team = side > 0 ? Look.TeamNorth : Look.TeamSouth;
            Material shell = Look.Lit(Look.Ink, 0.7f);

            Transform root = new GameObject("Seat").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(x, 0f, side * (halfZ - 1.6f));
            // 選手は会場の中央を向いて座る
            root.localRotation = Quaternion.LookRotation(new Vector3(0f, 0f, -side));

            GameObject desk = GrayBox.Box("Desk", root, new Vector3(0f, 0.4f, 0f), new Vector3(1.8f, 0.8f, 0.8f), Look.Lit(Look.Metal, 0.6f, 0.3f));
            desk.AddComponent<Bumpable>().kind = BumpKind.Obstacle;
            GrayBox.Box("Desk Light", root, new Vector3(0f, 0.68f, 0.405f), new Vector3(1.8f, 0.06f, 0.02f), Look.Glow(team, 2f), false);
            GrayBox.Box("Desk Light Low", root, new Vector3(0f, 0.05f, 0.405f), new Vector3(1.8f, 0.04f, 0.02f), Look.Glow(team, 1.2f), false);

            // モニターは選手のほう（机の奥）を向く。会場側から見えるのは背面なので、チームの色の印をつける。
            GrayBox.Box("Monitor", root, new Vector3(0f, 1.08f, 0.12f), new Vector3(1.0f, 0.5f, 0.06f), shell, false);
            GrayBox.Box("Monitor Screen", root, new Vector3(0f, 1.08f, 0.087f), new Vector3(0.92f, 0.42f, 0.01f), Look.Glow(new Color(0.55f, 0.75f, 1f), 1.3f), false);
            GrayBox.Box("Monitor Stand", root, new Vector3(0f, 0.82f, 0.14f), new Vector3(0.1f, 0.1f, 0.06f), shell, false);
            GrayBox.Box("Monitor Badge", root, new Vector3(0f, 1.08f, 0.153f), new Vector3(0.34f, 0.08f, 0.01f), Look.Glow(team, 2f), false);

            GrayBox.Box("Chair", root, new Vector3(0f, 0.75f, -1.34f), new Vector3(0.76f, 1.3f, 0.14f), Look.Lit(team * 0.75f, 0.3f), false);
            GrayBox.Box("Chair Stripe", root, new Vector3(0f, 0.75f, -1.415f), new Vector3(0.12f, 1.3f, 0.02f), Look.Lit(Look.Paper, 0.3f), false);

            // 人物モデルのときは、腰を下ろす座面を置く
            if (Character.ModelsReady) GrayBox.Box("Seat", root, new Vector3(0f, 0.22f, -1.0f), new Vector3(0.62f, 0.44f, 0.56f), Look.Lit(team * 0.6f, 0.3f), false);
            // 座っているように見せるため、体の下のほうは床に沈める
            Transform athleteRoot = new GameObject("Athlete").transform;
            athleteRoot.SetParent(root, false);
            athleteRoot.localPosition = new Vector3(0f, 0.62f, -0.92f);
            Character athlete = Character.Build(athleteRoot, Character.Kind.Athlete, team);

            // 届け先の目印：光の柱と、床の輪
            float radius = tuning.deliveryRadius;
            GameObject beacon = new GameObject("Beacon");
            beacon.transform.SetParent(root, false);
            beacon.transform.localPosition = new Vector3(0f, 0f, 1.3f);
            Look.Shape("Column", beacon.transform, Look.Tube(1f, 1f, false), Look.Additive(GrayBox.Target, 0.28f), new Vector3(0f, 0.02f, 0f))
                .transform.localScale = new Vector3(0.5f, 9f, 0.5f);
            Look.Shape("Zone", beacon.transform, Look.SoftDisc, Look.Additive(GrayBox.Target, 0.3f), new Vector3(0f, 0.025f, 0f))
                .transform.localScale = new Vector3(radius, 1f, radius);
            Transform ring = Look.Shape("Ring", beacon.transform, Look.Ring(0.93f), Look.Glow(GrayBox.Target, 1.6f), new Vector3(0f, 0.03f, 0f)).transform;
            ring.localScale = new Vector3(radius, 1f, radius);
            beacon.SetActive(false);

            Seats.Add(new Seat
            {
                point = root.TransformPoint(new Vector3(0f, 0f, 1.3f)),
                beacon = beacon,
                ring = ring,
                athlete = athlete,
                desk = root
            });
        }

        public void ShowTarget(int seatIndex)
        {
            targetSeat = seatIndex >= 0 && seatIndex < Seats.Count ? seatIndex : -1;
            for (int i = 0; i < Seats.Count; i++) Seats[i].beacon.SetActive(i == seatIndex);
        }

        /// <summary>届けた席で喜ぶ：選手が手を上げ、机に飲み物が置かれ、客席が沸いて紙吹雪が出る。</summary>
        public void Celebrate(int seatIndex)
        {
            if (seatIndex < 0 || seatIndex >= Seats.Count) return;
            Seat seat = Seats[seatIndex];
            seat.athlete.Cheer(1.8f);

            if (seat.Cups.Count < CupsPerDesk)
            {
                seat.Cups.Add(DrinkTray.BuildServed(seat.desk, new Vector3(-0.7f + 0.2f * seat.Cups.Count, 0.8f, 0.27f), 0.5f));
            }

            Stage.Cheer(seat.point);
        }

        /// <summary>遊び直す前に、前の回の飾り（机の飲み物、結果用の見せ方）を片づける。</summary>
        public void ResetDressing()
        {
            foreach (Seat seat in Seats)
            {
                foreach (GameObject cup in seat.Cups) Destroy(cup);
                seat.Cups.Clear();
            }
            Stage.SetResultView(false);
        }

        public void ClearObstacles()
        {
            foreach (GameObject obstacle in obstacles) Destroy(obstacle);
            obstacles.Clear();
        }

        /// <summary>
        /// 障害物を1つ足す。プレイヤー、席の前、ほかの障害物から離れた場所を探し、見つからなければ足さない。
        /// </summary>
        public bool TryAddObstacle(Vector3 playerPosition, bool moving)
        {
            return TryAddObstacle(playerPosition, moving, 3.5f);
        }

        public bool TryAddObstacle(Vector3 playerPosition, bool moving, float playerClearance)
        {
            for (int attempt = 0; attempt < 500; attempt++)
            {
                Vector3 position = new Vector3(Random.Range(-halfX + 3f, halfX - 3f), 0f, Random.Range(-halfZ + 3f, halfZ - 3f));
                if (FlatDistance(position, playerPosition) < Mathf.Max(3.5f, playerClearance)) continue;
                if (IsNearSeat(position, tuning.deliveryRadius + 1.6f)) continue;
                if (IsNearObstacle(position, tuning.obstacleSpacing)) continue;

                obstacles.Add(BuildObstacle(position, moving));
                return true;
            }
            return false;
        }

        GameObject BuildObstacle(Vector3 position, bool moving)
        {
            if (!moving && obstacles.Count % 4 == 3) return BuildCase(position);

            GameObject person = new GameObject(moving ? "Walker" : "Person");
            person.transform.SetParent(obstacleRoot, false);
            person.transform.localPosition = position + Vector3.up * 0.9f;
            CapsuleCollider capsule = person.AddComponent<CapsuleCollider>();
            capsule.radius = 0.45f;
            capsule.height = 1.8f;
            person.AddComponent<Bumpable>().kind = BumpKind.Obstacle;

            Character character = Character.Build(person.transform, Character.Kind.Fan, Character.Outfits[Random.Range(0, Character.Outfits.Length)]);
            character.Face(Random.Range(0f, 360f));
            character.turnWithMotion = moving;
            if (game.Player != null) character.lookAt = game.Player.transform;

            // 人はぶつかられると倒れる。見た目の部品を作ったあとで足す（Warperが点滅させる部品を拾うため）。
            Knockable knockable = person.AddComponent<Knockable>();
            knockable.Knocked += () => PersonKnocked?.Invoke();
            character.isDown = () => knockable.IsDown;
            person.AddComponent<Warper>().Setup(game, this);

            if (moving)
            {
                Vector3 axis = Random.value < 0.5f ? Vector3.right : Vector3.forward;
                person.AddComponent<Walker>().Setup(axis, Random.Range(0f, Mathf.PI * 2f), new Vector2(halfX - 1f, halfZ - 1f));
            }
            return person;
        }

        // 機材ケース。動かない。
        GameObject BuildCase(Vector3 position)
        {
            Material metal = Look.Lit(new Color(0.55f, 0.58f, 0.66f), 0.7f, 0.7f);
            GameObject box = GrayBox.Box("Case", obstacleRoot, position + Vector3.up * 0.55f, new Vector3(1.1f, 1.1f, 1.1f), Look.Lit(new Color(0.09f, 0.10f, 0.14f), 0.4f, 0.1f));
            box.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);
            box.AddComponent<Bumpable>().kind = BumpKind.Obstacle;

            // 以下の部品は、箱の大きさを1とした位置と大きさで置く
            Transform t = box.transform;
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    GrayBox.Box("Corner", t, new Vector3(x * 0.49f, 0f, z * 0.49f), new Vector3(0.07f, 1.02f, 0.07f), metal, false);
                }
            }
            GrayBox.Box("Rim Top", t, new Vector3(0f, 0.48f, 0f), new Vector3(1.03f, 0.06f, 1.03f), metal, false);
            GrayBox.Box("Rim Bottom", t, new Vector3(0f, -0.48f, 0f), new Vector3(1.03f, 0.06f, 1.03f), metal, false);
            Material label = Look.Glow(Look.Pink, 1.8f);
            GrayBox.Box("Label Front", t, new Vector3(0f, 0.12f, -0.505f), new Vector3(0.5f, 0.1f, 0.01f), label, false);
            GrayBox.Box("Label Back", t, new Vector3(0f, 0.12f, 0.505f), new Vector3(0.5f, 0.1f, 0.01f), label, false);
            GrayBox.Box("Label Left", t, new Vector3(-0.505f, 0.12f, 0f), new Vector3(0.01f, 0.1f, 0.5f), label, false);
            GrayBox.Box("Label Right", t, new Vector3(0.505f, 0.12f, 0f), new Vector3(0.01f, 0.1f, 0.5f), label, false);
            return box;
        }

        /// <summary>
        /// ワープの行き先を探す。いまの場所から少し離れた、席の前・ほかの障害物（とその行き先）・プレイヤーに近すぎない場所。
        /// </summary>
        public bool TryFindWarpSpot(GameObject who, Vector3 playerPosition, out Vector3 spot)
        {
            Vector3 from = who.transform.position;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(tuning.warpDistanceMin, tuning.warpDistanceMax);
                spot = new Vector3(from.x + Mathf.Cos(angle) * distance, 0f, from.z + Mathf.Sin(angle) * distance);

                if (Mathf.Abs(spot.x) > halfX - 2f || Mathf.Abs(spot.z) > halfZ - 2f) continue;
                if (FlatDistance(spot, playerPosition) < 2f) continue;
                if (IsNearSeat(spot, tuning.deliveryRadius + 1f)) continue;
                if (IsNearOther(spot, who, 2f)) continue;
                return true;
            }
            spot = from;
            return false;
        }

        bool IsNearOther(Vector3 position, GameObject self, float distance)
        {
            foreach (GameObject obstacle in obstacles)
            {
                if (obstacle == self) continue;
                if (FlatDistance(position, obstacle.transform.position) < distance) return true;
                Warper warper = obstacle.GetComponent<Warper>();
                if (warper != null && warper.IsTelegraphing && FlatDistance(position, warper.Destination) < distance) return true;
            }
            return false;
        }

        bool IsNearSeat(Vector3 position, float distance)
        {
            foreach (Seat seat in Seats)
            {
                if (FlatDistance(position, seat.point) < distance) return true;
            }
            return false;
        }

        bool IsNearObstacle(Vector3 position, float distance)
        {
            foreach (GameObject obstacle in obstacles)
            {
                if (FlatDistance(position, obstacle.transform.position) < distance) return true;
            }
            return false;
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
