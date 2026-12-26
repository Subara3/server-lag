using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PingGame
{
    /// <summary>
    /// 会場の飾り：床の光る線、外周のスポンサー枠、客席と観客、大型スクリーン、天井の照明と光の筋、紙吹雪。
    /// 遊びの当たり判定には関わらない。
    /// </summary>
    public class StageSet : MonoBehaviour
    {
        // 看板に出す広告は Ads が描く（はじめは架空の銘柄。ブースの設定で名前や画像に置き換わる）
        const float BoardWidth = 6.4f;
        const float AdSeconds = 6f;

        const float StandStart = 4.5f;
        const float TierDepth = 1.3f;
        const float TierRise = 0.5f;
        const float FirstTier = 0.4f;
        const float RigHeight = 11f;

        // 外側のすり鉢（2階席・外壁・屋根）。遊ぶ場所の広さは変えずに、会場を大きく見せる。
        // 2階席は、1階席のすぐ外から始まり、八角形に会場を囲む。
        const float UpperStart = StandStart + TierDepth * 6f + 1.2f;
        const float UpperBase = 4.6f;
        const float UpperDepth = 1.4f;
        const float UpperRise = 0.95f;
        const int UpperTiers = 9;
        // 四隅を斜めに切る長さ（辺の客席を、会場の角からこれだけ先まで伸ばす）
        const float CornerCut = 4f;
        const float RoofHeight = 19f;
        // 奥の段ほど長くして、隣の区画とすき間なくつなぐ（八角形なので 22.5 度）
        static readonly float Flare = Mathf.Tan(22.5f * Mathf.Deg2Rad);

        class CrowdGroup
        {
            public Transform bodies, lights;
            public float phase, speed;
        }

        class Beam
        {
            public Vector3 lamp, home;
            public Transform cone, spot;
            public float a, b, p, q;
        }

        // 2階席の1区画。客席のフラッシュを出す場所を選ぶのに使う。
        class Section
        {
            public Transform frame;
            public float length, front;
        }

        class Board
        {
            public Material face;
            public int offset;
        }

        public BigScreen Screen { get; private set; }

        readonly List<CrowdGroup> crowd = new List<CrowdGroup>();
        readonly List<Beam> beams = new List<Beam>();
        readonly List<Board> boards = new List<Board>();
        readonly List<Board> banners = new List<Board>();
        Ads ads;
        int adsVersion = -1;
        readonly List<Light> accentLights = new List<Light>();
        Transform overhead, floorDecor;
        ParticleSystem confetti, flashes;
        readonly List<Section> sections = new List<Section>();
        // 遊びの乱数に触れないよう、飾りのフラッシュは自分の乱数で出す
        readonly System.Random flashRandom = new System.Random(20261226);
        float flashDue;
        float cheer;
        int boardStep = -1;

        public void Build(Game game, float halfX, float halfZ)
        {
            // 会場の外の地面。客席の下や通路が、何もない空間に浮いて見えないようにする。
            GrayBox.Box("Ground", transform, new Vector3(0f, -0.52f, 0f), new Vector3(160f, 1f, 140f), Look.Lit(Look.GroundColor, 0.2f), false);

            BuildFloorDecor(halfX, halfZ);
            BuildWallTrim(halfX, halfZ);
            ads = gameObject.AddComponent<Ads>();
            ads.Show(Ads.House);
            BuildSponsorBoards(halfX, halfZ);

            BuildStand("Stand South", new Vector3(0f, 0f, -halfZ), Vector3.back, halfX * 2f + 6f, 6);
            BuildStand("Stand East", new Vector3(halfX, 0f, 0f), Vector3.right, halfZ * 2f, 6);
            BuildStand("Stand West", new Vector3(-halfX, 0f, 0f), Vector3.left, halfZ * 2f, 6);
            // 北側はスクリーンの下なので低くする
            BuildStand("Stand North", new Vector3(0f, 0f, halfZ), Vector3.forward, halfX * 2f + 6f, 3);

            BuildScreenWall(game, halfZ + StandStart + TierDepth * 3f + 0.8f);
            BuildOverhead(halfX, halfZ);
            BuildBowl(halfX, halfZ);
            BuildConfetti();
        }

        /// <summary>届けたときに客席を沸かせ、その場所で紙吹雪を出す。</summary>
        public void Cheer(Vector3 at)
        {
            cheer = 1f;
            confetti.transform.position = new Vector3(at.x, 0.6f, at.z);
            confetti.Emit(70);
        }

        /// <summary>結果画面（真上からの視点）では、走った跡が隠れないよう天井の照明と床の線を消す。</summary>
        public void SetResultView(bool on)
        {
            overhead.gameObject.SetActive(!on);
            floorDecor.gameObject.SetActive(!on);
        }

        void Update()
        {
            float time = Time.time;
            cheer = Mathf.MoveTowards(cheer, 0f, Time.deltaTime / 1.8f);

            foreach (CrowdGroup group in crowd)
            {
                float wave = Mathf.Abs(Mathf.Sin(time * group.speed + group.phase));
                float jump = wave * (0.04f + cheer * 0.3f);
                group.bodies.localPosition = new Vector3(0f, jump, 0f);
                // ペンライトは体より大きく、左右にも振る
                group.lights.localPosition = new Vector3(Mathf.Sin(time * 2.1f + group.phase) * 0.08f, jump + wave * 0.1f + cheer * 0.15f, 0f);
            }

            foreach (Beam beam in beams)
            {
                Vector3 target = beam.home + new Vector3(Mathf.Sin(time * beam.a + beam.p) * 5f, 0f, Mathf.Sin(time * beam.b + beam.q) * 3.5f);
                Vector3 toTarget = target - beam.lamp;
                float length = toTarget.magnitude;
                beam.cone.rotation = Quaternion.LookRotation(toTarget);
                beam.cone.localScale = Vector3.one * length;
                beam.spot.position = new Vector3(target.x, 0.02f, target.z);
            }

            foreach (Light light in accentLights) light.color = Look.Accent;

            // 2階席のカメラのフラッシュ。届けた直後は一斉に光る。
            flashDue += Time.deltaTime * (4f + cheer * 70f);
            while (flashDue >= 1f)
            {
                flashDue -= 1f;
                Flash();
            }

            // 看板の広告を、数秒ごとに入れ替える。隣どうしが同じにならないよう、看板ごとにずらす
            int step = Mathf.FloorToInt(time / AdSeconds);
            if ((step != boardStep || ads.Version != adsVersion) && ads.Wide.Count > 0 && ads.Tall.Count > 0)
            {
                boardStep = step;
                adsVersion = ads.Version;
                foreach (Board board in boards) board.face.mainTexture = ads.Wide[(step + board.offset * 3) % ads.Wide.Count];
                int half = Mathf.Max(1, ads.Tall.Count / 2);
                foreach (Board banner in banners) banner.face.mainTexture = ads.Tall[(step / 2 + banner.offset * half) % ads.Tall.Count];
            }
        }

        void BuildFloorDecor(float halfX, float halfZ)
        {
            floorDecor = new GameObject("Floor Decor").transform;
            floorDecor.SetParent(transform, false);
            const float Y = 0.012f;

            // 薄い格子
            for (float x = -halfX + 2f; x < halfX - 1f; x += 2f)
            {
                GrayBox.Box("Grid", floorDecor, new Vector3(x, Y, 0f), new Vector3(0.03f, 0.01f, halfZ * 2f - 1.2f), Look.AccentDim, false);
            }
            for (float z = -halfZ + 1f; z < halfZ; z += 2f)
            {
                GrayBox.Box("Grid", floorDecor, new Vector3(0f, Y, z), new Vector3(halfX * 2f - 1.2f, 0.01f, 0.03f), Look.AccentDim, false);
            }

            // 外枠、中央の線、中央の輪
            float bx = halfX - 0.6f, bz = halfZ - 0.6f;
            GrayBox.Box("Border", floorDecor, new Vector3(0f, Y, bz), new Vector3(bx * 2f, 0.012f, 0.09f), Look.AccentGlow, false);
            GrayBox.Box("Border", floorDecor, new Vector3(0f, Y, -bz), new Vector3(bx * 2f, 0.012f, 0.09f), Look.AccentGlow, false);
            GrayBox.Box("Border", floorDecor, new Vector3(bx, Y, 0f), new Vector3(0.09f, 0.012f, bz * 2f), Look.AccentGlow, false);
            GrayBox.Box("Border", floorDecor, new Vector3(-bx, Y, 0f), new Vector3(0.09f, 0.012f, bz * 2f), Look.AccentGlow, false);
            GrayBox.Box("Center Line", floorDecor, new Vector3(0f, Y, 0f), new Vector3(0.07f, 0.012f, bz * 2f), Look.AccentGlow, false);
            Look.Shape("Center Ring", floorDecor, Look.Ring(0.965f, 96), Look.AccentGlow, new Vector3(0f, Y + 0.008f, 0f)).transform.localScale = new Vector3(3f, 1f, 3f);
            Look.Shape("Center Glow", floorDecor, Look.SoftDisc, Look.AccentBeam, new Vector3(0f, Y + 0.004f, 0f)).transform.localScale = new Vector3(3f, 1f, 3f);
        }

        // 壁の上の縁に光る線を通す
        void BuildWallTrim(float halfX, float halfZ)
        {
            Transform trim = new GameObject("Wall Trim").transform;
            trim.SetParent(transform, false);
            GrayBox.Box("Trim", trim, new Vector3(0f, 1.02f, halfZ + 0.05f), new Vector3(halfX * 2f + 0.2f, 0.05f, 0.08f), Look.AccentGlow, false);
            GrayBox.Box("Trim", trim, new Vector3(0f, 1.02f, -halfZ - 0.05f), new Vector3(halfX * 2f + 0.2f, 0.05f, 0.08f), Look.AccentGlow, false);
            GrayBox.Box("Trim", trim, new Vector3(halfX + 0.05f, 1.02f, 0f), new Vector3(0.08f, 0.05f, halfZ * 2f + 0.2f), Look.AccentGlow, false);
            GrayBox.Box("Trim", trim, new Vector3(-halfX - 0.05f, 1.02f, 0f), new Vector3(0.08f, 0.05f, halfZ * 2f + 0.2f), Look.AccentGlow, false);
        }

        /// <summary>看板の文言を、スポンサーの名前に置き換える。small はスクリーン両脇の看板の小さい行（大会名など）。</summary>
        public void SetSponsors(string[] names, string small)
        {
            if (names == null || names.Length == 0) return;
            ads.Show(Ads.FromNames(names, small));
        }

        /// <summary>看板の広告を、StreamingAssets の画像に置き換える。wide は外周の壁（8:1）、tall はスクリーン両脇（14:15）。</summary>
        public void SetAdImages(string[] wide, string[] tall)
        {
            ads.LoadImages(wide, tall);
        }

        /// <summary>いま用意できている広告の数（横長、縦長）。</summary>
        public Vector2Int AdCount => new Vector2Int(ads.Wide.Count, ads.Tall.Count);

        // 外周の壁の内側に、スポンサー枠（募集中の看板）を並べる。席の机と重ならない位置に置く。
        void BuildSponsorBoards(float halfX, float halfZ)
        {
            Transform root = new GameObject("Sponsor Boards").transform;
            root.SetParent(transform, false);
            int index = 0;
            foreach (float x in new[] { -5f, 5f })
            {
                BuildBoard(root, new Vector3(x, 0.5f, halfZ - 0.04f), 0f, BoardWidth, index++);
                BuildBoard(root, new Vector3(x, 0.5f, -halfZ + 0.04f), 180f, BoardWidth, index++);
            }
            foreach (float z in new[] { -4.4f, 4.4f })
            {
                BuildBoard(root, new Vector3(halfX - 0.04f, 0.5f, z), 90f, BoardWidth, index++);
                BuildBoard(root, new Vector3(-halfX + 0.04f, 0.5f, z), -90f, BoardWidth, index++);
            }
        }

        // yaw は、枠を正面から見るときに向く向き（度）
        void BuildBoard(Transform parent, Vector3 center, float yaw, float width, int offset)
        {
            Transform board = new GameObject("Sponsor Board").transform;
            board.SetParent(parent, false);
            board.localPosition = center;
            board.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Material frame = Look.Glow(Look.Pink, 1.8f);
            GrayBox.Box("Back", board, Vector3.zero, new Vector3(width, 0.8f, 0.06f), Look.Lit(new Color(0.02f, 0.025f, 0.05f), 0.7f), false);
            GrayBox.Box("Frame Top", board, new Vector3(0f, 0.39f, -0.01f), new Vector3(width, 0.03f, 0.07f), frame, false);
            GrayBox.Box("Frame Bottom", board, new Vector3(0f, -0.39f, -0.01f), new Vector3(width, 0.03f, 0.07f), frame, false);
            GrayBox.Box("Frame Left", board, new Vector3(-width * 0.5f, 0f, -0.01f), new Vector3(0.03f, 0.8f, 0.07f), frame, false);
            GrayBox.Box("Frame Right", board, new Vector3(width * 0.5f, 0f, -0.01f), new Vector3(0.03f, 0.8f, 0.07f), frame, false);

            // 広告の面。LEDの看板らしく、粗い走査線を重ねる
            Material face = Look.Screen(ads.Wide[offset * 3 % ads.Wide.Count]);
            face.name = "Ad Board";
            face.SetFloat(Look.LinesId, 20f);
            face.SetFloat(Look.BrightnessId, 0.95f);
            Look.Shape("Face", board, Look.PrimitiveMesh(PrimitiveType.Quad), face, new Vector3(0f, 0f, -0.04f))
                .transform.localScale = new Vector3(width - 0.06f, 0.74f, 1f);
            boards.Add(new Board { face = face, offset = offset });
        }

        // 階段状の客席と観客。origin は会場の縁の中点、outward は外へ向かう向き。
        void BuildStand(string standName, Vector3 origin, Vector3 outward, float length, int tiers)
        {
            Transform stand = new GameObject(standName).transform;
            stand.SetParent(transform, false);
            stand.localPosition = origin;
            // この中では、+Z が外向き、X が客席の列に沿う向き
            stand.localRotation = Quaternion.LookRotation(outward);

            Material step = Look.Lit(Look.StandColor, 0.3f);
            Material[] shades =
            {
                Look.Lit(new Color(0.07f, 0.08f, 0.14f), 0.2f),
                Look.Lit(new Color(0.10f, 0.08f, 0.15f), 0.2f),
                Look.Lit(new Color(0.06f, 0.10f, 0.15f), 0.2f)
            };
            Material[] penlights =
            {
                Look.Glow(Look.Cyan, 2.2f), Look.Glow(Look.Pink, 2.2f), Look.Glow(new Color(1f, 0.95f, 0.75f), 1.8f)
            };

            Mesh sphere = Look.LowSphere;
            Mesh cube = Look.PrimitiveMesh(PrimitiveType.Cube);

            for (int tier = 0; tier < tiers; tier++)
            {
                float top = FirstTier + TierRise * tier;
                float z = StandStart + TierDepth * (tier + 0.5f);
                GameObject box = GrayBox.Box("Tier", stand, new Vector3(0f, top * 0.5f, z), new Vector3(length, top, TierDepth), step, false);
                box.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                GrayBox.Box("Tier Edge", stand, new Vector3(0f, top - 0.02f, z - TierDepth * 0.5f - 0.01f), new Vector3(length, 0.04f, 0.03f), Look.AccentDim, false);

                // 観客は3つの組に分け、組ごとに1つのメッシュへまとめる（組ごとにずれて跳ねる）
                List<CombineInstance>[] bodies = { new List<CombineInstance>(), new List<CombineInstance>(), new List<CombineInstance>() };
                List<CombineInstance>[] lights = { new List<CombineInstance>(), new List<CombineInstance>(), new List<CombineInstance>() };
                for (float x = -length * 0.5f + 0.6f; x < length * 0.5f - 0.5f; x += 0.85f)
                {
                    int g = Random.Range(0, 3);
                    float s = Random.Range(0.88f, 1.1f);
                    float px = x + Random.Range(-0.1f, 0.1f);
                    float pz = z + Random.Range(-0.15f, 0.15f);
                    bodies[g].Add(Piece(sphere, new Vector3(px, top + 0.4f * s, pz), Quaternion.identity, new Vector3(0.52f, 0.82f, 0.44f) * s));
                    bodies[g].Add(Piece(sphere, new Vector3(px, top + 0.96f * s, pz - 0.02f), Quaternion.identity, Vector3.one * (0.38f * s)));
                    if (Random.value < 0.4f)
                    {
                        Quaternion tilt = Quaternion.Euler(Random.Range(-20f, 10f), 0f, Random.Range(-25f, 25f));
                        lights[g].Add(Piece(cube, new Vector3(px + 0.22f, top + 1.08f * s, pz - 0.18f), tilt, new Vector3(0.05f, 0.36f, 0.05f)));
                    }
                }

                for (int g = 0; g < 3; g++)
                {
                    if (bodies[g].Count == 0) continue;
                    Transform bodyObject = Look.Shape("Crowd", stand, Combine(bodies[g]), shades[g], Vector3.zero).transform;
                    Transform lightObject = Look.Shape("Penlights", stand, Combine(lights[g]), penlights[g], Vector3.zero).transform;
                    crowd.Add(new CrowdGroup
                    {
                        bodies = bodyObject,
                        lights = lightObject,
                        phase = Random.Range(0f, Mathf.PI * 2f),
                        speed = Random.Range(2.2f, 3.4f)
                    });
                }
            }
        }

        static CombineInstance Piece(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            return new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, scale) };
        }

        static Mesh Combine(List<CombineInstance> pieces)
        {
            Mesh mesh = new Mesh { name = "Combined" };
            if (pieces.Count > 0) mesh.CombineMeshes(pieces.ToArray(), true, true);
            return mesh;
        }

        // 北側の正面：大型スクリーンと、その両脇のスポンサー枠
        void BuildScreenWall(Game game, float z)
        {
            Vector2 size = new Vector2(14f, 6f);
            Transform wall = new GameObject("Screen Wall").transform;
            wall.SetParent(transform, false);
            wall.localPosition = new Vector3(0f, 5.7f, z);
            // 客席から見やすいよう、少し下へ傾ける
            wall.localRotation = Quaternion.Euler(-6f, 0f, 0f);

            Screen = new GameObject("Big Screen").AddComponent<BigScreen>();
            Screen.transform.SetParent(wall, false);
            Screen.Setup(game, size, transform);

            Material pillar = Look.Lit(Look.Metal, 0.5f, 0.5f);
            GrayBox.Box("Pillar", wall, new Vector3(-size.x * 0.5f - 0.6f, -3f, 0.5f), new Vector3(0.5f, 12f, 0.5f), pillar, false);
            GrayBox.Box("Pillar", wall, new Vector3(size.x * 0.5f + 0.6f, -3f, 0.5f), new Vector3(0.5f, 12f, 0.5f), pillar, false);

            BuildBanner(wall, new Vector3(-size.x * 0.5f - 4.2f, 0f, 0f), 0);
            BuildBanner(wall, new Vector3(size.x * 0.5f + 4.2f, 0f, 0f), 1);
        }

        void BuildBanner(Transform parent, Vector3 center, int offset)
        {
            const float Width = 5.6f, Height = 6f;
            Transform banner = new GameObject("Sponsor Banner").transform;
            banner.SetParent(parent, false);
            banner.localPosition = center;

            Material frame = Look.Glow(Look.Pink, 2f);
            GrayBox.Box("Back", banner, new Vector3(0f, 0f, 0.1f), new Vector3(Width, Height, 0.2f), Look.Lit(new Color(0.03f, 0.03f, 0.06f), 0.6f), false);
            GrayBox.Box("Frame Top", banner, new Vector3(0f, Height * 0.5f - 0.2f, -0.02f), new Vector3(Width - 0.4f, 0.06f, 0.04f), frame, false);
            GrayBox.Box("Frame Bottom", banner, new Vector3(0f, -Height * 0.5f + 0.2f, -0.02f), new Vector3(Width - 0.4f, 0.06f, 0.04f), frame, false);
            GrayBox.Box("Frame Left", banner, new Vector3(-Width * 0.5f + 0.2f, 0f, -0.02f), new Vector3(0.06f, Height - 0.4f, 0.04f), frame, false);
            GrayBox.Box("Frame Right", banner, new Vector3(Width * 0.5f - 0.2f, 0f, -0.02f), new Vector3(0.06f, Height - 0.4f, 0.04f), frame, false);

            Material face = Look.Screen(ads.Tall[offset * Mathf.Max(1, ads.Tall.Count / 2) % ads.Tall.Count]);
            face.name = "Ad Banner";
            face.SetFloat(Look.LinesId, 90f);
            face.SetFloat(Look.BrightnessId, 0.9f);
            Look.Shape("Face", banner, Look.PrimitiveMesh(PrimitiveType.Quad), face, new Vector3(0f, 0f, -0.03f))
                .transform.localScale = new Vector3(Width - 0.5f, Height - 0.5f, 1f);
            banners.Add(new Board { face = face, offset = offset });
        }

        // 天井の骨組みと、ゆっくり動く照明
        void BuildOverhead(float halfX, float halfZ)
        {
            overhead = new GameObject("Overhead").transform;
            overhead.SetParent(transform, false);

            Material bar = Look.Lit(Look.Metal, 0.5f, 0.6f);
            float rx = halfX - 2f, rz = halfZ - 2.5f;
            GrayBox.Box("Truss", overhead, new Vector3(0f, RigHeight, rz), new Vector3(rx * 2f + 0.3f, 0.3f, 0.3f), bar, false);
            GrayBox.Box("Truss", overhead, new Vector3(0f, RigHeight, -rz), new Vector3(rx * 2f + 0.3f, 0.3f, 0.3f), bar, false);
            GrayBox.Box("Truss", overhead, new Vector3(rx, RigHeight, 0f), new Vector3(0.3f, 0.3f, rz * 2f), bar, false);
            GrayBox.Box("Truss", overhead, new Vector3(-rx, RigHeight, 0f), new Vector3(0.3f, 0.3f, rz * 2f), bar, false);

            Vector3[] lamps =
            {
                new Vector3(-8f, RigHeight, rz), new Vector3(0f, RigHeight, rz), new Vector3(8f, RigHeight, rz),
                new Vector3(-8f, RigHeight, -rz), new Vector3(0f, RigHeight, -rz), new Vector3(8f, RigHeight, -rz),
                new Vector3(rx, RigHeight, 0f), new Vector3(-rx, RigHeight, 0f)
            };
            Material pinkBeam = Look.Additive(Look.Pink, 0.1f, 1.5f);
            Mesh cone = Look.Tube(0.015f, 0.11f, true);
            for (int i = 0; i < lamps.Length; i++)
            {
                bool pink = i % 2 == 1;
                Vector3 lamp = lamps[i] + Vector3.down * 0.35f;
                GrayBox.Box("Lamp", overhead, lamp, Vector3.one * 0.5f, bar, false);
                GrayBox.Sphere("Lens", overhead, lamp + Vector3.down * 0.22f, Vector3.one * 0.34f, pink ? Look.Glow(Look.Pink, 2.4f) : Look.AccentGlow, false);

                Transform coneObject = Look.Shape("Beam", overhead, cone, pink ? pinkBeam : Look.AccentBeam, lamp).transform;
                Transform spot = Look.Shape("Beam Spot", overhead, Look.SoftDisc, pink ? pinkBeam : Look.AccentBeam, Vector3.zero).transform;
                spot.localScale = new Vector3(1.6f, 1f, 1.6f);
                beams.Add(new Beam
                {
                    lamp = lamp,
                    home = new Vector3(lamp.x * 0.5f, 0f, lamp.z * 0.45f),
                    cone = coneObject,
                    spot = spot,
                    a = Random.Range(0.25f, 0.5f),
                    b = Random.Range(0.2f, 0.45f),
                    p = Random.Range(0f, 6.28f),
                    q = Random.Range(0f, 6.28f)
                });
            }

            // 会場に色をつける照明。基調色のものは、pingに合わせて色が変わる。
            AddLight(new Vector3(-9f, 7.5f, 5f), Look.Cyan, true);
            AddLight(new Vector3(9f, 7.5f, -5f), Look.Cyan, true);
            AddLight(new Vector3(9f, 7.5f, 5f), Look.Pink, false);
            AddLight(new Vector3(-9f, 7.5f, -5f), Look.Pink, false);
        }

        void AddLight(Vector3 position, Color color, bool accent)
        {
            GameObject go = new GameObject("Color Light");
            go.transform.SetParent(overhead, false);
            go.transform.localPosition = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 14f;
            light.range = 20f;
            light.shadows = LightShadows.None;
            if (accent) accentLights.Add(light);
        }

        // ---- 外側のすり鉢 ----

        // 2階席で会場を八角形に囲み、その外に壁、上に屋根の骨組みと照明を置く。当たり判定は無い。
        void BuildBowl(float halfX, float halfZ)
        {
            Transform bowl = new GameObject("Bowl").transform;
            bowl.SetParent(transform, false);

            // 辺の4区画：原点は会場の縁の中点
            AddSection(bowl, "Upper South", new Vector3(0f, 0f, -halfZ), Vector3.back, halfX * 2f + CornerCut * 2f, UpperStart);
            AddSection(bowl, "Upper North", new Vector3(0f, 0f, halfZ), Vector3.forward, halfX * 2f + CornerCut * 2f, UpperStart);
            AddSection(bowl, "Upper East", new Vector3(halfX, 0f, 0f), Vector3.right, halfZ * 2f + CornerCut * 2f, UpperStart);
            AddSection(bowl, "Upper West", new Vector3(-halfX, 0f, 0f), Vector3.left, halfZ * 2f + CornerCut * 2f, UpperStart);

            // 角の4区画：原点は、隣り合う辺の前端どうしを結んだ線の中点
            float mid = (CornerCut + UpperStart) * 0.5f;
            float chord = (UpperStart - CornerCut) * Mathf.Sqrt(2f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    AddSection(bowl, "Upper Corner", new Vector3(sx * (halfX + mid), 0f, sz * (halfZ + mid)), new Vector3(sx, 0f, sz).normalized, chord, 0f);
                }
            }

            // 照明の骨組みを屋根から吊る（天井が高く見える）
            Material cable = Look.Lit(Look.Metal, 0.4f, 0.5f);
            float rx = halfX - 2f, rz = halfZ - 2.5f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    GrayBox.Box("Hanger", overhead, new Vector3(sx * rx, (RigHeight + RoofHeight + 6f) * 0.5f, sz * rz), new Vector3(0.08f, RoofHeight + 6f - RigHeight, 0.08f), cable, false);
                }
            }

            BuildFlashes();
        }

        // front は、原点から最前列までの距離。この中では +Z が外向き、X が列に沿う向き。
        void AddSection(Transform bowl, string sectionName, Vector3 origin, Vector3 outward, float length, float front)
        {
            Transform frame = new GameObject(sectionName).transform;
            frame.SetParent(bowl, false);
            frame.localPosition = origin;
            frame.localRotation = Quaternion.LookRotation(outward);
            sections.Add(new Section { frame = frame, length = length, front = front });

            Mesh cube = Look.PrimitiveMesh(PrimitiveType.Cube);
            Mesh person = FarPerson;
            List<CombineInstance> structure = new List<CombineInstance>();
            List<CombineInstance> lines = new List<CombineInstance>();
            List<CombineInstance> doors = new List<CombineInstance>();
            List<CombineInstance> lamps = new List<CombineInstance>();
            List<CombineInstance>[] bodies = { new List<CombineInstance>(), new List<CombineInstance>() };
            List<CombineInstance>[] lights = { new List<CombineInstance>(), new List<CombineInstance>() };

            for (int tier = 0; tier < UpperTiers; tier++)
            {
                float depth = UpperDepth * tier;
                float top = UpperBase + UpperRise * tier;
                float z = front + depth + UpperDepth * 0.5f;
                float row = length + Flare * (depth + UpperDepth) * 2f;
                structure.Add(Piece(cube, new Vector3(0f, top * 0.5f, z), Quaternion.identity, new Vector3(row, top, UpperDepth)));

                for (float x = -row * 0.5f + 0.6f; x < row * 0.5f - 0.5f; x += 0.85f)
                {
                    int g = Random.Range(0, 2);
                    float s = Random.Range(0.88f, 1.1f);
                    float px = x + Random.Range(-0.1f, 0.1f);
                    float pz = z + Random.Range(-0.2f, 0.2f);
                    bodies[g].Add(Piece(person, new Vector3(px, top + 0.62f * s, pz), Quaternion.identity, new Vector3(0.52f, 1.24f, 0.46f) * s));
                    if (Random.value < 0.3f)
                    {
                        // 遠くからでも見えるよう、1階席のものより太く長い
                        Quaternion tilt = Quaternion.Euler(Random.Range(-20f, 10f), 0f, Random.Range(-25f, 25f));
                        lights[g].Add(Piece(cube, new Vector3(px + 0.22f, top + 1.2f * s, pz - 0.2f), tilt, new Vector3(0.09f, 0.46f, 0.09f)));
                    }
                }
            }

            // 最前列の手すりの帯（会場の基調色で光り、pingに合わせて色が変わる）
            float frontRow = length + Flare * UpperDepth * 2f;
            lines.Add(Piece(cube, new Vector3(0f, UpperBase - 0.5f, front - 0.04f), Quaternion.identity, new Vector3(frontRow, 0.34f, 0.06f)));

            // 外壁。上の縁に光る線、途中に通路の明かり。
            float back = front + UpperDepth * UpperTiers;
            float wallLength = length + Flare * (back - front + 1.2f) * 2f;
            float topTier = UpperBase + UpperRise * (UpperTiers - 1);
            structure.Add(Piece(cube, new Vector3(0f, RoofHeight * 0.5f, back + 0.3f), Quaternion.identity, new Vector3(wallLength, RoofHeight, 0.6f)));
            lines.Add(Piece(cube, new Vector3(0f, RoofHeight - 0.3f, back - 0.04f), Quaternion.identity, new Vector3(wallLength, 0.12f, 0.06f)));
            for (float x = -wallLength * 0.5f + 3f; x < wallLength * 0.5f - 2f; x += 6f)
            {
                doors.Add(Piece(cube, new Vector3(x, topTier + 2.6f, back - 0.04f), Quaternion.identity, new Vector3(1.7f, 1.1f, 0.06f)));
            }

            // 屋根の骨組みと、そこに並ぶ照明
            float trussZ = front + 5f;
            float trussLength = length + Flare * 5f * 2f;
            structure.Add(Piece(cube, new Vector3(0f, RoofHeight - 0.6f, trussZ), Quaternion.identity, new Vector3(trussLength, 0.35f, 0.35f)));
            structure.Add(Piece(cube, new Vector3(0f, RoofHeight - 0.6f, (trussZ + back) * 0.5f), Quaternion.identity, new Vector3(0.3f, 0.3f, back - trussZ)));
            for (float x = -trussLength * 0.5f + 2f; x < trussLength * 0.5f - 1f; x += 4f)
            {
                lamps.Add(Piece(Look.LowSphere, new Vector3(x, RoofHeight - 0.95f, trussZ), Quaternion.identity, Vector3.one * 0.42f));
            }

            Look.Shape("Deck", frame, Combine(structure), Look.Lit(Look.StandColor, 0.3f), Vector3.zero);
            Look.Shape("Deck Lines", frame, Combine(lines), Look.AccentDim, Vector3.zero);
            Look.Shape("Concourse", frame, Combine(doors), Look.Glow(new Color(1f, 0.74f, 0.42f), 0.9f), Vector3.zero);
            Look.Shape("Roof Lamps", frame, Combine(lamps), Look.Glow(new Color(0.82f, 0.9f, 1f), 2.4f), Vector3.zero);

            Material[] shades = { Look.Lit(new Color(0.07f, 0.08f, 0.14f), 0.2f), Look.Lit(new Color(0.10f, 0.08f, 0.15f), 0.2f) };
            Material[] penlights = { Look.Glow(Look.Cyan, 2.2f), Look.Glow(Look.Pink, 2.2f) };
            for (int g = 0; g < 2; g++)
            {
                Transform bodyObject = Look.Shape("Far Crowd", frame, Combine(bodies[g]), shades[g], Vector3.zero).transform;
                Transform lightObject = Look.Shape("Far Penlights", frame, Combine(lights[g]), penlights[g], Vector3.zero).transform;
                crowd.Add(new CrowdGroup
                {
                    bodies = bodyObject,
                    lights = lightObject,
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    speed = Random.Range(2.2f, 3.4f)
                });
            }

            // 屋根から1階席へ落ちる光の筋（動かない）。結果画面では天井の照明と一緒に消える。
            bool side = front > 0f;
            // 遊んでいる画面が白っぽくならないよう、天井の動く照明より細く、淡くする
            Mesh cone = Look.Tube(0.015f, 0.07f, true);
            Material pinkBeam = Look.Additive(Look.Pink, 0.07f, 1.5f);
            for (int i = 0; i < (side ? 2 : 1); i++)
            {
                float x = side ? (i == 0 ? -1f : 1f) * length * 0.27f : 0f;
                Vector3 from = frame.TransformPoint(new Vector3(x, RoofHeight - 1.1f, trussZ));
                Vector3 to = frame.TransformPoint(new Vector3(x * 0.7f, 1.5f, front - 7.5f));
                Transform beam = Look.Shape("Roof Beam", overhead, cone, (sections.Count + i) % 2 == 0 ? Look.AccentBeam : pinkBeam, Vector3.zero).transform;
                beam.position = from;
                beam.rotation = Quaternion.LookRotation(to - from);
                beam.localScale = Vector3.one * (to - from).magnitude;
            }
        }

        // 遠くの観客1人ぶんの、頂点の少ないかたまり（1階席の観客は頭と体の2つの球。2階席は数が多いので1つにする）
        static Mesh farPerson;
        static Mesh FarPerson
        {
            get
            {
                if (farPerson != null) return farPerson;
                const int Lon = 6, Lat = 4;
                Vector3[] vertices = new Vector3[(Lon + 1) * (Lat + 1)];
                Vector3[] normals = new Vector3[vertices.Length];
                int[] triangles = new int[Lon * Lat * 6];
                for (int y = 0; y <= Lat; y++)
                {
                    float polar = y / (float)Lat * Mathf.PI;
                    for (int x = 0; x <= Lon; x++)
                    {
                        float around = x / (float)Lon * Mathf.PI * 2f;
                        Vector3 n = new Vector3(Mathf.Sin(polar) * Mathf.Cos(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(around));
                        vertices[y * (Lon + 1) + x] = n * 0.5f;
                        normals[y * (Lon + 1) + x] = n;
                    }
                }
                int t = 0;
                for (int y = 0; y < Lat; y++)
                {
                    for (int x = 0; x < Lon; x++)
                    {
                        int a = y * (Lon + 1) + x, b = a + Lon + 1;
                        triangles[t++] = a;
                        triangles[t++] = a + 1;
                        triangles[t++] = b;
                        triangles[t++] = a + 1;
                        triangles[t++] = b + 1;
                        triangles[t++] = b;
                    }
                }
                farPerson = new Mesh { name = "Far Person", vertices = vertices, normals = normals, triangles = triangles };
                return farPerson;
            }
        }

        void BuildFlashes()
        {
            GameObject go = new GameObject("Flashes");
            go.transform.SetParent(transform, false);
            flashes = go.AddComponent<ParticleSystem>();
            flashes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = flashes.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startSpeed = 0f;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = flashes.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = flashes.shape;
            shape.enabled = false;

            ParticleSystemRenderer particleRenderer = go.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = Look.Glow(Color.white, 3f);
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // 2階席のどこかで、カメラのフラッシュを1つ光らせる
        void Flash()
        {
            if (flashes == null || sections.Count == 0) return;
            Section section = sections[flashRandom.Next(sections.Count)];
            int tier = flashRandom.Next(UpperTiers);
            float depth = UpperDepth * tier;
            float row = section.length + Flare * depth * 2f;
            float x = ((float)flashRandom.NextDouble() - 0.5f) * (row - 1f);
            Vector3 local = new Vector3(x, UpperBase + UpperRise * tier + 1.35f, section.front + depth + UpperDepth * 0.4f);
            ParticleSystem.EmitParams flash = new ParticleSystem.EmitParams
            {
                position = section.frame.TransformPoint(local),
                velocity = Vector3.zero,
                startLifetime = 0.07f + (float)flashRandom.NextDouble() * 0.08f,
                startSize = 0.35f + (float)flashRandom.NextDouble() * 0.3f,
                startColor = Color.white
            };
            flashes.Emit(flash, 1);
        }

        void BuildConfetti()
        {
            GameObject go = new GameObject("Confetti");
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.LookRotation(Vector3.up);
            confetti = go.AddComponent<ParticleSystem>();
            confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = confetti.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.17f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.1f;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            Gradient colors = new Gradient();
            colors.SetKeys(
                new[]
                {
                    new GradientColorKey(Look.Cyan, 0f), new GradientColorKey(Look.Pink, 0.33f),
                    new GradientColorKey(GrayBox.Target, 0.66f), new GradientColorKey(Color.white, 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };

            ParticleSystem.EmissionModule emission = confetti.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = confetti.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.4f;

            ParticleSystemRenderer particleRenderer = go.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = Look.Glow(Color.white, 1.6f);
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
