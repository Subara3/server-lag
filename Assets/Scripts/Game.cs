using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PingGame
{
    public enum GameState
    {
        Title,
        Playing,
        Over
    }

    public enum EndReason
    {
        None,
        DrinkEmpty,
        TimeUp,
        AllDelivered
    }

    /// <summary>
    /// ゲーム全体の進行。会場とプレイヤーを組み立て、入力を記録し、届けるたびにpingを上げる。
    /// シーンにはこのコンポーネントを1つ置くだけでよい。
    /// </summary>
    public partial class Game : MonoBehaviour
    {
        public GameTuning tuning = new GameTuning();

        public GameState State { get; private set; } = GameState.Title;
        public EndReason Reason { get; private set; }
        public int Level { get; private set; }
        public float Drink { get; private set; } = 100f;
        public float Elapsed { get; private set; }
        /// <summary>最後に届けたときのping。1杯も届けていなければ0。</summary>
        public int ClearedPing { get; private set; }
        public int BestPing { get; private set; }
        public string Message { get; private set; } = "";
        public float MessageTime { get; private set; }
        /// <summary>手元の位置に、半透明の自分を出すか（Gキーで切り替え）。</summary>
        bool ShowGhost { get; set; } = true;
        public InputGhost Ghost { get; private set; }
        /// <summary>新しい仕掛けが始まるときに出す、短い説明。</summary>
        public string Hint { get; private set; } = "";
        public float HintTime { get; private set; }
        /// <summary>人がワープする段階に入っているか。</summary>
        /// <summary>パケットロスの予告が出ている残り秒数（出ていなければ0）。</summary>
        public float LossWarning { get; private set; }
        /// <summary>入力が届かなくなっている残り秒数（起きていなければ0）。</summary>
        float LossLeft { get; set; }
        public bool LossActive => LossLeft > 0f;
        /// <summary>
        /// 入れると、キーやスティックの代わりにこの関数の返す向き（世界の向き）で動く。
        /// 自動で遊ばせて難しさを確かめるテストと、紹介用の映像づくりに使う。
        /// </summary>
        public System.Func<Vector2> Autopilot { get; set; }

        public bool WarpActive => State == GameState.Playing && Level >= tuning.warpFromLevel;
        /// <summary>1人が次にワープするまでの平均秒数。段階が進むほど短くなる。</summary>
        public float WarpInterval => Mathf.Lerp(tuning.warpIntervalStart, tuning.warpIntervalEnd,
            Mathf.InverseLerp(tuning.warpFromLevel, tuning.pings.Length - 1, Level));
        public int Deliveries { get; private set; }
        public int Crashes { get; private set; }
        public int PeopleKnocked { get; private set; }
        /// <summary>結果（文字と跡の再生）を出してよい時間になったか。</summary>
        public bool ResultShown => State == GameState.Over && StateTime >= tuning.resultDelay;
        public bool CanRetry => State == GameState.Over && StateTime >= tuning.resultDelay + RetryWait && !NameBusy;

        public int Ping => tuning.pings[Mathf.Clamp(Level, 0, tuning.pings.Length - 1)];
        public float PingSeconds => Ping / 1000f;
        public float TimeLeft => Mathf.Max(0f, tuning.timeLimit - Elapsed);
        public InputDelayLine Delay { get; } = new InputDelayLine();
        public PlayerRunner Player { get; private set; }
        public Arena Arena { get; private set; }
        public OrbitCamera Orbit { get; private set; }
        /// <summary>画面の表示を描く層。</summary>
        public Ui Ui { get; private set; }
        /// <summary>タイトルや結果の画面になってからの秒数。</summary>
        float StateTime { get; set; }
        public Sfx Sfx { get; private set; }
        public Music Music { get; private set; }
        public ReplayView Replay { get; private set; }
        public Vector3 TargetPoint => Arena.Seats[Mathf.Max(seatIndex, 0)].point;
        /// <summary>最後に届けたのが開始から何秒後か。同じpingなら、これが短いほうが順位が上。</summary>
        float LastDeliveryTime { get; set; }
        public Leaderboard Board { get; private set; }
        /// <summary>直前の回の記録。結果が出るまでは null。</summary>
        public RunRecord LastRun { get; private set; }
        public AudienceState Audience { get; private set; }
        public float AudienceNoteUntil { get; private set; }
        AudienceScreen audienceScreen;
        RunRecord audienceLastRun;
        float audienceNextUpdate;
#if UNITY_WEBGL && !UNITY_EDITOR
        float audienceLastSent = -1f;
        string audienceSentJson = "";
#endif
        string audienceJson = "";
        string audienceDrawnJson = "";
        /// <summary>直前の回の、その日の中での順位（1が1位）。結果が出るまでは0。</summary>
        public int Rank { get; private set; }
        public int RankOutOf { get; private set; }
        /// <summary>ブラウザ版の全体ランキング。</summary>
        public OnlineBoard Online { get; private set; }
        public ResultCard Card { get; private set; }
        /// <summary>成績カードを保存した場所。保存していなければ null。</summary>
        public string CardPath { get; private set; }
        /// <summary>直前の回の記録に挑戦するリンクのQRコード。shareUrl が空なら null。</summary>
        public Texture2D ShareCode { get; private set; }
        /// <summary>リンクから開いたときの、超える相手の記録。無ければ null。</summary>
        public RunRecord Challenge { get; private set; }
        /// <summary>直前の回が、挑戦相手の記録を超えたか。</summary>
        public bool ChallengeBeaten => Challenge != null && LastRun != null && Leaderboard.Compare(LastRun, Challenge) < 0;

        /// <summary>ブースの担当者が設定ファイルで入れた値。無ければ null。</summary>
        public BoothConfig Booth { get; private set; }
        /// <summary>確認用のキー（pingの段階を変える）が使えるか。配る版では使えない。</summary>
        public bool DebugKeys => tuning.debugKeys && (Application.isEditor || Debug.isDebugBuild);

        /// <summary>音を消しているか（Mキーで切り替え。次に起動したときも覚えている）。</summary>
        public bool Muted { get; private set; }
        const string MutedKey = "PingGame.Muted";

        /// <summary>音を消す・戻す。無音で始めた回（自動の確認、アドレスに mute=1）では、選んだ結果を次の起動に残さない。</summary>
        public void SetMuted(bool muted, bool remember = true)
        {
            Muted = muted;
            AudioListener.volume = OutputVolume;
            if (remember && !silentCheck)
            {
                PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        // 出す音の大きさ：ブースの設定（booth.json の volume）に、Escのメニューで選んだ音量を掛ける。
        // 自動の確認（バッチ実行）の間は、Mキーやメニューで何を選んでも音を出さない
        float OutputVolume => Muted || forcedSilent ? 0f : masterVolume * VolumeStep / PauseMenu.Steps;

        /// <summary>
        /// 録音の道具（Tools/video）用。AudioRenderer で音をファイルへ取り出している間だけ、自動の確認の無音を外す。
        /// その間、Unity はスピーカーへは無音を出している。
        /// </summary>
        [PublicAPI]
        public void AllowSoundForCapture(bool allow)
        {
            forcedSilent = Application.isBatchMode && !allow;
            AudioListener.volume = OutputVolume;
        }

        /// <summary>題名画面で誰も触らないときに流す、自動のお手本プレイの最中か。記録には残さない。</summary>
        public bool IsDemo { get; private set; }

        const float RetryWait = 1f;

        InputAction moveAction, startAction, ghostAction;

        /// <summary>タッチ画面の操作（スマホで挑戦のリンクを開いた人のため）。</summary>
        public TouchPad Touch { get; } = new TouchPad();

        // 始める・やり直すの合図。キー、クリック、ボタンに加えて、画面に触れたとき
        bool StartPressed => startAction.WasPressedThisFrame() || Touch.Tapped;
        int seatIndex;
        float safeTime;
        float slowMoLeft;
        float baseFixedDeltaTime;
        float trailTimer;
        float nextLossIn;
        float demoEndAt = -1f;
        float masterVolume = 1f;
        bool muteDemo;
        bool resultStarted;
        int lastTickSecond;
        float mood;
        float snapAt = -1f;
        bool hasPhoto;
        readonly List<Vector3> actualTrail = new List<Vector3>();
        readonly List<Vector3> inputTrail = new List<Vector3>();
        readonly List<Vector3> crashPoints = new List<Vector3>();
        readonly List<int> crashSamples = new List<int>();

        void Awake()
        {
            Arena = new GameObject("Arena").AddComponent<Arena>();
            Arena.transform.SetParent(transform, false);
            Arena.Build(this);
            Arena.PersonKnocked += OnPersonKnocked;

            Sfx = gameObject.AddComponent<Sfx>();
            Music = gameObject.AddComponent<Music>();
            SetupShow();
            Replay = new GameObject("Replay").AddComponent<ReplayView>();
            Replay.transform.SetParent(transform, false);
            baseFixedDeltaTime = Time.fixedDeltaTime;

            Player = PlayerRunner.Create(this);

            Orbit = FindFirstObjectByType<OrbitCamera>();
            if (Orbit == null)
            {
                Camera view = Camera.main;
                if (view == null)
                {
                    GameObject cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                    view = cameraObject.AddComponent<Camera>();
                    cameraObject.AddComponent<AudioListener>();
                }
                Orbit = view.gameObject.AddComponent<OrbitCamera>();
            }
            Orbit.target = Player.transform;
            Look.SetupRendering(Orbit.GetComponent<Camera>(), transform);
            Ui = Ui.Create(transform, Orbit.GetComponent<Camera>());
            Orbit.autoOrbit = true;

            Board = Leaderboard.Load();
            foreach (RunRecord record in Board.records)
            {
                if (record != null && record.number == Board.lastNumber) audienceLastRun = record;
            }
            Online = gameObject.AddComponent<OnlineBoard>();
            Online.Setup(this);
            // 「この記録を超えてみて」のリンクから開かれたとき（ブラウザ版）
            if (ShareLink.TryParse(Application.absoluteURL, out int challengePing, out float challengeSeconds))
            {
                Challenge = new RunRecord { ping = challengePing, seconds = challengeSeconds };
            }
            Card = gameObject.AddComponent<ResultCard>();

            if (GetComponent<Hud>() == null) gameObject.AddComponent<Hud>();
            // 音：自動の確認（バッチ実行）では必ず消す。アドレスに mute=1 があるとき、前回消していたときも消して始める。
            string url = Application.absoluteURL ?? "";
            bool muteByUrl = url.Contains("?mute=1") || url.Contains("&mute=1");
            silentCheck = Application.isBatchMode || muteByUrl;
            forcedSilent = Application.isBatchMode;
            LoadSettings();
            SetMuted(Application.isBatchMode || muteByUrl || PlayerPrefs.GetInt(MutedKey, 0) == 1, false);
            StartCoroutine(BoothConfig.Load(ApplyBooth));

            // 手元の位置（いま送った入力がすべて届いたときに着く場所）に立つ、半透明の自分
            Ghost = InputGhost.Create(transform);

            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");

            startAction = new InputAction("Start", InputActionType.Button);
            startAction.AddBinding("<Keyboard>/space");
            startAction.AddBinding("<Keyboard>/enter");
            startAction.AddBinding("<Mouse>/leftButton");
            startAction.AddBinding("<Gamepad>/buttonSouth");
            startAction.AddBinding("<Gamepad>/start");

            ghostAction = new InputAction("Ghost", InputActionType.Button, "<Keyboard>/g");
        }

        void OnEnable()
        {
            moveAction.Enable();
            startAction.Enable();
            ghostAction.Enable();
        }

        void OnDisable()
        {
            if (Pause != null) Pause.FinishClosing();
            moveAction?.Disable();
            startAction?.Disable();
            ghostAction?.Disable();
        }

        void OnDestroy()
        {
            moveAction.Dispose();
            startAction.Dispose();
            ghostAction.Dispose();
            Cursor.lockState = CursorLockMode.None;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = baseFixedDeltaTime;
        }

        /// <summary>自動のお手本プレイを始める。何か押されると、その場で本番が始まる。</summary>
        public void StartDemo()
        {
            demoStarting = true;
            StartRun();
            demoStarting = false;
            IsDemo = true;
            // 遅れを少しだけ読める腕前にして、pingが上がると転ぶところも見せる
            Autopilot = new Bot(this) { foresight = 0.5f }.Steer;
            // 設定でお手本プレイを無音にしているときは、流している間だけ音を消す
            if (muteDemo) AudioListener.volume = 0f;
            Orbit.autoOrbit = false;
            Orbit.ShowFollow();
            Cursor.lockState = CursorLockMode.None;
        }

        public void StartRun()
        {
            if (!demoStarting) audienceLastRun = null;
            if (IsDemo)
            {
                IsDemo = false;
                Autopilot = null;
                AudioListener.volume = OutputVolume;
            }
            State = GameState.Playing;
            Reason = EndReason.None;
            Level = 0;
            Drink = 100f;
            Elapsed = 0f;
            ClearedPing = 0;
            safeTime = 0f;
            Message = "";
            MessageTime = 0f;
            Hint = "";
            HintTime = 0f;
            Ghost.Hide();
            seatIndex = -1;
            Deliveries = 0;
            Crashes = 0;
            PeopleKnocked = 0;
            slowMoLeft = 0f;
            trailTimer = 0f;
            resultStarted = false;
            lastTickSecond = int.MaxValue;
            actualTrail.Clear();
            inputTrail.Clear();
            crashPoints.Clear();
            crashSamples.Clear();
            LastDeliveryTime = 0f;
            LastRun = null;
            Rank = 0;
            RankOutOf = 0;
            CardPath = null;
            LossWarning = 0f;
            LossLeft = 0f;
            nextLossIn = 4f;
            demoEndAt = -1f;
            ClearShareCode();
            snapAt = -1f;
            hasPhoto = false;
            Arena.Stage.Screen.ClearPhoto();
            Replay.Hide();
            Arena.ResetDressing();
            Orbit.ShowFollow();
            if (Orbit.autoOrbit)
            {
                Orbit.autoOrbit = false;
                Orbit.ResetView();
            }

            Online.BeginRun();
            Delay.Reset();
            Player.ResetForRun();
            Arena.ClearObstacles();
            AddObstaclesForRun(false);
            PickSeat();
            Cursor.lockState = CursorLockMode.Locked;
            ShowStart();
        }

        void Update()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (State == GameState.Title && !Pause.Active && Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                if (!OpenAudienceScreen()) AudienceNoteUntil = Time.unscaledTime + 3f;
            }
#endif
            // タッチは最初に1回だけ読む。移動と視点に使うのは、遊んでいる間だけ
            Touch.Step(State == GameState.Playing && !IsDemo && !Pause.Active && !NameBusy);
            // Escのメニューを開いている間は、時間を止めて何も進めない
            if (UpdatePause()) return;
            Orbit.AddLook(Touch.Look);
            if (ghostAction.WasPressedThisFrame()) ShowGhost = !ShowGhost;
            // 名前を打っている間は、Mキーを消音の切り替えに使わない
            if (!NameBusy && Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) SetMuted(!Muted);
            UpdateSlowMo();

            // pingが上がるほど、会場の色が青から赤へ寄っていく
            UpdateMoodAndMusic();

            // 転んだ少しあと（体が宙にある瞬間）を、中継カメラで写真に残す
            if (snapAt >= 0f && Time.unscaledTime >= snapAt)
            {
                snapAt = -1f;
                Arena.Stage.Screen.Snap();
                hasPhoto = true;
            }

            if (UpdateOutsideRun()) return;

            if (UpdateDemo()) return;

            // Escで外れたカーソルは、クリックで戻す
            if (!IsDemo && Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
            }

            Elapsed += Time.deltaTime;
            safeTime -= Time.deltaTime;
            MessageTime -= Time.deltaTime;
            HintTime -= Time.deltaTime;

            if (DebugKeys && Keyboard.current != null)
            {
                if (Keyboard.current.pageUpKey.wasPressedThisFrame) SetLevel(Level + 1);
                if (Keyboard.current.pageDownKey.wasPressedThisFrame) SetLevel(Level - 1);
            }

            // 入力は、押した時点のカメラの向きで世界の向きに直してから記録する。
            // 視点はすぐ動き、体だけがping分遅れて動く。
            StepInput();

            RecordTrail();

            // 残り10秒から、1秒ごとに音で知らせる
            TickLastSeconds();

            // 制限時間に達したフレームの配達も先に数える。
            if (Player.State == PlayerRunner.Mode.Running &&
                Arena.FlatDistance(Player.transform.position, TargetPoint) < tuning.deliveryRadius)
            {
                Deliver();
            }

            if (State == GameState.Playing) UpdateGhost();
            if (State == GameState.Playing && Elapsed >= tuning.timeLimit) End(EndReason.TimeUp);
        }

        void UpdateMoodAndMusic()
        {
            float wantMood = State == GameState.Title ? 0f : Level / (float)(tuning.pings.Length - 1);
            mood = Mathf.MoveTowards(mood, wantMood, Time.unscaledDeltaTime * 0.6f);
            Look.SetMood(mood);
            Music.Set(State == GameState.Title ? Music.Scene.Title : ResultShown ? Music.Scene.Result : Music.Scene.Play,
                Level / (float)(tuning.pings.Length - 1));
        }

        bool UpdateOutsideRun()
        {
            if (State != GameState.Playing)
            {
                // 飲み物が空になって終わったときは、転んだ場面と同じように消える
                if (State == GameState.Over && !ResultShown) Ghost.Leave();
                else Ghost.Hide();
                StateTime += Time.unscaledDeltaTime;
                if (ResultShown && !resultStarted) BeginResult();
                // ブースで放置されたら、次の人のためにタイトルへ戻る
                if (State == GameState.Over && StateTime > tuning.resultDelay + tuning.idleReturnSeconds)
                {
                    ReturnToTitle();
                    return true;
                }
                // ブラウザ版は、Cキーで成績カードを持ち帰れる
                if (ResultShown && !NameBusy && ResultCard.CanDownload && Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
                {
                    Card.Download("ping-" + ClearedPing + "-run-" + LastRun.number.ToString("0000") + ".png");
                }
                // 結果が出た直後の連打で、読む前にやり直しにならないよう少し待つ
                bool ready = State == GameState.Title || CanRetry;
                // メニューを閉じた次のフレーム以降の新しい入力は、次の人のために受け付ける。
                if (ready && StartPressed) StartRun();
                // 題名のまま誰も触らなければ、自動のお手本プレイを流す
                else if (State == GameState.Title && tuning.demoAfterSeconds > 0f && StateTime > tuning.demoAfterSeconds) StartDemo();
                return true;
            }

            return false;
        }

        bool UpdateDemo()
        {
            if (IsDemo)
            {
                if (StartPressed)
                {
                    StartRun();
                    return true;
                }
                if (Elapsed >= tuning.demoSeconds || (demoEndAt >= 0f && Time.unscaledTime >= demoEndAt))
                {
                    ReturnToTitle();
                    return true;
                }
            }

            return false;
        }

        void StepInput()
        {
            Vector2 command;
            if (Autopilot != null) command = Autopilot();
            else
            {
                Vector2 stick = moveAction.ReadValue<Vector2>();
                if (Touch.Move != Vector2.zero) stick = Touch.Move;
                Vector3 world = Quaternion.Euler(0f, Orbit.Yaw, 0f) * new Vector3(stick.x, 0f, stick.y);
                command = new Vector2(world.x, world.z);
            }
            // パケットロスの間は、入力が記録されない（直前に送った入力のまま動き続ける）
            UpdateLoss();
            if (!LossActive) Delay.Record(Time.time, Vector2.ClampMagnitude(command, 1f));
            ReadJump();
        }

        void TickLastSeconds()
        {
            int secondsLeft = Mathf.CeilToInt(TimeLeft);
            if (secondsLeft <= 10 && secondsLeft < lastTickSecond && secondsLeft > 0) Sfx.PlayTick();
            lastTickSecond = secondsLeft;
        }

        /// <summary>体に反映する入力（ping分だけ古いもの）。PlayerRunnerが物理更新のたびに呼ぶ。</summary>
        public Vector2 SampleCommand()
        {
            return State == GameState.Playing ? Delay.Sample(Time.time, PingSeconds) : Vector2.zero;
        }

        /// <summary>飲み物をこぼす。こぼれない時間の間は何もせず false を返す。</summary>
        public bool Spill(float amount, string text)
        {
            if (State != GameState.Playing || safeTime > 0f) return false;
            Drink = Mathf.Max(0f, Drink - amount);
            Flash(text);
            if (Drink <= 0f) End(EndReason.DrinkEmpty);
            return true;
        }

        public void GrantSafeTime(float seconds)
        {
            safeTime = Mathf.Max(safeTime, seconds);
        }

        /// <summary>pingの段階を直接変える（確認用のキーから使う）。</summary>
        public void SetLevel(int level)
        {
            int before = Level;
            Level = Mathf.Clamp(level, 0, tuning.pings.Length - 1);
            Flash("PING " + Ping);
            AnnounceNewTricks(before);
        }

        // ある段階を初めてまたいだときに、そこから始まる仕掛けを知らせる
        void AnnounceNewTricks(int levelBefore)
        {
            if (levelBefore < tuning.warpFromLevel && Level >= tuning.warpFromLevel)
            {
                Hint = "Other people are lagging too: they teleport to the purple circles";
                HintTime = 5f;
            }
            if (levelBefore < tuning.lossFromLevel && Level >= tuning.lossFromLevel)
            {
                Hint = "Packet loss: sometimes your keys are not sent";
                HintTime = 6f;
                nextLossIn = 4f;
            }
        }

        /// <summary>プレイヤーがぶつかって転んだとき。演出と記録をまとめて行う。</summary>
        public void RegisterCrash(Vector3 position, bool spilled)
        {
            if (State == GameState.Playing || Reason == EndReason.DrinkEmpty)
            {
                Crashes++;
                crashPoints.Add(position);
                crashSamples.Add(actualTrail.Count);
                snapAt = Time.unscaledTime + 0.3f;
            }
            slowMoLeft = Mathf.Max(slowMoLeft, Reason == EndReason.DrinkEmpty ? tuning.slowMoOnEnd : tuning.slowMoDuration);
            Orbit.Shake(tuning.shakeOnCrash);
            Sfx.PlayCrash();
            Sfx.PlayFly();
            if (spilled) Sfx.PlaySplash();
        }

        void OnPersonKnocked()
        {
            if (State == GameState.Playing) PeopleKnocked++;
            Sfx.PlayBonk();
        }

        void Deliver()
        {
            Deliveries++;
            Sfx.PlayDeliver();
            ShowDeliver();
            Arena.Celebrate(seatIndex);
            LastDeliveryTime = Elapsed;
            Online.AddDelivery(Elapsed);
            ClearedPing = Ping;
            // お手本プレイの記録は、結果画面の「BEST PING」に混ぜない
            if (!IsDemo) BestPing = Mathf.Max(BestPing, ClearedPing);
            if (Level >= tuning.pings.Length - 1)
            {
                End(EndReason.AllDelivered);
                return;
            }

            Level++;
            Drink = Mathf.Min(100f, Drink + tuning.refillOnDelivery);
            GrantSafeTime(tuning.safeAfterDelivery);
            Flash("PING " + Ping);
            AnnounceNewTricks(Level - 1);
            ShowPingUp(Level - 1);
            AddObstacles();
            PickSeat();
        }

        void End(EndReason reason)
        {
            // お手本プレイは、結果も順位も出さない。転ぶところを少し見せてから題名へ戻る。
            if (IsDemo)
            {
                if (demoEndAt < 0f) demoEndAt = Time.unscaledTime + 1.6f;
                return;
            }
            State = GameState.Over;
            StateTime = 0f;
            Reason = reason;
            // お手本プレイの記録は、結果画面の「BEST PING」に混ぜない
            if (!IsDemo) BestPing = Mathf.Max(BestPing, ClearedPing);
            Arena.ShowTarget(-1);
            Cursor.lockState = CursorLockMode.None;
            // 一度も転ばなかった回は、終わった瞬間を写真にする
            if (!hasPhoto && snapAt < 0f) snapAt = Time.unscaledTime + 0.25f;
            ShowEnd(reason);
        }

        void ClearShareCode()
        {
            if (ShareCode != null) Destroy(ShareCode);
            ShareCode = null;
        }

        public void ReturnToTitle()
        {
            if (State == GameState.Over && LastRun == null)
            {
                RecordFinishedRun();
                MakeResultCard();
            }
            if (IsDemo)
            {
                IsDemo = false;
                Autopilot = null;
                AudioListener.volume = OutputVolume;
            }
            Time.timeScale = 1f;
            Time.fixedDeltaTime = baseFixedDeltaTime;
            slowMoLeft = 0f;
            Touch.Reset();
            Arena.ShowTarget(-1);
            ClearShareCode();
            State = GameState.Title;
            StateTime = 0f;
            Level = 0;
            // 前の人が消していても、次の人には出す
            ShowGhost = true;
            Ghost.Hide();
            Replay.Hide();
            Arena.ResetDressing();
            Arena.ClearObstacles();
            Player.ResetForRun();
            Orbit.ShowFollow();
            Orbit.autoOrbit = true;
            ShowLeave();
        }

        // 最後の転び方を見せ終わったら、真上からの視点に移って跡を再生する
        void BeginResult()
        {
            resultStarted = true;
            Orbit.ShowOverview(tuning.arenaSize);
            Arena.Stage.SetResultView(true);

            RecordFinishedRun();
            MakeResultCard();
            Replay.Show(actualTrail, inputTrail, crashPoints, crashSamples);
            if (Reason == EndReason.AllDelivered)
            {
                Sfx.PlayWin();
                Music.PlayBigCheer();
            }
            else Sfx.PlayLose();
            ShowResult();
        }

        void MakeResultCard()
        {
            // リンク先は、設定があればそれ、無ければ（ブラウザ版なら）いま開いているページ自身
            string shareBase = string.IsNullOrEmpty(tuning.shareUrl) ? ShareLink.BaseOf(Application.absoluteURL) : tuning.shareUrl;
            if (!string.IsNullOrEmpty(shareBase) && ClearedPing > 0)
            {
                bool[,] code = QrCode.Encode(ShareLink.Build(shareBase, ClearedPing, LastDeliveryTime));
                if (code != null) ShareCode = QrCode.ToTexture(code);
            }
            RenderCard();
        }

        void RecordFinishedRun()
        {
            if (LastRun != null) return;
            LastRun = new RunRecord
            {
                ping = ClearedPing,
                seconds = LastDeliveryTime,
                crashes = Crashes,
                knocked = PeopleKnocked,
                duration = Elapsed,
                date = Leaderboard.Today
            };
            Rank = Board.Add(LastRun);
            RankOutOf = Board.CountOn(LastRun.date);
            audienceLastRun = LastRun;
            Board.Save();
            Online.FinishRun(Elapsed, Crashes);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void PingGameAudienceSend(string json);
#endif

        bool OpenAudienceScreen()
        {
            if (audienceScreen != null) return true;
            audienceScreen = AudienceScreen.Create(transform);
            audienceDrawnJson = "";
            return audienceScreen != null;
        }

        void UpdateAudience()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (audienceScreen == null) return;
#endif
            float now = Time.unscaledTime;
            if (now >= audienceNextUpdate)
            {
                audienceNextUpdate = now + 0.2f;
                GameState shown = State == GameState.Over && LastRun == null ? GameState.Playing : State;
                Audience = AudienceState.Build(Board, Leaderboard.Today, shown, IsDemo, Pause.Active,
                    Ping, ClearedPing, LastDeliveryTime, Crashes, Drink, TimeLeft, Deliveries,
                    audienceLastRun, Rank);
                audienceJson = JsonUtility.ToJson(Audience);
                if (audienceScreen != null && audienceDrawnJson != audienceJson)
                {
                    audienceScreen.Draw(Audience);
                    audienceDrawnJson = audienceJson;
                }
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            float sinceSent = now - audienceLastSent;
            if (audienceJson.Length > 0 && ((audienceJson != audienceSentJson && sinceSent >= 0.2f) || sinceSent >= 1f))
            {
                PingGameAudienceSend(audienceJson);
                audienceLastSent = now;
                audienceSentJson = audienceJson;
            }
#endif
        }

        // ぶつかった瞬間だけ時間を遅くし、そのあと滑らかに戻す
        void UpdateSlowMo()
        {
            // ぶつかった瞬間は、ごく短く時間を止める（当たった手ごたえを出す）
            if (hitStopLeft > 0f)
            {
                hitStopLeft -= Time.unscaledDeltaTime;
                Time.timeScale = 0.02f;
                Time.fixedDeltaTime = baseFixedDeltaTime * 0.02f;
                return;
            }
            float scale;
            if (slowMoLeft > 0f)
            {
                slowMoLeft -= Time.unscaledDeltaTime;
                scale = tuning.slowMoScale;
            }
            else
            {
                scale = Mathf.MoveTowards(Time.timeScale, 1f, Time.unscaledDeltaTime * 4f);
            }
            Time.timeScale = scale;
            // 物理の刻みも合わせて細かくし、スロー中もなめらかに動かす
            Time.fixedDeltaTime = baseFixedDeltaTime * scale;
        }

        void RecordTrail()
        {
            trailTimer -= Time.deltaTime;
            if (trailTimer > 0f) return;
            trailTimer = tuning.trailInterval;

            Vector3 p = Player.transform.position;
            Vector2 pending = Delay.Pending(Time.time, PingSeconds) * tuning.moveSpeed;
            actualTrail.Add(p);
            inputTrail.Add(new Vector3(p.x + pending.x, p.y, p.z + pending.y));
        }

        /// <summary>ブースの設定を反映する。</summary>
        public void ApplyBooth(BoothConfig config)
        {
            Booth = config;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (config.audienceScreen) OpenAudienceScreen();
#endif
            if (config.shareUrl.Length > 0) tuning.shareUrl = config.shareUrl;
            if (config.timeLimit > 0f) tuning.timeLimit = config.timeLimit;
            if (config.idleReturnSeconds > 0f) tuning.idleReturnSeconds = config.idleReturnSeconds;
            masterVolume = config.volume;
            if (config.muteDemo) muteDemo = true;
            Announcer.on = config.commentary;
            Fun.SetOn(config.mischief);
            if (config.rankingUrl.Length > 0) Online.SetUrl(config.rankingUrl);
            SetMuted(Muted, false);
            if (config.sponsors.Length > 0) Arena.Stage.SetSponsors(config.sponsors, config.eventName);
            Arena.Stage.SetAdImages(config.adImages, config.bannerImages);
        }

        // パケットロス：予告 → 入力が届かない時間 → 次まで待つ、を繰り返す
        void UpdateLoss()
        {
            if (Level < tuning.lossFromLevel)
            {
                LossWarning = 0f;
                LossLeft = 0f;
                return;
            }
            if (LossLeft > 0f)
            {
                LossLeft = Mathf.Max(0f, LossLeft - Time.deltaTime);
                if (LossLeft <= 0f)
                {
                    float progress = Mathf.InverseLerp(tuning.lossFromLevel, tuning.pings.Length - 1, Level);
                    float interval = Mathf.Lerp(tuning.lossIntervalStart, tuning.lossIntervalEnd, progress);
                    nextLossIn = interval * Random.Range(0.7f, 1.3f);
                }
                return;
            }
            if (LossWarning > 0f)
            {
                LossWarning = Mathf.Max(0f, LossWarning - Time.deltaTime);
                if (LossWarning <= 0f)
                {
                    LossLeft = tuning.lossDuration;
                    Sfx.PlayStutter();
                }
                return;
            }
            nextLossIn -= Time.deltaTime;
            if (nextLossIn <= 0f)
            {
                LossWarning = tuning.lossTelegraph;
                Sfx.PlayWarn();
            }
        }

        void Flash(string text)
        {
            Message = text;
            MessageTime = 1f;
        }

        void AddObstacles()
        {
            AddObstaclesForRun(true);
        }

        void AddObstaclesForRun(bool delivery)
        {
            int want = Mathf.Min(tuning.obstaclesAtStart + Level * tuning.obstaclesPerLevel, tuning.obstaclesMax);
            while (Arena.ObstacleCount < want)
            {
                bool moving = Level >= tuning.moversFromLevel && Arena.ObstacleCount % 3 == 0;
                if (delivery)
                {
                    Rigidbody body = Player.GetComponent<Rigidbody>();
                    float clearance = SpawnClearance(body, moving);
                    if (float.IsInfinity(clearance) || !Arena.TryAddObstacle(body.position, moving, clearance)) break;
                }
                else if (!Arena.TryAddObstacle(Player.transform.position, moving)) break;
            }
        }

        // 曲がる入力や反応前の入力も含め、止まるまでに届き得る範囲の外に置く。
        float SpawnClearance(Rigidbody body, bool moving)
        {
            if (tuning.moveResponse <= 0f) return float.PositiveInfinity;
            Vector3 velocity = body.linearVelocity;
            float speed = Mathf.Max(tuning.moveSpeed, new Vector2(velocity.x, velocity.z).magnitude);
            float reaction = 0.35f + Time.deltaTime + Time.fixedDeltaTime * 2f;
            if (LossActive || (LossWarning > 0f && LossWarning <= reaction) ||
                (LossWarning <= 0f && tuning.lossTelegraph <= reaction && Level >= tuning.lossFromLevel))
            {
                reaction += Mathf.Max(0f, tuning.lossDuration);
            }
            float stopping = speed / tuning.moveResponse;
            // 箱の角、体の半径、歩く人の往復幅も含める。
            float colliderMargin = 0.4f + 1.1f * Mathf.Sqrt(2f) * 0.5f + 0.1f;
            return speed * (PingSeconds + reaction) + stopping + colliderMargin + (moving ? 2.4f : 0f);
        }

        // いまの位置から離れた席を次の届け先にする。離れた席が無ければ一番遠い席。
        void PickSeat()
        {
            Vector3 from = Player.transform.position;
            int farthest = -1, count = 0, pick = -1;
            float farthestDistance = -1f;
            for (int i = 0; i < Arena.Seats.Count; i++)
            {
                if (i == seatIndex) continue;
                float distance = Arena.FlatDistance(from, Arena.Seats[i].point);
                if (distance > farthestDistance)
                {
                    farthestDistance = distance;
                    farthest = i;
                }
                if (distance > tuning.minSeatDistance)
                {
                    count++;
                    if (Random.Range(0, count) == 0) pick = i;
                }
            }
            seatIndex = pick >= 0 ? pick : farthest;
            Arena.ShowTarget(seatIndex);
        }

        void UpdateGhost()
        {
            if (!ShowGhost) Ghost.Hide();
            else if (Player.State != PlayerRunner.Mode.Running) Ghost.Leave();
            else Ghost.Follow(Player.transform.position, Delay, PingSeconds, tuning.moveSpeed, tuning.arenaSize * 0.5f - Vector2.one * 0.5f, LossActive);
        }
    }
}
