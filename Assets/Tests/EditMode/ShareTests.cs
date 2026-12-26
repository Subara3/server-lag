using NUnit.Framework;

namespace PingGame.Tests
{
    public class ShareTests
    {
        [Test]
        public void リンクに記録を付けて読み戻せる()
        {
            string link = ShareLink.Build("https://example.com/game/", 640, 87.46f);
            Assert.AreEqual("https://example.com/game/?p=640&t=87.5", link);
            Assert.IsTrue(ShareLink.TryParse(link, out int ping, out float seconds));
            Assert.AreEqual(640, ping);
            Assert.AreEqual(87.5f, seconds, 0.001f);
        }

        [Test]
        public void 記録が付いていないアドレスやおかしな値は受け取らない()
        {
            Assert.IsFalse(ShareLink.TryParse("https://example.com/game/", out _, out _));
            Assert.IsFalse(ShareLink.TryParse("https://example.com/game/?p=640", out _, out _));
            Assert.IsFalse(ShareLink.TryParse("https://example.com/game/?p=99999&t=1.0", out _, out _));
            Assert.IsFalse(ShareLink.TryParse("https://example.com/game/?p=-5&t=1.0", out _, out _));
            Assert.IsFalse(ShareLink.TryParse("", out _, out _));

            Assert.AreEqual("https://example.com/game/", ShareLink.BaseOf("https://example.com/game/?p=640&t=87.5#top"));
            Assert.AreEqual("https://example.com/game/", ShareLink.BaseOf("https://example.com/game/"));
            Assert.AreEqual("", ShareLink.BaseOf("file:///C:/game/index.html"));
            Assert.AreEqual("", ShareLink.BaseOf(""));
        }

        [Test]
        public void QRコードは長さに合った大きさで隅の目印がつく()
        {
            // 14バイトまでは型番1（21マス）、それを超えると大きくなる
            Assert.AreEqual(21, QrCode.Encode("hello").GetLength(0));
            bool[,] code = QrCode.Encode("https://example.com/ping-game/?p=640&t=87.5");
            int size = code.GetLength(0);
            Assert.AreEqual(33, size);

            // 3つの隅に、黒い枠・白い輪・黒い中心の目印がある
            foreach ((int row, int col) in new[] { (0, 0), (0, size - 7), (size - 7, 0) })
            {
                Assert.IsTrue(code[row, col], "枠が黒くない");
                Assert.IsFalse(code[row + 1, col + 1], "輪が白くない");
                Assert.IsTrue(code[row + 3, col + 3], "中心が黒くない");
            }
            Assert.IsNull(QrCode.Encode(new string('a', QrCode.MaxBytes + 1)), "入らない長さなのに作られた");
            Assert.IsNotNull(QrCode.Encode(new string('a', QrCode.MaxBytes)));
        }
    }
}
