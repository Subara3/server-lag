using System;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 会場の人物（運ぶ係、観客、席の選手）の見た目。
    /// 骨つきのモデル（Humanoid）が読めればそれを使い、歩く・走る・座る・手足をばたつかせる、を動かす。
    /// 読めないときは、球・カプセル・箱だけで組んだ丸い頭の二頭身キャラに切り替える。
    /// 当たり判定や移動は持たない。置かれた先（プレイヤー、歩く人、席の選手）の動きを見て、見た目だけを変える。
    /// 原点は体の中心（立っているとき床から0.9m）。
    /// </summary>
    public class Character : MonoBehaviour
    {
        public enum Kind
        {
            /// <summary>飲み物を運ぶ係（プレイヤー）。帽子とエプロン、右手にお盆。</summary>
            Staff,
            /// <summary>会場を歩く観客。髪型と小物がばらばら。</summary>
            Fan,
            /// <summary>席に座る選手。ヘッドセットをつけている。</summary>
            Athlete
        }

        static readonly Color[] Skins =
        {
            new Color(1.00f, 0.86f, 0.74f), new Color(0.96f, 0.76f, 0.60f),
            new Color(0.80f, 0.58f, 0.42f), new Color(0.56f, 0.39f, 0.29f)
        };

        static readonly Color[] Hairs =
        {
            new Color(0.13f, 0.10f, 0.10f), new Color(0.36f, 0.21f, 0.12f), new Color(0.93f, 0.78f, 0.36f),
            new Color(0.96f, 0.47f, 0.62f), new Color(0.42f, 0.78f, 0.96f), new Color(0.86f, 0.86f, 0.92f)
        };

        /// <summary>観客の服の色。</summary>
        public static readonly Color[] Outfits =
        {
            new Color(0.98f, 0.80f, 0.25f), new Color(0.45f, 0.85f, 0.55f), new Color(0.95f, 0.52f, 0.45f),
            new Color(0.62f, 0.55f, 0.95f), new Color(0.35f, 0.80f, 0.85f), new Color(0.95f, 0.65f, 0.85f),
            new Color(0.88f, 0.90f, 0.95f), new Color(0.98f, 0.62f, 0.25f)
        };

        static readonly Vector3 EyeSize = new Vector3(0.10f, 0.15f, 0.06f);
        static readonly Vector3 MouthSize = new Vector3(0.07f, 0.035f, 0.03f);
        static readonly Vector3 MouthOpenSize = new Vector3(0.09f, 0.10f, 0.03f);
        const float StrideLength = 2.2f;
        // モデルの歩き・走りの動きが、等倍でちょうど合う速さ（m/s）
        const float WalkSpeed = 1.5f;
        const float RunSpeed = 5.2f;
        // 座った選手の腰と、キーボードの高さ（Rig から見た高さ）
        const float SeatHipHeight = -0.10f;
        const float KeyboardHeight = 0.22f;
        // お盆を掲げる場所。右肩から見た、横・上・前へのずれ（腕の長さに対する割合）
        const float TrayOut = 0.62f, TrayUp = 0.22f, TrayForward = 0.16f;
        // 首の骨から頭の中心までの高さ
        const float HeadCenter = 0.11f;

        /// <summary>false にすると、モデルがあっても二頭身キャラを使う。</summary>
        public static bool UseModels = true;
        public static bool ModelsReady => UseModels && Humanoid.Available;
        /// <summary>確認用。名前を入れると、観客をそのモデルで作る。</summary>
        public static string ForceModel;

        /// <summary>倒れている間は true を返す関数。目を回した顔にする。</summary>
        public Func<bool> isDown;
        /// <summary>止まっている間、この相手のほうを向く。</summary>
        public Transform lookAt;
        /// <summary>true なら、進んでいる向きへ体を向ける（土台が回転しない「歩く人」用）。</summary>
        public bool turnWithMotion;
        /// <summary>係の右手が支える場所（お盆の裏）。モデルのときだけ使う。</summary>
        public Transform grip;

        public Transform Rig { get; private set; }
        /// <summary>係が持つお盆の位置。</summary>
        public Transform Hand { get; private set; }

        Kind kind;
        Transform head, footL, footR, armL, armR, eyeL, eyeR, mouth;
        GameObject eyes, dazedEyes;
        Vector3 footLBase, footRBase, headBase;
        Vector3 lastPosition;
        float speed, phase, seed;
        float worldYaw;
        bool hasYaw, wasUpright = true, dazed;
        float blinkWait, blinkLeft, cheerLeft;

        Humanoid human;
        Transform headset;
        GameObject stars;
        Quaternion headRestInverse = Quaternion.identity;
        bool down, cheering;

        /// <summary>見た目だけを持ち上げる高さ（ジャンプ）。当たり判定は動かない。</summary>
        public float lift;

        public static Character Build(Transform root, Kind characterKind, Color outfit)
        {
            Character character = root.gameObject.AddComponent<Character>();
            character.Assemble(characterKind, outfit);
            return character;
        }

        /// <summary>立っているときの向き（度）を決める。</summary>
        public void Face(float yaw)
        {
            worldYaw = yaw;
            hasYaw = true;
        }

        /// <summary>両手を上げて跳ねる。</summary>
        public void Cheer(float seconds)
        {
            cheerLeft = Mathf.Max(cheerLeft, seconds);
        }

        void Assemble(Kind characterKind, Color outfit)
        {
            kind = characterKind;
            seed = UnityEngine.Random.Range(0f, 100f);
            blinkWait = UnityEngine.Random.Range(0.5f, 4f);
            lastPosition = transform.position;

            if (ModelsReady && AssembleModel(outfit)) return;

            Material outfitMaterial = Look.Lit(outfit, 0.25f);
            Material skin = Look.Lit(Skins[UnityEngine.Random.Range(0, Skins.Length)], 0.3f);
            Material hair = Look.Lit(Hairs[UnityEngine.Random.Range(0, Hairs.Length)], 0.45f);
            Material ink = Look.Lit(Look.Ink, 0.6f);

            Rig = new GameObject("Rig").transform;
            Rig.SetParent(transform, false);

            GrayBox.Capsule("Body", Rig, new Vector3(0f, -0.3f, 0f), new Vector3(0.62f, 0.95f, 0.56f), outfitMaterial, false);

            // 頭。顔の部品は頭の中心からの位置で置く（頭の半径は0.39）
            headBase = new Vector3(0f, 0.42f, 0f);
            head = new GameObject("Head").transform;
            head.SetParent(Rig, false);
            head.localPosition = headBase;
            GrayBox.Sphere("Skull", head, Vector3.zero, Vector3.one * 0.78f, skin, false);

            eyes = new GameObject("Eyes");
            eyes.transform.SetParent(head, false);
            eyeL = BuildEye(-0.15f, ink);
            eyeR = BuildEye(0.15f, ink);

            dazedEyes = new GameObject("Dazed Eyes");
            dazedEyes.transform.SetParent(head, false);
            BuildCross(-0.15f, ink);
            BuildCross(0.15f, ink);
            dazedEyes.SetActive(false);

            Material blush = Look.Lit(new Color(1f, 0.56f, 0.6f), 0.2f);
            GrayBox.Sphere("Cheek L", head, new Vector3(-0.25f, -0.09f, 0.29f), new Vector3(0.11f, 0.07f, 0.04f), blush, false);
            GrayBox.Sphere("Cheek R", head, new Vector3(0.25f, -0.09f, 0.29f), new Vector3(0.11f, 0.07f, 0.04f), blush, false);
            mouth = GrayBox.Sphere("Mouth", head, new Vector3(0f, -0.115f, 0.368f), MouthSize, ink, false).transform;

            switch (kind)
            {
                case Kind.Staff:
                    BuildStaff(hair);
                    break;
                case Kind.Athlete:
                    BuildHair(hair);
                    BuildHeadset(outfit);
                    break;
                default:
                    BuildFan(hair, outfitMaterial);
                    break;
            }

            Material shoe = Look.Lit(Look.Paper, 0.4f);
            footLBase = new Vector3(-0.16f, -0.82f, 0.04f);
            footRBase = new Vector3(0.16f, -0.82f, 0.04f);
            footL = GrayBox.Sphere("Foot L", Rig, footLBase, new Vector3(0.26f, 0.16f, 0.36f), shoe, false).transform;
            footR = GrayBox.Sphere("Foot R", Rig, footRBase, new Vector3(0.26f, 0.16f, 0.36f), shoe, false).transform;
            // 座っている選手の足は机の下なので、作るだけで見せない
            if (kind == Kind.Athlete)
            {
                footL.gameObject.SetActive(false);
                footR.gameObject.SetActive(false);
            }

            armL = BuildArm(-1, outfitMaterial, skin);
            armR = BuildArm(1, outfitMaterial, skin);

            if (kind == Kind.Staff)
            {
                // 右手はお盆を持って上げたまま
                Vector3 shoulder = armR.localPosition;
                Vector3 tray = new Vector3(0.74f, 0.34f, 0.12f);
                armR.localRotation = Quaternion.FromToRotation(Vector3.down, (tray - shoulder).normalized);
                armR.localScale = new Vector3(1f, (tray - shoulder).magnitude / 0.42f, 1f);
                Hand = new GameObject("Hand").transform;
                Hand.SetParent(Rig, false);
                Hand.localPosition = tray;
            }
        }

        // 骨つきのモデルで組む。読めなかったら false を返す。
        bool AssembleModel(Color outfit)
        {
            Rig = new GameObject("Rig").transform;
            Rig.SetParent(transform, false);

            string model;
            Color? top;
            Color skinTone = Skins[UnityEngine.Random.Range(0, Skins.Length)];
            switch (kind)
            {
                case Kind.Staff:
                    model = Humanoid.StaffModel;
                    top = Look.StaffOrange;
                    skinTone = Skins[1];
                    break;
                case Kind.Athlete:
                    model = Humanoid.AthleteModels[UnityEngine.Random.Range(0, Humanoid.AthleteModels.Length)];
                    top = outfit;
                    break;
                default:
                    model = ForceModel ?? Humanoid.FanModels[UnityEngine.Random.Range(0, Humanoid.FanModels.Length)];
                    top = outfit;
                    break;
            }

            human = Humanoid.Spawn(Rig, model, top, skinTone, -0.9f);
            if (human == null)
            {
                Destroy(Rig.gameObject);
                return false;
            }
            human.CastShadows(kind == Kind.Staff);

            if (human.Head != null) headRestInverse = Quaternion.Inverse(Quaternion.Inverse(Rig.rotation) * human.Head.rotation);

            if (kind == Kind.Staff)
            {
                // お盆を構える場所：給仕の持ち方。ひじを曲げ、手のひらを上にして、肩の横の高さに掲げる。
                // 腕の長さに合わせて決めるので、モデルを替えてもひじの曲がり方が変わらない。
                Vector3 shoulder = Rig.InverseTransformPoint(human.Shoulder(1));
                float arm = human.ArmLength(1);
                Hand = new GameObject("Hand").transform;
                Hand.SetParent(Rig, false);
                Hand.localPosition = shoulder + new Vector3(TrayOut, TrayUp, TrayForward) * arm;
            }
            else if (kind == Kind.Athlete)
            {
                // 腰が椅子の高さに来るまで下げる（脚は LateUpdate で前へ曲げる）
                if (human.Hips != null)
                {
                    float hips = Rig.InverseTransformPoint(human.Hips.position).y;
                    human.Root.localPosition += new Vector3(0f, SeatHipHeight - hips, 0f);
                }
                headset = new GameObject("Headset").transform;
                headset.SetParent(Rig, false);
                headset.localScale = Vector3.one * 0.3f;
                head = headset;
                BuildHeadset(outfit);
            }

            // 倒れている間、頭の上を回る星
            stars = new GameObject("Stars");
            stars.transform.SetParent(Rig, false);
            Material star = Look.Glow(GrayBox.Target, 2.2f);
            for (int i = 0; i < 3; i++)
            {
                float angle = i * Mathf.PI * 2f / 3f;
                GrayBox.Sphere("Star", stars.transform, new Vector3(Mathf.Cos(angle) * 0.2f, i * 0.03f, Mathf.Sin(angle) * 0.2f), Vector3.one * 0.07f, star, false);
            }
            stars.SetActive(false);
            return true;
        }

        Transform BuildEye(float x, Material ink)
        {
            Transform eye = GrayBox.Sphere("Eye", eyes.transform, new Vector3(x, 0.02f, 0.352f), EyeSize, ink, false).transform;
            // 目の光。目の球の中での位置と大きさ
            GrayBox.Sphere("Shine", eye, new Vector3(0.18f, 0.22f, 0.4f), new Vector3(0.3f, 0.22f, 0.3f), Look.Glow(Color.white, 1f), false);
            return eye;
        }

        // 目を回したときの×印
        void BuildCross(float x, Material ink)
        {
            Transform cross = new GameObject("Cross").transform;
            cross.SetParent(dazedEyes.transform, false);
            cross.localPosition = new Vector3(x, 0.02f, 0.375f);
            Vector3 size = new Vector3(0.18f, 0.045f, 0.03f);
            GrayBox.Box("A", cross, Vector3.zero, size, ink, false).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            GrayBox.Box("B", cross, Vector3.zero, size, ink, false).transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
        }

        // おかっぱの髪。頭より少し大きい球を、上と後ろへずらして重ねる（顔は前へはみ出して見える）
        void BuildHair(Material hair)
        {
            GrayBox.Sphere("Hair", head, new Vector3(0f, 0.08f, -0.07f), Vector3.one * 0.84f, hair, false);
        }

        void BuildStaff(Material hair)
        {
            Material cap = Look.Lit(Look.StaffOrange, 0.3f);
            GrayBox.Sphere("Hair", head, new Vector3(0f, 0.02f, -0.09f), Vector3.one * 0.82f, hair, false);
            GrayBox.Sphere("Cap", head, new Vector3(0f, 0.16f, -0.03f), new Vector3(0.84f, 0.6f, 0.84f), cap, false);
            GrayBox.Box("Visor", head, new Vector3(0f, 0.2f, 0.46f), new Vector3(0.5f, 0.04f, 0.28f), cap, false);
            GrayBox.Sphere("Apron", Rig, new Vector3(0f, -0.34f, 0.21f), new Vector3(0.5f, 0.62f, 0.2f), cap, false);
        }

        void BuildHeadset(Color team)
        {
            Material shell = Look.Lit(Look.Ink, 0.6f);
            Material glow = Look.Glow(team, 2f);
            GrayBox.Box("Band", head, new Vector3(0f, 0.5f, -0.03f), new Vector3(0.72f, 0.06f, 0.12f), shell, false);
            for (int side = -1; side <= 1; side += 2)
            {
                GrayBox.Box("Band Side", head, new Vector3(side * 0.41f, 0.27f, -0.03f), new Vector3(0.06f, 0.5f, 0.12f), shell, false);
                Transform cup = GrayBox.Cylinder("Ear Cup", head, new Vector3(side * 0.42f, 0f, -0.02f), new Vector3(0.32f, 0.12f, 0.32f), shell, false).transform;
                cup.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Transform ring = GrayBox.Cylinder("Ear Light", head, new Vector3(side * 0.46f, 0f, -0.02f), new Vector3(0.18f, 0.06f, 0.18f), glow, false).transform;
                ring.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            GrayBox.Box("Mic Arm", head, new Vector3(-0.38f, -0.14f, 0.18f), new Vector3(0.04f, 0.04f, 0.34f), shell, false);
            GrayBox.Sphere("Mic", head, new Vector3(-0.34f, -0.14f, 0.36f), Vector3.one * 0.08f, shell, false);
        }

        void BuildFan(Material hair, Material outfitMaterial)
        {
            switch (UnityEngine.Random.Range(0, 5))
            {
                case 0:
                    // ニット帽
                    GrayBox.Sphere("Beanie", head, new Vector3(0f, 0.1f, -0.05f), new Vector3(0.84f, 0.76f, 0.84f), outfitMaterial, false);
                    GrayBox.Sphere("Pompom", head, new Vector3(0f, 0.5f, -0.05f), Vector3.one * 0.2f, Look.Lit(Look.Paper, 0.2f), false);
                    break;
                case 1:
                    // お団子
                    BuildHair(hair);
                    GrayBox.Sphere("Bun", head, new Vector3(0f, 0.5f, -0.12f), Vector3.one * 0.28f, hair, false);
                    break;
                case 2:
                    // ツインテール
                    BuildHair(hair);
                    GrayBox.Sphere("Tail L", head, new Vector3(-0.42f, 0.02f, -0.12f), new Vector3(0.24f, 0.4f, 0.24f), hair, false);
                    GrayBox.Sphere("Tail R", head, new Vector3(0.42f, 0.02f, -0.12f), new Vector3(0.24f, 0.4f, 0.24f), hair, false);
                    break;
                case 3:
                    // めがね
                    BuildHair(hair);
                    Material frame = Look.Lit(Look.Ink, 0.7f);
                    GrayBox.Box("Glasses", head, new Vector3(0f, 0.02f, 0.4f), new Vector3(0.52f, 0.035f, 0.02f), frame, false);
                    GrayBox.Box("Lens L", head, new Vector3(-0.15f, 0.02f, 0.405f), new Vector3(0.2f, 0.2f, 0.015f), Look.Glow(new Color(0.6f, 0.85f, 1f), 0.9f), false);
                    GrayBox.Box("Lens R", head, new Vector3(0.15f, 0.02f, 0.405f), new Vector3(0.2f, 0.2f, 0.015f), Look.Glow(new Color(0.6f, 0.85f, 1f), 0.9f), false);
                    break;
                default:
                    BuildHair(hair);
                    break;
            }
        }

        Transform BuildArm(int side, Material outfitMaterial, Material skin)
        {
            Transform pivot = new GameObject(side < 0 ? "Arm L" : "Arm R").transform;
            pivot.SetParent(Rig, false);
            pivot.localPosition = new Vector3(side * 0.33f, -0.02f, 0f);
            GrayBox.Capsule("Sleeve", pivot, new Vector3(0f, -0.2f, 0f), new Vector3(0.17f, 0.44f, 0.17f), outfitMaterial, false);
            GrayBox.Sphere("Hand", pivot, new Vector3(0f, -0.42f, 0f), Vector3.one * 0.16f, skin, false);
            return pivot;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float time = Time.time + seed;

            Vector3 position = transform.position;
            Vector3 step = position - lastPosition;
            lastPosition = position;
            step.y = 0f;
            float speedNow = step.magnitude / dt;
            // ワープや置き直しで一気に動いたときは、走ったことにしない
            if (speedNow > 25f) speedNow = 0f;
            speed = Mathf.Lerp(speed, speedNow, 1f - Mathf.Exp(-12f * dt));

            down = isDown != null && isDown();
            bool upright = !down && transform.up.y > 0.85f;
            cheerLeft -= dt;
            cheering = cheerLeft > 0f && upright;

            // 立っている間の向き
            if (upright && !wasUpright) worldYaw = Rig.rotation.eulerAngles.y;
            wasUpright = upright;
            Quaternion yaw = Rig.localRotation;
            if (upright)
            {
                Vector3 want = Vector3.zero;
                if (turnWithMotion && speed > 0.4f && step.sqrMagnitude > 0f) want = step;
                else if (lookAt != null && speed < 0.4f) want = lookAt.position - position;
                want.y = 0f;
                if (want.sqrMagnitude > 0.0001f)
                {
                    if (!hasYaw) worldYaw = transform.eulerAngles.y;
                    hasYaw = true;
                    worldYaw = Mathf.MoveTowardsAngle(worldYaw, Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg, 240f * dt);
                }
                yaw = hasYaw ? Quaternion.Inverse(transform.rotation) * Quaternion.Euler(0f, worldYaw, 0f) : Quaternion.identity;
            }

            if (human != null)
            {
                UpdateModel(upright, yaw, time);
                return;
            }

            SetDazed(down);
            Blink(dt);

            float move = upright && kind != Kind.Athlete ? Mathf.Clamp01(speed / 3f) : 0f;
            phase += speed * dt * (Mathf.PI * 2f / StrideLength);
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);

            float hop = cheering ? Mathf.Abs(Mathf.Sin(time * 9f)) * 0.18f : 0f;
            float bob = Mathf.Abs(s) * 0.08f * move + hop;
            Rig.localPosition = new Vector3(0f, (upright ? bob : 0f) + lift, 0f);
            // 走ると前へ傾き、左右に揺れる
            Rig.localRotation = upright ? yaw * Quaternion.Euler(move * 10f, 0f, s * 4f * move) : yaw;

            footL.localPosition = footLBase + new Vector3(0f, Mathf.Max(0f, c) * 0.12f * move, s * 0.22f * move);
            footR.localPosition = footRBase + new Vector3(0f, Mathf.Max(0f, -c) * 0.12f * move, -s * 0.22f * move);

            head.localPosition = headBase + new Vector3(0f, Mathf.Sin(time * 2f) * 0.008f, 0f);
            head.localRotation = Quaternion.Euler(0f, 0f, s * 3f * move + (cheering ? Mathf.Sin(time * 9f) * 6f : 0f));

            if (cheering)
            {
                float wave = Mathf.Sin(time * 14f) * 15f;
                armL.localRotation = Quaternion.Euler(0f, 0f, -150f + wave);
                if (Hand == null) armR.localRotation = Quaternion.Euler(0f, 0f, 150f - wave);
            }
            else if (kind == Kind.Athlete)
            {
                // キーボードを打つ手
                armL.localRotation = Quaternion.Euler(-70f + Mathf.Sin(time * 17f) * 6f, 0f, 0f);
                armR.localRotation = Quaternion.Euler(-70f + Mathf.Sin(time * 19f + 1f) * 6f, 0f, 0f);
            }
            else
            {
                armL.localRotation = Quaternion.Euler(s * 40f * move, 0f, -12f);
                if (Hand == null) armR.localRotation = Quaternion.Euler(-s * 40f * move, 0f, 12f);
            }
        }

        // モデルのとき：体の向きと、再生する動きを決める
        void UpdateModel(bool upright, Quaternion yaw, float time)
        {
            float hop = cheering && kind == Kind.Fan ? Mathf.Abs(Mathf.Sin(time * 9f)) * 0.07f : 0f;
            Rig.localPosition = new Vector3(0f, hop + lift, 0f);
            Rig.localRotation = yaw;

            if (!upright || kind == Kind.Athlete) human.Play("Idle_Neutral", 0.1f);
            else if (cheering && Hand == null) human.Play("Wave", 0.15f, 1.6f);
            else if (speed > 2.8f) human.Play("Run", 0.12f, Mathf.Clamp(speed / RunSpeed, 0.7f, 1.6f));
            else if (speed > 0.3f) human.Play("Walk", 0.15f, Mathf.Clamp(speed / WalkSpeed, 0.6f, 1.8f));
            else human.Play("Idle", 0.2f);
        }

        // モデルのとき：再生された動きの上から、手足の向きを決め直す
        void LateUpdate()
        {
            if (human == null) return;
            float time = Time.time + seed;
            Vector3 up = Rig.up, right = Rig.right, forward = Rig.forward;

            if (down)
            {
                // 倒れている間は、手足をばたつかせる
                float t = time * 11f;
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    Vector3 arm = up + right * (side * (0.55f + 0.3f * Mathf.Sin(t + side))) + forward * (0.5f * Mathf.Sin(t * 1.3f + side * 2f));
                    human.AimArm(i, arm, arm + up * 0.4f + forward * (0.5f * Mathf.Cos(t * 1.7f + side)));
                    Vector3 leg = -up + right * (side * 0.35f) + forward * (0.7f * Mathf.Sin(t * 0.9f + side * 1.5f));
                    human.AimLeg(i, leg, leg - forward * 0.5f - up * 0.3f);
                }
            }
            else if (kind == Kind.Athlete)
            {
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    // 座る：ももは前へ、すねは下へ
                    human.AimLeg(i, forward + right * (side * 0.16f) - up * 0.06f, -up + forward * 0.12f);
                    if (cheering)
                    {
                        Vector3 arm = up + right * (side * 0.45f) + forward * 0.15f;
                        human.AimArm(i, arm, up + right * (0.25f * Mathf.Sin(time * 14f + i)));
                    }
                    else
                    {
                        // キーボードを打つ手
                        float tap = Mathf.Sin(time * (17f + i * 2f) + i) * 0.012f;
                        Vector3 key = Rig.TransformPoint(new Vector3(side * 0.17f, KeyboardHeight + tap, 0.4f));
                        human.Reach(i, key, -up + right * (side * 0.7f));
                    }
                }
            }
            else if (grip != null && grip.gameObject.activeInHierarchy)
            {
                // 右手のひらでお盆を下から支える。ひじは下へ。手はお盆の傾きについていく。
                Transform tray = grip.parent;
                Vector3 offset = grip.localPosition;
                Vector3 fingers = -tray.TransformDirection(new Vector3(offset.x, 0f, offset.z));
                human.Reach(1, grip.position, -up + forward * 0.35f - right * 0.1f);
                human.PoseHand(1, fingers, tray.up);
            }

            if (!down && lift > 0.01f)
            {
                // 跳んでいる間：ひざを前へ抱え、空いている左手を横へ上げる（高いほど大きく）
                float tuck = Mathf.Clamp01(lift / 0.5f);
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    human.AimLeg(i, -up + forward * (1.1f * tuck) + right * (side * 0.14f), -up - forward * (0.9f * tuck));
                }
                Vector3 arm = -up * (1f - tuck) + up * (0.7f * tuck) - right;
                human.AimArm(0, arm, arm + up * (0.8f * tuck));
            }

            if (headset != null && human.Head != null)
            {
                headset.rotation = human.Head.rotation * headRestInverse;
                headset.position = human.Head.position + headset.up * HeadCenter;
            }

            if (stars.activeSelf != down) stars.SetActive(down);
            if (down && human.Head != null)
            {
                stars.transform.position = human.Head.position + Vector3.up * 0.32f;
                stars.transform.rotation = Quaternion.Euler(0f, time * 300f, 0f);
            }
        }

        void SetDazed(bool value)
        {
            if (dazed == value) return;
            dazed = value;
            eyes.SetActive(!value);
            dazedEyes.SetActive(value);
            mouth.localScale = value ? MouthOpenSize : MouthSize;
        }

        void Blink(float dt)
        {
            blinkWait -= dt;
            if (blinkWait < 0f)
            {
                blinkWait = UnityEngine.Random.Range(2f, 5f);
                blinkLeft = 0.12f;
            }
            blinkLeft -= dt;
            Vector3 size = new Vector3(EyeSize.x, EyeSize.y * (blinkLeft > 0f ? 0.1f : 1f), EyeSize.z);
            eyeL.localScale = size;
            eyeR.localScale = size;
        }
    }
}
