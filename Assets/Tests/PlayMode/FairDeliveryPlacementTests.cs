using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Random = UnityEngine.Random;

namespace PingGame.Tests
{
    public class FairDeliveryPlacementTests
    {
        Game game;
        GameObject cameraObject;
        Random.State randomState;
        bool persist, audioPause;
        float volume;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            randomState = Random.state;
            persist = Leaderboard.Persist;
            volume = AudioListener.volume;
            audioPause = AudioListener.pause;
            Leaderboard.Persist = false;
            AudioListener.pause = true;
            AudioListener.volume = 0f;
            cameraObject = new GameObject("Placement Test Camera");
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<OrbitCamera>();
            game = new GameObject("Placement Test Game").AddComponent<Game>();
            game.StopAllCoroutines();
            game.Online.StopAllCoroutines();
            game.SetMuted(true, false);
            game.tuning.demoAfterSeconds = 0f;
            game.tuning.lossFromLevel = 99;
            game.tuning.warpFromLevel = 99;
            game.tuning.moversFromLevel = 99;
            game.tuning.obstaclesAtStart = 0;
            game.tuning.obstaclesMax = 0;
            game.Autopilot = () => Vector2.zero;
            yield return null;
            game.StartRun();
            game.SetLevel(9);
            game.tuning.obstaclesAtStart = 1;
            game.tuning.obstaclesPerLevel = 0;
            game.tuning.obstaclesMax = 1;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (game != null)
            {
                if (game.Player != null) Object.Destroy(game.Player.gameObject);
                Object.Destroy(game.gameObject);
            }
            if (cameraObject != null) Object.Destroy(cameraObject);
            yield return null;
            Random.state = randomState;
            Leaderboard.Persist = persist;
            AudioListener.volume = volume;
            AudioListener.pause = audioPause;
        }

        [UnityTest]
        public IEnumerator 配達後は進路を空けて新しい遅延で分身を描く()
        {
            Rigidbody body = game.Player.GetComponent<Rigidbody>();
            body.position = new Vector3(0f, 0.9f, 0f);
            body.linearVelocity = Vector3.right * game.tuning.moveSpeed;
            game.Delay.Reset();
            game.Delay.Record(Time.time - 2f, Vector2.right);
            game.Delay.Sample(Time.time, game.PingSeconds);

            int seed = 0;
            for (; seed < 10000; seed++)
            {
                Random.InitState(seed);
                float x = Random.Range(-11f, 11f);
                float z = Random.Range(-6f, 6f);
                if (x is > 4f and < 5f && Mathf.Abs(z) < 0.5f) break;
            }
            Assert.Less(seed, 10000);
            Random.InitState(seed);
            AddObstacles();
            Assert.AreEqual(1, game.Arena.ObstacleCount);
            float required = game.tuning.moveSpeed * (game.PingSeconds + 0.35f) + game.tuning.moveSpeed / game.tuning.moveResponse + 0.4f + 1.1f * Mathf.Sqrt(2f) * 0.5f;
            Assert.Greater(Arena.FlatDistance(body.position, game.Arena.Obstacles[0].transform.position), required);

            Vector3 target = game.TargetPoint + Vector3.up * 0.9f;
            Vector2 direction = target.x > 0f ? Vector2.left : Vector2.right;
            game.Player.transform.position = target;
            body.position = target;
            body.linearVelocity = new Vector3(direction.x, 0f, direction.y) * game.tuning.moveSpeed;
            game.Delay.Reset();
            game.Delay.Record(Time.time - 2f, direction);
            game.Delay.Sample(Time.time, game.PingSeconds);
            game.Autopilot = () => direction;
            float previousPing = game.PingSeconds;
            MethodInfo update = typeof(Game).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new AssertionException("Missing method: Game.Update");
            update.Invoke(game, null);
            Assert.AreEqual(10, game.Level);
            float rendered = game.Ghost.Distance;
            Vector2 half = game.tuning.arenaSize * 0.5f - Vector2.one * 0.5f;
            game.Ghost.Follow(game.Player.transform.position, game.Delay, game.PingSeconds, game.tuning.moveSpeed, half, game.LossActive);
            Assert.AreEqual(game.Ghost.Distance, rendered, 0.001f);
            game.Ghost.Follow(game.Player.transform.position, game.Delay, previousPing, game.tuning.moveSpeed, half, game.LossActive);
            Assert.Greater(Mathf.Abs(rendered - game.Ghost.Distance), 0.3f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator 開始時は元の配置を保ち公平な場所がなければその場で打ち切る()
        {
            int seed = 0;
            float x = 0f, z = 0f;
            for (; seed < 10000; seed++)
            {
                Random.InitState(seed);
                x = Random.Range(-11f, 11f);
                z = Random.Range(-6f, 6f);
                if (x is > 3.6f and < 3.9f && Mathf.Abs(z) < 0.3f) break;
            }
            Assert.Less(seed, 10000);
            Random.InitState(seed);
            game.StartRun();
            Assert.AreEqual(1, game.Arena.ObstacleCount);
            Assert.AreEqual(x, game.Arena.Obstacles[0].transform.position.x, 0.001f);
            Assert.AreEqual(z, game.Arena.Obstacles[0].transform.position.z, 0.001f);
            game.Arena.ClearObstacles();
            game.SetLevel(9);

            SetField(game.Arena, "halfX", 8f);
            SetField(game.Arena, "halfZ", 8f);
            Rigidbody body = game.Player.GetComponent<Rigidbody>();
            body.position = new Vector3(0f, 0.9f, 0f);
            body.linearVelocity = Vector3.right * game.tuning.moveSpeed;
            Random.InitState(713);
            AddObstacles();
            Assert.AreEqual(0, game.Arena.ObstacleCount);

            body.position = new Vector3(13f, 0.9f, 0f);
            body.linearVelocity = Vector3.zero;
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(0, game.Arena.ObstacleCount);
            Random.InitState(713);
            AddObstacles();
            Assert.AreEqual(1, game.Arena.ObstacleCount);
        }

        void AddObstacles()
        {
            MethodInfo method = typeof(Game).GetMethod("AddObstacles", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new AssertionException("Missing method: Game.AddObstacles");
            method.Invoke(game, null);
        }

        static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new AssertionException($"Missing field: {target.GetType().Name}.{name}");
            field.SetValue(target, value);
        }
    }
}