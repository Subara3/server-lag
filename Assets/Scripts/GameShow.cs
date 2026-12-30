using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace PingGame
{
    /// <summary>
    /// Game のうち、盛り上げ役の部分：実況の声、観客の反応、ぶつかったときの演出、順位表に入ったときの名前入力。
    /// ゲームの進み方（Game.cs）からは、出来事が起きたところで Show〜 を1行呼ぶだけにしてある。
    /// </summary>
    public partial class Game
    {
        public Crowd Crowd { get; private set; }
        public Announcer Announcer { get; private set; }
        public Impact Impact { get; private set; }
        public NameEntry Names { get; private set; }
        /// <summary>お遊びの要素（転んでいる間の一言、猫、ボール）。難しさには関係しない。</summary>
        public Mischief Fun { get; private set; }
        /// <summary>Escで開くメニュー（やめる、音量、視点の速さ）。</summary>
        public PauseMenu Pause { get; private set; }

        /// <summary>Escのメニューで選んだ音量（0〜10）。次に起動したときも覚えている。</summary>
        public int VolumeStep { get; private set; } = PauseMenu.Steps;
        /// <summary>Escのメニューで選んだ視点の速さ（1〜10。4 がふつう）。</summary>
        public int LookStep { get; private set; } = DefaultLookStep;
        public const int DefaultLookStep = 4;
        const string VolumeKey = "PingGame.Volume", LookKey = "PingGame.Look";
        // 音を出さない確認の最中か（バッチ実行、またはアドレスに mute=1）。この間は、メニューで音量を変えても音を出さず、設定にも残さない。
        bool silentCheck;
        // 自動の確認（バッチ実行）の最中か。この間は、消音を解いても音量は 0 のまま。
        bool forcedSilent;
        // カーソルを捕まえ続けている時間を数える（ブラウザがEscでカーソルを放したのを見分けるため）
        float lockedSince = -1f;

        /// <summary>視点の速さの段階を、倍率に直す（4 で 1.0 倍）。</summary>
        public static float LookScaleOf(int step)
        {
            return 0.2f + 0.2f * Mathf.Clamp(step, 1, PauseMenu.Steps);
        }

        /// <summary>音量を変える（0 で無音）。消音（Mキー）していたら、上げたときに解除する。</summary>
        public void SetVolumeStep(int step)
        {
            VolumeStep = Mathf.Clamp(step, 0, PauseMenu.Steps);
            if (silentCheck)
            {
                // 設定には残さない。Mキーで音を出しているときだけ、選んだ大きさで鳴らす
                SetMuted(Muted, false);
                return;
            }
            PlayerPrefs.SetInt(VolumeKey, VolumeStep);
            if (Muted && VolumeStep > 0) SetMuted(false);
            else
            {
                PlayerPrefs.Save();
                SetMuted(Muted, false);
            }
        }

        /// <summary>視点（マウスと右スティック）の速さを変える。</summary>
        public void SetLookStep(int step)
        {
            LookStep = Mathf.Clamp(step, 1, PauseMenu.Steps);
            if (Orbit != null) Orbit.lookScale = LookScaleOf(LookStep);
            if (silentCheck) return;
            PlayerPrefs.SetInt(LookKey, LookStep);
            PlayerPrefs.Save();
        }

        // 前に選んだ音量と視点の速さを読む
        void LoadSettings()
        {
            if (!silentCheck)
            {
                VolumeStep = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, PauseMenu.Steps), 0, PauseMenu.Steps);
                LookStep = Mathf.Clamp(PlayerPrefs.GetInt(LookKey, DefaultLookStep), 1, PauseMenu.Steps);
            }
            Orbit.lookScale = LookScaleOf(LookStep);
        }

        /// <summary>タッチで遊んでいる人に、メニューのボタンを見せる場面か（題名と、遊んでいる最中）。</summary>
        public bool TouchMenuShown => Touch.Used && !IsDemo && !NameBusy && (State == GameState.Title || State == GameState.Playing);

        bool TouchMenuPressed => TouchMenuShown && Touch.Tapped && Ui != null
            && TouchPad.MenuButton(Ui.Width, State == GameState.Title).Contains(NameEntry.PointerOnUi(Touch.TapPoint, Ui.Scale));

        // Escのメニューを開く・動かす。開いている間は true を返し、その間ゲームは進まない。
        bool UpdatePause()
        {
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            float now = Time.unscaledTime;

            // ブラウザのEscはキーとして届かずカーソルだけを放す。フォーカスが外れたときも止める。
            // 遊んでいる最中に、1秒以上捕まえていたカーソルが放されたら、Escが押されたものとして扱う。
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool lostLock = !locked && lockedSince >= 0f && now - lockedSince > 1f
                && State == GameState.Playing && !IsDemo && !Application.isBatchMode;
            if (!locked) lockedSince = -1f;
            else if (lockedSince < 0f) lockedSince = now;

            if (!Pause.Active)
            {
                bool asked = lostLock
                    || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                    || (pad != null && pad.selectButton.wasPressedThisFrame)
                    || TouchMenuPressed;
                if (!asked || NameBusy || now - Pause.ClosedAt < 0.25f) return false;
                // お手本プレイの最中なら、止めて題名に戻してから開く
                if (IsDemo) ReturnToTitle();
                Touch.Release();
                Pause.Open();
                return true;
            }

            // F2は係員用なので、メニューの後ろでもHudが受け付ける。
            Pause.Step();
            if (Pause.Active) Time.timeScale = 0f;
            return true;
        }

        /// <summary>順位表に入ったときに名前を聞くか。自動の確認（バッチ実行）では聞かない。</summary>
        [FormerlySerializedAs("AskName")] public bool askName = true;
        /// <summary>名前が決まったときに呼ばれる（飛ばしたときは呼ばれない）。</summary>
        public event Action<string> NameEntered;
        /// <summary>いまの回の名前。入れていなければ空。</summary>
        public string PlayerName => LastRun?.name ?? "";
        /// <summary>名前入力が出ている間と、閉じた直後。この間は、決定キーでやり直しを始めない。</summary>
        public bool NameBusy => Names != null && (Names.Active || Time.unscaledTime - Names.ClosedAt < 0.4f);

        /// <summary>この回で跳んだ回数。</summary>
        public int Jumps { get; private set; }

        float hitStopLeft;
        bool demoStarting;
        bool hurried;
        bool nameAsked;
        // 押されたジャンプの時刻（Time.time）。ping分たってから体に届く。
        readonly List<float> jumpPresses = new List<float>();
        float nextChatAt, nextJumpLineAt;

        void SetupShow()
        {
            Crowd = gameObject.AddComponent<Crowd>();
            Announcer = gameObject.AddComponent<Announcer>();
            Impact = new GameObject("Impact").AddComponent<Impact>();
            Impact.transform.SetParent(transform, false);
            Names = gameObject.AddComponent<NameEntry>();
            Names.Setup(this);
            Names.Done += OnNameDone;
            Fun = new GameObject("Mischief").AddComponent<Mischief>();
            Fun.transform.SetParent(transform, false);
            Fun.Setup(this);
            Pause = gameObject.AddComponent<PauseMenu>();
            Pause.Setup(this);
            if (Application.isBatchMode) askName = false;
        }

        // 回の始まり
        void ShowStart()
        {
            Impact.Clear();
            Announcer.Hush();
            Names.Cancel();
            Fun.ResetForRun();
            hitStopLeft = 0f;
            hurried = false;
            nameAsked = false;
            jumpPresses.Clear();
            Jumps = 0;
            nextChatAt = Time.unscaledTime + UnityEngine.Random.Range(8f, 11f);
            nextJumpLineAt = 0f;
            if (demoStarting)
            {
                // お手本プレイ：ときどき呼び込みの声を入れる
                if (UnityEngine.Random.value < 0.5f) Announcer.Say("title", 1, 0.6f, 2f);
                return;
            }
            Sfx.PlayGo();
            Announcer.Say("start", 1, 0.3f);
        }

        // 題名へ戻るとき
        void ShowLeave()
        {
            Names.Cancel();
            Announcer.Hush();
            hitStopLeft = 0f;
        }

        /// <summary>
        /// プレイヤーがぶつかって転んだときの演出。normal ははじかれる向き、travel は進んでいた向き、
        /// glass はグラスのあった場所、amount はこぼれた量（0〜100）。
        /// </summary>
        public void ShowCrash(Vector3 position, Vector3 glass, Vector3 normal, Vector3 travel, bool spilled, float amount, bool wall)
        {
            bool empty = Reason == EndReason.DrinkEmpty;
            float strength = Mathf.Clamp01(amount / 30f);
            // 一瞬だけ時間を止めてから、スローに入る
            hitStopLeft = empty ? 0.11f : 0.07f;
            Orbit.Punch(empty ? 0.16f : 0.1f);
            Orbit.CloseUp(empty ? 1f : 0.75f);
            Impact.Crash(position, normal, strength);
            if (spilled) Impact.Splash(glass, travel, Mathf.Clamp01(amount / 30f), DrinkTray.Top, DrinkTray.Bottom);

            if (empty)
            {
                Crowd.Shock();
                Announcer.Say("empty", 3, 0.35f, 2f);
                return;
            }
            Crowd.Ouch();
            // 毎回しゃべるとくどいので、3回に2回
            if (UnityEngine.Random.value < 0.67f) Announcer.Say(wall && UnityEngine.Random.value < 0.6f ? "wall" : "crash", 2, 0.12f, 0.6f);
        }

        // 席に届けたとき（pingが上がる前に呼ぶ）
        void ShowDeliver()
        {
            float progress = Level / (float)(tuning.pings.Length - 1);
            // 歓声と拍手を回ごとに替え、段階が上がるほど大きくする
            if (UnityEngine.Random.value < 0.5f) Music.PlayCheer();
            else Crowd.Applause(progress);
            if (progress >= 0.5f)
            {
                Crowd.Whistle();
                if (UnityEngine.Random.value < 0.5f) Crowd.Ooh();
            }
            else if (UnityEngine.Random.value < 0.3f) Crowd.Whistle();
            Announcer.Say(progress < 0.36f ? "deliver_a" : progress < 0.8f ? "deliver_b" : "deliver_c", 2, 0.18f, 0.8f);
        }

        // pingが上がったとき。levelBefore は上がる前の段階
        void ShowPingUp(int levelBefore)
        {
            StartCoroutine(After(0.32f, Sfx.PlayPingUp));
            if (levelBefore < tuning.warpFromLevel && Level >= tuning.warpFromLevel) Announcer.Say("warp", 2, 1.5f, 3f);
            else if (levelBefore < tuning.lossFromLevel && Level >= tuning.lossFromLevel) Announcer.Say("loss", 2, 1.5f, 3f);
            else if (Ping == 100 || Ping == 300 || Ping == 640 || Ping == 999) Announcer.Say("ping_" + Ping, 1, 1.4f, 2.5f);
        }

        // 回が終わったとき（お手本プレイでは呼ばれない）
        void ShowEnd(EndReason reason)
        {
            if (reason == EndReason.TimeUp)
            {
                Sfx.PlayStutter();
                Announcer.Say("timeup", 3, 0.1f, 2f);
            }
            else if (reason == EndReason.AllDelivered)
            {
                Crowd.Applause(1f);
                Crowd.Whistle();
                Announcer.Say("clear", 3, 0.3f, 2f);
            }
        }

        // 結果の画面に入ったとき（順位が決まったあと）
        void ShowResult()
        {
            bool ranked = ClearedPing > 0 && Rank is >= 1 and <= NameEntry.TopRanks;
            if (ranked && Rank == 1 && RankOutOf > 1)
            {
                Sfx.PlayFanfare();
                Announcer.Say("rank_1", 2, 1.2f, 3f);
            }
            else if (ranked && RankOutOf >= 3) Announcer.Say("rank_in", 2, 1.2f, 3f);
            else Announcer.Say("thanks", 1, 1.6f, 3f);
        }

        void OnNameDone(string playerName)
        {
            if (LastRun == null || State != GameState.Over) return;
            if (playerName.Length == 0)
            {
                Sfx.PlayBack();
                return;
            }
            LastRun.name = playerName;
            Board.Save();
            Online.SubmitName(playerName);
            // 成績カードにも名前を入れて作り直す
            RenderCard();
            Sfx.PlayOk();
            Crowd.Applause(0.3f);
            NameEntered?.Invoke(playerName);
        }

        void RenderCard()
        {
            Card.Render(this, Arena.Stage.Screen.Photo);
            if (Leaderboard.Persist && !ResultCard.CanDownload)
            {
                CardPath = Card.Save(System.IO.Path.Combine(Application.persistentDataPath, "cards"),
                    LastRun.date + "-run-" + LastRun.number.ToString("0000") + ".png");
            }
        }

        // 出来事を待つだけの見張りは、ここでまとめて行う
        // スペース（ゲームパッドは下のボタン）でジャンプ。始めるときに押した分は数えない。
        void ReadJump()
        {
            if (Autopilot != null || LossActive || Elapsed < 0.25f) return;
            bool pressed = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
            if (pressed) QueueJump();
        }

        /// <summary>ジャンプを1回押したことにする（ping分たってから跳ぶ）。</summary>
        public void QueueJump()
        {
            if (State == GameState.Playing && jumpPresses.Count < 8) jumpPresses.Add(Time.time);
        }

        /// <summary>体に届いたジャンプがあれば true（PlayerRunner が物理更新のたびに呼ぶ）。届いた分は消える。</summary>
        public bool TakeJump()
        {
            if (State != GameState.Playing)
            {
                jumpPresses.Clear();
                return false;
            }
            float at = Time.time - PingSeconds;
            bool any = false;
            while (jumpPresses.Count > 0 && jumpPresses[0] <= at)
            {
                jumpPresses.RemoveAt(0);
                any = true;
            }
            return any;
        }

        /// <summary>跳んだとき（PlayerRunner から）。意味のないジャンプに、実況がたまに一言いう。</summary>
        public void ShowJump()
        {
            Jumps++;
            float now = Time.unscaledTime;
            if (IsDemo || now < nextJumpLineAt) return;
            nextJumpLineAt = now + 20f;
            nextChatAt = Mathf.Max(nextChatAt, now + 8f);
            Announcer.Say("jump", 0, 0.2f, 0.8f);
        }

        // 何も起きていない時間が続いたら、実況が雑談をはさむ。出来事の台詞のほうが優先で、雑談は途中で切られる。
        void UpdateChat()
        {
            if (State != GameState.Playing || IsDemo || Pause.Active) return;
            float now = Time.unscaledTime;
            if (now < nextChatAt || Announcer.SilentFor < 4f || TimeLeft < 14f) return;
            if (Player.State != PlayerRunner.Mode.Running || LossActive) return;
            nextChatAt = now + UnityEngine.Random.Range(12f, 18f);
            // pingが上がってからは、回線の話が半分
            bool laggy = Ping >= 150 && UnityEngine.Random.value < 0.5f;
            Announcer.Say(laggy ? "chat_lag" : "chat", 0, 0f, 0.5f);
        }

        void LateUpdate()
        {
            UpdateChat();
            UpdateAudience();

            // 実況が話している間は、音楽を少し下げる
            Music.duck = Mathf.MoveTowards(Music.duck, Announcer.Speaking ? 0.6f : 1f, Time.unscaledDeltaTime * 2.5f);

            if (State == GameState.Playing && !IsDemo && !Pause.Active && !hurried && TimeLeft <= 10f)
            {
                hurried = true;
                Announcer.Say("hurry", 2, 0f, 1.5f);
            }

            // 順位表に入っていたら、結果が出て少ししてから名前を聞く（やり直しができるようになる前に出す）
            if (State == GameState.Over && resultStarted && !nameAsked && StateTime >= tuning.resultDelay + 0.9f)
            {
                nameAsked = true;
                bool wanted = Booth == null || Booth.nameEntry;
                if (askName && wanted && !IsDemo && LastRun != null && ClearedPing > 0 && Rank is >= 1 and <= NameEntry.TopRanks) Names.Open(Rank);
            }
        }

        // スローの影響を受けない時計で少し待ってから実行する
        static IEnumerator After(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }
    }
}
