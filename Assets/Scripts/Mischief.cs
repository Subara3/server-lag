using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// お遊びの要素：転んでいる間に出るサポート窓口ふうの一言、会場を横切る猫、蹴れるビーチボール。
    /// どれも当たり判定を持たず、プレイヤーの動き・飲み物・時間には一切さわらない（難しさは変わらない）。
    /// 乱数も自前のものを使い、ゲーム本体の乱数の並びを変えない。
    /// </summary>
    public class Mischief : MonoBehaviour
    {
        /// <summary>転んでいる間に出す一言。全部出るまで同じものは出さない。</summary>
        public static readonly string[] SupportLines =
        {
            "YOUR CONTROLLER IS PROBABLY FINE.",
            "THIS IS NOT A HARDWARE PROBLEM.",
            "HAVE YOU TRIED BLAMING THE WI-FI?",
            "INPUT RECEIVED. BODY UNAVAILABLE.",
            "KEYBOARD STATUS: INNOCENT.",
            "THE FLOOR IS WORKING AS INTENDED.",
            "PLEASE DO NOT SHAKE THE MONITOR.",
            "NO REFUNDS ON SPILLED DRINKS.",
            "YOUR CALL IS IMPORTANT TO US. PLEASE HOLD.",
            "HAVE YOU TRIED TURNING THE WAITER OFF AND ON AGAIN?",
            "SKILL ISSUE NOT DETECTED. PROBABLY."
        };
        const string CatSawLine = "THE CAT SAW THAT.";
        const string CatScaredLine = "YOU SCARED THE CAT. +0 POINTS.";
        public const string BallLine = "KICKING THE BALL IS WORTH 0 POINTS.";
        const string BallAgainLine = "STILL 0 POINTS.";

        const float BallRadius = 0.36f;
        const float CatScale = 1.3f, CatWalkSpeed = 1.7f, CatRunSpeed = 7.5f, CatNoticeDistance = 1.5f;
        const float ToastSeconds = 2.6f;
        // 転んだときの一言は「SPILLED!」が消えてから見えるので、その分長く出す
        const float FallToastSeconds = ToastSeconds + 0.9f;

        /// <summary>画面に出す一言（Hud が描く）。Toast が文、ToastTag が左の札、ToastUntil まで出す（Time.unscaledTime）。</summary>
        public string Toast { get; private set; } = "";
        public string ToastTag { get; private set; } = "";
        public float ToastAt { get; private set; }
        public float ToastUntil { get; private set; }

        /// <summary>この回でボールを蹴った回数と、猫を驚かせた回数。成績には関係しない。</summary>
        public int BallKicks { get; private set; }
        public int CatsStartled { get; private set; }

        public Transform Ball => ball;
        public Transform Cat => cat;
        public bool CatVisible => catState != CatState.Away;
        public bool CatWatching => catState == CatState.Watching;
        bool On { get; set; } = true;

        enum CatState
        {
            Away,
            Walking,
            Hopping,
            Fleeing,
            Watching
        }

        Game game;
        readonly System.Random dice = new System.Random();
        readonly List<int> unusedLines = new List<int>();
        float halfX = 10f, halfZ = 7f;
        bool built;
        PlayerRunner.Mode lastPlayerMode = PlayerRunner.Mode.Running;
        Rigidbody playerBody;

        // ボール
        Transform ball;
        Vector3 ballVelocity;
        float kickCooldown;

        // 猫
        Transform cat, catModel, catTail, catHead;
        readonly Transform[] catLegs = new Transform[4];
        readonly List<Renderer> catFur = new List<Renderer>();
        CatState catState = CatState.Away;
        Vector3 catTarget;
        float catTimer, catNextVisit, catStride, catHop, catSit, catShown, catLinger;
        int catTurns;

        static readonly Color[] FurColors =
        {
            new Color(1f, 0.62f, 0.2f),
            new Color(0.96f, 0.95f, 0.9f),
            new Color(0.7f, 0.75f, 0.84f),
            new Color(1f, 0.88f, 0.66f)
        };

        public void Setup(Game owner)
        {
            game = owner;
        }

        /// <summary>お遊び要素を出すか（booth.json の mischief）。消すと、猫もボールも一言も出ない。</summary>
        public void SetOn(bool on)
        {
            On = on;
            if (!on)
            {
                Toast = "";
                ToastUntil = 0f;
                catState = CatState.Away;
            }
            if (ball != null) ball.gameObject.SetActive(on);
            if (cat != null) cat.gameObject.SetActive(on && catState != CatState.Away);
        }

        /// <summary>回の始まり：数を0に戻す。猫とボールは、いる場所のままにする。</summary>
        public void ResetForRun()
        {
            BallKicks = 0;
            CatsStartled = 0;
            Toast = "";
            ToastUntil = 0f;
            lastPlayerMode = PlayerRunner.Mode.Running;
        }

        void Start()
        {
            if (game == null) game = GetComponentInParent<Game>();
            if (game == null)
            {
                enabled = false;
                return;
            }
            halfX = Mathf.Max(3f, game.tuning.arenaSize.x * 0.5f);
            halfZ = Mathf.Max(3f, game.tuning.arenaSize.y * 0.5f);
            BuildBall();
            BuildCat();
            built = true;
            catNextVisit = Time.time + Range(7f, 12f);
            PlaceBall(FreeSpot(BallRadius + 0.15f, 4f));
            SetOn(On);
        }

        void Update()
        {
            if (!built || !On || game == null) return;
            float dt = Time.deltaTime;
            PlayerRunner player = game.Player;
            WatchPlayer(player);
            if (dt <= 0f) return;
            UpdateBall(dt, player);
            UpdateCat(dt, player);
        }

        // ---- 一言 ----

        void Say(string speaker, string text, float seconds = ToastSeconds)
        {
            ToastTag = speaker;
            Toast = text;
            ToastAt = Time.unscaledTime;
            ToastUntil = ToastAt + seconds;
        }

        bool ToastFree => Time.unscaledTime >= ToastUntil;

        // プレイヤーが転んだ瞬間を見つけて、一言を出す
        void WatchPlayer(PlayerRunner player)
        {
            if (player == null) return;
            PlayerRunner.Mode mode = player.State;
            if (mode == PlayerRunner.Mode.Tumbling && lastPlayerMode == PlayerRunner.Mode.Running && game.State != GameState.Title)
            {
                bool catNear = CatVisible && catState != CatState.Fleeing && Arena.FlatDistance(cat.position, player.transform.position) < 8f;
                if (catNear && catState != CatState.Hopping)
                {
                    // 猫が寄ってきて、座って見ている
                    catState = CatState.Watching;
                    catTimer = 0f;
                    catLinger = 1.6f;
                }
                if (catNear && dice.NextDouble() < 0.5) Say("CAT", CatSawLine, FallToastSeconds);
                else Say("SUPPORT", NextSupportLine(), FallToastSeconds);
            }
            lastPlayerMode = mode;
        }

        string NextSupportLine()
        {
            if (unusedLines.Count == 0)
            {
                for (int i = 0; i < SupportLines.Length; i++) unusedLines.Add(i);
            }
            int pick = dice.Next(unusedLines.Count);
            int index = unusedLines[pick];
            unusedLines.RemoveAt(pick);
            return SupportLines[index];
        }

        // ---- ボール ----

        void BuildBall()
        {
            ball = new GameObject("Beach Ball").transform;
            ball.SetParent(transform, false);
            float d = BallRadius * 2f;
            GrayBox.Sphere("Skin", ball, Vector3.zero, new Vector3(d, d, d), Look.Lit(new Color(0.96f, 0.96f, 0.92f), 0.6f), false);
            // 転がりが見えるように、色の帯を3本巻く
            Color[] bands = { Hud.Hot, Look.Pink, Look.Cyan };
            for (int i = 0; i < bands.Length; i++)
            {
                GameObject band = GrayBox.Cylinder("Band", ball, Vector3.zero, new Vector3(d * 1.012f, d * 0.16f, d * 1.012f), Look.Lit(bands[i], 0.6f), false);
                band.transform.localRotation = Quaternion.Euler(i == 1 ? 90f : 0f, 0f, i == 2 ? 90f : 0f);
            }
        }

        /// <summary>ボールをその場所の床に置く。</summary>
        public void PlaceBall(Vector3 position)
        {
            if (ball == null) return;
            ball.position = new Vector3(position.x, BallRadius, position.z);
            ballVelocity = Vector3.zero;
            kickCooldown = 0f;
        }

        void UpdateBall(float dt, PlayerRunner player)
        {
            kickCooldown -= dt;
            Vector3 position = ball.position;

            // プレイヤーが触れたら蹴られる（プレイヤーの側には何も起きない）
            KickBallIfTouched(player, position);

            // 重力、床での弾み、転がりの減速
            position = StepBallPhysics(dt, position);
            ball.position = position;

            // 進んだ分だけ回す
            Vector3 roll = new Vector3(ballVelocity.x, 0f, ballVelocity.z);
            if (roll.sqrMagnitude > 0.0001f)
            {
                Vector3 axis = Vector3.Cross(Vector3.up, roll.normalized);
                ball.Rotate(axis, roll.magnitude * dt / BallRadius * Mathf.Rad2Deg, Space.World);
            }

            // 飛んできたボールに、猫が驚く
            if (CatVisible && catState != CatState.Fleeing && catState != CatState.Hopping && roll.sqrMagnitude > 9f
                && Arena.FlatDistance(position, cat.position) < 0.9f) StartleCat(position, false);
        }

        void KickBallIfTouched(PlayerRunner player, Vector3 position)
        {
            if (player != null && kickCooldown <= 0f && game.State == GameState.Playing)
            {
                Vector3 from = player.transform.position;
                float reach = BallRadius + 0.5f;
                if (Arena.FlatDistance(from, position) < reach && position.y < 1.3f)
                {
                    Vector3 away = position - from;
                    away.y = 0f;
                    Vector3 run = PlayerVelocity(player);
                    run.y = 0f;
                    if (away.sqrMagnitude < 0.0004f) away = run.sqrMagnitude > 0.01f ? run : Vector3.forward;
                    away.Normalize();
                    bool running = player.State == PlayerRunner.Mode.Running;
                    float speed = Mathf.Clamp(run.magnitude * 1.7f, 4.5f, 13f) * (running ? 1f : 0.6f);
                    Vector3 direction = (away + run.normalized * 0.8f).normalized;
                    ballVelocity = direction * speed + Vector3.up * (running ? 4.6f : 2.5f);
                    kickCooldown = 0.35f;
                    if (running)
                    {
                        BallKicks++;
                        if (game.Sfx != null) game.Sfx.PlayBonk();
                        if (!game.IsDemo && ToastFree)
                        {
                            if (BallKicks == 1) Say("BALL", BallLine);
                            else if (BallKicks % 5 == 0) Say("BALL", BallAgainLine, 1.8f);
                        }
                    }
                }
            }
        }

        Vector3 StepBallPhysics(float dt, Vector3 position)
        {
            ballVelocity.y -= 15f * dt;
            Vector3 step = ballVelocity * dt;

            // 箱や人には、当たったことにして跳ね返る（相手には何も起きない）
            Vector3 flat = new Vector3(step.x, 0f, step.z);
            float distance = flat.magnitude;
            if (distance > 0.0005f && Physics.SphereCast(position, BallRadius * 0.9f, flat / distance, out RaycastHit hit, distance + 0.02f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<PlayerRunner>() == null && Mathf.Abs(hit.normal.y) < 0.6f)
            {
                Vector3 normal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                Vector3 side = new Vector3(ballVelocity.x, 0f, ballVelocity.z);
                side = Vector3.Reflect(side, normal) * 0.6f;
                ballVelocity = new Vector3(side.x, ballVelocity.y, side.z);
                step = new Vector3(0f, step.y, 0f);
            }
            position += step;

            if (position.y < BallRadius)
            {
                position.y = BallRadius;
                ballVelocity.y = ballVelocity.y < -1.2f ? -ballVelocity.y * 0.58f : 0f;
                float slow = Mathf.Exp(-1.1f * dt);
                ballVelocity.x *= slow;
                ballVelocity.z *= slow;
            }
            // 会場の外へは出ない
            float limitX = halfX - BallRadius - 0.3f, limitZ = halfZ - BallRadius - 0.3f;
            if (Mathf.Abs(position.x) > limitX)
            {
                position.x = Mathf.Sign(position.x) * limitX;
                ballVelocity.x = -ballVelocity.x * 0.7f;
            }
            if (Mathf.Abs(position.z) > limitZ)
            {
                position.z = Mathf.Sign(position.z) * limitZ;
                ballVelocity.z = -ballVelocity.z * 0.7f;
            }

            return position;
        }

        Vector3 PlayerVelocity(PlayerRunner player)
        {
            if (playerBody == null) playerBody = player.GetComponent<Rigidbody>();
            return playerBody != null ? playerBody.linearVelocity : Vector3.zero;
        }

        // ---- 猫 ----

        void BuildCat()
        {
            cat = new GameObject("Cat").transform;
            cat.SetParent(transform, false);
            // 形の原点は後ろ足の付け根の真下（座るとき、ここを軸に体を起こす）
            catModel = new GameObject("Model").transform;
            catModel.SetParent(cat, false);
            catModel.localPosition = new Vector3(0f, 0f, -0.2f);

            Material fur = Look.Lit(FurColors[0], 0.25f);
            Material eye = Look.Glow(new Color(0.75f, 1f, 0.3f), 0.8f);
            Material nose = Look.Lit(Look.Pink, 0.4f);
            Material white = Look.Lit(new Color(0.97f, 0.97f, 0.94f), 0.25f);
            Material dark = Look.Lit(Look.Ink, 0.5f);

            Fur(GrayBox.Box("Body", catModel, new Vector3(0f, 0.27f, 0.2f), new Vector3(0.2f, 0.19f, 0.5f), fur, false));
            catHead = new GameObject("Head").transform;
            catHead.SetParent(catModel, false);
            catHead.localPosition = new Vector3(0f, 0.38f, 0.5f);
            Fur(GrayBox.Box("Skull", catHead, Vector3.zero, new Vector3(0.23f, 0.2f, 0.2f), fur, false));
            for (int side = -1; side <= 1; side += 2)
            {
                // 耳は、箱を45度まわして三角に見せる
                GameObject ear = GrayBox.Box("Ear", catHead, new Vector3(side * 0.075f, 0.1f, -0.02f), new Vector3(0.085f, 0.085f, 0.05f), fur, false);
                ear.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Fur(ear);
                GrayBox.Sphere("Eye", catHead, new Vector3(side * 0.058f, 0.03f, 0.1f), new Vector3(0.055f, 0.062f, 0.02f), eye, false);
                // 縦長の瞳
                GrayBox.Box("Pupil", catHead, new Vector3(side * 0.058f, 0.03f, 0.108f), new Vector3(0.016f, 0.05f, 0.01f), dark, false);
            }
            GrayBox.Box("Muzzle", catHead, new Vector3(0f, -0.05f, 0.1f), new Vector3(0.12f, 0.07f, 0.03f), white, false);
            GrayBox.Box("Nose", catHead, new Vector3(0f, -0.028f, 0.118f), new Vector3(0.035f, 0.025f, 0.012f), nose, false);

            catTail = new GameObject("Tail").transform;
            catTail.SetParent(catModel, false);
            catTail.localPosition = new Vector3(0f, 0.33f, -0.04f);
            Fur(GrayBox.Box("Tail Fur", catTail, new Vector3(0f, 0.13f, 0f), new Vector3(0.05f, 0.26f, 0.05f), fur, false));
            GrayBox.Box("Tail Tip", catTail, new Vector3(0f, 0.285f, 0f), new Vector3(0.056f, 0.07f, 0.056f), white, false);

            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float side = i % 2 == 0 ? -1f : 1f;
                Transform hip = new GameObject(front ? "Front Leg" : "Hind Leg").transform;
                hip.SetParent(catModel, false);
                hip.localPosition = new Vector3(side * 0.07f, 0.19f, front ? 0.4f : 0.02f);
                Fur(GrayBox.Box("Leg", hip, new Vector3(0f, -0.095f, 0f), new Vector3(0.06f, 0.19f, 0.06f), fur, false));
                GrayBox.Box("Sock", hip, new Vector3(0f, -0.166f, 0f), new Vector3(0.066f, 0.05f, 0.066f), white, false);
                catLegs[i] = hip;
            }
            cat.localScale = Vector3.one * CatScale;
            cat.gameObject.SetActive(false);
        }

        void Fur(GameObject part)
        {
            catFur.Add(part.GetComponent<Renderer>());
        }

        /// <summary>猫をその場所に出し、to へ向かって歩かせる（確かめるとき用。ふだんは時間で勝手に出てくる）。</summary>
        public void SummonCat(Vector3 from, Vector3 to)
        {
            if (cat == null || !On) return;
            Material fur = Look.Lit(FurColors[dice.Next(FurColors.Length)], 0.25f);
            foreach (Renderer part in catFur)
            {
                if (part != null) part.sharedMaterial = fur;
            }
            cat.position = new Vector3(from.x, 0f, from.z);
            catTarget = new Vector3(to.x, 0f, to.z);
            Face(catTarget, 1000f);
            catState = CatState.Walking;
            catTimer = 0f;
            catHop = 0f;
            catSit = 0f;
            catShown = 0f;
            catTurns = 0;
            cat.gameObject.SetActive(true);
            PoseCat();
        }

        void UpdateCat(float dt, PlayerRunner player)
        {
            if (catState == CatState.Away)
            {
                if (Time.time >= catNextVisit) BeginVisit();
                return;
            }
            catShown = Mathf.MoveTowards(catShown, 1f, dt * 3f);
            Vector3 playerAt = player != null ? player.transform.position : new Vector3(999f, 0f, 999f);
            bool playing = game.State == GameState.Playing && player != null;

            switch (catState)
            {
                case CatState.Walking:
                    if (playing && player.State == PlayerRunner.Mode.Running && Arena.FlatDistance(playerAt, cat.position) < CatNoticeDistance)
                    {
                        StartleCat(playerAt, true);
                        break;
                    }
                    // 前がふさがっていたら向きを変える
                    if (Blocked(cat.forward))
                    {
                        if (++catTurns > 6) StartleCat(cat.position + cat.forward, false);
                        else catTarget = EdgePoint(Quaternion.Euler(0f, (dice.NextDouble() < 0.5 ? -1f : 1f) * Range(70f, 120f), 0f) * cat.forward);
                    }
                    if (MoveCat(CatWalkSpeed, dt)) LeaveCat();
                    break;

                case CatState.Hopping:
                    catTimer += dt;
                    catHop = Mathf.Sin(Mathf.Clamp01(catTimer / 0.42f) * Mathf.PI) * 0.55f;
                    if (catTimer >= 0.42f)
                    {
                        catHop = 0f;
                        catState = CatState.Fleeing;
                    }
                    break;

                case CatState.Fleeing:
                    if (MoveCat(CatRunSpeed, dt)) LeaveCat();
                    break;

                case CatState.Watching:
                    catTimer += dt;
                    bool down = playing && player.State != PlayerRunner.Mode.Running;
                    bool over = game.State == GameState.Over;
                    // 起き上がったあとも、少しの間は座ったまま見ている。結果の画面まで居座ったら、しばらくして帰る
                    if (down || over) catLinger = 1.6f;
                    else catLinger -= dt;
                    if (catLinger <= 0f || game.State == GameState.Title || (over && catTimer > 7f))
                    {
                        ResumeWalk();
                        break;
                    }
                    Vector3 toward = playerAt - cat.position;
                    toward.y = 0f;
                    if ((down || over) && toward.magnitude > 1.5f && !Blocked(toward.normalized))
                    {
                        // 倒れた人のそばまで駆け寄る
                        catTarget = new Vector3(playerAt.x, 0f, playerAt.z);
                        MoveCat(4.8f, dt);
                        catSit = Mathf.MoveTowards(catSit, 0f, dt * 5f);
                    }
                    else
                    {
                        Face(playerAt, dt * 360f);
                        catSit = Mathf.MoveTowards(catSit, 1f, dt * 5f);
                    }
                    break;
            }
            PoseCat();
        }

        void BeginVisit()
        {
            // 何もない道が見つかったときだけ出てくる
            for (int attempt = 0; attempt < 10; attempt++)
            {
                Vector3 from = EdgePoint(Quaternion.Euler(0f, Range(0f, 360f), 0f) * Vector3.forward);
                Vector3 to = EdgePoint(-from.normalized + new Vector3(Range(-0.6f, 0.6f), 0f, Range(-0.6f, 0.6f)));
                Vector3 path = to - from;
                if (path.magnitude < 6f) continue;
                PlayerRunner player = game.Player;
                if (player != null && Arena.FlatDistance(player.transform.position, from) < 5f) continue;
                if (Physics.SphereCast(from + Vector3.up * 0.4f, 0.3f, path.normalized, out RaycastHit hit, path.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<PlayerRunner>() == null) continue;
                SummonCat(from, to);
                return;
            }
            catNextVisit = Time.time + 4f;
        }

        void ResumeWalk()
        {
            catState = CatState.Walking;
            catTurns = 0;
            catTarget = EdgePoint(cat.forward);
        }

        void LeaveCat()
        {
            catState = CatState.Away;
            cat.gameObject.SetActive(false);
            catNextVisit = Time.time + Range(16f, 28f);
        }

        // 跳び上がってから、threat と反対の端へ逃げる
        void StartleCat(Vector3 threat, bool byPlayer)
        {
            Vector3 away = cat.position - threat;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0004f) away = -cat.forward;
            catTarget = EdgePoint(away.normalized);
            catState = CatState.Hopping;
            catTimer = 0f;
            catSit = 0f;
            if (!byPlayer) return;
            CatsStartled++;
            if (!game.IsDemo && ToastFree) Say("CAT", CatScaredLine);
        }

        // 猫を catTarget へ進める。着いたら true。
        bool MoveCat(float speed, float dt)
        {
            Vector3 to = catTarget - cat.position;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance < 0.15f) return true;
            Face(catTarget, dt * 540f);
            cat.position += to / distance * Mathf.Min(distance, speed * dt);
            catStride += speed * dt * 7.5f;
            return false;
        }

        void Face(Vector3 point, float maxDegrees)
        {
            Vector3 look = point - cat.position;
            look.y = 0f;
            if (look.sqrMagnitude < 0.0001f) return;
            cat.rotation = Quaternion.RotateTowards(cat.rotation, Quaternion.LookRotation(look.normalized, Vector3.up), maxDegrees);
        }

        bool Blocked(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return false;
            return Physics.SphereCast(cat.position + Vector3.up * 0.4f, 0.25f, direction.normalized, out RaycastHit hit, 0.9f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<PlayerRunner>() == null;
        }

        // 足の振り、しっぽ、座った姿勢
        void PoseCat()
        {
            bool moving = catState == CatState.Walking || catState == CatState.Fleeing || (catState == CatState.Watching && catSit < 0.05f);
            float swing = moving ? (catState == CatState.Fleeing ? 48f : 26f) : 0f;
            float sit = Mathf.SmoothStep(0f, 1f, catSit);
            float air = catHop > 0.01f ? 1f : 0f;
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                // 対角の足をそろえて振る
                float phase = (i == 0 || i == 3) ? 0f : Mathf.PI;
                float angle = Mathf.Sin(catStride + phase) * swing;
                // 座ると、前足はまっすぐ下、後ろ足は前へたたむ（体を34度起こすので、その分を引く）。跳んだときは4本とも広げる
                angle = Mathf.Lerp(angle, front ? 34f : -56f, sit);
                angle = Mathf.Lerp(angle, front ? -50f : 50f, air);
                catLegs[i].localRotation = Quaternion.Euler(angle, 0f, 0f);
            }
            float bob = moving ? Mathf.Abs(Mathf.Sin(catStride)) * 0.018f : 0f;
            catModel.localPosition = new Vector3(0f, bob + catHop, -0.2f);
            catModel.localRotation = Quaternion.Euler(-34f * sit + (air > 0f ? -14f : 0f), 0f, 0f);
            catHead.localRotation = Quaternion.Euler(30f * sit, 0f, 0f);
            float wave = Mathf.Sin(Time.time * (catState == CatState.Watching ? 2.2f : 5f)) * 16f;
            catTail.localRotation = Quaternion.Euler(-24f + (air > 0f ? 24f : 0f) + 14f * sit, 0f, wave);
            // 出てくるときは、小さいところからふくらむ
            cat.localScale = Vector3.one * (CatScale * Mathf.SmoothStep(0.05f, 1f, catShown));
        }

        // ---- 場所選び ----

        float Range(float min, float max)
        {
            return min + (float)dice.NextDouble() * (max - min);
        }

        // 会場の中心から direction の向きへ進んだ、壁ぎわの点
        Vector3 EdgePoint(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;
            direction.Normalize();
            float limitX = halfX - 0.9f, limitZ = halfZ - 0.9f;
            float scale = Mathf.Min(Mathf.Abs(direction.x) > 0.0001f ? limitX / Mathf.Abs(direction.x) : float.MaxValue,
                Mathf.Abs(direction.z) > 0.0001f ? limitZ / Mathf.Abs(direction.z) : float.MaxValue);
            return direction * scale;
        }

        // 何にも重ならず、プレイヤーから離れた床の点
        Vector3 FreeSpot(float radius, float fromPlayer)
        {
            PlayerRunner player = game.Player;
            Vector3 spot = new Vector3(0f, 0f, 2f);
            for (int attempt = 0; attempt < 24; attempt++)
            {
                spot = new Vector3(Range(-halfX + 3f, halfX - 3f), 0f, Range(-halfZ + 3f, halfZ - 3f));
                if (player != null && Arena.FlatDistance(player.transform.position, spot) < fromPlayer) continue;
                if (spot.magnitude < fromPlayer) continue;
                if (!Physics.CheckSphere(spot + Vector3.up * (radius + 0.05f), radius, ~0, QueryTriggerInteraction.Ignore)) return spot;
            }
            return spot;
        }
    }
}
