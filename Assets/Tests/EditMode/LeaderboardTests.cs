using NUnit.Framework;

namespace PingGame.Tests
{
    public class LeaderboardTests
    {
        static RunRecord Run(int ping, float seconds, string date = "2026-12-25", int crashes = 0)
        {
            return new RunRecord { ping = ping, seconds = seconds, crashes = crashes, date = date };
        }

        [Test]
        public void 届けたpingが高いほうが上()
        {
            Leaderboard board = new Leaderboard();
            Assert.AreEqual(1, board.Add(Run(300, 50f)));
            Assert.AreEqual(1, board.Add(Run(640, 90f)));
            Assert.AreEqual(3, board.Add(Run(100, 10f)));
        }

        [Test]
        public void 全部届けた人どうしは早いほうが上()
        {
            Leaderboard board = new Leaderboard();
            RunRecord slow = Run(999, 110f);
            RunRecord fast = Run(999, 84.5f);
            board.Add(slow);
            Assert.AreEqual(1, board.Add(fast));
            Assert.AreEqual(2, board.RankOf(slow));
        }

        [Test]
        public void 順位は同じ日の中でつける()
        {
            Leaderboard board = new Leaderboard();
            board.Add(Run(999, 80f, "2026-12-24"));
            Assert.AreEqual(1, board.Add(Run(200, 40f, "2026-12-25")));
            Assert.AreEqual(1, board.CountOn("2026-12-25"));
            Assert.AreEqual(1, board.Top("2026-12-25", 5).Count);
        }

        [Test]
        public void 通し番号は足した順につく()
        {
            Leaderboard board = new Leaderboard();
            RunRecord first = Run(100, 20f);
            RunRecord second = Run(999, 80f);
            board.Add(first);
            board.Add(second);
            Assert.AreEqual(1, first.number);
            Assert.AreEqual(2, second.number);
            Assert.AreSame(second, board.Top("2026-12-25", 5)[0]);
        }
    }
}
