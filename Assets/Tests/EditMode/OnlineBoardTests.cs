using NUnit.Framework;
using UnityEngine;

namespace PingGame.Tests
{
    public class OnlineBoardTests
    {
        [Test]
        public void ページと同じ場所のランキングを指す()
        {
            const string Expected = "https://example.com/server-lag/api/ranking.php";
            Assert.AreEqual(Expected, OnlineBoard.UrlFor("https://example.com/server-lag/"));
            Assert.AreEqual(Expected, OnlineBoard.UrlFor("https://example.com/server-lag/index.html?p=640&t=87.5"));
            Assert.AreEqual("https://example.com/api/ranking.php", OnlineBoard.UrlFor("https://example.com"));
            Assert.AreEqual("", OnlineBoard.UrlFor(""), "Windows版では使わない");
            Assert.AreEqual("", OnlineBoard.UrlFor("file:///C:/game/index.html"));
        }

        [Test]
        public void 返事を読み断られたときや別のページが返ったときはnullになる()
        {
            OnlineBoard.Reply reply = OnlineBoard.Parse(
                "{\"ok\":true,\"number\":7,\"rank\":2,\"count\":9,\"top\":[{\"number\":3,\"ping\":640,\"seconds\":50.25}]}");
            Assert.AreEqual(2, reply.rank);
            Assert.AreEqual(640, reply.top[0].ping);
            Assert.AreEqual(50.25f, reply.top[0].seconds, 0.001f);
            Assert.IsNull(OnlineBoard.Parse("{\"ok\":false,\"error\":\"too_fast\"}"));
            Assert.IsNull(OnlineBoard.Parse("<!DOCTYPE html><html></html>"));
            Assert.IsNull(OnlineBoard.Parse(""));
        }

        [Test]
        public void サーバーの判定と同じ制限時間である()
        {
            Assert.AreEqual(OnlineBoard.RankedTimeLimit, new GameTuning().timeLimit);
        }
    }
}
