using NUnit.Framework;

namespace PingGame.Tests
{
    public class BoothTests
    {
        [Test]
        public void 設定は大文字にそろえ長すぎる値や範囲外の値を整える()
        {
            BoothConfig config = BoothConfig.Parse(
                "{\"eventName\":\"  Sky Cup 2027 \",\"sponsors\":[\"Acme Keyboards\",\"\",\"a very very very long sponsor name that does not fit\"]," +
                "\"shareUrl\":\"https://example.com/game/?p=1\",\"timeLimit\":999,\"idleReturnSeconds\":1}");
            Assert.IsNotNull(config);
            Assert.AreEqual("SKY CUP 2027", config.eventName);
            Assert.AreEqual(2, config.sponsors.Length, "空の名前は捨てる");
            Assert.AreEqual("ACME KEYBOARDS", config.sponsors[0]);
            Assert.LessOrEqual(config.sponsors[1].Length, BoothConfig.MaxSponsorLength);
            Assert.AreEqual("https://example.com/game/", config.shareUrl, "アドレスの ? 以降は落とす");
            Assert.AreEqual(170f, config.timeLimit, "1回は3分未満に収める");
            Assert.AreEqual(10f, config.idleReturnSeconds);
        }

        [Test]
        public void 実況と名前入力は書かなければ有効で設定で切れる()
        {
            BoothConfig config = BoothConfig.Parse("{\"eventName\":\"x\"}");
            Assert.IsTrue(config.commentary);
            Assert.IsTrue(config.nameEntry);
            Assert.IsTrue(config.mischief);
            Assert.AreEqual("", config.rankingUrl);
            // ランキングの宛先は https:// で始まるものだけ通す
            Assert.AreEqual("https://example.com/server-lag/api/ranking.php",
                BoothConfig.Parse("{\"rankingUrl\":\" https://example.com/server-lag/api/ranking.php \"}").rankingUrl);
            Assert.AreEqual("", BoothConfig.Parse("{\"rankingUrl\":\"http://example.com/api/ranking.php\"}").rankingUrl);
            Assert.AreEqual("", BoothConfig.Parse("{\"rankingUrl\":\"javascript:alert(1)\"}").rankingUrl);
            Assert.AreEqual("", BoothConfig.Parse("{\"rankingUrl\":\"https://example.com/a b\"}").rankingUrl);
            config = BoothConfig.Parse("{\"commentary\":false,\"nameEntry\":false,\"mischief\":false}");
            Assert.IsFalse(config.commentary);
            Assert.IsFalse(config.nameEntry);
            Assert.IsFalse(config.mischief);
        }

        [Test]
        public void 名前は英大文字と数字の6文字までにそろえ出せない言葉は断る()
        {
            Assert.AreEqual("LAG9", NameEntry.Clean("lag_9!"));
            Assert.AreEqual("ABCDEF", NameEntry.Clean("abcdefgh"));
            Assert.AreEqual("", NameEntry.Clean(""));
            Assert.AreEqual("", NameEntry.Clean(null));
            Assert.AreEqual("", NameEntry.Clean("5h1t"), "数字に置き換えた言葉も断る");
            Assert.AreEqual("SHIFT", NameEntry.Clean("shift"), "似ているだけの言葉は通す");
        }

        [Test]
        public void 名前は順位表のファイルに残り古い記録は名前なしで読める()
        {
            Leaderboard board = new Leaderboard();
            board.Add(new RunRecord { ping = 100, seconds = 20f, date = "2027-01-01", name = "LAG" });
            Leaderboard loaded = UnityEngine.JsonUtility.FromJson<Leaderboard>(UnityEngine.JsonUtility.ToJson(board));
            Assert.AreEqual("LAG", loaded.records[0].name);
            // 名前の項目が無い、前の版のファイル
            loaded = UnityEngine.JsonUtility.FromJson<Leaderboard>("{\"records\":[{\"number\":1,\"ping\":60,\"seconds\":9.5,\"date\":\"2026-12-26\"}],\"lastNumber\":1}");
            Assert.IsTrue(string.IsNullOrEmpty(loaded.records[0].name));
            Assert.AreEqual(60, loaded.records[0].ping);
        }

        [Test]
        public void 実況の台詞は組ごとに番号つきのファイル名になる()
        {
            Assert.AreEqual("crash", Announcer.FileName("crash", 0));
            Assert.AreEqual("crash_3", Announcer.FileName("crash", 2));
            foreach (System.Collections.Generic.KeyValuePair<string, string[]> group in Announcer.Lines)
            {
                Assert.Greater(group.Value.Length, 0, group.Key);
            }
        }

