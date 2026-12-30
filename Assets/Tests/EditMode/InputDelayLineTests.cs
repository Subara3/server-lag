using NUnit.Framework;
using UnityEngine;

namespace PingGame.Tests
{
    public class InputDelayLineTests
    {
        static readonly Vector2 Up = new Vector2(0f, 1f);
        static readonly Vector2 Right = new Vector2(1f, 0f);

        [Test]
        public void 何も押していなければ止まったまま()
        {
            var line = new InputDelayLine();
            Assert.AreEqual(Vector2.zero, line.Sample(5f, 0.3f));
        }

        [Test]
        public void 入力はping分たつまで反映されない()
        {
            var line = new InputDelayLine();
            line.Record(1.0f, Up);

            Assert.AreEqual(Vector2.zero, line.Sample(1.29f, 0.3f));
            Assert.AreEqual(Up, line.Sample(1.31f, 0.3f));
        }

        [Test]
        public void 離した入力もping分遅れて止まる()
        {
            var line = new InputDelayLine();
            line.Record(1.0f, Up);
            line.Record(1.5f, Vector2.zero);

            Assert.AreEqual(Up, line.Sample(1.7f, 0.3f));
            Assert.AreEqual(Vector2.zero, line.Sample(1.81f, 0.3f));
        }

        [Test]
        public void 同じ入力が続く間は記録を増やさない()
        {
            var line = new InputDelayLine();
            line.Record(1.0f, Up);
            line.Record(1.1f, Up);
            line.Record(1.2f, Up);

            Assert.AreEqual(2, line.Count);
        }

        [Test]
        public void 届き終わった入力は捨てる()
        {
            var line = new InputDelayLine();
            line.Record(1.0f, Up);
            line.Record(1.1f, Right);
            line.Record(1.2f, Up);
            line.Sample(10f, 0.3f);

            Assert.AreEqual(1, line.Count);
            Assert.AreEqual(Up, line[0].Dir);
        }

        [Test]
        public void pingが急に増えたら直前の入力を続ける()
        {
            var line = new InputDelayLine();
            line.Record(1.0f, Up);
            Assert.AreEqual(Up, line.Sample(1.1f, 0.02f));

            // 遅延が0.02秒から0.5秒になり、0.6秒時点（まだ押す前）を指すことになっても止まらない
            Assert.AreEqual(Up, line.Sample(1.1f, 0.5f));
        }

        [Test]
        public void 手元の位置はまだ届いていない入力の合計()
        {
            var line = new InputDelayLine();
            line.Record(1.0f, Up);
            line.Record(1.2f, Right);

            // 1.3秒の時点で遅延0.5秒：上が0.2秒ぶん、右が0.1秒ぶん、まだ届いていない
            Vector2 pending = line.Pending(1.3f, 0.5f);
            Assert.AreEqual(0.1f, pending.x, 1e-4f);
            Assert.AreEqual(0.2f, pending.y, 1e-4f);
        }

        [Test]
        public void 押し続けている間の手元の位置はping分だけ先()
        {
            var line = new InputDelayLine();
            line.Record(1.0f, Up);
            line.Sample(5f, 0.4f);

            Vector2 pending = line.Pending(5f, 0.4f);
            Assert.AreEqual(0f, pending.x, 1e-4f);
            Assert.AreEqual(0.4f, pending.y, 1e-4f);
        }

        [Test]
        public void 道筋は向きが変わった場所で曲がり手元の位置で終わる()
        {
            var line = new InputDelayLine();
            line.Record(1.0f, Up);
            line.Record(1.2f, Right);

            var points = new System.Collections.Generic.List<Vector2>();
            line.Trace(1.3f, 0.5f, points);
            Assert.AreEqual(Vector2.zero, points[0]);
            Assert.AreEqual(0f, (points[^2] - new Vector2(0f, 0.2f)).magnitude, 1e-4f, "曲がり角の場所が違う");
            Assert.AreEqual(0f, (points[^1] - line.Pending(1.3f, 0.5f)).magnitude, 1e-4f, "末尾が手元の位置と違う");
        }
    }
}
