using NUnit.Framework;
using UnityEngine;

namespace PingGame.Tests
{
    public class AudienceTests
    {
        const string Today = "2026-12-25";

        [Test]
        public void 観客画面は設定がなければ無効で明示すれば有効()
        {
            Assert.IsFalse(BoothConfig.Parse("{}").audienceScreen);
            Assert.IsFalse(BoothConfig.Parse("{\"audienceScreen\":false}").audienceScreen);
            Assert.IsTrue(BoothConfig.Parse("{\"audienceScreen\":true}").audienceScreen);
        }

        static RunRecord Run(int ping, float seconds, string name = "", string date = Today, int crashes = 0)
        {
            return new RunRecord { ping = ping, seconds = seconds, name = name, date = date, crashes = crashes };
        }

        static AudienceState Playing(Leaderboard board, int clearedPing, float lastDeliveryTime = 30f, int crashes = 0)
        {
            return AudienceState.Build(board, Today, GameState.Playing, false, false, 500, clearedPing,
                lastDeliveryTime, crashes, 73.5f, 60.2f, 3, null, 0);
        }

        [Test]
        public void 次に超える相手は途中の一番下の未達成者()
        {
            Leaderboard board = new Leaderboard();
            board.Add(Run(100, 10f, "LOW"));
            board.Add(Run(400, 40f, "TOP"));
            board.Add(Run(300, 30f, "MID"));

            AudienceState view = Playing(board, 200);
            Assert.AreEqual("NEXT TO BEAT: MID - PING 300", view.nextToBeat);
            Assert.AreEqual("playing", view.mode);
            Assert.AreEqual(500, view.ping);
            Assert.AreEqual(73.5f, view.drink);
            Assert.AreEqual(61, view.seconds);
            Assert.AreEqual(3, view.deliveries);
        }

        [Test]
        public void 一位だけが残れば一位を示し全員を超えれば新記録()
        {
            Leaderboard board = new Leaderboard();
            board.Add(Run(400, 40f, "ANA"));
            board.Add(Run(100, 10f, "BOB"));
            Assert.AreEqual("NEXT TO BEAT: ANA - PING 400", Playing(board, 300).nextToBeat);
            Assert.AreEqual("NEW BEST TODAY", Playing(board, 500).nextToBeat);
        }

        [Test]
        public void 記録がなければ最初の回()
        {
            AudienceState view = Playing(new Leaderboard(), 0);
            Assert.AreEqual("FIRST RUN OF THE DAY", view.nextToBeat);
            Assert.AreEqual(0, view.runsToday);
            Assert.IsEmpty(view.rows);
        }

        [Test]
        public void 別の日の記録は今日の回数にも相手にも入らない()
        {
            Leaderboard board = new Leaderboard();
            board.Add(Run(999, 20f, "OLD", "2026-12-24"));
            AudienceState view = Playing(board, 0);
            Assert.AreEqual("FIRST RUN OF THE DAY", view.nextToBeat);
            Assert.AreEqual(0, view.runsToday);
            Assert.IsEmpty(view.rows);
        }

        [Test]
        public void 同じpingは速さと衝突回数で超えたか決まる()
        {
            Leaderboard board = new Leaderboard();
            board.Add(Run(400, 30f, "ANA", crashes: 1));
            Assert.AreEqual("NEW BEST TODAY", Playing(board, 400, 29f, 99).nextToBeat);
            Assert.AreEqual("NEXT TO BEAT: ANA - PING 400", Playing(board, 400, 31f).nextToBeat);
            Assert.AreEqual("NEXT TO BEAT: ANA - PING 400", Playing(board, 400, crashes: 1).nextToBeat);
            Assert.AreEqual("NEW BEST TODAY", Playing(board, 400).nextToBeat);
        }

        [Test]
        public void 表示外の記録も相手に含め順位表は元の順序を変えずに並べる()
        {
            Leaderboard board = new Leaderboard();
            for (int i = 1; i <= 10; i++) board.Add(Run(i * 100, i, "R" + i));
            board.records.Reverse();
            RunRecord first = board.records[0];

            AudienceState view = Playing(board, 150);
            Assert.AreEqual("NEXT TO BEAT: R2 - PING 200", view.nextToBeat);
            Assert.AreEqual(10, view.runsToday);
            Assert.AreEqual(8, view.rows.Length);
            Assert.AreEqual(1, view.rows[0].place);
            Assert.AreEqual("R10", view.rows[0].name);
            Assert.AreEqual(1000, view.rows[0].ping);
            Assert.AreEqual(10f, view.rows[0].seconds);
            Assert.AreEqual(8, view.rows[7].place);
            Assert.AreEqual("R3", view.rows[7].name);
            Assert.AreSame(first, board.records[0]);
        }

