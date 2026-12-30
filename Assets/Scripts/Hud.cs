using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace PingGame
{
    /// <summary>
    /// 画面の表示（題名、プレイ中、結果）。斜めの帯と太い文字で組む。
    /// 描くのは Ui で、ここは「いま何をどこに出すか」だけを決める。文字は英語（応募先が英語のため）。
    /// </summary>
    [RequireComponent(typeof(Game))]
    [DefaultExecutionOrder(100)] // カメラが動いたあとで、届け先の印の位置を決める
    public class Hud : MonoBehaviour
    {
        // 色は、黒・白・黄の3つを基本にして、危ないときだけ赤、飲み物は水色、ラグは紫
        public static readonly Color Ink = new Color(0.035f, 0.04f, 0.07f);
        public static readonly Color Paper = new Color(0.97f, 0.97f, 0.93f);
        public static readonly Color Hot = new Color(1f, 0.85f, 0.13f);
        public static readonly Color Red = new Color(1f, 0.2f, 0.27f);
        public static readonly Color Cyan = new Color(0.22f, 0.86f, 1f);
        public static readonly Color Purple = new Color(0.72f, 0.42f, 1f);
        public static readonly Color Dim = new Color(0.63f, 0.66f, 0.74f);

        const Ui.FontKind Display = Ui.FontKind.Display;
        const Ui.FontKind Label = Ui.FontKind.Label;

        Game game;
        Ui ui;

        // 出来事が起きた時刻（スローの影響を受けない時計で持つ）
        float now;
        /// <summary>ブースの担当者向けのまとめを出しているか（F2で切り替え）。</summary>
        [FormerlySerializedAs("ShowStats")] public bool showStats;
        GameState shownState = GameState.Title;
        float stateAt;
        float resultAt = -100f;
        bool resultWasShown;
        float lastMessageTime;
        float levelUpAt = -100f;
        float spillAt = -100f;
        string spillText = "";
        float spillAmount;
        float drinkBefore = 100f;
        float drinkGhost = 100f;
        int levelShown;
        // 「SPILLED!」と、段階が上がったときの帯を出している秒数。この間は、重なる文字を出さない
        const float SpillSeconds = 1.1f, LevelUpSeconds = 1.5f;
        bool SpillShown => now - spillAt >= 0f && now - spillAt <= SpillSeconds;
        bool LevelUpShown => now - levelUpAt >= 0f && now - levelUpAt <= LevelUpSeconds;
        bool ToastShown => game.Fun != null && now < game.Fun.ToastUntil && !string.IsNullOrEmpty(game.Fun.Toast);
        float elapsedShown;

        // 心電図のように流れる、回線の波形。書く点が左から右へ進み、古い線は薄れていく
        const int EcgSamples = 120;
        const float EcgSweep = 2.2f;
        readonly float[] ecg = new float[EcgSamples];
        int ecgHead;
        float ecgClock, ecgPhase, ecgBeatSpeed = 1f;
        bool ecgSkip;
        uint ecgSeed = 0x9E3779B9u;

        void Awake()
        {
            game = GetComponent<Game>();
        }

        void LateUpdate()
        {
            ui = game.Ui;
            if (ui == null) return;
            now = Time.unscaledTime;
            Track();

            ui.Begin();
            switch (game.State)
            {
                case GameState.Title:
                    DrawTitle();
                    break;
                case GameState.Playing:
                    DrawPlaying();
                    break;
                case GameState.Over:
                    // 最後の転び方を見せている間は、プレイ中の表示のままにする
                    if (game.ResultShown) DrawResult();
                    else
                    {
                        DrawPlaying();
                        DrawEndStamp();
                    }
                    break;
            }
            DrawCaption();
            DrawToast();
            // 音を消しているときは、右端に小さく出す（左下は結果画面の成績と重なるので、時間の表示の下に置く）
            if (game.Muted)
            {
                // 題名の画面では右上にその日の順位が出るので、右下の説明のすぐ上へ下げる
                // タッチの人には同じ場所にメニューのボタンを出しているので、その分ずらす
                bool touch = game.Touch.Used;
                float y = game.State == GameState.Title ? Ui.Height - (touch ? 116f : 92f) : touch ? 160f : 124f;
                string how = touch ? "SOUND OFF   MENU: ON" : "SOUND OFF   M: ON";
                float wide = ui.Measure(how, 16f, Label) + 46f;
                ui.Slab(new Rect(ui.Width - wide, y, wide + 20f, 26f), new Color(Ink.r, Ink.g, Ink.b, 0.85f));
                ui.Text(how, ui.Width - 16f, y + 3f, 16f, Hot, TextAnchor.UpperRight, Label, 0f);
            }
            // ブースの担当者向けのまとめ（F2で出し入れ）。遊んでいる最中には出さない。
            if (!game.NameBusy && Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame) showStats = !showStats;
            if (showStats && game.State != GameState.Playing) DrawStats();
            DrawTouch();
            // 順位表に入ったときの名前入力は、いちばん手前に描く
            if (game.Names != null) game.Names.Draw(ui);
            if (game.Pause != null) game.Pause.Draw(ui);
            ui.End();
        }

        // タッチで遊んでいる人にだけ、メニューのボタンと、指の下の移動のつまみを描く
        void DrawTouch()
        {
            TouchPad touch = game.Touch;
            if (game.Pause != null && game.Pause.Active) return;
            if (game.TouchMenuShown)
            {
                Rect button = TouchPad.MenuButton(ui.Width, game.State == GameState.Title);
                ui.Slab(button, new Color(Hot.r, Hot.g, Hot.b, 0.92f));
                ui.Text("MENU", button.center.x, button.y + 9f, 20f, Ink, TextAnchor.UpperCenter, Label, 0f);
            }

            if (!touch.StickActive || game.State != GameState.Playing) return;
            Vector2 from = NameEntry.PointerOnUi(touch.StickFrom, ui.Scale);
            Vector2 to = NameEntry.PointerOnUi(touch.StickTo, ui.Scale);
            float radius = Ui.Height * TouchPad.StickRadius;
            ui.Ring(from, radius, 3f, new Color(Paper.r, Paper.g, Paper.b, 0.45f));
            ui.Disc(from + Vector2.ClampMagnitude(to - from, radius), 26f, new Color(Hot.r, Hot.g, Hot.b, 0.8f));
        }

        // 実況の台詞を字幕で出す（会場がうるさいとき、音を消しているときにも伝わるように）
        void DrawCaption()
        {
            Announcer caster = game.Announcer;
            if (caster == null || now >= caster.CaptionUntil || string.IsNullOrEmpty(caster.Caption)) return;
            if (game.Names != null && game.Names.Active) return;

            float alpha = Mathf.Clamp01((caster.CaptionUntil - now) / 0.3f);
            string text = caster.Caption.ToUpperInvariant();
            const float Tag = 70f, Size = 24f;
            float width = ui.Measure(text, Size, Label) + Tag + 44f;
            float x = (ui.Width - width) * 0.5f;
            // プレイ中は説明の帯（566〜）の上、結果の画面では跡の再生のすぐ下
            float y = game.State == GameState.Playing || !game.ResultShown ? 522f : 552f;
            ui.Slab(new Rect(x, y, width, 34f), new Color(Ink.r, Ink.g, Ink.b, 0.86f * alpha));
            ui.Slab(new Rect(x, y, Tag, 34f), new Color(Hot.r, Hot.g, Hot.b, alpha));
            ui.Text("CAST", x + 15f, y + 6f, 19f, new Color(Ink.r, Ink.g, Ink.b, alpha), TextAnchor.UpperLeft, Label, 0f);
            ui.Text(text, x + Tag + 18f, y + 4f, Size, new Color(Paper.r, Paper.g, Paper.b, alpha), TextAnchor.UpperLeft, Label, 0f);
        }

        // お遊びの一言（転んでいる間のサポート窓口ふうの文など）。実況の字幕と同じ形で、転んだ体に重ならない上のほうに出す。
        void DrawToast()
        {
            Mischief fun = game.Fun;
            if (fun == null || now >= fun.ToastUntil || string.IsNullOrEmpty(fun.Toast)) return;
            if (game.State == GameState.Title || game.ResultShown) return;
            // 「SPILLED!」や段階の帯が消えてから、同じ場所に出す
            if (SpillShown || LevelUpShown || game.State == GameState.Over) return;
            if (game.Names != null && game.Names.Active) return;

            float alpha = Mathf.Clamp01((fun.ToastUntil - now) / 0.3f) * Mathf.Clamp01((now - fun.ToastAt) / 0.1f);
            const float Size = 24f, Y = 212f;
            float tagWidth = ui.Measure(fun.ToastTag, 19f, Label) + 30f;
            float width = ui.Measure(fun.Toast, Size, Label) + tagWidth + 44f;
            float x = (ui.Width - width) * 0.5f;
            ui.Slab(new Rect(x, Y, width, 34f), new Color(Ink.r, Ink.g, Ink.b, 0.86f * alpha));
            ui.Slab(new Rect(x, Y, tagWidth, 34f), new Color(Cyan.r, Cyan.g, Cyan.b, alpha));
            ui.Text(fun.ToastTag, x + 15f, Y + 6f, 19f, new Color(Ink.r, Ink.g, Ink.b, alpha), TextAnchor.UpperLeft, Label, 0f);
            ui.Text(fun.Toast, x + tagWidth + 18f, Y + 4f, Size, new Color(Paper.r, Paper.g, Paper.b, alpha), TextAnchor.UpperLeft, Label, 0f);
        }

        // その日の回数、1回の平均の長さ、どの段階まで届いたかの分布
        void DrawStats()
        {
            float w = ui.Width;
            int[] pings = game.tuning.pings;
            Leaderboard.DayStats stats = game.Board.StatsOn(Leaderboard.Today, pings);

            ui.Box(new Rect(0f, 0f, w, Ui.Height), Ink);
            ui.Box(new Rect(0f, 0f, w, Ui.Height), new Color(Paper.r, Paper.g, Paper.b, 0.035f), Ui.Pattern.Halftone, 14f);
            ui.Slab(new Rect(-40f, 36f, 520f, 62f), Hot);
            ui.Text("BOOTH STATS", 40f, 38f, 52f, Ink);
            ui.Text("TODAY  " + Leaderboard.Today + "     F2: CLOSE", w - 40f, 58f, 22f, Dim, TextAnchor.UpperRight, Label, 0f);

            // 上の段：数字3つ
            float pace = stats.averageDuration > 0f ? 3600f / (stats.averageDuration + game.tuning.resultDelay + 15f) : 0f;
            StatNumber(60f, 130f, stats.runs.ToString(), "RUNS TODAY");
            StatNumber(360f, 130f, stats.averageDuration > 0f ? stats.averageDuration.ToString("0") + " S" : "-", "AVERAGE RUN");
            StatNumber(700f, 130f, pace > 0f ? "~" + pace.ToString("0") : "-", "RUNS PER HOUR IF THE QUEUE NEVER STOPS");

            // 下の段：届いた段階ごとの回数
            ui.Text("HOW FAR PEOPLE GOT", 60f, 268f, 26f, Hot);
            const float Top = 306f, Row = 31f, BarX = 230f;
            float barMax = w - BarX - 140f;
            for (int i = 0; i < stats.byLevel.Length; i++)
            {
                float y = Top + i * Row;
                string label = i == 0 ? "NO DELIVERY" : "PING " + pings[i - 1];
                ui.Text(label, BarX - 16f, y + 1f, 22f, Paper, TextAnchor.UpperRight, Label, 0f);
                ui.Slab(new Rect(BarX, y + 3f, barMax, Row - 10f), new Color(Paper.r, Paper.g, Paper.b, 0.08f));
                int count = stats.byLevel[i];
                if (count > 0)
                {
                    float length = barMax * count / stats.peak;
                    ui.Slab(new Rect(BarX, y + 3f, Mathf.Max(8f, length), Row - 10f), i == 0 ? Dim : Hot);
                    string share = count + "   " + (100f * count / stats.runs).ToString("0") + "%";
                    ui.Text(share, BarX + Mathf.Max(8f, length) + 14f, y + 1f, 22f, Paper, TextAnchor.UpperLeft, Label, 0f);
                }
            }
            ui.Text("ALL-TIME RUNS ON THIS MACHINE: " + game.Board.lastNumber, 60f, Ui.Height - 40f, 18f, Dim, TextAnchor.UpperLeft, Label, 0f);
        }

        void StatNumber(float x, float y, string value, string label)
        {
            ui.Text(value, x, y, 84f, Paper);
            ui.Text(label, x + 4f, y + 96f, 20f, Hot, TextAnchor.UpperLeft, Label, 0f);
        }

        // 進行役の値の変化から、演出のきっかけを拾う
        void Track()
        {
            // お手本プレイの途中で本番が始まると、状態は「プレイ中」のまま回だけが替わる。経過時間が戻ったことで見分ける
            bool newRun = game.State == GameState.Playing && game.Elapsed < elapsedShown - 0.001f;
            elapsedShown = game.Elapsed;
            if (game.State != shownState || newRun)
            {
                shownState = game.State;
                stateAt = now;
                if (game.State == GameState.Playing)
                {
                    levelUpAt = -100f;
                    spillAt = -100f;
                    drinkBefore = game.Drink;
                    drinkGhost = game.Drink;
                    levelShown = game.Level;
                }
            }
            if (game.ResultShown && !resultWasShown) resultAt = now;
            resultWasShown = game.ResultShown;

            // メッセージが出し直されたら（残り時間が増えたら）新しい出来事
            if (game.MessageTime > lastMessageTime + 0.001f && !string.IsNullOrEmpty(game.Message))
            {
                if (game.Message.StartsWith("PING")) levelUpAt = now;
                else
                {
                    spillAt = now;
                    spillText = game.Message;
                    spillAmount = Mathf.Max(0f, drinkBefore - game.Drink);
                }
            }
            lastMessageTime = game.MessageTime;
            if (game.Level != levelShown)
            {
                levelShown = game.Level;
                if (now - levelUpAt > 0.5f) levelUpAt = now;
            }

            // 減った分を少しの間だけ白く残してから縮める
            drinkGhost = game.Drink > drinkGhost ? game.Drink : Mathf.MoveTowards(drinkGhost, game.Drink, Time.unscaledDeltaTime * 45f);
            drinkBefore = game.Drink;
        }

        // ---- 題名 ----

        void DrawTitle()
        {
            float w = ui.Width;
            float t = now - stateAt;

            // 左に斜めの黒い面、その縁に黄色の線と網点
            ui.Box(new Rect(0f, 0f, w, Ui.Height), new Color(Ink.r, Ink.g, Ink.b, 0.28f));
            float edgeTop = w * 0.50f, edgeBottom = w * 0.36f;
            ui.Quad(new Vector2(0f, 0f), new Vector2(edgeTop, 0f), new Vector2(edgeBottom, Ui.Height), new Vector2(0f, Ui.Height),
                new Color(Ink.r, Ink.g, Ink.b, 0.95f));
            ui.Quad(new Vector2(edgeTop, 0f), new Vector2(edgeTop + 260f, 0f), new Vector2(edgeBottom + 260f, Ui.Height), new Vector2(edgeBottom, Ui.Height),
                new Color(Ink.r, Ink.g, Ink.b, 0.95f), Ui.Pattern.Halftone, 13f);
            ui.Quad(new Vector2(edgeTop, 0f), new Vector2(edgeTop + 10f, 0f), new Vector2(edgeBottom + 10f, Ui.Height), new Vector2(edgeBottom, Ui.Height), Hot);

            // 題名。2行目は「遅れて届く」ように、少しあとから入ってきて、ときどき引っかかる
            DrawTitleLogo(t);

            // ひとことの説明
            float tagIn = EaseOut((t - 0.7f) / 0.3f);
            if (tagIn > 0f)
            {
                const string Tag = "DELIVER THE DRINKS. SURVIVE THE PING.";
                float tagWidth = ui.Measure(Tag, 30f) + 56f;
                float tagX = -40f - (1f - tagIn) * 500f;
                ui.Slab(new Rect(tagX, 460f, tagWidth + 60f, 46f), Paper);
                ui.Text(Tag, tagX + 96f, 465f, 30f, Ink);
            }

            // 遊び方（3つだけ）
            DrawTitleHowTo(t, w);

            // 始め方。黄色の帯を点滅させる
            float blink = 0.72f + 0.28f * Mathf.Sin(now * 5f);
            float startWidth = edgeBottom + 120f;
            ui.Slab(new Rect(-40f, 634f, startWidth + 40f, 54f), new Color(Hot.r, Hot.g, Hot.b, blink));
            ui.Slab(new Rect(startWidth - 104f, 634f, 104f, 54f), new Color(Ink.r, Ink.g, Ink.b, 0.85f), Ui.Pattern.Stripes, 22f);
            ui.Text(game.Touch.Used ? "TAP TO START" : "PRESS SPACE / CLICK TO START", 54f, 641f, 34f, Ink);

            // 右上にその日の上位、その下に挑戦の内容
            DrawTitleBoardsAndChallenge(w);

            if (now < game.AudienceNoteUntil)
            {
                ui.Slab(new Rect(w - 410f, 558f, 430f, 34f), Ink);
                ui.Text("NO SECOND MONITOR FOUND", w - 24f, 563f, 20f, Hot, TextAnchor.UpperRight, Label, 0f);
            }

            string place = game.Booth != null && game.Booth.eventName.Length > 0 ? game.Booth.eventName : "THE ARENA";
            DrawTicker(w, "LIVE FROM " + place + "   ///   THE PING IS RISING   ///   SOMEBODY BRING THE PLAYERS A DRINK   ///   ");
        }

        void DrawTitleLogo(float t)
        {
            string title = string.IsNullOrEmpty(game.tuning.title) ? "PING" : game.tuning.title.ToUpperInvariant();
            int space = title.IndexOf(' ');
            string first = space > 0 ? title.Substring(0, space) : title;
            string second = space > 0 ? title.Substring(space + 1) : "";
            float slideA = EaseOut(t / 0.35f);
            float slideB = EaseOut((t - 0.45f) / 0.3f);
            float stutter = Stutter(t);
            ui.Text("ARENA DRINK DELIVERY", 58f - (1f - slideA) * 300f, 96f, 22f, Hot, TextAnchor.UpperLeft, Label, 0f);
            ui.TextShadow(first, 50f - (1f - slideA) * 500f, 110f, 150f, Paper, Hot, TextAnchor.UpperLeft, Display, Ui.Slant, 7f);
            if (second.Length > 0)
            {
                float x = 50f - (1f - slideB) * 600f + stutter;
                // 色ずれ（赤と水色）を重ねて、通信が乱れている感じを出す
                float split = 3f + Mathf.Abs(stutter) * 0.5f;
                ui.Text(second, x - split, 236f, 196f, new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f));
                ui.Text(second, x + split, 236f, 196f, new Color(Red.r, Red.g, Red.b, 0.8f));
                ui.Text(second, x, 236f, 196f, Hot);
            }
        }

        void DrawTitleHowTo(float t, float w)
        {
            float howIn = EaseOut((t - 0.9f) / 0.3f);
            if (howIn > 0f)
            {
                float alpha = howIn;
                bool touch = game.Touch.Used;
                HowTo(58f, 526f, touch ? "DRAG LEFT SIDE" : "WASD / STICK", "MOVE", alpha);
                HowTo(58f, 558f, touch ? "DRAG RIGHT SIDE" : "MOUSE / R-STICK", "LOOK AROUND", alpha);
                HowTo(58f, 590f, "EVERY DELIVERY", "YOUR PING GETS WORSE", alpha);
                // タッチの人には、キーの代わりにメニューのボタンを出している
                if (!touch) ui.Text("ESC: SETTINGS     M: SOUND ON / OFF", w - 24f, Ui.Height - 58f, 15f, new Color(Dim.r, Dim.g, Dim.b, alpha), TextAnchor.UpperRight, Label, 0f);
            }
        }

        void DrawTitleBoardsAndChallenge(float w)
        {
            float boardBottom = DrawBoard(w - 330f, 28f, "TODAY'S BEST");
            // その下に、ブラウザ版の全体の上位
            if (game.Online.Top.Count > 0)
            {
                float worldY = boardBottom > 28f ? boardBottom + 14f : 28f;
                boardBottom = DrawRows(w - 330f, worldY, "WORLD BEST", game.Online.Top, 0);
            }
            if (game.Challenge != null)
            {
                float y = Mathf.Max(boardBottom + 18f, 40f);
                ui.Slab(new Rect(w - 356f, y + 6f, 400f, 78f), Hot);
                ui.Slab(new Rect(w - 362f, y, 400f, 78f), Ink);
                ui.Text("A FRIEND CHALLENGES YOU", w - 326f, y + 8f, 18f, Hot, TextAnchor.UpperLeft, Label, 0f);
                ui.Text("BEAT PING " + game.Challenge.ping, w - 332f, y + 26f, 42f, Paper);
                ui.Text("IN " + game.Challenge.seconds.ToString("0.0", CultureInfo.InvariantCulture) + " S", w - 26f, y + 44f, 20f, Dim, TextAnchor.UpperRight, Label, 0f);
            }
        }

        void HowTo(float x, float y, string key, string what, float alpha)
        {
            float keyWidth = ui.Measure(key, 20f, Label) + 22f;
            ui.Slab(new Rect(x, y, keyWidth, 26f), new Color(Paper.r, Paper.g, Paper.b, alpha));
            ui.Text(key, x + 14f, y + 2f, 20f, new Color(Ink.r, Ink.g, Ink.b, alpha), TextAnchor.UpperLeft, Label, 0f);
            ui.Text(what, x + keyWidth + 18f, y + 1f, 22f, new Color(Paper.r, Paper.g, Paper.b, alpha), TextAnchor.UpperLeft, Label, 0f);
        }

        // 下の端を流れる帯
        void DrawTicker(float w, string content)
        {
            ui.Box(new Rect(0f, Ui.Height - 26f, w, 26f), Ink);
            float span = ui.Measure(content, 16f, Label);
            if (span < 10f) return;
            float offset = (now * 70f) % span;
            for (float x = -offset; x < w; x += span)
            {
                ui.Text(content, x, Ui.Height - 24f, 16f, Dim, TextAnchor.UpperLeft, Label, 0f);
            }
        }

        // ---- プレイ中 ----

        void DrawPlaying()
        {
            float w = ui.Width;
            int ping = game.Ping;
            float danger = Mathf.InverseLerp(150f, 800f, ping);
            Color accent = Color.Lerp(Hot, Red, danger);

            DrawDangerEdges(w);
            DrawPingBlock(ping, accent);
            DrawDelayStrip(26f, 132f, ping);
            DrawProgress(w);
            DrawTimer(w);
            DrawDrink(w);

            if (game.State == GameState.Playing)
            {
                // 倒れている間は動けないので、行き先は出さない
                if (game.Player.State == PlayerRunner.Mode.Running) DrawTargetMarker(w);
                DrawGhostLabel();
                // 説明は、ほかの大きな文字が出ていないときだけ
                bool busy = game.Player.State != PlayerRunner.Mode.Running || LevelUpShown || SpillShown || game.LossActive || game.LossWarning > 0f;
                if (game.HintTime > 0f && !busy) DrawHint(w, game.Hint, Mathf.Clamp01(game.HintTime / 0.4f));
                float startT = now - stateAt;
                if (startT < 0.9f) Stamp(w * 0.5f, 250f, "GO!", 150f, Hot, Ink, startT, 0.9f, -6f);

                if (game.IsDemo) DrawDemo(w);
                else
                {
                    string keys = game.Touch.Used
                        ? "LEFT THUMB: MOVE     RIGHT THUMB: LOOK AROUND"
                        : "ESC: MENU     SPACE: JUMP (JUST FOR FUN)     G: INPUT GHOST ON / OFF" + (game.DebugKeys ? "     PGUP / PGDN: CHANGE PING (DEBUG)" : "");
                    ui.Text(keys, 22f, Ui.Height - 24f, 14f, new Color(Dim.r, Dim.g, Dim.b, 0.8f), TextAnchor.UpperLeft, Label, 0f);
                }
            }

            DrawLoss(w);
            DrawLevelUp(w);
            DrawSpill(w);
        }

        // 自動のお手本プレイの最中：「これはデモ」「押せば始まる」を見つけやすい位置に出す
        void DrawDemo(float w)
        {
            ui.Slab(new Rect(28f, 126f, 196f, 42f), Hot);
            ui.Slab(new Rect(22f, 120f, 196f, 42f), Ink);
            ui.Text("DEMO PLAY", 120f, 126f, 30f, Hot, TextAnchor.UpperCenter);

            float blink = 0.72f + 0.28f * Mathf.Sin(now * 5f);
            string call = game.Touch.Used ? "TAP TO PLAY" : "PRESS SPACE / CLICK TO PLAY";
            const float Size = 34f;
            float width = ui.Measure(call, Size) + 76f;
            float x = (w - width) * 0.5f;
            ui.Slab(new Rect(x + 6f, 572f, width, 46f), Ink);
            ui.Slab(new Rect(x, 566f, width, 46f), new Color(Hot.r, Hot.g, Hot.b, blink));
            ui.Text(call, w * 0.5f, 571f, Size, Ink, TextAnchor.UpperCenter);
        }

        // パケットロス：予告のあいだは残り時間の棒を出し、起きているあいだは画面に横線を走らせる
        void DrawLoss(float w)
        {
            if (game.State != GameState.Playing) return;
            const float Y = 112f, SlabWidth = 430f, SlabHeight = 46f;
            float x = (w - SlabWidth) * 0.5f;
            if (game.LossActive)
            {
                ui.Box(new Rect(0f, 0f, w, Ui.Height), new Color(Ink.r, Ink.g, Ink.b, 0.3f), Ui.Pattern.Scanlines, 6f);
                // 転んだ瞬間は「SPILLED!」に場所をゆずる（倒れている間は、入力が届かなくても変わらない）
                if (SpillShown) return;
                bool flash = Mathf.Sin(now * 40f) > 0f;
                ui.Slab(new Rect(x + 6f, Y + 7f, SlabWidth, SlabHeight), Ink);
                ui.Slab(new Rect(x, Y, SlabWidth, SlabHeight), flash ? Red : Paper);
                ui.Text("PACKET LOSS!  KEYS NOT SENT", w * 0.5f + 4f, Y + 6f, 30f, Ink, TextAnchor.UpperCenter);
            }
            else if (game.LossWarning > 0f)
            {
                float left = Mathf.Clamp01(game.LossWarning / game.tuning.lossTelegraph);
                ui.Slab(new Rect(x + 6f, Y + 7f, SlabWidth, SlabHeight), Red);
                ui.Slab(new Rect(x, Y, SlabWidth, SlabHeight), Ink);
                ui.Slab(new Rect(x, Y + SlabHeight - 8f, SlabWidth * left, 8f), Red);
                ui.Text("PACKET LOSS INCOMING", x + 30f, Y + 3f, 28f, Red);
                ui.Text("LET GO!", x + SlabWidth - 12f, Y + 3f, 28f, Paper, TextAnchor.UpperRight);
            }
        }

        // 左上：いまのping。数字が主役
        void DrawPingBlock(int ping, Color accent)
        {
            const float Top = 20f, BlockHeight = 96f;
            float number = ui.Measure(ping.ToString(), 84f);
            const float EcgWidth = 164f;
            float ecgX = 32f + number + 44f;
            float width = Mathf.Max(300f, ecgX + EcgWidth + 68f);
            ui.Slab(new Rect(-34f, Top + 8f, width, BlockHeight), accent);
            ui.Slab(new Rect(-40f, Top, width, BlockHeight), Ink);

            ui.Text("PING", 26f, Top + 8f, 22f, accent, TextAnchor.UpperLeft, Label, 0f);
            // 段階が上がった瞬間は、数字を大きく出してから戻す
            float punch = 1f + 0.5f * (1f - EaseOut((now - levelUpAt) / 0.35f));
            ui.Push(new Vector2(24f, Top + 86f), 0f, punch);
            ui.Text(ping.ToString(), 24f, Top + 12f, 84f, Color.Lerp(Paper, Red, Mathf.InverseLerp(400f, 999f, ping)));
            ui.Text("MS", 32f + number, Top + 58f, 24f, Dim, TextAnchor.UpperLeft, Label, 0f);
            ui.Pop();

            // 回線の波形。pingが上がるほど脈が速く乱れ、パケットロスの間は平らになる
            AdvanceEcg(ping);
            DrawEcg(new Rect(ecgX, Top + 24f, EcgWidth, 60f), game.LossActive ? Red : accent);
        }

        float EcgRandom()
        {
            ecgSeed ^= ecgSeed << 13;
            ecgSeed ^= ecgSeed >> 17;
            ecgSeed ^= ecgSeed << 5;
            return (ecgSeed & 0xFFFFFF) / 16777216f;
        }

        // 1拍ぶんの形（p は 0〜1）。小さな山、鋭い谷と山、ゆるい山の順
        static float EcgWave(float p)
        {
            return 0.13f * Bump(p, 0.16f, 0.045f) - 0.16f * Bump(p, 0.335f, 0.018f) + Bump(p, 0.38f, 0.022f)
                - 0.3f * Bump(p, 0.43f, 0.02f) + 0.3f * Bump(p, 0.66f, 0.07f);
        }

        static float Bump(float p, float center, float width)
        {
            float d = (p - center) / width;
            return Mathf.Exp(-d * d);
        }

        void AdvanceEcg(int ping)
        {
            ecgClock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            const float Step = EcgSweep / EcgSamples;
            const int Sub = 4;
            float danger = Mathf.InverseLerp(20f, 999f, ping);
            float wobble = Mathf.InverseLerp(300f, 999f, ping);
            float beatsPerSecond = Mathf.Lerp(66f, 176f, Mathf.Pow(danger, 0.6f)) / 60f;
            bool shaken = game.Player != null && game.Player.State != PlayerRunner.Mode.Running;

            while (ecgClock >= Step)
            {
                ecgClock -= Step;
                // 鋭い山を取りこぼさないよう、細かく刻んで、いちばん振れた値を残す
                float value = 0f;
                for (int i = 0; i < Sub; i++)
                {
                    ecgPhase += Step / Sub * beatsPerSecond * ecgBeatSpeed;
                    if (ecgPhase >= 1f)
                    {
                        ecgPhase -= 1f;
                        // pingが高いほど、拍の間隔が乱れ、ときどき1拍抜ける
                        ecgBeatSpeed = 1f + (EcgRandom() * 2f - 1f) * 0.45f * wobble;
                        ecgSkip = EcgRandom() < wobble * 0.18f;
                    }
                    float v = ecgSkip ? 0f : EcgWave(ecgPhase);
                    if (Mathf.Abs(v) > Mathf.Abs(value)) value = v;
                }
                value *= Mathf.Lerp(0.6f, 1f, danger);
                value += (EcgRandom() * 2f - 1f) * (0.015f + 0.09f * danger);
                if (game.LossActive) value = (EcgRandom() * 2f - 1f) * 0.02f;
                else if (shaken) value = EcgRandom() * 1.5f - 0.5f;
                ecg[ecgHead] = Mathf.Clamp(value, -0.5f, 1.05f);
                ecgHead = (ecgHead + 1) % EcgSamples;
            }
        }

        void DrawEcg(Rect box, Color color)
        {
            Color faint = new Color(Paper.r, Paper.g, Paper.b, 0.07f);
            ui.Box(box, new Color(Paper.r, Paper.g, Paper.b, 0.04f));
            for (int i = 1; i < 6; i++) ui.Box(new Rect(box.x + box.width * i / 6f, box.y, 1f, box.height), faint);
            float baseY = box.y + box.height * 0.7f;
            ui.Box(new Rect(box.x, baseY, box.width, 1f), new Color(Paper.r, Paper.g, Paper.b, 0.12f));

            const int Gap = 12;
            float stepX = box.width / (EcgSamples - 1);
            float scale = box.height * 0.62f;
            for (int i = 0; i < EcgSamples - 1; i++)
            {
                // age は、その点を書いてからの古さ（0 がいちばん新しい）。書く点のすぐ先は空けておく
                int age = (ecgHead - 1 - i + EcgSamples) % EcgSamples;
                if (age == 0 || age >= EcgSamples - Gap) continue;
                float alpha = Mathf.Lerp(1f, 0.1f, Mathf.Sqrt(age / (float)(EcgSamples - Gap)));
                Vector2 from = new Vector2(box.x + i * stepX, baseY - ecg[i] * scale);
                Vector2 to = new Vector2(box.x + (i + 1) * stepX, baseY - ecg[i + 1] * scale);
                ui.Line(from, to, 7f, new Color(color.r, color.g, color.b, alpha * 0.2f));
                ui.Line(from, to, 2.5f, new Color(color.r, color.g, color.b, alpha));
            }

            int head = (ecgHead - 1 + EcgSamples) % EcgSamples;
            Vector2 dot = new Vector2(box.x + head * stepX, baseY - ecg[head] * scale);
            ui.Disc(dot, 9f, new Color(color.r, color.g, color.b, 0.3f));
            ui.Disc(dot, 3.5f, Paper);

            if (game.LossActive)
            {
                if (Mathf.Sin(now * 14f) > -0.3f) ui.Text("NO SIGNAL", box.x + box.width * 0.5f, box.y + 6f, 18f, Red, TextAnchor.UpperCenter, Label, 0f);
            }
            else
            {
                ui.Text("SIGNAL", box.x + 2f, box.y - 16f, 12f, Dim, TextAnchor.UpperLeft, Label, 0f);
            }
        }

        // 送った入力が右から左へ流れ、左端に届くと体に反映される。帯の長さがpingの大きさ。
        void DrawDelayStrip(float x, float y, int ping)
        {
            const float PixelsPerMs = 0.3f;
            float length = ping * PixelsPerMs;
            ui.Text("INPUT DELAY", x, y, 14f, Dim, TextAnchor.UpperLeft, Label, 0f);
            float trackY = y + 22f;
            ui.Box(new Rect(x - 2f, trackY + 5f, length + 6f, 6f), new Color(Ink.r, Ink.g, Ink.b, 0.7f));
            ui.Box(new Rect(x, trackY + 7f, length, 2f), new Color(Paper.r, Paper.g, Paper.b, 0.5f));

            InputDelayLine delay = game.Delay;
            float at = Time.time - game.PingSeconds;
            for (int i = 0; i < delay.Count; i++)
            {
                InputDelayLine.Entry entry = delay[i];
                float px = (entry.Time - at) * 1000f * PixelsPerMs;
                if (px < 0f || px > length) continue;
                bool moving = entry.Dir.sqrMagnitude > 0.01f;
                ui.Slab(new Rect(x + px - 2f, trackY, 4f, 16f), moving ? Cyan : new Color(Dim.r, Dim.g, Dim.b, 0.7f));
            }
            // パケットロスの間は、送り口（右端）が赤くふさがる
            if (game.LossActive) ui.Slab(new Rect(x + length - 4f, trackY - 2f, 10f, 20f), Red);
            // 左端の受け口
            ui.Slab(new Rect(x - 5f, trackY - 3f, 6f, 22f), Paper);
            ui.Text("YOU", x - 2f, trackY + 22f, 12f, Paper, TextAnchor.UpperLeft, Label, 0f);
            if (length > 60f) ui.Text("KEYS", x + length, trackY + 22f, 12f, Cyan, TextAnchor.UpperRight, Label, 0f);
        }

        // 上の中央：何杯目か
        void DrawProgress(float w)
        {
            int total = game.tuning.pings.Length;
            const float Pip = 26f, Gap = 7f;
            float span = total * Pip + (total - 1) * Gap;
            float x = (w - span) * 0.5f;
            const float Y = 30f;
            ui.Slab(new Rect(x - 34f, 16f, span + 60f, 62f), new Color(Ink.r, Ink.g, Ink.b, 0.88f));
            for (int i = 0; i < total; i++)
            {
                Rect pip = new Rect(x + i * (Pip + Gap), Y, Pip, 12f);
                ui.Slab(pip, new Color(Paper.r, Paper.g, Paper.b, 0.16f));
                if (i < game.Level) ui.Slab(pip, Hot);
                else if (i == game.Level && game.State == GameState.Playing)
                {
                    float blink = 0.55f + 0.45f * Mathf.Sin(now * 7f);
                    ui.Slab(pip, new Color(Paper.r, Paper.g, Paper.b, blink));
                }
            }
            string label = "ORDER " + Mathf.Min(game.Level + 1, total) + " / " + total;
            ui.Text(label, w * 0.5f, Y + 18f, 20f, Paper, TextAnchor.UpperCenter, Label, 0f);
        }

        // 右上：残り時間
        void DrawTimer(float w)
        {
            int seconds = Mathf.CeilToInt(game.TimeLeft);
            bool hurry = seconds <= 10 && game.State == GameState.Playing;
            const float Top = 20f, BlockWidth = 236f, BlockHeight = 78f;
            float x = w - BlockWidth + 26f;
            ui.Slab(new Rect(x - 8f, Top + 8f, BlockWidth, BlockHeight), hurry ? Red : Hot);
            ui.Slab(new Rect(x, Top, BlockWidth, BlockHeight), Ink);
            ui.Text("TIME", x + 34f, Top + 8f, 20f, hurry ? Red : Hot, TextAnchor.UpperLeft, Label, 0f);

            string text = seconds / 60 + ":" + (seconds % 60).ToString("00");
            float pulse = hurry ? 1f + 0.18f * (1f - Mathf.Repeat(game.TimeLeft, 1f)) * Mathf.Repeat(game.TimeLeft, 1f) * 4f : 1f;
            ui.Push(new Vector2(w - 24f, Top + 70f), 0f, pulse);
            ui.Text(text, w - 24f, Top + 6f, 66f, hurry ? Red : Paper, TextAnchor.UpperRight);
            ui.Pop();
        }

        // 下の中央：残りの飲み物
        void DrawDrink(float w)
        {
            const float BarWidth = 400f, BarHeight = 26f;
            float shake = 0f;
            float sinceSpill = now - spillAt;
            if (sinceSpill < 0.35f) shake = Mathf.Sin(sinceSpill * 90f) * 8f * (1f - sinceSpill / 0.35f);
            float x = (w - BarWidth) * 0.5f + shake, y = 656f;
            float amount = Mathf.Clamp01(game.Drink / 100f);
            bool low = game.Drink <= 25f;

            ui.Slab(new Rect(x - 4f, y + 1f, BarWidth + 14f, BarHeight + 10f), low ? Red : Cyan);
            ui.Slab(new Rect(x - 10f, y - 6f, BarWidth + 16f, BarHeight + 12f), Ink);
            // こぼした分は、白く残してから縮める
            if (drinkGhost > game.Drink + 0.1f) ui.Slab(new Rect(x, y, BarWidth * Mathf.Clamp01(drinkGhost / 100f), BarHeight), Paper);
            if (amount > 0f)
            {
                Color fill = low ? Red : Cyan;
                ui.Slab(new Rect(x, y, BarWidth * amount, BarHeight), fill);
                if (low) ui.Slab(new Rect(x, y, BarWidth * amount, BarHeight), new Color(Ink.r, Ink.g, Ink.b, 0.35f), Ui.Pattern.Stripes, 16f);
            }
            for (int i = 1; i < 4; i++) ui.Slab(new Rect(x + BarWidth * i / 4f - 1.5f, y, 3f, BarHeight), new Color(Ink.r, Ink.g, Ink.b, 0.55f));

            ui.TextShadow("DRINK", x + 10f, y - 34f, 22f, Paper, Ink, TextAnchor.UpperLeft, Label, 0f, 1.5f);
            ui.TextShadow(Mathf.CeilToInt(game.Drink) + "%", x + BarWidth + 6f, y - 40f, 30f, low ? Red : Paper, Ink, TextAnchor.UpperRight);
        }

        // 飲み物が少ない、時間が少ない、こぼした直後は、画面の左右を赤い網点で縁取る
        void DrawDangerEdges(float w)
        {
            float level = 0f;
            if (game.State == GameState.Playing)
            {
                if (game.Drink <= 25f) level = Mathf.Max(level, 0.3f + 0.15f * Mathf.Sin(now * 6f));
                if (game.TimeLeft <= 10f) level = Mathf.Max(level, 0.25f + 0.15f * Mathf.Sin(now * 9f));
            }
            float sinceSpill = now - spillAt;
            if (sinceSpill < 0.6f) level = Mathf.Max(level, 0.7f * (1f - sinceSpill / 0.6f));
            if (level <= 0.01f) return;

            Color color = new Color(Red.r, Red.g, Red.b, level);
            const float Depth = 200f;
            ui.Quad(new Vector2(0f, 0f), new Vector2(Depth, 0f), new Vector2(Depth, Ui.Height), new Vector2(0f, Ui.Height), color, Ui.Pattern.Halftone, 14f);
            ui.Quad(new Vector2(w, 0f), new Vector2(w - Depth, 0f), new Vector2(w - Depth, Ui.Height), new Vector2(w, Ui.Height), color, Ui.Pattern.Halftone, 14f);
        }

        // 届けた直後：斜めの帯が横切って、新しいpingを告げる
        void DrawLevelUp(float w)
        {
            const float Duration = LevelUpSeconds;
            float t = now - levelUpAt;
            if (!LevelUpShown || game.State != GameState.Playing) return;

            float enter = EaseOut(t / 0.2f);
            float leave = Mathf.Clamp01((t - (Duration - 0.22f)) / 0.22f);
            float shift = -(1f - enter) * (w + 200f) + leave * leave * (w + 200f);
            const float Y = 158f, BandHeight = 92f;
            Color accent = Color.Lerp(Hot, Red, Mathf.InverseLerp(150f, 800f, game.Ping));

            ui.PushOffset(new Vector2(shift, 0f));
            ui.Slab(new Rect(-60f, Y + 10f, w + 120f, BandHeight), accent);
            ui.Slab(new Rect(-60f, Y, w + 120f, BandHeight), Ink);
            ui.Slab(new Rect(w * 0.5f + 190f, Y, 380f, BandHeight), new Color(accent.r, accent.g, accent.b, 0.9f), Ui.Pattern.Stripes, 26f);

            ui.Text("DELIVERED!  YOUR CONNECTION GOT WORSE", w * 0.5f - 330f, Y + 8f, 18f, accent, TextAnchor.UpperLeft, Label, 0f);
            ui.Text("PING " + game.Ping, w * 0.5f - 336f, Y + 18f, 76f, Paper);
            string rankName = RankName(game.Ping).ToUpperInvariant();
            ui.TextShadow(rankName, w * 0.5f + 20f, Y + 40f, 40f, accent, Ink, TextAnchor.UpperLeft, Display, Ui.Slant, 2f);
            ui.Pop();
        }

        // ぶつかってこぼした直後：判子のように文字を押す。転んだ体を隠さないよう、頭より上に置く
        void DrawSpill(float w)
        {
            float t = now - spillAt;
            if (!SpillShown) return;
            // 空になって終わったときは、代わりに「ALL SPILLED!」の帯が出る
            if (game.State == GameState.Playing) Stamp(w * 0.5f, 166f, spillText.ToUpperInvariant(), 100f, Red, Paper, t, SpillSeconds, -5f);
            if (spillAmount > 0.5f)
            {
                float rise = EaseOut(t / 0.5f) * 34f;
                float alpha = 1f - Mathf.Clamp01((t - 0.7f) / 0.4f);
                Color color = new Color(Red.r, Red.g, Red.b, alpha);
                ui.TextShadow("-" + Mathf.RoundToInt(spillAmount) + "%", w * 0.5f + 300f, 640f - rise, 44f, color, new Color(Ink.r, Ink.g, Ink.b, alpha));
            }
        }

        // 終わった瞬間：理由を大きく出す（結果の画面に切り替わるまで）
        void DrawEndStamp()
        {
            float t = now - stateAt;
            string text;
            Color color;
            switch (game.Reason)
            {
                case EndReason.DrinkEmpty:
                    text = "ALL SPILLED!";
                    color = Red;
                    break;
                case EndReason.TimeUp:
                    text = "TIME UP!";
                    color = Hot;
                    break;
                case EndReason.AllDelivered:
                    text = "ALL DELIVERED!";
                    color = Hot;
                    break;
                default: return;
            }
            float w = ui.Width;
            // 最後の転び方が見えるよう、体より上に置く
            const float BandY = 140f;
            float band = EaseOut(t / 0.18f);
            ui.Slab(new Rect(-60f, BandY + 10f, (w + 120f) * band, 130f), color);
            ui.Slab(new Rect(-60f, BandY, (w + 120f) * band, 130f), Ink);
            Stamp(w * 0.5f, BandY, text, 128f, color, Ink, t, 10f, -3f);
        }

        // 大きな文字を、拡大した状態から叩きつけるように出す
        void Stamp(float centerX, float top, string text, float size, Color color, Color shadow, float t, float duration, float degrees)
        {
            if (t < 0f || t > duration) return;
            float hit = Mathf.Clamp01(t / 0.12f);
            float scale = Mathf.Lerp(2.4f, 1f, hit * hit);
            if (t is > 0.12f and < 0.22f) scale = 1f + 0.08f * Mathf.Sin((t - 0.12f) / 0.1f * Mathf.PI);
            float alpha = Mathf.Clamp01(t / 0.06f) * (1f - Mathf.Clamp01((t - (duration - 0.25f)) / 0.25f));
            Color c = new Color(color.r, color.g, color.b, alpha);
            Color s = new Color(shadow.r, shadow.g, shadow.b, alpha);
            ui.Push(new Vector2(centerX, top + size * 0.6f), degrees, scale);
            ui.TextShadow(text, centerX, top, size, c, s, TextAnchor.UpperCenter, Display, Ui.Slant, size * 0.055f);
            ui.Pop();
        }

        void DrawHint(float w, string hint, float alpha)
        {
            string text = hint.ToUpperInvariant();
            float width = ui.Measure(text, 22f, Label) + 70f;
            float x = (w - width) * 0.5f;
            ui.Slab(new Rect(x + 5f, 566f + 6f, width, 40f), new Color(Ink.r, Ink.g, Ink.b, alpha));
            ui.Slab(new Rect(x, 566f, width, 40f), new Color(Purple.r, Purple.g, Purple.b, alpha));
            ui.Text(text, w * 0.5f + 4f, 573f, 22f, new Color(Ink.r, Ink.g, Ink.b, alpha), TextAnchor.UpperCenter, Label, 0f);
        }

        // 届け先の方向。画面の外や後ろにあるときは、画面の端に寄せて矢印にする。
        void DrawTargetMarker(float w)
        {
            Camera view = game.Orbit != null ? game.Orbit.GetComponent<Camera>() : Camera.main;
            if (view == null) return;

            Vector3 world = game.TargetPoint + Vector3.up * 2.4f;
            Vector3 screen = view.WorldToScreenPoint(world);
            Vector2 p = new Vector2(screen.x / ui.Scale, (view.pixelHeight - screen.y) / ui.Scale);
            bool behind = screen.z < 0f;
            if (behind)
            {
                // 後ろにあるときは左右が逆に写るので反転し、下の端へ
                p.x = w - p.x;
                p.y = Ui.Height;
            }
            const float Margin = 64f;
            Vector2 clamped = new Vector2(Mathf.Clamp(p.x, Margin, w - Margin), Mathf.Clamp(p.y, Margin + 150f, Ui.Height - Margin - 80f));
            bool offscreen = behind || (clamped - p).sqrMagnitude > 4f;

            float distance = Arena.FlatDistance(game.Player.transform.position, game.TargetPoint);
            float bob = Mathf.Sin(now * 6f) * 4f;
            Vector2 c = clamped + new Vector2(0f, offscreen ? 0f : bob);
            // 上の中央に一言が出ている間は、その下へよける
            if (ToastShown && !LevelUpShown && Mathf.Abs(c.x - w * 0.5f) < 380f) c.y = Mathf.Max(c.y, 272f);

            if (offscreen)
            {
                // 行き先のほうを指す矢印
                Vector2 direction = (p - clamped).sqrMagnitude > 0.01f ? (p - clamped).normalized : Vector2.down;
                float degrees = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                ui.Push(c, degrees);
                ui.Triangle(c + new Vector2(32f, 0f), c + new Vector2(-4f, -24f), c + new Vector2(-4f, 24f), Ink);
                ui.Triangle(c + new Vector2(24f, 0f), c + new Vector2(0f, -16f), c + new Vector2(0f, 16f), Hot);
                ui.Pop();
            }
            else
            {
                // ひし形
                Diamond(c, 17f, Ink);
                Diamond(c, 11f, Hot);
            }
            ui.TextShadow("SEAT  " + Mathf.RoundToInt(distance) + " M", c.x, c.y + 20f, 20f, Hot, Ink, TextAnchor.UpperCenter, Label, 0f, 1.5f);
        }

        // 半透明の自分の頭の上に出す、小さな札
        void DrawGhostLabel()
        {
            InputGhost ghost = game.Ghost;
            if (ghost.Strength < 0.6f || game.Player.State != PlayerRunner.Mode.Running) return;
            Camera view = game.Orbit.GetComponent<Camera>();
            Vector3 screen = view.WorldToScreenPoint(ghost.LabelPoint);
            if (screen.z <= 0f) return;
            Color color = game.LossActive ? Red : Cyan;
            ui.TextShadow("YOUR INPUT", screen.x / ui.Scale, (view.pixelHeight - screen.y) / ui.Scale - 20f, 18f, color, Ink, TextAnchor.UpperCenter, Label, 0f, 1.5f);
        }

        void Diamond(Vector2 c, float r, Color color)
        {
            ui.Quad(c + new Vector2(0f, -r), c + new Vector2(r, 0f), c + new Vector2(0f, r), c + new Vector2(-r, 0f), color);
        }

        // ---- 結果 ----

        // 中央は真上から見た会場と走った跡のために空け、文字は上下の帯と左右の列に置く。
        void DrawResult()
        {
            float w = ui.Width;
            float t = now - resultAt;
            float top = EaseOut(t / 0.3f);
            float bottom = EaseOut((t - 0.1f) / 0.3f);
            float side = EaseOut((t - 0.25f) / 0.35f);

            // 上の帯（下の辺が斜め）
            ui.PushOffset(new Vector2(0f, -(1f - top) * 200f));
            ui.Quad(new Vector2(0f, 0f), new Vector2(w, 0f), new Vector2(w, 128f), new Vector2(0f, 176f), Ink);
            ui.Quad(new Vector2(0f, 176f), new Vector2(w, 128f), new Vector2(w, 136f), new Vector2(0f, 184f), Hot);
            ui.Quad(new Vector2(0f, 184f), new Vector2(w, 136f), new Vector2(w, 176f), new Vector2(0f, 224f), new Color(Ink.r, Ink.g, Ink.b, 0.75f), Ui.Pattern.FadeDown);

            ui.Text(ReasonText(), 44f, 12f, 20f, game.Reason == EndReason.DrinkEmpty ? Red : Hot, TextAnchor.UpperLeft, Label, 0f);
            bool delivered = game.ClearedPing > 0;
            string headline = delivered ? "PING " + game.ClearedPing : "NO DELIVERY";
            ui.Text(delivered ? "YOU SURVIVED UP TO" : "NOT A SINGLE DRINK ARRIVED", 44f, 34f, 20f, Dim, TextAnchor.UpperLeft, Label, 0f);
            // 数字は、叩きつけるように出す
            float punch = 1f + 0.9f * (1f - EaseOut((t - 0.15f) / 0.3f));
            ui.Push(new Vector2(44f, 140f), 0f, punch);
            ui.TextShadow(headline, 38f, 44f, 112f, Paper, Hot, TextAnchor.UpperLeft, Display, Ui.Slant, 6f);
            ui.Pop();

            // 呼び名と順位
            DrawConnectionAndRank(headline);
            DrawChallengeBadge(w);
            ui.Pop();

            // 左：その日の上位
            ui.PushOffset(new Vector2(-(1f - side) * 400f, 0f));
            if (game.Online.Rank > 0) DrawRows(22f, 238f, "WORLD BEST", game.Online.Top, game.Online.Number);
            else DrawBoard(22f, 238f, "TODAY'S BEST");
            ui.Pop();

            // 右：成績カード（少し傾けて、写真のように）と、挑戦用のQRコード
            DrawResultCardAndCode(side, w);

            // 下の帯（上の辺が斜め）
            DrawResultBottomBand(bottom, w);
        }

        void DrawChallengeBadge(float w)
        {
            if (game.Challenge != null)
            {
                bool beaten = game.ChallengeBeaten;
                string text = beaten ? "CHALLENGE BEATEN!" : "CHALLENGE NOT BEATEN";
                float width = ui.Measure(text, 26f) + 50f;
                ui.Slab(new Rect(w - width - 30f, 82f, width + 60f, 40f), beaten ? Hot : new Color(Dim.r, Dim.g, Dim.b, 0.9f));
                ui.Text(text, w - 26f, 86f, 26f, Ink, TextAnchor.UpperRight);
                ui.Text("TARGET: PING " + game.Challenge.ping + " IN " + game.Challenge.seconds.ToString("0.0", CultureInfo.InvariantCulture) + " S", w - 26f, 60f, 16f, Dim, TextAnchor.UpperRight, Label, 0f);
            }
        }

        void DrawConnectionAndRank(string headline)
        {
            float nameX = 60f + ui.Measure(headline, 112f) + 50f;
            string connection = "CONNECTION: " + RankName(game.ClearedPing).ToUpperInvariant();
            float nameWidth = ui.Measure(connection, 30f) + 50f;
            ui.Slab(new Rect(nameX, 30f, nameWidth, 44f), Hot);
            ui.Text(connection, nameX + 30f, 34f, 30f, Ink);
            if (game.Rank > 0)
            {
                string rank = "#" + game.Rank;
                ui.Text(rank, nameX + 6f, 76f, 62f, Paper);
                float rankWidth = ui.Measure(rank, 62f);
                ui.Text("TODAY", nameX + 22f + rankWidth, 84f, 24f, Hot, TextAnchor.UpperLeft, Label, 0f);
                ui.Text("OF " + game.RankOutOf + (game.RankOutOf == 1 ? " RUN" : " RUNS"), nameX + 22f + rankWidth, 108f, 18f, Dim, TextAnchor.UpperLeft, Label, 0f);
                // 全体の順位は、サーバーの返事が届いたら出す
                float worldX = nameX + 22f + rankWidth + 110f;
                if (game.Online.Rank > 0)
                {
                    string world = "#" + game.Online.Rank;
                    ui.Text(world, worldX, 76f, 62f, Paper);
                    float worldWidth = ui.Measure(world, 62f);
                    ui.Text("WORLD", worldX + 16f + worldWidth, 84f, 24f, Hot, TextAnchor.UpperLeft, Label, 0f);
                    ui.Text("OF " + game.Online.Count, worldX + 16f + worldWidth, 108f, 18f, Dim, TextAnchor.UpperLeft, Label, 0f);
                }
                else if (game.Online.Failed) ui.Text("WORLD RANK NOT RECORDED", worldX, 108f, 18f, Dim, TextAnchor.UpperLeft, Label, 0f);
            }
        }

        void DrawResultCardAndCode(float side, float w)
        {
            ui.PushOffset(new Vector2((1f - side) * 460f, 0f));
            if (game.Card != null && game.Card.Texture != null)
            {
                Rect card = new Rect(w - 372f, 204f, 344f, 180.6f);
                ui.Push(card.center, 2.5f);
                ui.Box(new Rect(card.x + 8f, card.y + 10f, card.width, card.height + 34f), new Color(0f, 0f, 0f, 0.45f));
                ui.Box(new Rect(card.x - 8f, card.y - 8f, card.width + 16f, card.height + 42f), Paper);
                ui.Image(card, game.Card.Texture);
                string caption = ResultCard.CanDownload ? "PRESS C TO SAVE THIS CARD"
                    : !string.IsNullOrEmpty(game.CardPath) ? "SAVED: " + System.IO.Path.GetFileName(game.CardPath).ToUpperInvariant() : "YOUR CARD";
                ui.Text(caption, card.center.x, card.yMax + 6f, 17f, Ink, TextAnchor.UpperCenter, Label, 0f);
                ui.Pop();
            }
            if (game.ShareCode != null)
            {
                Rect code = new Rect(w - 178f, 432f, 142f, 142f);
                ui.Box(new Rect(code.x - 8f, code.y - 8f, code.width + 16f, code.height + 16f), Paper);
                ui.Image(code, game.ShareCode);
                ui.Slab(new Rect(w - 396f, 452f, 204f, 34f), Hot);
                ui.Text("DARE A FRIEND", w - 374f, 456f, 24f, Ink);
                ui.TextShadow("SCAN TO SEND", w - 200f, 494f, 18f, Paper, Ink, TextAnchor.UpperRight, Label, 0f, 1.5f);
                ui.TextShadow("THIS RUN AS A", w - 200f, 514f, 18f, Paper, Ink, TextAnchor.UpperRight, Label, 0f, 1.5f);
                ui.TextShadow("CHALLENGE", w - 200f, 534f, 18f, Paper, Ink, TextAnchor.UpperRight, Label, 0f, 1.5f);
            }
            ui.Pop();
        }

        void DrawResultBottomBand(float bottom, float w)
        {
            ui.PushOffset(new Vector2(0f, (1f - bottom) * 200f));
            ui.Quad(new Vector2(0f, 612f), new Vector2(w, 580f), new Vector2(w, Ui.Height), new Vector2(0f, Ui.Height), Ink);
            ui.Quad(new Vector2(0f, 606f), new Vector2(w, 574f), new Vector2(w, 580f), new Vector2(0f, 612f), Hot);

            float x = 44f;
            Stat(ref x, game.Deliveries.ToString(), "DELIVERED");
            Stat(ref x, game.Crashes.ToString(), game.Crashes == 1 ? "CRASH" : "CRASHES");
            Stat(ref x, game.PeopleKnocked.ToString(), "KNOCKED OVER");
            Stat(ref x, game.BestPing.ToString(), "BEST PING");

            // 跡の色の説明
            float legendX = x + 30f;
            ui.Text("REPLAY", legendX, 626f, 16f, Hot, TextAnchor.UpperLeft, Label, 0f);
            Legend(legendX, 648f, GrayBox.Drink, "WHERE YOUR INPUT WAS");
            Legend(legendX, 668f, GrayBox.Light, "WHERE YOU ACTUALLY WERE");
            Legend(legendX, 688f, GrayBox.Crash, "CRASH");

            if (game.CanRetry)
            {
                float blink = 0.7f + 0.3f * Mathf.Sin(now * 5f);
                ui.Slab(new Rect(w - 400f, 640f, 460f, 52f), new Color(Hot.r, Hot.g, Hot.b, blink));
                ui.Text(game.Touch.Used ? "TAP TO RETRY" : "PRESS SPACE TO RETRY", w - 28f, 646f, 34f, Ink, TextAnchor.UpperRight);
            }
            ui.Pop();
        }

        void Stat(ref float x, string value, string label)
        {
            ui.Text(value, x, 618f, 64f, Paper);
            float width = Mathf.Max(ui.Measure(value, 64f), ui.Measure(label, 16f, Label));
            ui.Text(label, x + 4f, 688f, 16f, Hot, TextAnchor.UpperLeft, Label, 0f);
            x += width + 44f;
        }

        void Legend(float x, float y, Color color, string label)
        {
            ui.Slab(new Rect(x, y + 4f, 24f, 10f), color);
            ui.Text(label, x + 34f, y, 15f, Dim, TextAnchor.UpperLeft, Label, 0f);
        }

        // その日の上位5回。直前の回は白地にして目立たせる。下の端の位置を返す。
        float DrawBoard(float x, float y, string title)
        {
            if (game.Board == null) return y;
            List<RunRecord> top = game.Board.Top(Leaderboard.Today, 5);
            return DrawRows(x, y, title, top, game.LastRun?.number ?? 0);
        }

        // 順位表を描く。mineNumber の回を白地にする（0なら無し）。下の端の位置を返す。
        float DrawRows(float x, float y, string title, List<RunRecord> top, int mineNumber)
        {
            if (top.Count == 0) return y;

            const float BoardWidth = 300f, Row = 38f;
            ui.Slab(new Rect(x + 6f, y + 6f, BoardWidth, 34f), Hot);
            ui.Slab(new Rect(x, y, BoardWidth, 34f), Ink);
            ui.Text(title, x + 26f, y + 5f, 22f, Hot);
            for (int i = 0; i < top.Count; i++)
            {
                RunRecord run = top[i];
                bool mine = mineNumber > 0 && run.number == mineNumber;
                float rowY = y + 42f + i * Row;
                // 行は下へ行くほど左へずらして、全体を斜めに並べる
                float rowX = x - i * 7f;
                ui.Slab(new Rect(rowX, rowY, BoardWidth, Row - 5f), mine ? Paper : new Color(Ink.r, Ink.g, Ink.b, 0.82f));
                ui.Slab(new Rect(rowX, rowY, 40f, Row - 5f), Hot);
                Color ink = mine ? Ink : Paper;
                ui.Text((i + 1).ToString(), rowX + 23f, rowY + 1f, 28f, Ink, TextAnchor.UpperCenter);
                if (run.ping > 0)
                {
                    ui.Text("PING " + run.ping, rowX + 54f, rowY + 2f, 27f, ink);
                    ui.Text(run.seconds.ToString("0.0", CultureInfo.InvariantCulture) + " S", rowX + 232f, rowY + 6f, 20f, ink, TextAnchor.UpperRight, Label, 0f);
                }
                else ui.Text("NO DELIVERY", rowX + 54f, rowY + 2f, 27f, mine ? Ink : Dim);
                // 名前を入れた人は名前を、入れていない人は通し番号を出す
                if (!string.IsNullOrEmpty(run.name)) ui.Text(run.name, rowX + 291f, rowY + 6f, 19f, mine ? Ink : Hot, TextAnchor.UpperRight);
                else ui.Text("#" + run.number, rowX + 290f, rowY + 9f, 15f, mine ? Ink : Dim, TextAnchor.UpperRight, Label, 0f);
            }
            return y + 42f + top.Count * Row;
        }

        // 届けられた最後のpingを、回線にたとえた呼び名にする
        public static string RankName(int ping)
        {
            if (ping >= 999) return "Carrier Pigeon";
            if (ping >= 800) return "Dial-up Modem";
            if (ping >= 640) return "Satellite Link";
            if (ping >= 500) return "Airplane Wi-Fi";
            if (ping >= 400) return "Train Tunnel";
            if (ping >= 300) return "Convention Wi-Fi";
            if (ping >= 200) return "Tethered Phone";
            if (ping >= 150) return "Hotel Wi-Fi";
            if (ping >= 100) return "Coffee Shop Wi-Fi";
            if (ping >= 60) return "Home Wi-Fi";
            if (ping >= 20) return "LAN Cable";
            return "Unplugged";
        }

        string ReasonText()
        {
            switch (game.Reason)
            {
                case EndReason.DrinkEmpty: return "THE DRINK IS GONE";
                case EndReason.TimeUp: return "TIME IS UP";
                case EndReason.AllDelivered: return "EVERY DRINK DELIVERED!";
                default: return "";
            }
        }

        // ---- 動きの形 ----

        // 0から1へ、最後がゆっくりになる
        static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        // 題名の2行目を、数秒に一度だけ横へ引っかける（通信が詰まったように）
        static float Stutter(float t)
        {
            float cycle = Mathf.Repeat(t, 3.4f);
            if (cycle < 2.9f) return 0f;
            float step = Mathf.Floor((cycle - 2.9f) / 0.07f);
            return (step % 2f == 0f ? -1f : 1f) * (14f - step * 2f);
        }
    }
}
