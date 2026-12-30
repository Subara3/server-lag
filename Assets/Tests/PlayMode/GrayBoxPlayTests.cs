using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace PingGame.Tests
{
    /// <summary>
    /// 実際にゲームを動かして確かめる。キー入力は仮のキーボードから送る。
    /// 障害物は乱数で置かれるので、ここでは0個にして結果が毎回同じになるようにする。
    /// </summary>
    public class GrayBoxPlayTests
    {
        Game game;
        Keyboard keyboard;
        InputSettings.EditorInputBehaviorInPlayMode savedEditorBehavior;
        InputSettings.BackgroundBehavior savedBackgroundBehavior;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // バッチ実行ではゲーム画面にフォーカスが無い。それでも入力がゲームに届くようにする。
            savedEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            savedBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();

            // 自動テストの結果を、この機械の順位表に混ぜない
            Leaderboard.Persist = false;
            game = new GameObject("Game").AddComponent<Game>();
            game.tuning.obstaclesAtStart = 0;
            game.tuning.obstaclesMax = 0;
            // パケットロスは、それを確かめるテストでだけ起こす
            game.tuning.lossFromLevel = 99;
            // 自動のお手本プレイも、それを確かめるテストでだけ流す
            game.tuning.demoAfterSeconds = 0f;
            yield return null;
            game.StartRun();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Object.Destroy(game.Player.gameObject);
            Object.Destroy(game.Orbit.gameObject);
            Object.Destroy(game.gameObject);
            yield return null;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = savedEditorBehavior;
            InputSystem.settings.backgroundBehavior = savedBackgroundBehavior;
        }

        [UnityTest]
        public IEnumerator プレイ中の視点は調整された距離と角度を使う()
        {
            yield return null;
            Camera view = game.Orbit.GetComponent<Camera>();
            Assert.AreEqual(4.6f, game.Orbit.distance, 0.01f);
            Assert.AreEqual(1.1f, game.Orbit.height, 0.01f);
            Assert.AreEqual(65f, view.fieldOfView, 0.01f);
            Assert.AreEqual(13f, game.Orbit.transform.eulerAngles.x, 0.5f);
        }

        [UnityTest]
        public IEnumerator カメラは壁と角の内側で止まる()
        {
            game.Orbit.ResetView();
            game.Orbit.AddLook(new Vector2(180f, 0f));
            Place(new Vector3(0f, 0.9f, 8.4f));
            game.Orbit.ShowFollow();
            Physics.SyncTransforms();
            yield return null;
            Assert.Less(game.Orbit.transform.position.z, 9f, "壁の外へカメラが出ている");

            game.Orbit.ResetView();
            game.Orbit.AddLook(new Vector2(225f, 0f));
            Place(new Vector3(13f, 0.9f, 8f));
            game.Orbit.ShowFollow();
            Physics.SyncTransforms();
            yield return null;
            Assert.Less(game.Orbit.transform.position.x, 14f, "角の外へカメラが出ている");
            Assert.Less(game.Orbit.transform.position.z, 9f, "角の外へカメラが出ている");
        }

        [UnityTest]
        public IEnumerator カメラは背後の箱に入らない()
        {
            GameObject box = new GameObject("Test Box");
            box.transform.SetParent(game.transform, true);
            box.transform.position = new Vector3(0f, 2.2f, -2.7f);
            box.AddComponent<BoxCollider>();
            Place(new Vector3(0f, 0.9f, 0f));
            game.Orbit.ResetView();
            game.Orbit.ShowFollow();
            Physics.SyncTransforms();
            yield return null;
            Assert.Greater(game.Orbit.transform.position.z, -2.1f, "カメラが箱を通り抜けた");
        }

        [UnityTest]
        public IEnumerator お手本中はタイトルの広いカメラを使わない()
        {
            game.Orbit.autoOrbit = true;
            game.Orbit.ShowFollow();
            game.StartDemo();
            yield return null;
            Assert.IsTrue(game.IsDemo);
            Assert.IsFalse(game.Orbit.autoOrbit);
            Assert.Less(Vector3.Distance(game.Orbit.transform.position, game.Player.transform.position), 6f);
        }

        [UnityTest]
        public IEnumerator 転んだあとはカメラが寄ってから戻る()
        {
            game.Orbit.ShowFollow();
            yield return null;
            Vector3 player = game.Player.transform.position;
            Vector3 focus = new Vector3(player.x, 0.9f, player.z);
            game.Orbit.CloseUp(1f);
            yield return WaitFor(() => HiddenField<float>(game.Orbit, "close") > 0.95f, 0.5f, "転んだあとカメラが寄らない");
            float closeDistance = Vector3.Distance(game.Orbit.transform.position, focus);
            game.Orbit.CloseUp(0f);
            yield return WaitFor(() => HiddenField<float>(game.Orbit, "close") < 0.05f, 1f, "転んだあとカメラが戻らない");
            float followDistance = Vector3.Distance(game.Orbit.transform.position, focus);
            Assert.Less(closeDistance, followDistance);
        }

        [UnityTest]
        public IEnumerator 結果の俯瞰視点は真上を向く()
        {
            game.Orbit.ShowOverview(game.tuning.arenaSize);
            yield return new WaitForSecondsRealtime(game.Orbit.overviewTime + 0.1f);
            Assert.Less(Quaternion.Angle(game.Orbit.transform.rotation, Quaternion.Euler(90f, 0f, 0f)), 0.5f);
        }

        [UnityTest]
        public IEnumerator 押した入力はping分たってから体に届く()
        {
            game.SetLevel(7);
            Assert.AreEqual(500, game.Ping);
            Transform player = game.Player.transform;

            // 前後には席があるので、何も無い横方向（右）へ走らせる
            float pressed = Time.time;
            Hold(Key.D);
            yield return WaitUntilTime(pressed + 0.25f);
            Assert.Less(Mathf.Abs(player.position.x), 0.3f, "ping 500なのに0.25秒で動き出した");

            yield return WaitUntilTime(pressed + 1.3f);
            Assert.Greater(player.position.x, 2f, "1.3秒たっても進んでいない");

            // 離してもping分は走り続け、そのあと止まる
            float released = Time.time;
            float xAtRelease = player.position.x;
            Hold();
            yield return WaitUntilTime(released + 0.4f);
            Assert.Greater(player.position.x, xAtRelease + 1f, "離した直後に止まってしまった");
            yield return WaitUntilTime(released + 1.2f);
            float xStopped = player.position.x;
            yield return WaitUntilTime(released + 1.5f);
            Assert.AreEqual(xStopped, player.position.x, 0.05f, "離してping分たっても止まらない");
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(100f, game.Drink, "何にもぶつかっていないのにこぼれた");
        }

        [UnityTest]
        public IEnumerator 壁に走り込むと転んでこぼし起き上がる()
        {
            Place(new Vector3(5f, 0.9f, game.tuning.arenaSize.y * 0.5f - 1.6f));
            yield return new WaitForFixedUpdate();

            Hold(Key.W);
            yield return WaitFor(() => game.Player.State == PlayerRunner.Mode.Tumbling, 3f, "壁にぶつかっても転ばない");
            Assert.AreEqual(100f - game.tuning.spillOnWall, game.Drink, 0.01f);
            Hold();

            yield return WaitFor(() => game.Player.State == PlayerRunner.Mode.Running, 4f, "転んだまま起き上がらない");
            yield return new WaitForFixedUpdate();
            Assert.Greater(game.Player.transform.up.y, 0.99f, "起き上がったのに体が傾いている");
            Assert.AreEqual(0.9f, game.Player.transform.position.y, 0.1f);
            Assert.AreEqual(GameState.Playing, game.State);
        }

        [UnityTest]
        public IEnumerator 人物のモデルが読めて転ぶとお盆が手を離れ起き上がると戻る()
        {
            Assert.IsTrue(Character.ModelsReady, "人物のモデル（Resources/Characters）が読めていない");
            foreach (string model in Humanoid.FanModels) Assert.IsNotNull(Resources.Load<GameObject>("Characters/" + model), model + " が読めない");
            Assert.IsNotNull(game.Player.GetComponentInChildren<SkinnedMeshRenderer>(), "係がモデルで出ていない");
            Assert.IsTrue(game.Player.Tray.Held, "始まったときにお盆を持っていない");

            Place(new Vector3(5f, 0.9f, game.tuning.arenaSize.y * 0.5f - 1.6f));
            yield return new WaitForFixedUpdate();
            Hold(Key.W);
            yield return WaitFor(() => game.Player.State == PlayerRunner.Mode.Tumbling, 3f, "壁にぶつかっても転ばない");
            Hold();
            Assert.IsFalse(game.Player.Tray.Held, "転んだのにお盆を持ったまま");

            yield return WaitFor(() => game.Player.State == PlayerRunner.Mode.Running, 4f, "転んだまま起き上がらない");
            Assert.IsTrue(game.Player.Tray.Held, "起き上がったのにお盆が戻らない");
            // お盆は手を追うので、体から離れすぎない
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vector3.Distance(game.Player.Tray.transform.position, game.Player.transform.position), 1.2f, "お盆が体から離れている");
        }

        [UnityTest]
        public IEnumerator 看板には広告が用意され曲と歓声はファイルから流れる()
        {
            Vector2Int count = game.Arena.Stage.AdCount;
            Assert.AreEqual(Ads.House.Length, count.x, "横長の広告の数");
            Assert.AreEqual(Ads.House.Length, count.y, "縦長の広告の数");
            foreach (string clip in new[] { "play", "title", "crowd", "cheer", "cheer_2", "cheer_long" })
            {
                Assert.IsNotNull(Resources.Load<AudioClip>("Music/" + clip), "Resources/Music/" + clip + " が読めない");
            }
            yield return WaitFor(() => game.Music.Ready, 5f, "音楽の用意が終わらない");
            Assert.IsTrue(game.Music.UsesFiles, "曲がファイルから流れていない");

            // スポンサーの名前を渡すと、その数だけの看板に置き換わる
            game.Arena.Stage.SetSponsors(new[] { "ACME KEYS", "NIMBUS" }, "SKY CUP");
            Assert.AreEqual(new Vector2Int(2, 2), game.Arena.Stage.AdCount);
        }

        [UnityTest]
        public IEnumerator 実況と観客と効果音の音声ファイルがすべて読める()
        {
            int lines = 0;
            foreach (string[] group in Announcer.Lines.Values) lines += group.Length;
            Assert.AreEqual(lines, game.Announcer.LoadedLines, "Resources/Voice に、台詞の数だけの音声が無い");
            Assert.AreEqual(Crowd.Kinds.Length, game.Crowd.LoadedKinds, "Resources/Crowd に、読めない種類がある");
            Assert.AreEqual(12, game.Sfx.OptionalSets, "Resources/Sfx に、読めない自作の音がある");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ぶつかると輪としぶきが出て観客と実況が反応する()
        {
            // 回が始まると、実況が始まりの一言を話す（字幕にも出る）
            yield return WaitFor(() => game.Announcer.LastGroup == "start", 2f, "始まりの実況が流れない");
            Assert.IsNotEmpty(game.Announcer.Caption);

            Place(new Vector3(5f, 0.9f, game.tuning.arenaSize.y * 0.5f - 1.6f));
            yield return new WaitForFixedUpdate();
            Hold(Key.W);
            yield return WaitFor(() => game.Player.State == PlayerRunner.Mode.Tumbling, 3f, "壁にぶつかっても転ばない");
            Hold();
            Assert.Greater(game.Impact.Count, 10, "ぶつかった演出が出ていない");
            Assert.AreEqual("ouch", game.Crowd.LastPlayed, "観客が反応していない");
            // 飛んだしずくは転がらず、床に落ちて跡になる
            int before = game.Impact.Splats;
            yield return WaitFor(() => game.Impact.Splats >= before + 5, 4f, "しずくが床の跡にならない");
            Assert.IsNull(GameObject.Find("Drop"), "転がる球のしずくが残っている");

            // 次の回が始まると、前の回の跡は消える
            game.StartRun();
            yield return null;
            Assert.AreEqual(0, game.Impact.Count);
        }

        [UnityTest]
        public IEnumerator 順位表に入ると名前を聞かれ入れた名前が順位表に残る()
        {
            game.askName = true;
            Place(game.TargetPoint + Vector3.up * 0.9f);
            yield return WaitFor(() => game.Level == 1, 1f, "席に着いても届いたことにならない");
            // 届けた直後はこぼれない時間があるので、こぼせるようになるまで待つ
            yield return WaitFor(() => game.Spill(100f, "test"), 5f, "届けたあと、こぼせるようにならない");
            yield return WaitFor(() => game.ResultShown, 3f, "結果が出ない");
            yield return WaitFor(() => game.Names.Active, 3f, "順位表に入ったのに名前を聞かれない");
            Assert.IsFalse(game.CanRetry, "名前を打っている間に、やり直しができてしまう");
            Assert.AreEqual("YOU", game.Names.Text, "開いたときは YOU が入っている");
            Assert.IsTrue(game.Names.Untouched);

            // 開いた直後の連打は拾わないので、少し待ってから打つ
            float until = Time.unscaledTime + 0.4f;
            while (Time.unscaledTime < until) yield return null;
            // キーボードで2文字、画面のキーで1文字、消して入れ直し、OKで決定
            Hold(Key.L);
            yield return null;
            yield return null;
            Hold();
            yield return null;
            Hold(Key.M);
            yield return null;
            yield return null;
            Hold();
            yield return null;
            Assert.AreEqual("LM", game.Names.Text, "打ち始めたら、入っていた YOU は消えて空から始まる");
            Assert.IsFalse(game.Names.Untouched);
            Assert.IsTrue(game.Muted, "名前に M を打っていないのに、消音が切り替わった");
            Assert.IsTrue(game.Names.PressAt(game.Names.CenterOf("X")));
            Assert.IsTrue(game.Names.PressAt(game.Names.CenterOf("DEL")));
            Assert.IsTrue(game.Names.PressAt(game.Names.CenterOf("G")));
            Assert.AreEqual("LMG", game.Names.Text);
            string entered = null;
            game.NameEntered += n => entered = n;
            Assert.IsTrue(game.Names.PressAt(game.Names.CenterOf("OK")));

            Assert.IsFalse(game.Names.Active);
            Assert.AreEqual("LMG", entered);
            Assert.AreEqual("LMG", game.PlayerName);
            Assert.AreEqual("LMG", game.Board.Top(Leaderboard.Today, 5)[0].name);
            Assert.IsFalse(game.CanRetry, "決定した直後のキーで、やり直しが始まってしまう");
            yield return WaitFor(() => game.CanRetry, 3f, "名前を入れたあと、やり直せるようにならない");
        }

        [UnityTest]
        public IEnumerator 名前を打たずにOKを押すとYOUで登録される()
        {
            game.askName = true;
            Place(game.TargetPoint + Vector3.up * 0.9f);
            yield return WaitFor(() => game.Level == 1, 1f, "席に着いても届いたことにならない");
            yield return WaitFor(() => game.Spill(100f, "test"), 5f, "届けたあと、こぼせるようにならない");
            yield return WaitFor(() => game.Names.Active, 6f, "順位表に入ったのに名前を聞かれない");
            Assert.IsTrue(game.Names.PressAt(game.Names.CenterOf("OK")));
            Assert.IsFalse(game.Names.Active);
            Assert.AreEqual("YOU", game.PlayerName);
            Assert.AreEqual("YOU", game.Board.Top(Leaderboard.Today, 5)[0].name);

            // 入っていた YOU は、DEL 1回でまとめて消える。空のまま OK は、飛ばしたのと同じ。
            yield return WaitFor(() => game.CanRetry, 3f, "やり直せるようにならない");
            game.StartRun();
            yield return null;
            Place(game.TargetPoint + Vector3.up * 0.9f);
            yield return WaitFor(() => game.Level == 1, 1f, "席に着いても届いたことにならない");
            yield return WaitFor(() => game.Spill(100f, "test"), 5f, "届けたあと、こぼせるようにならない");
            yield return WaitFor(() => game.Names.Active, 6f, "順位表に入ったのに名前を聞かれない");
            Assert.IsTrue(game.Names.PressAt(game.Names.CenterOf("DEL")));
            Assert.AreEqual("", game.Names.Text);
            Assert.IsTrue(game.Names.PressAt(game.Names.CenterOf("OK")));
            Assert.AreEqual("", game.PlayerName);
        }

        [UnityTest]
        public IEnumerator スペースで跳べるが見た目だけで遅延も同じようにかかる()
        {
            // 始めた直後のスペース（開始に使った分）は数えない時間があるので、少し待つ
            yield return WaitUntilTime(Time.time + 0.4f);
            // 始まりの一言が終わってから跳ぶ（一言は、ほかの台詞にかぶせない）
            yield return WaitFor(() => game.Announcer.LastGroup == "start" && game.Announcer.SilentFor > 0.2f, 6f, "始まりの実況が終わらない");
            game.SetLevel(4);
            float delay = game.Ping / 1000f;
            Assert.Greater(delay, 0.15f);
            float pressedAt = Time.time;
            Hold(Key.Space);
            yield return null;
            yield return null;
            Hold();
            // 押してからping分たつまでは跳ばない
            while (Time.time < pressedAt + delay * 0.5f)
            {
                Assert.IsFalse(game.Player.Jumping, "ping分たつ前に跳んだ");
                yield return null;
            }
            yield return WaitFor(() => game.Player.Jumping, delay + 0.5f, "スペースを押しても跳ばない");
            Assert.AreEqual(1, game.Jumps);
            yield return WaitFor(() => game.Player.Lift > PlayerRunner.JumpHeight * 0.7f, 1f, "体が浮かない");
            // 浮くのは見た目だけ。当たり判定の体は床にいる。
            Assert.AreEqual(0.9f, game.Player.GetComponent<Rigidbody>().position.y, 0.05f);
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(100f, game.Drink, "跳んだだけでこぼれた");
            yield return WaitFor(() => !game.Player.Jumping, 1f, "着地しない");
            Assert.AreEqual(0f, game.Player.Lift);
            // 意味のないジャンプに、実況が一言いう
            yield return WaitFor(() => game.Announcer.LastGroup == "jump", 2f, "ジャンプへの一言が無い");
        }

        [UnityTest]
        public IEnumerator 名前は飛ばせて飛ばした回は名前なしで残る()
        {
            game.askName = true;
            Place(game.TargetPoint + Vector3.up * 0.9f);
            yield return WaitFor(() => game.Level == 1, 1f, "席に着いても届いたことにならない");
            yield return WaitFor(() => game.Spill(100f, "test"), 5f, "届けたあと、こぼせるようにならない");
            yield return WaitFor(() => game.Names.Active, 6f, "順位表に入ったのに名前を聞かれない");
            Assert.IsTrue(game.Names.PressAt(game.Names.CenterOf("SKIP")));
            Assert.IsFalse(game.Names.Active);
            Assert.AreEqual("", game.PlayerName);

            // 1杯も届けていない回は、順位が1位でも名前を聞かない
            yield return WaitFor(() => game.CanRetry, 3f, "やり直せるようにならない");
            game.StartRun();
            yield return null;
            game.Spill(100f, "test");
            yield return WaitFor(() => game.ResultShown, 3f, "結果が出ない");
            float until = Time.unscaledTime + 1.5f;
            while (Time.unscaledTime < until) yield return null;
            Assert.IsFalse(game.Names.Active, "届けていないのに名前を聞かれた");
        }

        [UnityTest]
        public IEnumerator 席に届けるとpingが上がり次の席に変わる()
        {
            Vector3 firstSeat = game.TargetPoint;
            Place(firstSeat + Vector3.up * 0.9f);
            yield return WaitFor(() => game.Level == 1, 1f, "席に着いても届いたことにならない");

            Assert.AreEqual(60, game.Ping);
            Assert.AreEqual(20, game.ClearedPing);
            Assert.AreNotEqual(firstSeat, game.TargetPoint);
            Assert.Greater(Arena.FlatDistance(firstSeat, game.TargetPoint), game.tuning.minSeatDistance);
        }

        [UnityTest]
        public IEnumerator 制限時間に達したフレームの配達も数えてから時間切れになる()
        {
            yield return null;
            Assert.Greater(Time.deltaTime, 0f);
            Place(game.TargetPoint + Vector3.up * 0.9f);
            game.tuning.timeLimit = game.Elapsed + Time.deltaTime * 0.5f;
            Assert.Less(game.Elapsed, game.tuning.timeLimit);

            // 同じ更新で時間をまたぐようにし、先に配達されるかを見る
            InvokeUpdate(game);
            Assert.GreaterOrEqual(game.Elapsed, game.tuning.timeLimit);
            Assert.AreEqual(1, game.Deliveries);
            Assert.AreEqual(20, game.ClearedPing);
            Assert.AreEqual(1, game.Level);
            Assert.AreEqual(GameState.Over, game.State);
            Assert.AreEqual(EndReason.TimeUp, game.Reason);
        }

        [UnityTest]
        public IEnumerator 制限時間に達したフレームの最後の配達は全配達完了になる()
        {
            yield return null;
            Assert.Greater(Time.deltaTime, 0f);
            game.SetLevel(game.tuning.pings.Length - 1);
            Place(game.TargetPoint + Vector3.up * 0.9f);
            game.tuning.timeLimit = game.Elapsed + Time.deltaTime * 0.5f;
            Assert.Less(game.Elapsed, game.tuning.timeLimit);

            InvokeUpdate(game);
            Assert.GreaterOrEqual(game.Elapsed, game.tuning.timeLimit);
            Assert.AreEqual(1, game.Deliveries);
            Assert.AreEqual(999, game.ClearedPing);
            Assert.AreEqual(GameState.Over, game.State);
            Assert.AreEqual(EndReason.AllDelivered, game.Reason);
        }

        [UnityTest]
        public IEnumerator 飲み物が空になると終わる()
        {
            Assert.IsTrue(game.Spill(100f, "test"));
            yield return null;
            Assert.AreEqual(GameState.Over, game.State);
            Assert.AreEqual(EndReason.DrinkEmpty, game.Reason);
            Assert.AreEqual(0, game.ClearedPing);
        }

        [UnityTest]
        public IEnumerator 人にぶつかると相手も倒れてあとで起き上がる()
        {
            Assert.IsTrue(game.Arena.TryAddObstacle(new Vector3(-10f, 0f, 0f), false));
            GameObject person = game.Arena.Obstacles[0];
            Knockable knockable = person.GetComponent<Knockable>();
            Assert.IsNotNull(knockable, "人が倒れるようになっていない");
            Vector3 spot = new Vector3(4f, 0.9f, 0f);
            person.transform.position = spot;
            person.GetComponent<Rigidbody>().position = spot;
            yield return new WaitForFixedUpdate();

            Hold(Key.D);
            yield return WaitFor(() => knockable.IsDown, 3f, "ぶつかっても相手が倒れない");
            Hold();
            Assert.AreEqual(1, game.PeopleKnocked);
            Assert.AreEqual(1, game.Crashes);
            Assert.AreEqual(100f - game.tuning.spillOnObstacle, game.Drink, 0.01f);

            yield return WaitFor(() => !knockable.IsDown, 6f, "倒れた人が起き上がらない");
            yield return new WaitForFixedUpdate();
            Assert.Greater(person.transform.up.y, 0.99f, "起き上がった人が傾いている");
            Assert.AreEqual(0.9f, person.transform.position.y, 0.1f);
        }

        [UnityTest]
        public IEnumerator 終わると少し待ってから結果と跡の再生が出る()
        {
            Hold(Key.D);
            yield return WaitUntilTime(Time.time + 0.6f);
            Hold();
            game.Spill(100f, "test");
            yield return null;
            Assert.IsFalse(game.ResultShown, "終わった瞬間に結果が出た");
            Assert.IsFalse(game.Replay.gameObject.activeSelf);

            yield return WaitFor(() => game.ResultShown, 3f, "結果が出ない");
            yield return null;
            Assert.IsTrue(game.Replay.gameObject.activeSelf, "跡の再生が出ない");
            // 順位と成績カードも、結果と同時に出る
            Assert.AreEqual(1, game.Rank);
            Assert.AreEqual(1, game.RankOutOf);
            Assert.IsNotNull(game.Card.Texture, "成績カードが作られていない");
            Assert.IsNotNull(game.Arena.Stage.Screen.Photo, "転んだ瞬間の写真が撮られていない");
            yield return WaitFor(() => game.CanRetry, 3f, "やり直せるようにならない");

            // やり直すと跡は消え、成績は0に戻る
            game.StartRun();
            yield return null;
            Assert.IsFalse(game.Replay.gameObject.activeSelf);
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(0, game.Crashes);
        }

        [UnityTest]
        public IEnumerator ワープは予告のあいだ動かず予告が終わると行き先へ移る()
        {
            game.SetLevel(game.tuning.warpFromLevel);
            GameObject person = AddPersonAt(new Vector3(4f, 0.9f, 3f));
            Warper warper = person.GetComponent<Warper>();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(warper.TryStartWarp(), "行き先が見つからない");
            Vector3 from = person.transform.position;
            Vector3 destination = warper.Destination;
            float jump = Arena.FlatDistance(from, destination);
            Assert.GreaterOrEqual(jump, game.tuning.warpDistanceMin - 0.01f);
            Assert.LessOrEqual(jump, game.tuning.warpDistanceMax + 0.01f);
            Assert.Greater(Arena.FlatDistance(destination, game.Player.transform.position), 2f, "プレイヤーの真上が行き先になった");

            // 予告は 0.9秒 + ping 300 = 1.2秒。その半分の時点ではまだ元の場所にいる
            yield return WaitUntilTime(Time.time + 0.6f);
            Assert.IsTrue(warper.IsTelegraphing, "予告が短すぎる");
            Assert.Less(Arena.FlatDistance(person.transform.position, from), 0.05f, "予告中に動いた");

            yield return WaitFor(() => !warper.IsTelegraphing, 3f, "予告が終わらない");
            yield return new WaitForFixedUpdate();
            Assert.Less(Arena.FlatDistance(person.transform.position, destination), 0.05f, "予告した場所に出ていない");
            Assert.AreEqual(100f, game.Drink, "離れていたのにこぼれた");
        }

        [UnityTest]
        public IEnumerator ワープの行き先に立っていると転ばされる()
        {
            game.SetLevel(game.tuning.warpFromLevel);
            GameObject person = AddPersonAt(new Vector3(4f, 0.9f, 3f));
            Warper warper = person.GetComponent<Warper>();
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(warper.TryStartWarp());
            Place(new Vector3(warper.Destination.x, 0.9f, warper.Destination.z));
            yield return WaitFor(() => game.Player.State == PlayerRunner.Mode.Tumbling, 3f, "行き先にいたのに転ばない");
            Assert.AreEqual(100f - game.tuning.spillOnObstacle, game.Drink, 0.01f);
            Assert.AreEqual(1, game.Crashes);
        }

        [UnityTest]
        public IEnumerator 飲み物は届けても戻らず人に3回ぶつかると終わる()
        {
            GameTuning tuning = game.tuning;
            game.Spill(tuning.spillOnObstacle, "test");
            float left = game.Drink;
            Place(game.TargetPoint + Vector3.up * 0.9f);
            yield return WaitFor(() => game.Deliveries == 1, 2f, "届かない");
            Assert.AreEqual(left, game.Drink, 0.01f, "届けたら飲み物が戻った");

            yield return new WaitForSeconds(tuning.safeAfterDelivery + 0.1f);
            game.Spill(tuning.spillOnObstacle, "test");
            Assert.AreEqual(GameState.Playing, game.State, "2回で終わった");
            game.Spill(tuning.spillOnObstacle, "test");
            Assert.AreEqual(EndReason.DrinkEmpty, game.Reason, "3回ぶつかっても終わらない");
        }

        [UnityTest]
        public IEnumerator 半透明の自分はpingが高いときだけ先を走り転ぶと消える()
        {
            Hold(Key.D);
            yield return new WaitForSeconds(0.4f);
            Assert.Less(game.Ghost.Strength, 0.05f, "ping 20 で、体に重なる分身が見えている");
            Hold();
            yield return new WaitForSeconds(0.3f);

            game.SetLevel(7);
            Hold(Key.A);
            yield return new WaitForSeconds(0.45f);
            Assert.Greater(game.Ghost.Strength, 0.9f, "ping 500 で分身が見えない");
            Assert.Greater(game.Ghost.Distance, 2f, "分身が体のすぐ近くにいる");

            game.Player.Knock(Vector3.back, BumpKind.Obstacle);
            Hold();
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.AreEqual(PlayerRunner.Mode.Tumbling, game.Player.State);
            Assert.AreEqual(0f, game.Ghost.Strength, 0.02f, "転んだあとも分身が残っている");
        }

        [UnityTest]
        public IEnumerator pingが低いうちは人がワープしない()
        {
            game.tuning.warpIntervalStart = 0.2f;
            game.tuning.warpIntervalEnd = 0.2f;
            GameObject person = AddPersonAt(new Vector3(4f, 0.9f, 3f));
            Warper warper = person.GetComponent<Warper>();

            game.SetLevel(game.tuning.warpFromLevel - 1);
            yield return WaitUntilTime(Time.time + 1f);
            Assert.IsFalse(warper.IsTelegraphing, "ワープが始まる段階より前に予告が出た");

            game.SetLevel(game.tuning.warpFromLevel);
            yield return WaitFor(() => warper.IsTelegraphing, 3f, "段階に達しても予告が出ない");
            Assert.Greater(game.HintTime, 0f, "始まるときの説明が出ていない");
        }

        [UnityTest]
        public IEnumerator 結果のまま放置するとタイトルへ戻る()
        {
            game.tuning.idleReturnSeconds = 0.5f;
            game.Spill(100f, "test");
            yield return WaitFor(() => game.ResultShown, 3f, "結果が出ない");
            yield return WaitFor(() => game.State == GameState.Title, 3f, "タイトルへ戻らない");
            Assert.IsFalse(game.Replay.gameObject.activeSelf);
            Assert.IsTrue(game.Orbit.autoOrbit, "タイトルで会場を回っていない");

            // そこから始めれば、いつもどおり遊べる
            game.StartRun();
            yield return null;
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(0f, game.Orbit.Yaw, 0.01f);
        }

        // 障害物は乱数で置かれるので、決まった場所へ置き直す
        GameObject AddPersonAt(Vector3 position)
        {
            Assert.IsTrue(game.Arena.TryAddObstacle(new Vector3(-10f, 0f, 0f), false));
            GameObject person = game.Arena.Obstacles[^1];
            Assert.IsNotNull(person.GetComponent<Knockable>(), "置かれたのが人ではない");
            person.transform.position = position;
            person.GetComponent<Rigidbody>().position = position;
            return person;
        }

        [UnityTest]
        public IEnumerator パケットロスは予告のあとに起き入力が記録されなくなる()
        {
            game.tuning.lossFromLevel = 6;
            game.tuning.lossTelegraph = 0.5f;
            game.tuning.lossDuration = 0.5f;
            game.SetLevel(6);
            Assert.AreEqual(0f, game.LossWarning);
            Assert.IsFalse(game.LossActive);

            // まず予告が出る。その間は、まだ入力が記録される
            yield return WaitFor(() => game.LossWarning > 0f, 6f, "パケットロスの予告が出ない");
            Assert.IsFalse(game.LossActive);
            Hold(Key.W);
            yield return null;
            yield return null;
            Assert.Greater(LastRecorded().sqrMagnitude, 0.5f, "予告のあいだの入力が記録されていない");

            // 起きているあいだは、キーを離しても記録されない（最後に送った「前へ」のまま動き続ける）
            yield return WaitFor(() => game.LossActive, 2f, "予告のあとにパケットロスが起きない");
            Hold();
            yield return null;
            yield return null;
            Assert.IsTrue(game.LossActive);
            Assert.Greater(LastRecorded().sqrMagnitude, 0.5f, "パケットロスの最中に入力が記録された");

            // 終わると、いまの入力（離している）が記録される
            yield return WaitFor(() => !game.LossActive, 2f, "パケットロスが終わらない");
            yield return null;
            yield return null;
            Assert.Less(LastRecorded().sqrMagnitude, 0.01f, "パケットロスのあとに入力が記録されない");
        }

        Vector2 LastRecorded()
        {
            return game.Delay[^1].Dir;
        }

        [UnityTest]
        public IEnumerator 自動操作で席まで届けられる()
        {
            Bot bot = new Bot(game);
            game.Autopilot = bot.Steer;
            yield return WaitFor(() => game.Deliveries >= 2, 30f, "自動操作で2杯届けられない");
            Assert.AreEqual(100, game.Ping);
            game.Autopilot = null;
        }

        [UnityTest]
        public IEnumerator 題名のまま放置するとお手本プレイが流れ記録には残らない()
        {
            int runsBefore = game.Board.CountOn(Leaderboard.Today);
            game.ReturnToTitle();
            game.tuning.demoAfterSeconds = 0.3f;
            game.tuning.demoSeconds = 9f;
            yield return WaitFor(() => game.IsDemo, 3f, "お手本プレイが始まらない");
            Assert.AreEqual(GameState.Playing, game.State);
            yield return WaitFor(() => game.Deliveries >= 1, 8f, "お手本プレイで1杯も届かない");

            // 決めた長さで題名へ戻り、順位表には何も足さない
            yield return WaitFor(() => game.State == GameState.Title, 12f, "お手本プレイが終わらない");
            Assert.IsFalse(game.IsDemo);
            Assert.IsNull(game.Autopilot);
            Assert.AreEqual(runsBefore, game.Board.CountOn(Leaderboard.Today));
            Assert.AreEqual(0, game.BestPing, "お手本プレイで届けた分が BEST PING に入っている");
        }

        [UnityTest]
        public IEnumerator 観客画面は題名から本番と結果に追いつく()
        {
            game.askName = false;
            game.ReturnToTitle();
            yield return WaitFor(() => game.Audience is { mode: "idle" }, 2f, "題名が観客に届かない");

            game.StartRun();
            yield return WaitFor(() => game.Audience.mode == "playing", 2f, "本番が観客に届かない");
            Assert.AreEqual(game.Ping, game.Audience.ping);
            Place(game.TargetPoint + Vector3.up * 0.9f);
            yield return WaitFor(() => game.Deliveries == 1, 2f, "配達できない");
            yield return WaitFor(() => game.Audience.deliveries == 1, 2f, "配達数が観客に届かない");
            yield return WaitFor(() => game.Spill(100f, "test"), 5f, "回が終わらない");
            yield return WaitFor(() => game.Audience.mode == "result", 5f, "結果が観客に届かない");
            Assert.AreEqual(game.ClearedPing, game.Audience.ping);
            Assert.AreEqual(game.Rank, game.Audience.resultRank);
            Assert.AreEqual(game.RankOutOf, game.Audience.runsToday);
            Assert.IsTrue(game.Audience.rows[0].highlighted);
        }

        [UnityTest]
        public IEnumerator 観客画面のお手本は無人のまま直前の結果を残す()
        {
            game.askName = false;
            Assert.IsTrue(game.Spill(100f, "test"));
            yield return WaitFor(() => game.Audience is { mode: "result" }, 5f, "結果が観客に届かない");
            game.ReturnToTitle();
            game.StartDemo();
            yield return WaitFor(() => game.Audience.mode == "idle", 2f, "お手本が無人表示にならない");
            Assert.IsTrue(game.IsDemo);
            Assert.AreEqual(0, game.Audience.ping);
            Assert.AreEqual(0, game.Audience.deliveries);
            Assert.IsTrue(string.IsNullOrEmpty(game.Audience.nextToBeat));
            Assert.IsTrue(game.Audience.rows[0].highlighted, "お手本で直前の人の印が消えた");
        }

        [UnityTest]
        public IEnumerator 観客画面の描画はプレイヤー画面の尺度を変えない()
        {
            yield return WaitFor(() => game.Audience != null, 2f, "観客向けの状態がない");
            AudienceScreen screen = AudienceScreen.CreateOffscreen(game.transform);
            try
            {
                game.Ui.Begin();
                int scaleId = Shader.PropertyToID("_PingUiScale");
                float playerScale = Shader.GetGlobalFloat(scaleId);
                Assert.AreEqual(game.Ui.Scale, playerScale, 0.0001f);
                screen.Draw(game.Audience);
                Assert.AreEqual(playerScale, Shader.GetGlobalFloat(scaleId), 0.0001f);
                Assert.AreEqual(1920, screen.Texture.width);
                Assert.AreEqual(1080, screen.Texture.height);
                game.Ui.End();
            }
            finally
            {
                Object.Destroy(screen.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator 題名の開始キーを押し続けても新しい回は一度だけ始まる()
        {
            game.ReturnToTitle();
            int runs = HiddenField<int>(game.Online, "runId");
            Hold(Key.Space);
            yield return null;
            AssertNewRun(false);
            Assert.AreEqual(runs + 1, HiddenField<int>(game.Online, "runId"));
            game.SetLevel(1);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(1, game.Level, "押し続けたキーで回がやり直された");
            Assert.AreEqual(runs + 1, HiddenField<int>(game.Online, "runId"));
            Assert.Greater(game.Elapsed, 0f);
            Hold();
        }

        [UnityTest]
        public IEnumerator 結果のやり直しキーを押し続けても新しい回は一度だけ始まる()
        {
            game.askName = false;
            Assert.IsTrue(game.Spill(100f, "test"));
            SetHiddenProperty(game, "StateTime", game.tuning.resultDelay + 2f);
            Assert.IsTrue(game.CanRetry);
            int runs = HiddenField<int>(game.Online, "runId");
            Hold(Key.Enter);
            yield return null;
            AssertNewRun(false);
            Assert.AreEqual(runs + 1, HiddenField<int>(game.Online, "runId"));
            game.SetLevel(1);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(1, game.Level, "押し続けたキーで回がやり直された");
            Assert.AreEqual(runs + 1, HiddenField<int>(game.Online, "runId"));
            Assert.Greater(game.Elapsed, 0f);
            Hold();
        }

        [UnityTest]
        public IEnumerator 題名の放置時間が過ぎるとお手本が一度だけ始まる()
        {
            game.ReturnToTitle();
            game.tuning.demoAfterSeconds = 1f;
            SetHiddenProperty(game, "StateTime", 2f);
            int runs = HiddenField<int>(game.Online, "runId");
            yield return null;
            AssertNewRun(true);
            Assert.AreEqual(runs + 1, HiddenField<int>(game.Online, "runId"));
            game.SetLevel(1);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(1, game.Level, "お手本の回が繰り返し始まった");
            Assert.AreEqual(runs + 1, HiddenField<int>(game.Online, "runId"));
            Assert.Greater(game.Elapsed, 0f);
        }

        void AssertNewRun(bool demo)
        {
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(EndReason.None, game.Reason);
            Assert.AreEqual(demo, game.IsDemo);
            if (demo) Assert.IsNotNull(game.Autopilot);
            else Assert.IsNull(game.Autopilot);
            Assert.AreEqual(0f, game.Elapsed, "開始したフレームに時計が進んだ");
            Assert.AreEqual(0, game.Deliveries);
            Assert.AreEqual(0, game.Level);
            Assert.AreEqual(100f, game.Drink);
            Assert.AreEqual(0, game.Jumps);
            Assert.AreEqual(1, game.Delay.Count);
        }

        [UnityTest]
        public IEnumerator お手本プレイの最中に押すと本番が始まる()
        {
            game.ReturnToTitle();
            game.tuning.demoAfterSeconds = 0.3f;
            yield return WaitFor(() => game.IsDemo, 3f, "お手本プレイが始まらない");
            yield return new WaitForSeconds(1.5f);

            Hold(Key.Space);
            yield return null;
            yield return null;
            Hold();
            Assert.IsFalse(game.IsDemo, "押してもお手本プレイのまま");
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.IsNull(game.Autopilot, "本番なのに自動操作が残っている");
            Assert.Less(game.Elapsed, 0.5f, "本番が最初から始まっていない");
            Assert.AreEqual(0, game.Deliveries);
        }

        [UnityTest]
        public IEnumerator 自動の確認では音を消して始まりMキーを押しても音は出ず設定にも残らない()
        {
            // バッチ実行のテストは、必ず無音で始まる
            if (Application.isBatchMode)
            {
                Assert.IsTrue(game.Muted);
                Assert.AreEqual(0f, AudioListener.volume);
            }
            game.SetMuted(true, false);
            Assert.AreEqual(0f, AudioListener.volume);
            PlayerPrefs.DeleteKey("PingGame.Muted");
            Hold(Key.M);
            yield return null;
            float volumeAfterKey = AudioListener.volume;
            yield return null;
            Hold();
            bool switched = !game.Muted;
            bool saved = PlayerPrefs.HasKey("PingGame.Muted");
            // 音を出したままにしない（設定にも残さない）
            game.SetMuted(true, false);
            PlayerPrefs.DeleteKey("PingGame.Muted");
            Assert.IsTrue(switched, "Mキーで消音の表示が切り替わらない");
            if (Application.isBatchMode)
            {
                Assert.AreEqual(0f, volumeAfterKey, "自動の確認の間に、Mキーで音が出た");
                Assert.IsFalse(saved, "自動の確認の間の選択が、設定に残った");
                // メニューで音量を上げても同じ
                game.SetMuted(false, false);
                game.SetVolumeStep(PauseMenu.Steps);
                Assert.AreEqual(0f, AudioListener.volume, "自動の確認の間に、音量の変更で音が出た");
                game.SetMuted(true, false);
            }
            else Assert.Greater(volumeAfterKey, 0f, "Mキーで音が戻らない");
            Assert.AreEqual(0f, AudioListener.volume);
        }

        [UnityTest]
        public IEnumerator 転ぶとサポート窓口ふうの一言が出る()
        {
            yield return null;
            Assert.AreEqual("", game.Fun.Toast);
            Assert.IsTrue(game.Player.Knock(Vector3.back, BumpKind.Obstacle), "転ばせられない");
            yield return WaitFor(() => game.Fun.Toast.Length > 0, 1f, "転んでも一言が出ない");
            Assert.AreEqual("SUPPORT", game.Fun.ToastTag);
            CollectionAssert.Contains(Mischief.SupportLines, game.Fun.Toast);
            Assert.Greater(game.Fun.ToastUntil, Time.unscaledTime + 1f);
        }

        [UnityTest]
        public IEnumerator ボールは蹴れるが当たり判定がなくプレイヤーには何も起きない()
        {
            yield return null;
            Mischief fun = game.Fun;
            Assert.IsNotNull(fun.Ball);
            Assert.AreEqual(0, fun.Ball.GetComponentsInChildren<Collider>(true).Length, "ボールに当たり判定がある");
            Assert.AreEqual(0, fun.Cat.GetComponentsInChildren<Collider>(true).Length, "猫に当たり判定がある");
            Vector3 at = game.Player.transform.position;
            fun.PlaceBall(at + Vector3.forward * 0.3f);
            yield return WaitFor(() => fun.BallKicks == 1, 1f, "ボールに触れても蹴れない");
            Assert.AreEqual(Mischief.BallLine, fun.Toast);
            yield return WaitFor(() => Arena.FlatDistance(fun.Ball.position, at) > 1.5f, 2f, "蹴ったボールが飛んでいかない");
            Assert.AreEqual(PlayerRunner.Mode.Running, game.Player.State, "ボールで転んだ");
            Assert.AreEqual(100f, game.Drink, "ボールでこぼれた");
            Assert.AreEqual(0, game.Crashes);
            Assert.Less(Arena.FlatDistance(game.Player.transform.position, at), 0.3f, "ボールに押されて動いた");
        }

        [UnityTest]
        public IEnumerator ボールは連続して触れても待ち時間が過ぎるまで二度蹴れない()
        {
            yield return null;
            Mischief fun = game.Fun;
            Rigidbody body = game.Player.GetComponent<Rigidbody>();
            Vector3 at = game.Player.transform.position;
            Vector3 velocity = body.linearVelocity;
            float drink = game.Drink, elapsed = game.Elapsed;
            fun.PlaceBall(at + Vector3.right * 0.3f);

            StepBall(fun, 0.01f);
            Assert.AreEqual(1, fun.BallKicks);
            // PlaceBall は待ち時間も消すため、位置だけ戻して再接触を作る
            fun.Ball.position = at + new Vector3(0.3f, 0.36f - at.y, 0f);
            StepBall(fun, 0.01f);
            Assert.AreEqual(1, fun.BallKicks);
            fun.Ball.position = at + new Vector3(2f, 0.36f - at.y, 0f);
            StepBall(fun, 0.33f);
            Assert.AreEqual(1, fun.BallKicks);
            fun.Ball.position = at + new Vector3(0.3f, 0.36f - at.y, 0f);
            StepBall(fun, 0.02f);
            Assert.AreEqual(2, fun.BallKicks);
            AssertBallDidNotAffectPlayer(at, velocity, drink, elapsed);
        }

        [UnityTest]
        public IEnumerator ボールが壁で跳ね返ってもプレイヤーには影響しない()
        {
            yield return null;
            Mischief fun = game.Fun;
            Rigidbody body = game.Player.GetComponent<Rigidbody>();
            Vector3 at = game.Player.transform.position;
            Vector3 velocity = body.linearVelocity;
            float drink = game.Drink, elapsed = game.Elapsed;
            GameObject wall = new GameObject("Test Ball Wall");
            wall.transform.SetParent(game.transform);
            wall.transform.position = at + new Vector3(3f, 0f, 0f);
            wall.AddComponent<BoxCollider>().size = new Vector3(0.2f, 4f, 4f);
            Physics.SyncTransforms();
            fun.PlaceBall(at + Vector3.right * 0.3f);

            StepBall(fun, 0.01f);
            Assert.AreEqual(1, fun.BallKicks);
            float furthest = fun.Ball.position.x;
            for (int i = 0; i < 100 && HiddenField<Vector3>(fun, "ballVelocity").x > 0f; i++)
            {
                StepBall(fun, 0.02f);
                furthest = Mathf.Max(furthest, fun.Ball.position.x);
            }
            Assert.Greater(furthest, at.x + 2f, "壁まで届かなかった");
            Assert.Less(HiddenField<Vector3>(fun, "ballVelocity").x, 0f, "壁で跳ね返らなかった");
            float bouncedAt = fun.Ball.position.x;
            StepBall(fun, 0.02f);
            Assert.Less(fun.Ball.position.x, bouncedAt);
            AssertBallDidNotAffectPlayer(at, velocity, drink, elapsed);
        }

        void StepBall(Mischief fun, float dt)
        {
            MethodInfo method = typeof(Mischief).GetMethod("UpdateBall", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new AssertionException("Missing method: Mischief.UpdateBall");
            method.Invoke(fun, new object[] { dt, game.Player });
        }

        void AssertBallDidNotAffectPlayer(Vector3 position, Vector3 velocity, float drink, float elapsed)
        {
            Assert.AreEqual(position, game.Player.transform.position);
            Assert.AreEqual(velocity, game.Player.GetComponent<Rigidbody>().linearVelocity);
            Assert.AreEqual(drink, game.Drink);
            Assert.AreEqual(elapsed, game.Elapsed);
            Assert.AreEqual(PlayerRunner.Mode.Running, game.Player.State);
            Assert.AreEqual(0, game.Crashes);
        }

        [UnityTest]
        public IEnumerator 猫は転ぶと見に来て近づくと跳んで逃げる()
        {
            yield return null;
            Mischief fun = game.Fun;
            Vector3 at = game.Player.transform.position;
            // 離れたところを歩いている猫は、驚かない
            fun.SummonCat(new Vector3(at.x + 4f, 0f, at.z), new Vector3(at.x + 4f, 0f, at.z + 3f));
            Assert.IsTrue(fun.CatVisible);
            yield return null;
            Assert.AreEqual(0, fun.CatsStartled);
            // 転ぶと、こちらを見に来る
            Assert.IsTrue(game.Player.Knock(Vector3.back, BumpKind.Obstacle), "転ばせられない");
            yield return WaitFor(() => fun.CatWatching, 1f, "転んでも猫が見に来ない");
            yield return WaitFor(() => game.Player.State == PlayerRunner.Mode.Running, 5f, "起き上がらない");
            // すぐそばに来た猫は、驚いて逃げる。プレイヤーには何も起きない。
            float drink = game.Drink;
            int crashes = game.Crashes;
            Vector3 here = game.Player.transform.position;
            fun.SummonCat(new Vector3(here.x + 0.8f, 0f, here.z), new Vector3(here.x + 4f, 0f, here.z));
            yield return WaitFor(() => fun.CatsStartled == 1, 1f, "そばに来た猫が驚かない");
            yield return WaitFor(() => !fun.CatVisible, 6f, "驚いた猫が逃げていかない");
            Assert.AreEqual(PlayerRunner.Mode.Running, game.Player.State, "猫で転んだ");
            Assert.AreEqual(drink, game.Drink, "猫でこぼれた");
            Assert.AreEqual(crashes, game.Crashes);
        }

        [UnityTest]
        public IEnumerator お遊び要素は設定で消せる()
        {
            yield return null;
            game.Fun.SetOn(false);
            Assert.IsFalse(game.Fun.Ball.gameObject.activeSelf);
            Assert.IsFalse(game.Fun.CatVisible);
            Assert.IsTrue(game.Player.Knock(Vector3.back, BumpKind.Obstacle), "転ばせられない");
            yield return WaitUntilTime(Time.time + 0.3f);
            Assert.AreEqual("", game.Fun.Toast);
        }

        [UnityTest]
        public IEnumerator Escで時間が止まり閉じると続きから再開する()
        {
            Hold(Key.W);
            yield return WaitUntilTime(Time.time + 0.4f);
            yield return Tap(Key.Escape);
            Assert.IsTrue(game.Pause.Active, "Escでメニューが開かない");
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            Assert.Contains(PauseMenu.Row.Quit, game.Pause.Rows);

            float elapsed = game.Elapsed;
            Vector3 at = game.Player.transform.position;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(elapsed, game.Elapsed, 0.0001f, "止めている間に時計が進んだ");
            Assert.Less(Vector3.Distance(at, game.Player.transform.position), 0.01f, "止めている間に体が動いた");

            // もう一度Escで閉じると、同じ回の続きになる
            yield return Tap(Key.Escape);
            Assert.IsFalse(game.Pause.Active, "Escでメニューが閉じない");
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            yield return WaitUntilTime(Time.time + 0.2f);
            Assert.Greater(game.Elapsed, elapsed + 0.1f);
        }

        [UnityTest]
        public IEnumerator メニューからやめると題名へ戻り記録に残らない()
        {
            int runsBefore = game.Board.CountOn(Leaderboard.Today);
            yield return WaitUntilTime(Time.time + 0.3f);
            yield return Tap(Key.Escape);
            Assert.IsTrue(game.Pause.Active);
            yield return new WaitForSecondsRealtime(0.3f);
            // 下キーで「QUIT TO TITLE」まで動かして決定する
            yield return Tap(Key.DownArrow);
            yield return Tap(Key.DownArrow);
            yield return Tap(Key.DownArrow);
            Assert.AreEqual(PauseMenu.Row.Quit, game.Pause.Rows[game.Pause.Selected]);
            yield return Tap(Key.Enter);

            Assert.IsFalse(game.Pause.Active);
            Assert.AreEqual(GameState.Title, game.State);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            Assert.AreEqual(runsBefore, game.Board.CountOn(Leaderboard.Today), "やめた回が順位表に入っている");
            // 決定に使ったキーで、すぐ次の回が始まらない
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(GameState.Title, game.State);

            // 題名の画面で開いたメニューには「題名へ戻る」が無い
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Tap(Key.Escape);
            Assert.IsTrue(game.Pause.Active, "題名の画面でメニューが開かない");
            Assert.IsFalse(game.Pause.Select(PauseMenu.Row.Quit));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Tap(Key.Escape);
            Assert.IsFalse(game.Pause.Active);
        }

        [UnityTest]
        public IEnumerator 終わった回を結果前にやめても一度だけ記録される()
        {
            int before = game.Board.CountOn(Leaderboard.Today);
            Assert.IsTrue(game.Spill(100f, "test"));
            Assert.AreEqual(GameState.Over, game.State);
            Assert.IsNull(game.LastRun);
            game.Pause.Open();
            game.Pause.Quit();
            Assert.AreEqual(GameState.Title, game.State);
            Assert.AreEqual(before + 1, game.Board.CountOn(Leaderboard.Today));
            RunRecord recorded = game.LastRun ?? throw new AssertionException("終わった回が記録されていない");
            Assert.AreEqual("", recorded.name);
            Assert.IsFalse(game.Names.Active);
            Assert.IsNull(game.CardPath);
            Assert.IsNotNull(game.Card.Texture);
            game.ReturnToTitle();
            yield return null;
            Assert.AreEqual(before + 1, game.Board.CountOn(Leaderboard.Today));

            // 結果画面を経た回も、題名に戻るときに重ねて記録しない。
            game.StartRun();
            game.tuning.resultDelay = 0f;
            Assert.IsTrue(game.Spill(100f, "test"));
            yield return null;
            Assert.IsNotNull(game.LastRun);
            game.Pause.Open();
            game.Pause.Quit();
            Assert.AreEqual(before + 2, game.Board.CountOn(Leaderboard.Today));
        }

        [UnityTest]
        public IEnumerator メニュー中は実況を始めず再開後に期限内の台詞だけ話す()
        {
            game.Announcer.Hush();
            SetHiddenField(game.Announcer, "busyUntil", Time.unscaledTime + 0.1f);
            SetHiddenField(game, "nextChatAt", Time.unscaledTime - 1f);
            string before = game.Announcer.LastGroup;
            game.Announcer.Say("ping_100", 3, 0f, 10f);
            game.Announcer.Say("warp", 1, 0f, 0.1f);
            game.Pause.Open();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsFalse(game.Announcer.Speaking);
            // 話し終わって雑談の条件がそろっても、メニュー中は新しく予約しない。
            SetHiddenField(game.Announcer, "busyUntil", -10f);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(before, game.Announcer.LastGroup);
            Assert.AreEqual(2, HiddenField<ICollection>(game.Announcer, "queue").Count);
            SetHiddenField(game, "nextChatAt", Time.unscaledTime + 100f);
            game.Pause.Close();
            yield return null;
            Assert.AreEqual("ping_100", game.Announcer.LastGroup);
            Assert.AreEqual(0, HiddenField<ICollection>(game.Announcer, "queue").Count);
        }

        [UnityTest]
        public IEnumerator メニュー中に無効化すると元の時間と視点入力に戻る()
        {
            Time.timeScale = 0.5f;
            game.Orbit.inputOff = true;
            game.Pause.Open();
            Assert.AreEqual(0f, Time.timeScale);
            game.enabled = false;
            Assert.IsFalse(game.Pause.Active);
            Assert.AreEqual(0.5f, Time.timeScale);
            Assert.IsTrue(game.Orbit.inputOff);
            game.Orbit.inputOff = false;
            game.enabled = true;
            game.Pause.Open();
            game.enabled = false;
            Assert.AreEqual(0.5f, Time.timeScale);
            Assert.IsFalse(game.Orbit.inputOff);
            game.enabled = true;
            yield return null;
        }

        [UnityTest]
        public IEnumerator メニューで音量と視点の速さを変えられる()
        {
            bool wasMuted = game.Muted;
            yield return Tap(Key.Escape);
            Assert.IsTrue(game.Pause.Active);
            yield return new WaitForSecondsRealtime(0.3f);

            Assert.AreEqual(PauseMenu.Steps, game.VolumeStep);
            Assert.IsTrue(game.Pause.Select(PauseMenu.Row.Volume));
            // 消音している間（自動の確認）は 0 から数える。消音していなければ、いちばん上のまま変わらない
            yield return Tap(Key.RightArrow);
            int expected = wasMuted ? 1 : PauseMenu.Steps;
            Assert.AreEqual(expected, game.VolumeStep);
            // 目盛りの3つめを押すと、その段階になる
            Rect row = game.Pause.RowRect(game.Pause.Selected);
            Assert.IsTrue(game.Pause.ClickAt(new Vector2(row.xMax - 104f - 294f + 3f * 30f - 8f, row.center.y)));
            Assert.AreEqual(3, game.VolumeStep);
            // 自動の確認（バッチ実行）では、音量を変えても音は出ない
            if (Application.isBatchMode) Assert.AreEqual(0f, AudioListener.volume);

            Assert.IsTrue(game.Pause.Select(PauseMenu.Row.LookSpeed));
            Assert.AreEqual(Game.DefaultLookStep, game.LookStep);
            Assert.AreEqual(1f, game.Orbit.lookScale, 0.001f);
            yield return Tap(Key.RightArrow);
            Assert.AreEqual(Game.DefaultLookStep + 1, game.LookStep);
            Assert.AreEqual(1.2f, game.Orbit.lookScale, 0.001f);

            // 変えた値を残さない
            game.SetVolumeStep(PauseMenu.Steps);
            game.SetLookStep(Game.DefaultLookStep);
            game.SetMuted(true, false);
            PlayerPrefs.DeleteKey("PingGame.Volume");
            PlayerPrefs.DeleteKey("PingGame.Look");
            PlayerPrefs.DeleteKey("PingGame.Muted");
            game.Pause.Close();
        }

        [UnityTest]
        public IEnumerator メニューのマウス操作は行を変えなくても放置時間を戻す()
        {
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                game.Pause.Open();
                SetHiddenField(game.Pause, "openedAt", Time.unscaledTime - 1f);
                Rect selected = game.Pause.RowRect(game.Pause.Selected);
                Vector2 onRow = new Vector2(selected.center.x * game.Ui.Scale, Screen.height - selected.center.y * game.Ui.Scale);
                Vector2 outside = new Vector2(0f, Screen.height);

                // 振動程度では放置時間が戻らない
                float old = Time.unscaledTime - 30f;
                SetHiddenField(game.Pause, "lastInputAt", old);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = onRow, delta = new Vector2(0.1f, 0f) });
                yield return null;
                Assert.AreEqual(old, HiddenField<float>(game.Pause, "lastInputAt"));

                // 選択中の行の上と行の外でも、十分な移動は操作とする
                InputSystem.QueueStateEvent(mouse, new MouseState { position = onRow, delta = new Vector2(2f, 0f) });
                yield return null;
                Assert.IsTrue(game.Pause.Active);
                Assert.AreEqual(0, game.Pause.Selected);
                Assert.Greater(HiddenField<float>(game.Pause, "lastInputAt"), old + 20f);
                old = Time.unscaledTime - 30f;
                SetHiddenField(game.Pause, "lastInputAt", old);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = outside, delta = new Vector2(2f, 0f) });
                yield return null;
                Assert.Greater(HiddenField<float>(game.Pause, "lastInputAt"), old + 20f);

                // 行の外ではどのボタンもメニューを実行せず、放置だけを防ぐ
                foreach (MouseButton button in new[] { MouseButton.Left, MouseButton.Right, MouseButton.Middle, MouseButton.Forward, MouseButton.Back })
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = outside });
                    yield return null;
                    old = Time.unscaledTime - 30f;
                    SetHiddenField(game.Pause, "lastInputAt", old);
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = outside }.WithButton(button));
                    yield return null;
                    Assert.IsTrue(game.Pause.Active, button.ToString());
                    Assert.Greater(HiddenField<float>(game.Pause, "lastInputAt"), old + 20f, button.ToString());
                }

                SetHiddenField(game.Pause, "lastInputAt", Time.unscaledTime - PauseMenu.IdleSeconds - 1f);
                yield return null;
                Assert.IsFalse(game.Pause.Active, "操作がなければ放置で閉じる");
                Assert.AreEqual(GameState.Title, game.State);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator メニューを直接閉じるかやめると視点入力が戻る()
        {
            yield return null;
            game.Pause.Open();
            Assert.IsTrue(game.Orbit.inputOff);
            game.Pause.Close();
            Assert.IsFalse(game.Pause.Active);
            Assert.IsFalse(game.Orbit.inputOff, "直接閉じたあとも視点入力が止まっている");
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);

            game.Pause.Open();
            Assert.IsTrue(game.Orbit.inputOff);
            game.Pause.Quit();
            Assert.IsFalse(game.Pause.Active);
            Assert.IsFalse(game.Orbit.inputOff, "直接やめたあとも視点入力が止まっている");
            Assert.AreEqual(GameState.Title, game.State);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
        }

        [UnityTest]
        public IEnumerator メニューを決定で閉じたフレームはゲームに入力を渡さない()
        {
            game.Pause.Open();
            SetHiddenField(game.Pause, "openedAt", Time.unscaledTime - 1f);
            float elapsed = game.Elapsed;
            Hold(Key.Space);
            yield return null;
            Assert.IsFalse(game.Pause.Active);
            Assert.IsFalse(game.Orbit.inputOff);
            Assert.AreEqual(elapsed, game.Elapsed, "閉じたフレームに時計が進んだ");
            Assert.AreEqual(0, game.Jumps);
            Hold();
            for (int i = 0; i < 3 && game.Elapsed <= elapsed; i++) yield return null;
            Assert.Greater(game.Elapsed, elapsed);
        }

        [UnityTest]
        public IEnumerator タッチは左半分のドラッグで体が動き右半分のドラッグで視点が回る()
        {
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                yield return null;
                Transform player = game.Player.transform;
                float startX = player.position.x;
                float yaw = game.Orbit.Yaw;

                // 左半分に置いた指を、右へつまみの半径いっぱいまで引く
                Vector2 left = new Vector2(Screen.width * 0.25f, Screen.height * 0.4f);
                TouchAt(screen, 1, TouchPhase.Began, left);
                yield return null;
                Assert.IsTrue(game.Touch.Used);
                Assert.IsTrue(game.Touch.StickActive);
                TouchAt(screen, 1, TouchPhase.Moved, left + new Vector2(Screen.height * TouchPad.StickRadius, 0f));
                yield return null;
                Assert.AreEqual(1f, game.Touch.Move.x, 0.02f);
                Assert.AreEqual(0f, game.Touch.Move.y, 0.02f);
                yield return WaitFor(() => player.position.x > startX + 1f, 3f, "左半分のドラッグで体が動かない");
                Assert.AreEqual(yaw, game.Orbit.Yaw, 0.01f, "移動の指で視点が回った");

                // 右半分に置いた2本目の指を、画面の幅の4分の1だけ横へなぞる
                Vector2 right = new Vector2(Screen.width * 0.75f, Screen.height * 0.5f);
                TouchAt(screen, 2, TouchPhase.Began, right);
                yield return null;
                TouchAt(screen, 2, TouchPhase.Moved, right + new Vector2(Screen.width * 0.25f, 0f));
                yield return null;
                Assert.AreEqual(TouchPad.DegreesPerWidth * 0.25f * game.Orbit.lookScale, Mathf.DeltaAngle(yaw, game.Orbit.Yaw), 1f);
                Assert.IsTrue(game.Touch.StickActive, "視点の指で移動のつまみが外れた");

                // 指を放すと、つまみは戻る
                TouchAt(screen, 1, TouchPhase.Ended, left);
                TouchAt(screen, 2, TouchPhase.Ended, right);
                yield return null;
                Assert.IsFalse(game.Touch.StickActive);
                Assert.AreEqual(Vector2.zero, game.Touch.Move);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
            }
        }

        [UnityTest]
        public IEnumerator 題名で画面に触れると始まりその指は移動に使われない()
        {
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                game.ReturnToTitle();
                yield return null;
                Assert.AreEqual(GameState.Title, game.State);
                Vector2 at = new Vector2(Screen.width * 0.2f, Screen.height * 0.3f);
                TouchAt(screen, 1, TouchPhase.Began, at);
                yield return null;
                AssertNewRun(false);

                // 始めるのに使った指を置いたまま動かしても、体は動かない
                TouchAt(screen, 1, TouchPhase.Moved, at + new Vector2(Screen.height * 0.2f, 0f));
                for (int i = 0; i < 3; i++) yield return null;
                Assert.AreEqual(GameState.Playing, game.State, "置いたままの指でやり直しになった");
                Assert.IsFalse(game.Touch.StickActive);
                Assert.AreEqual(Vector2.zero, game.Touch.Move);
                TouchAt(screen, 1, TouchPhase.Ended, at);
                yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
            }
        }

        [UnityTest]
        public IEnumerator タッチではメニューのボタンで開き行に触れて閉じる()
        {
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                yield return null;
                Assert.IsFalse(game.TouchMenuShown, "キーボードで遊んでいる人にタッチ用のボタンが出ている");

                // 1回触れると、タッチで遊んでいると分かってボタンが出る
                Vector2 anywhere = new Vector2(Screen.width * 0.8f, Screen.height * 0.3f);
                TouchAt(screen, 1, TouchPhase.Began, anywhere);
                yield return null;
                TouchAt(screen, 1, TouchPhase.Ended, anywhere);
                yield return null;
                Assert.IsTrue(game.TouchMenuShown);
                Assert.IsFalse(game.Pause.Active);

                TouchAt(screen, 2, TouchPhase.Began, OnScreen(TouchPad.MenuButton(game.Ui.Width, false).center));
                yield return null;
                Assert.IsTrue(game.Pause.Active, "メニューのボタンに触れても開かない");
                Assert.IsFalse(game.Touch.StickActive);
                TouchAt(screen, 2, TouchPhase.Ended, OnScreen(TouchPad.MenuButton(game.Ui.Width, false).center));
                yield return null;

                // 行の外に触れても閉じない。RESUME の行に触れると続きに戻る
                SetHiddenField(game.Pause, "openedAt", Time.unscaledTime - 1f);
                TouchAt(screen, 3, TouchPhase.Began, new Vector2(4f, 4f));
                yield return null;
                TouchAt(screen, 3, TouchPhase.Ended, new Vector2(4f, 4f));
                yield return null;
                Assert.IsTrue(game.Pause.Active);
                Vector2 resume = OnScreen(game.Pause.RowRect(0).center);
                TouchAt(screen, 4, TouchPhase.Began, resume);
                yield return null;
                Assert.IsFalse(game.Pause.Active, "RESUME の行に触れても閉じない");
                Assert.AreEqual(GameState.Playing, game.State);
                TouchAt(screen, 4, TouchPhase.Ended, resume);
                yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
            }
        }

        [UnityTest]
        public IEnumerator 名前入力のキーは触れても押せ決定してもやり直しにならない()
        {
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                game.askName = true;
                Place(game.TargetPoint + Vector3.up * 0.9f);
                yield return WaitFor(() => game.Level == 1, 1f, "席に着いても届いたことにならない");
                yield return WaitFor(() => game.Spill(100f, "test"), 5f, "届けたあと、こぼせるようにならない");
                yield return WaitFor(() => game.Names.Active, 6f, "順位表に入ったのに名前を聞かれない");
                // 開いた直後は、連打していた入力を拾わない作りなので、少し待ってから触れる
                yield return new WaitForSecondsRealtime(0.35f);

                Vector2 key = OnScreen(game.Names.CenterOf("G"));
                TouchAt(screen, 1, TouchPhase.Began, key);
                yield return null;
                TouchAt(screen, 1, TouchPhase.Ended, key);
                for (int i = 0; i < 2; i++) yield return null;
                Assert.AreEqual("G", game.Names.Text, "触れたキーが入らない");

                Vector2 ok = OnScreen(game.Names.CenterOf("OK"));
                TouchAt(screen, 2, TouchPhase.Began, ok);
                for (int i = 0; i < 2; i++) yield return null;
                Assert.IsFalse(game.Names.Active);
                Assert.AreEqual(GameState.Over, game.State, "名前を決めた指でやり直しになった");
                TouchAt(screen, 2, TouchPhase.Ended, ok);
                yield return null;
                Assert.AreEqual(GameState.Over, game.State);
                Assert.AreEqual("G", game.Board.Top(Leaderboard.Today, 5)[0].name);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
            }
        }

        static void TouchAt(Touchscreen screen, int id, TouchPhase phase, Vector2 position)
        {
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = position });
        }

        // UIの座標（左上が原点）を、画面の座標（左下が原点）へ直す
        Vector2 OnScreen(Vector2 ui)
        {
            return new Vector2(ui.x * game.Ui.Scale, Screen.height - ui.y * game.Ui.Scale);
        }

        static void InvokeUpdate(Game owner)
        {
            MethodInfo method = typeof(Game).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new AssertionException("Missing method: Game.Update");
            method.Invoke(owner, null);
        }

        static T HiddenField<T>(object owner, string name)
        {
            FieldInfo field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new AssertionException($"Missing field: {owner.GetType().Name}.{name}");
            return (T)field.GetValue(owner);
        }

        static void SetHiddenField(object owner, string name, object value)
        {
            FieldInfo field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new AssertionException($"Missing field: {owner.GetType().Name}.{name}");
            field.SetValue(owner, value);
        }

        static void SetHiddenProperty(object owner, string name, object value)
        {
            PropertyInfo property = owner.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new AssertionException($"Missing property: {owner.GetType().Name}.{name}");
            property.SetValue(owner, value);
        }

        // キーを1回押して離す（時間を止めている間も使えるよう、フレームで待つ）
        IEnumerator Tap(Key key)
        {
            Hold(key);
            yield return null;
            yield return null;
            Hold();
            yield return null;
        }

        void Hold(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

        void Place(Vector3 position)
        {
            Rigidbody body = game.Player.GetComponent<Rigidbody>();
            body.position = position;
            game.Player.transform.position = position;
        }

        static IEnumerator WaitUntilTime(float time)
        {
            while (Time.time < time) yield return null;
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float timeout, string message)
        {
            float limit = Time.time + timeout;
            while (!condition())
            {
                if (Time.time > limit) Assert.Fail(message);
                yield return null;
            }
        }
    }
}