        [Test]
        public void お手本と題名は数値と相手を見せない()
        {
            Leaderboard board = new Leaderboard();
            board.Add(Run(400, 30f, "ANA"));
            foreach (GameState state in new[] { GameState.Title, GameState.Playing, GameState.Over })
            {
                AudienceState view = AudienceState.Build(board, Today, state, true, true, 999, 400,
                    30f, 2, 80f, 45f, 4, board.records[0], 1);
                Assert.AreEqual("idle", view.mode);
                Assert.IsTrue(view.paused);
                Assert.AreEqual(0, view.ping);
                Assert.AreEqual(0f, view.drink);
                Assert.AreEqual(0, view.seconds);
                Assert.AreEqual(0, view.deliveries);
                Assert.AreEqual(0, view.resultRank);
                Assert.IsEmpty(view.rankName);
                Assert.IsEmpty(view.nextToBeat);
                Assert.AreEqual(1, view.runsToday);
            }
            AudienceState title = AudienceState.Build(board, Today, GameState.Title, false, false, 999, 400,
                30f, 2, 80f, 45f, 4, null, 1);
            Assert.AreEqual("idle", title.mode);
            Assert.AreEqual(0, title.ping);
            Assert.IsEmpty(title.nextToBeat);
        }

        [Test]
        public void 直前の記録だけを次の回まで強調する()
        {
            Leaderboard board = new Leaderboard();
            board.Add(Run(400, 40f, "TOP"));
            RunRecord last = Run(200, 30f);
            board.Add(last);
            AudienceState title = AudienceState.Build(board, Today, GameState.Title, false, false, 0, 0,
                0f, 0, 0f, 0f, 0, last, 2);
            Assert.IsFalse(title.rows[0].highlighted);
            Assert.IsTrue(title.rows[1].highlighted);
            Assert.AreEqual("#2", title.rows[1].name);
            AudienceState copy = AudienceState.Build(board, Today, GameState.Title, false, false, 0, 0,
                0f, 0, 0f, 0f, 0, new RunRecord { number = last.number }, 2);
            Assert.IsTrue(copy.rows[1].highlighted);
            AudienceState next = Playing(board, 0);
            Assert.IsFalse(next.rows[0].highlighted);
            Assert.IsFalse(next.rows[1].highlighted);
        }

        [Test]
        public void 結果は途中の値でなく最後の記録を使う()
        {
            Leaderboard board = new Leaderboard();
            RunRecord last = Run(400, 30f, "ANA");
            board.Add(last);
            AudienceState view = AudienceState.Build(board, Today, GameState.Over, false, true, 999, 800,
                70f, 5, 23f, 42f, 8, last, 1);
            Assert.AreEqual("result", view.mode);
            Assert.IsTrue(view.paused);
            Assert.AreEqual(400, view.ping);
            Assert.AreEqual(Hud.RankName(400), view.rankName);
            Assert.AreEqual(1, view.resultRank);
            Assert.AreEqual(1, view.runsToday);
            Assert.IsEmpty(view.nextToBeat);
        }

        [Test]
        public void 結果の記録がまだなければ値を作らない()
        {
            AudienceState view = AudienceState.Build(new Leaderboard(), Today, GameState.Over, false, false, 999, 800,
                70f, 5, 23f, 42f, 8, null, 1);
            Assert.AreEqual("result", view.mode);
            Assert.AreEqual(0, view.ping);
            Assert.AreEqual(0, view.resultRank);
            Assert.IsEmpty(view.rankName);
        }

        [Test]
        public void 飲み物と残り時間は範囲に収める()
        {
            AudienceState high = AudienceState.Build(null, Today, GameState.Playing, false, false, 20, 0,
                0f, 0, 101f, -0.5f, 0, null, 0);
            Assert.AreEqual(100f, high.drink);
            Assert.AreEqual(0, high.seconds);
            Assert.AreEqual("FIRST RUN OF THE DAY", high.nextToBeat);
            AudienceState low = AudienceState.Build(null, Today, GameState.Playing, false, false, 20, 0,
                0f, 0, -1f, 0.1f, 0, null, 0);
            Assert.AreEqual(0f, low.drink);
            Assert.AreEqual(1, low.seconds);
        }

        [Test]
        public void 記号を含む名前と状態はjsonの往復で残る()
        {
            Leaderboard board = new Leaderboard();
            board.Add(Run(400, 30.5f, "A<\"B"));
            AudienceState view = Playing(board, 200);
            AudienceState copy = JsonUtility.FromJson<AudienceState>(JsonUtility.ToJson(view));
            Assert.AreEqual(view.mode, copy.mode);
            Assert.AreEqual(view.ping, copy.ping);
            Assert.AreEqual(view.drink, copy.drink);
            Assert.AreEqual(view.seconds, copy.seconds);
            Assert.AreEqual(view.deliveries, copy.deliveries);
            Assert.AreEqual(view.runsToday, copy.runsToday);
            Assert.AreEqual("NEXT TO BEAT: A<\"B - PING 400", copy.nextToBeat);
            Assert.AreEqual(1, copy.rows.Length);
            Assert.AreEqual("A<\"B", copy.rows[0].name);
            Assert.AreEqual(1, copy.rows[0].place);
            Assert.AreEqual(400, copy.rows[0].ping);
            Assert.AreEqual(30.5f, copy.rows[0].seconds);
            AudienceState result = AudienceState.Build(board, Today, GameState.Over, false, true, 0, 0,
                0f, 0, 0f, 0f, 0, board.records[0], 1);
            AudienceState resultCopy = JsonUtility.FromJson<AudienceState>(JsonUtility.ToJson(result));
            Assert.IsTrue(resultCopy.paused);
            Assert.AreEqual("result", resultCopy.mode);
            Assert.AreEqual(result.rankName, resultCopy.rankName);
            Assert.AreEqual(1, resultCopy.resultRank);
            Assert.IsTrue(resultCopy.rows[0].highlighted);
        }
    }
}