        [Test]
        public void 看板の画像は安全な名前のものだけ残す()
        {
            BoothConfig config = BoothConfig.Parse(
                "{\"adImages\":[\"ads/wide1.png\",\"../secret.png\",\"http://example.com/a.png\",\"ads/logo.JPG\",\"ads/run.exe\",\" ads/pad.png \"]," +
                "\"bannerImages\":[\"/etc/x.png\",\"ads/tall_1.jpeg\"]}");
            Assert.AreEqual(new[] { "ads/wide1.png", "ads/logo.JPG", "ads/pad.png" }, config.adImages);
            Assert.AreEqual(new[] { "ads/tall_1.jpeg" }, config.bannerImages);
            Assert.IsEmpty(BoothConfig.Parse("{}").adImages);
        }

        [Test]
        public void スポンサーの名前から看板の中身を作る()
        {
            Ads.Ad[] ads = Ads.FromNames(new[] { "ACME KEYS", "NIMBUS" }, "SKY CUP");
            Assert.AreEqual(2, ads.Length);
            Assert.AreEqual("ACME KEYS", ads[0].brand);
            Assert.AreEqual("SKY CUP", ads[1].small);
            Assert.AreEqual(Ads.Motif.Initial, ads[0].motif);
        }

        [Test]
        public void 空の設定は何も変えない値になる()
        {
            BoothConfig config = BoothConfig.Parse("{}");
            Assert.IsNotNull(config);
            Assert.AreEqual("", config.eventName);
            Assert.AreEqual(0, config.sponsors.Length);
            Assert.AreEqual("", config.shareUrl);
            Assert.AreEqual(0f, config.timeLimit);
            Assert.AreEqual(1f, config.volume, "音量を書かなければ、そのままの大きさ");
            Assert.IsFalse(config.muteDemo);
            Assert.AreEqual(0f, BoothConfig.Parse("{\"volume\":-3}").volume);
            Assert.IsNull(BoothConfig.Parse(""));
            Assert.IsNull(BoothConfig.Parse("this is not json"));
        }

        [Test]
        public void その日のまとめは回数と平均の長さと段階ごとの分布を出す()
        {
            int[] pings = { 20, 60, 100 };
            Leaderboard board = new Leaderboard();
            board.Add(new RunRecord { ping = 0, duration = 10f, date = "2027-01-10" });
            board.Add(new RunRecord { ping = 60, duration = 50f, date = "2027-01-10" });
            board.Add(new RunRecord { ping = 60, duration = 60f, date = "2027-01-10" });
            board.Add(new RunRecord { ping = 100, duration = 0f, date = "2027-01-10" });   // 長さの分からない古い記録
            board.Add(new RunRecord { ping = 100, duration = 99f, date = "2027-01-09" });  // 別の日

            Leaderboard.DayStats stats = board.StatsOn("2027-01-10", pings);
            Assert.AreEqual(4, stats.runs);
            Assert.AreEqual(40f, stats.averageDuration, 0.001f);
            Assert.AreEqual(new[] { 1, 0, 2, 1 }, stats.byLevel);
            Assert.AreEqual(2, stats.peak);
        }

        [Test]
        public void 視点の速さは段階ごとに決まり範囲の外は端に丸める()
        {
            // 初期の段階は、これまでと同じ速さ（1倍）
            Assert.AreEqual(1f, Game.LookScaleOf(Game.DefaultLookStep), 0.0001f);
            Assert.AreEqual(0.4f, Game.LookScaleOf(1), 0.0001f);
            Assert.AreEqual(2.2f, Game.LookScaleOf(PauseMenu.Steps), 0.0001f);
            // 段階が上がると必ず速くなる
            for (int step = 2; step <= PauseMenu.Steps; step++)
            {
                Assert.Greater(Game.LookScaleOf(step), Game.LookScaleOf(step - 1));
            }
            // 保存された値が壊れていても、止まったり速すぎたりしない
            Assert.AreEqual(Game.LookScaleOf(1), Game.LookScaleOf(0), 0.0001f);
            Assert.AreEqual(Game.LookScaleOf(1), Game.LookScaleOf(-5), 0.0001f);
            Assert.AreEqual(Game.LookScaleOf(PauseMenu.Steps), Game.LookScaleOf(99), 0.0001f);
        }
    }
}
