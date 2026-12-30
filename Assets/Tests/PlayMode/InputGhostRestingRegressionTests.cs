using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PingGame.Tests
{
    public class InputGhostRestingRegressionTests
    {
        Game game;
        GameObject cameraObject;
        Vector2 command;
        float volume, capture, scale, fixedStep;
        bool audioPause, persist;
        Random.State randomState;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            volume = AudioListener.volume;
            audioPause = AudioListener.pause;
            persist = Leaderboard.Persist;
            capture = Time.captureDeltaTime;
            scale = Time.timeScale;
            fixedStep = Time.fixedDeltaTime;
            randomState = Random.state;
            AudioListener.pause = true;
            AudioListener.volume = 0f;
            Leaderboard.Persist = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            Time.captureDeltaTime = 0.02f;
            Random.InitState(201);
            Assert.IsNull(Object.FindFirstObjectByType<Game>());
            Assert.IsNull(Object.FindFirstObjectByType<OrbitCamera>());
            cameraObject = new GameObject("Ghost Regression Camera");
            cameraObject.AddComponent<Camera>().enabled = false;
            cameraObject.AddComponent<OrbitCamera>();
            game = new GameObject("Ghost Regression Game").AddComponent<Game>();
            game.StopAllCoroutines();
            game.Online.StopAllCoroutines();
            game.SetMuted(true, false);
            game.tuning.obstaclesAtStart = 0;
            game.tuning.obstaclesMax = 0;
            game.tuning.lossFromLevel = 99;
            game.tuning.warpFromLevel = 99;
            game.tuning.demoAfterSeconds = 0f;
            game.Autopilot = () => command;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (game != null)
            {
                Object.Destroy(game.Player.gameObject);
                Object.Destroy(game.gameObject);
            }
            if (cameraObject != null) Object.Destroy(cameraObject);
            yield return null;
            Time.captureDeltaTime = capture;
            Time.timeScale = scale;
            Time.fixedDeltaTime = fixedStep;
            AudioListener.volume = volume;
            AudioListener.pause = audioPause;
            Leaderboard.Persist = persist;
            Random.state = randomState;
        }

        [UnityTest]
        public IEnumerator 離したときの分身は通常時もpingが上がった後も停止位置に立つ()
        {
            foreach (int level in new[] { 0, 7 })
            {
                command = Vector2.zero;
                game.StartRun();
                command = Vector2.right;
                yield return new WaitForSeconds(0.65f);
                game.SetLevel(level);
                if (level > 0) command = Vector2.up;
                yield return new WaitForSeconds(0.1f);

                game.Ghost.Follow(game.Player.transform.position, game.Delay, game.PingSeconds, game.tuning.moveSpeed, game.tuning.arenaSize * 0.5f - Vector2.one * 0.5f, false);
                Vector3 predicted = game.Ghost.transform.Find("Figure").position;
                command = Vector2.zero;
                game.Delay.Record(Time.time, command);
                yield return new WaitForSeconds(game.PingSeconds + 0.8f);

                Rigidbody body = game.Player.GetComponent<Rigidbody>();
                Assert.AreEqual(PlayerRunner.Mode.Running, game.Player.State);
                Assert.Less(new Vector2(body.linearVelocity.x, body.linearVelocity.z).magnitude, 0.02f);
                Assert.Less(Arena.FlatDistance(predicted, body.position), 0.15f, "停止位置と分身が離れている");
            }
        }

        [UnityTest]
        public IEnumerator 長く曲がる点線も分身の位置で終わる()
        {
            game.StartRun();
            InputDelayLine line = new InputDelayLine();
            float now = Time.time;
            line.Record(now - 0.9f, Vector2.right);
            line.Record(now - 0.6f, Vector2.up);
            line.Record(now - 0.3f, Vector2.right);
            game.Ghost.Follow(game.Player.transform.position, line, 0.9f, 20f, new Vector2(100f, 100f), false);

            Transform floor = game.Ghost.transform.Find("Floor");
            Transform last = null;
            foreach (Transform child in floor)
            {
                if (child.name == "Dash" && child.gameObject.activeSelf) last = child;
            }
            Assert.IsNotNull(last, "点線がない");
            Assert.Less(Arena.FlatDistance(last.position, game.Ghost.transform.Find("Figure").position), 0.001f, "点線が分身まで届かない");
            yield return null;
        }
    }
}