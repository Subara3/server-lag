using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 飲み物を運ぶ人。体は、Gameが返す「ping分だけ古い入力」で動く。
    /// 速くぶつかると物理まかせで転び、しばらくして起き上がる。
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerRunner : MonoBehaviour
    {
        public enum Mode
        {
            Running,
            Tumbling,
            GettingUp
        }

        const float StandY = 0.9f;
        const float StrideLength = 1.1f;
        /// <summary>ジャンプの高さ（m）と、跳んでから着くまでの秒数。</summary>
        public const float JumpHeight = 0.62f, JumpSeconds = 0.46f;

        public Mode State { get; private set; }

        Game game;
        Rigidbody body;
        CapsuleCollider capsule;
        PhysicsMaterial slick, rough;
        DrinkTray tray;

        /// <summary>手に持っているお盆と飲み物（見た目だけ。残りの量は Game.Drink が持つ）。</summary>
        public DrinkTray Tray => tray;
        /// <summary>
        /// ジャンプの最中か。ジャンプは見た目だけで、当たり判定も速さも変わらない（ぶつかれば同じように転ぶ）。
        /// 体の動きなので、ほかの操作と同じくping分だけ遅れて跳ぶ。
        /// </summary>
        public bool Jumping => jumpTime >= 0f;
        /// <summary>いま浮いている高さ（m）。</summary>
        public float Lift => character != null ? character.lift : 0f;

        Character character;
        float jumpTime = -1f;

        Vector3 lastVelocity;
        float timer;
        float stride;
        Vector3 getUpFromPosition, getUpToPosition;
        Quaternion getUpFromRotation, getUpToRotation;

        public static PlayerRunner Create(Game owner)
        {
            GameObject root = new GameObject("Player");
            PlayerRunner runner = root.AddComponent<PlayerRunner>();
            runner.Setup(owner);
            return runner;
        }

        void Setup(Game owner)
        {
            game = owner;

            capsule = GetComponent<CapsuleCollider>();
            capsule.radius = 0.4f;
            capsule.height = 1.8f;
            // 走っている間は壁に引っかからないよう滑らせ、転んだら摩擦で止める
            slick = new PhysicsMaterial("Slick") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
            rough = new PhysicsMaterial("Rough") { dynamicFriction = 0.7f, staticFriction = 0.7f, bounciness = 0.2f };
            capsule.sharedMaterial = slick;

            body = GetComponent<Rigidbody>();
            body.mass = 70f;
            body.angularDamping = 1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotation;

            // 原点は体の中心（床から0.9m）。見た目はCharacterが作る。部品には当たり判定をつけない。
            character = Character.Build(transform, Character.Kind.Staff, Look.Paper);
            character.isDown = () => State != Mode.Running;

            // 右手のお盆と、その上のグラス。残りの量が後ろからも見える。
            tray = DrinkTray.Create(transform, character.Hand, () => game.Drink / 100f);
            character.grip = tray.Grip;

            ResetForRun();
        }

        public void ResetForRun()
        {
            State = Mode.Running;
            body.isKinematic = false;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            capsule.sharedMaterial = slick;
            Vector3 start = new Vector3(0f, StandY, 0f);
            transform.SetPositionAndRotation(start, Quaternion.identity);
            body.position = start;
            body.rotation = Quaternion.identity;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            lastVelocity = Vector3.zero;
            tray.SetHeld(true);
            EndJump();
        }

        void EndJump()
        {
            jumpTime = -1f;
            if (character != null) character.lift = 0f;
        }

        void Update()
        {
            if (jumpTime < 0f) return;
            jumpTime += Time.deltaTime;
            float t = jumpTime / JumpSeconds;
            if (t >= 1f)
            {
                EndJump();
                if (State == Mode.Running) game.Sfx.PlayStep();
                return;
            }
            character.lift = 4f * JumpHeight * t * (1f - t);
        }

        void FixedUpdate()
        {
            // 届いたジャンプは、走っているときだけ跳ぶ（転んでいる間に届いた分は捨てる）
            if (game.TakeJump() && State == Mode.Running && jumpTime < 0f)
            {
                jumpTime = 0f;
                game.Sfx.PlayJump();
                game.ShowJump();
            }

            switch (State)
            {
                case Mode.Running:
                    Run();
                    break;
                case Mode.Tumbling:
                    timer -= Time.fixedDeltaTime;
                    // 飲み物が空になって終わったときは、倒れたままにする
                    if (timer <= 0f && game.Drink > 0f) BeginGetUp();
                    break;
                case Mode.GettingUp:
                    timer += Time.fixedDeltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, timer / game.tuning.getUpDuration);
                    body.MovePosition(Vector3.Lerp(getUpFromPosition, getUpToPosition, t));
                    body.MoveRotation(Quaternion.Slerp(getUpFromRotation, getUpToRotation, t));
                    if (timer >= game.tuning.getUpDuration) EndGetUp();
                    break;
            }

            // 壁の当たり判定は高くしてあるが、万一外へ出たら中央に戻す
            if (body.position.y < -3f) ResetForRun();
        }

        void Run()
        {
            GameTuning tuning = game.tuning;
            Vector2 command = game.SampleCommand();

            Vector3 velocity = body.linearVelocity;
            float k = Mathf.Min(1f, Time.fixedDeltaTime * tuning.moveResponse);
            velocity.x += (command.x * tuning.moveSpeed - velocity.x) * k;
            velocity.z += (command.y * tuning.moveSpeed - velocity.z) * k;
            body.linearVelocity = velocity;
            lastVelocity = velocity;

            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            // 体が実際に進んだ分だけ足音を鳴らす（入力ではなく、遅れて動く体に合わせる）
            stride += flat.magnitude * Time.fixedDeltaTime;
            if (stride > StrideLength)
            {
                stride = 0f;
                game.Sfx.PlayStep();
            }
            if (flat.sqrMagnitude > 0.25f)
            {
                Quaternion facing = Quaternion.LookRotation(flat);
                body.MoveRotation(Quaternion.Slerp(body.rotation, facing, Mathf.Min(1f, Time.fixedDeltaTime * tuning.turnResponse)));
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            if (State != Mode.Running || game.State != GameState.Playing) return;

            Bumpable bumpable = collision.collider.GetComponentInParent<Bumpable>();
            if (bumpable == null) return;

            ContactPoint contact = collision.GetContact(0);
            Vector3 normal = contact.normal;
            normal.y = 0f;
            if (normal.sqrMagnitude < 0.01f) return;
            normal.Normalize();
            // 相手から自分へ向く向きにそろえる
            if (Vector3.Dot(normal, transform.position - contact.point) < 0f) normal = -normal;

            float impact = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
            if (impact < game.tuning.minImpactSpeed) return;

            Tumble(normal, bumpable.kind);
        }

        /// <summary>
        /// 当たり判定を通さずに転ばせる（ワープしてきた人に重なられたとき）。normal は、はじかれる向き。
        /// </summary>
        public bool Knock(Vector3 normal, BumpKind kind)
        {
            if (State != Mode.Running || game.State != GameState.Playing) return false;
            Tumble(normal, kind);
            return true;
        }

        void Tumble(Vector3 normal, BumpKind kind)
        {
            GameTuning tuning = game.tuning;
            bool wall = kind == BumpKind.Wall;
            float amount = wall ? tuning.spillOnWall : tuning.spillOnObstacle;
            bool spilled = game.Spill(amount, wall ? "WALL!" : "SPILLED!");

            Vector3 travel = new Vector3(lastVelocity.x, 0f, lastVelocity.z);
            travel = travel.sqrMagnitude > 0.01f ? travel.normalized : -normal;

            State = Mode.Tumbling;
            EndJump();
            timer = tuning.tumbleDuration;
            body.constraints = RigidbodyConstraints.None;
            capsule.sharedMaterial = rough;

            // 足元がはじかれ、頭は進んでいた向きへ倒れ込む
            body.linearVelocity = normal * tuning.bounceSpeed + Vector3.up * tuning.popSpeed;
            body.angularVelocity = Vector3.Cross(Vector3.up, travel) * tuning.spinSpeed + Random.insideUnitSphere * 2f;

            // 手のお盆とグラス、中身を前へ放り出す
            Vector3 glass = tray.transform.position + Vector3.up * 0.2f;
            tray.Throw(travel, spilled);
            tray.SetHeld(false);
            game.RegisterCrash(transform.position, spilled);
            game.ShowCrash(transform.position, glass, normal, travel, spilled, amount, wall);
        }

        void BeginGetUp()
        {
            State = Mode.GettingUp;
            timer = 0f;
            body.isKinematic = true;

            getUpFromPosition = body.position;
            getUpFromRotation = body.rotation;
            getUpToPosition = new Vector3(body.position.x, StandY, body.position.z);
            Vector3 forward = Vector3.ProjectOnPlane(body.rotation * Vector3.up, Vector3.up);
            getUpToRotation = forward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(forward) : Quaternion.Euler(0f, body.rotation.eulerAngles.y, 0f);
        }

        void EndGetUp()
        {
            State = Mode.Running;
            body.isKinematic = false;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.rotation = getUpToRotation;
            capsule.sharedMaterial = slick;
            lastVelocity = Vector3.zero;
            tray.SetHeld(true);
            game.GrantSafeTime(game.tuning.safeAfterTumble);
        }
    }
}
