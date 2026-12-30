using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace PingGame.Tests
{
    public class PromiseProbes
    {
        const float Frame = 0.02f;
        static readonly int[] WarpCases = Cases(5, 10, 4);
        static readonly int[] WarpDiagnosticCases = Cases(8, 10, 4);
        static readonly int[] LossLevels = { 6, 7, 8, 9, 10 };
        static readonly int[] SpawnCases = SpawnProbeCases();
        static readonly int[] AllLevels = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        Game game;
        GameObject cameraObject;
        Vector2 command;
        Random.State randomState;
        float capture, scale, fixedStep, volume;
        bool persist, audioPause, cursorVisible;
        CursorLockMode cursorLock;
        bool fog;
        FogMode fogMode;
        Color fogColor, ambient;
        float fogDensity, reflectionIntensity;
        AmbientMode ambientMode;
        DefaultReflectionMode reflectionMode;
        Texture reflection;
        readonly List<LightState> lights = new List<LightState>();
        float measurement;
        bool outcome;
        bool valid;
        bool saved;
        Color accent;
        readonly Dictionary<Material, Color> accentMaterials = new Dictionary<Material, Color>();
        readonly HashSet<GameObject> existingRoots = new HashSet<GameObject>();
        ProbeCollisionWatcher watcher;
        System.Diagnostics.Stopwatch clock;
        string invalidReason;
        Vector3 sceneBody, sceneVelocity, sceneGhost, sceneObstacle;
        int sceneSeat, sceneNewCount;
        readonly Dictionary<GameObject, Vector3> spawnPositions = new Dictionary<GameObject, Vector3>();
        Collider[] overlapBuffer = new Collider[32];
        RaycastHit[] castBuffer = new RaycastHit[32];
        static readonly Dictionary<int, WarpRow[]> WarpResults = new Dictionary<int, WarpRow[]>();
        static readonly Dictionary<int, SpawnRow[]> SpawnResults = new Dictionary<int, SpawnRow[]>();

        class WarpRow
        {
            public int trials, failures, cancelled, interrupted, diverted, placement, warpStart, unknown, incomplete, attempted, worstSeed;
            public float worst = float.PositiveInfinity;
            public double elapsed;
        }

        class SpawnRow
        {
            public int trials, failures, interrupted, inconsistentSpawn, fixtureFailed, worstSeed, worstSeverity, firstEscape, oldOnly, mixed, surfaceOnly, attempted, incomplete, scenesNew, scenesOld, scenesSurface, noNew;
            public string worstScene;
            public double elapsed;
        }

        static int[] Cases(int first, int last, int chunks)
        {
            int[] cases = new int[(last - first + 1) * chunks];
            for (int i = 0; i < cases.Length; i++) cases[i] = (first + i / chunks) * 100 + i % chunks;
            return cases;
        }

        static int[] SpawnProbeCases()
        {
            List<int> cases = new List<int>();
            for (int level = 0; level <= 7; level++)
                for (int chunk = 0; chunk < (level >= 4 ? 20 : 10); chunk++) cases.Add(level * 100 + chunk);
            return cases.ToArray();
        }

        class LightState
        {
            public Light light;
            public Color color;
            public float intensity, shadowStrength;
            public LightShadows shadows;
            public Quaternion rotation;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            saved = false;
            lights.Clear();
            accentMaterials.Clear();
            existingRoots.Clear();
            command = Vector2.zero;
            Assert.IsNull(Object.FindFirstObjectByType<Game>(), "既存のゲームを変更しない");
            Assert.IsNull(Object.FindFirstObjectByType<OrbitCamera>(), "既存のカメラを変更しない");
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) existingRoots.Add(root);
            randomState = Random.state;
            capture = Time.captureDeltaTime;
            scale = Time.timeScale;
            fixedStep = Time.fixedDeltaTime;
            volume = AudioListener.volume;
            audioPause = AudioListener.pause;
            persist = Leaderboard.Persist;
            cursorLock = Cursor.lockState;
            cursorVisible = Cursor.visible;
            fog = RenderSettings.fog;
            fogMode = RenderSettings.fogMode;
            fogColor = RenderSettings.fogColor;
            fogDensity = RenderSettings.fogDensity;
            ambientMode = RenderSettings.ambientMode;
            ambient = RenderSettings.ambientLight;
            reflectionMode = RenderSettings.defaultReflectionMode;
            reflection = RenderSettings.customReflectionTexture;
            reflectionIntensity = RenderSettings.reflectionIntensity;
            accent = Look.Accent;
            foreach (string name in new[] { "accentGlow", "accentDim", "accentBeam", "accentText" })
            {
                FieldInfo field = typeof(Look).GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
                Material material = field?.GetValue(null) as Material;
                if (material != null) accentMaterials[material] = material.color;
            }
            saved = true;
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional) continue;
                lights.Add(new LightState { light = light, color = light.color, intensity = light.intensity, shadows = light.shadows, shadowStrength = light.shadowStrength, rotation = light.transform.rotation });
            }

            AudioListener.pause = true;
            AudioListener.volume = 0f;
            Leaderboard.Persist = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = Frame;
            Time.captureDeltaTime = Frame;
            cameraObject = new GameObject("Probe Camera");
            cameraObject.AddComponent<Camera>().enabled = false;
            cameraObject.AddComponent<OrbitCamera>();
            game = new GameObject("Probe Game").AddComponent<Game>();
            game.StopAllCoroutines();
            game.Online.StopAllCoroutines();
            SetField(game, "silentCheck", true);
            SetField(game, "forcedSilent", true);
            game.SetMuted(true, false);
            SetField(game.Online, "url", "");
            game.Fun.SetOn(false);
            game.Announcer.on = false;
            game.tuning.obstaclesAtStart = 0;
            game.tuning.obstaclesMax = 0;
            game.tuning.lossFromLevel = 99;
            game.tuning.warpFromLevel = 99;
            game.tuning.demoAfterSeconds = 0f;
            game.tuning.debugKeys = false;
            game.tuning.timeLimit = 100000f;
            game.Autopilot = () => command;
            watcher = game.Player.gameObject.AddComponent<ProbeCollisionWatcher>();
            watcher.arena = game.Arena;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!saved) yield break;
            Texture generatedReflection = RenderSettings.customReflectionTexture;
            ClearDebris();
            if (game != null)
            {
                DisposeServedMeshes();
                foreach (Component item in game.GetComponentsInChildren<Component>(true))
                {
                    if (item == null || item.GetType().FullName != "UnityEngine.Rendering.Volume") continue;
                    Object profile = item.GetType().GetProperty("sharedProfile")?.GetValue(item) as Object;
                    if (profile != null) Object.Destroy(profile);
                }
                if (game.Player != null)
                {
                    if (game.Player.Tray != null) Object.Destroy(GetField<Mesh>(game.Player.Tray, "liquidMesh"));
                    Object.Destroy(GetField<PhysicsMaterial>(game.Player, "slick"));
                    Object.Destroy(GetField<PhysicsMaterial>(game.Player, "rough"));
                    Object.Destroy(game.Player.gameObject);
                }
                Object.Destroy(game.gameObject);
            }
            if (cameraObject != null) Object.Destroy(cameraObject);
            yield return null;
            RenderSettings.fog = fog;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambient;
            RenderSettings.defaultReflectionMode = reflectionMode;
            RenderSettings.customReflectionTexture = reflection;
            RenderSettings.reflectionIntensity = reflectionIntensity;
            if (generatedReflection != null && generatedReflection != reflection) Object.Destroy(generatedReflection);
            foreach (LightState state in lights)
            {
                if (state.light == null) continue;
                state.light.color = state.color;
                state.light.intensity = state.intensity;
                state.light.shadows = state.shadows;
                state.light.shadowStrength = state.shadowStrength;
                state.light.transform.rotation = state.rotation;
            }
            (typeof(Look).GetProperty("Accent") ?? throw new System.MissingMemberException("Look.Accent")).SetValue(null, accent);
            foreach (KeyValuePair<Material, Color> item in accentMaterials)
            {
                if (item.Key != null) item.Key.color = item.Value;
            }
            Cursor.lockState = cursorLock;
            Cursor.visible = cursorVisible;
            Time.captureDeltaTime = capture;
            Time.timeScale = scale;
            Time.fixedDeltaTime = fixedStep;
            AudioListener.volume = volume;
            AudioListener.pause = audioPause;
            Leaderboard.Persist = persist;
            Random.state = randomState;
            saved = false;
        }

        static T GetField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new System.MissingFieldException(target.GetType().FullName, name);
            return (T)(field.GetValue(target) ?? throw new System.InvalidOperationException($"{target.GetType().Name}.{name} is null"));
        }

        static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new System.MissingFieldException(target.GetType().FullName, name);
            field.SetValue(target, value);
        }

        static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }

        void StartAt(int level, int seed)
        {
            ClearDebris();
            DisposeServedMeshes();
            Random.InitState(seed);
            command = Vector2.zero;
            game.StartRun();
            game.SetLevel(level);
        }

        void AddSeededObstacles(int seed)
        {
            Random.InitState(seed);
            (typeof(Game).GetMethod("AddObstacles", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new System.MissingMethodException("Game.AddObstacles")).Invoke(game, null);
        }

        bool AddFixtureObstacle(System.Random layout, Vector3 playerPosition, bool moving)
        {
            List<GameObject> obstacles = GetField<List<GameObject>>(game.Arena, "obstacles");
            MethodInfo build = typeof(Arena).GetMethod("BuildObstacle", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new System.MissingMethodException("Arena.BuildObstacle");
            Vector2 half = game.tuning.arenaSize * 0.5f;
            for (int attempt = 0; attempt < 500; attempt++)
            {
                Vector3 position = new Vector3((float)(layout.NextDouble() * 2d - 1d) * (half.x - 3f), 0f, (float)(layout.NextDouble() * 2d - 1d) * (half.y - 3f));
                if (Arena.FlatDistance(position, playerPosition) < 3.5f) continue;
                bool blocked = false;
                foreach (Arena.Seat seat in game.Arena.Seats)
                    if (Arena.FlatDistance(position, seat.point) < game.tuning.deliveryRadius + 1.6f) { blocked = true; break; }
                if (blocked) continue;
                foreach (GameObject obstacle in obstacles)
                    if (Arena.FlatDistance(position, obstacle.transform.position) < game.tuning.obstacleSpacing) { blocked = true; break; }
                if (blocked) continue;
                int geometrySeed = layout.Next();
                Random.InitState(geometrySeed);
                GameObject added = (GameObject)(build.Invoke(game.Arena, new object[] { position, moving }) ?? throw new System.InvalidOperationException("BuildObstacle returned null"));
                obstacles.Add(added);
                NormalizeGeometry(added, geometrySeed);
                return true;
            }
            return false;
        }

        void NormalizeGeometry(GameObject obstacle, int seed)
        {
            System.Random geometry = new System.Random(seed);
            Walker walker = obstacle.GetComponent<Walker>();
            if (walker != null)
            {
                Vector3 axis = geometry.Next(2) == 0 ? Vector3.right : Vector3.forward;
                float phase = (float)geometry.NextDouble() * Mathf.PI * 2f - Time.time * walker.frequency;
                walker.Setup(axis, phase, game.tuning.arenaSize * 0.5f - Vector2.one);
            }
            else if (obstacle.GetComponent<BoxCollider>() != null)
                obstacle.transform.localRotation = Quaternion.Euler(0f, (float)geometry.NextDouble() * 90f, 0f);
        }

        void DeliverAtTarget()
        {
            Assert.AreEqual(PlayerRunner.Mode.Running, game.Player.State);
            Assert.Less(Arena.FlatDistance(game.Player.transform.position, game.TargetPoint), game.tuning.deliveryRadius);
            (typeof(Game).GetMethod("Deliver", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new System.MissingMethodException("Game.Deliver")).Invoke(game, null);
        }

        void PickProbeSeat(int seed)
        {
            int previous = GetField<int>(game, "seatIndex");
            Vector3 from = game.Player.GetComponent<Rigidbody>().position;
            List<int> eligible = new List<int>();
            int farthest = -1;
            float distance = -1f;
            for (int i = 0; i < game.Arena.Seats.Count; i++)
            {
                if (i == previous) continue;
                float current = Arena.FlatDistance(from, game.Arena.Seats[i].point);
                if (current > distance) { distance = current; farthest = i; }
                if (current > game.tuning.minSeatDistance) eligible.Add(i);
            }
            int seat = eligible.Count > 0 ? eligible[new System.Random(seed).Next(eligible.Count)] : farthest;
            SetField(game, "seatIndex", seat);
            game.Arena.ShowTarget(seat);
        }

        void DisposeServedMeshes()
        {
            if (game == null || game.Arena == null) return;
            foreach (Arena.Seat seat in game.Arena.Seats)
            {
                foreach (GameObject cup in seat.Cups)
                {
                    if (cup == null) continue;
                    foreach (MeshFilter filter in cup.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (filter.sharedMesh != null && filter.sharedMesh.name == "Liquid") Object.Destroy(filter.sharedMesh);
                    }
                }
            }
        }

        void ClearDebris()
        {
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (existingRoots.Contains(root)) continue;
                if (root.name == "Flying Tray" || root.name == "Flying Glass" || root.name == "Flying Ice" || root.name == "Droplet") Object.Destroy(root);
            }
        }

        void Place(Vector3 position)
        {
            Rigidbody body = game.Player.GetComponent<Rigidbody>();
            body.position = position;
            game.Player.transform.position = position;
            Physics.SyncTransforms();
        }

        void Print(int promise, int ping, int trials, int failures, float worst, int seed, string detail, double? elapsed = null)
        {
            Debug.Log($"PROBE P{promise} ping={ping} trials={trials} failures={failures} worst={worst:F3} seed={seed} elapsed_seconds={(elapsed ?? clock.Elapsed.TotalSeconds):F1} {detail}");
        }

        bool InBudget => clock.Elapsed.TotalSeconds < 110d;

        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator ワープの予告から届く操作で着地点を避ける([ValueSource(nameof(WarpCases))] int testCase)
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            int level = testCase / 100, chunk = testCase % 100;
            WarpRow row = new WarpRow();
            for (int i = chunk * 10; i < (chunk + 1) * 10 && InBudget; i++)
            {
                row.attempted++;
                int seed = 10000 + level * 100 + i;
                float best = 0f;
                bool escaped = false, usable = true;
                for (int direction = 0; direction < 17; direction++)
                {
                    if (!InBudget) { usable = false; row.incomplete++; break; }
                    yield return WarpBranch(level, seed, direction, false);
                    if (!valid)
                    {
                        usable = false;
                        if (invalidReason == "cancelled") row.cancelled++;
                        else if (invalidReason == "interrupted") row.interrupted++;
                        else if (invalidReason == "placement") row.placement++;
                        else if (invalidReason == "warp_start_failed") row.warpStart++;
                        else if (invalidReason == "diverted") row.diverted++;
                        else row.unknown++;
                        break;
                    }
                    best = Mathf.Max(best, measurement);
                    if (!outcome) { escaped = true; break; }
                }
                if (!usable) continue;
                row.trials++;
                if (!escaped) row.failures++;
                if (best < row.worst) { row.worst = best; row.worstSeed = seed; }
            }
            row.elapsed = clock.Elapsed.TotalSeconds;
            Debug.Log($"PROBE_CHUNK P1 ping={game.tuning.pings[level]} chunk={chunk} attempted={row.attempted} trials={row.trials} failures={row.failures} cancelled={row.cancelled} interrupted={row.interrupted} diverted={row.diverted} placement_failed={row.placement} warp_start_failed={row.warpStart} unknown_invalid={row.unknown} incomplete={row.incomplete} unattempted={10 - row.attempted} worst={(row.trials > 0 ? row.worst : -1f):F3} seed={row.worstSeed} elapsed_seconds={row.elapsed:F1}");
            if (!WarpResults.TryGetValue(level, out WarpRow[] rows)) WarpResults[level] = rows = new WarpRow[4];
            rows[chunk] = row;
            PrintWarpTotal(level, rows);
            Assert.IsTrue(row.attempted == 10 && row.incomplete == 0, "P1 chunk did not finish its requested scenes within the budget");
        }

        void PrintWarpTotal(int level, WarpRow[] rows)
        {
            foreach (WarpRow item in rows) if (item == null) return;
            WarpRow total = new WarpRow();
            foreach (WarpRow item in rows)
            {
                total.trials += item.trials; total.failures += item.failures; total.cancelled += item.cancelled;
                total.interrupted += item.interrupted; total.diverted += item.diverted; total.placement += item.placement;
                total.warpStart += item.warpStart; total.unknown += item.unknown; total.incomplete += item.incomplete; total.attempted += item.attempted;
                total.elapsed += item.elapsed;
                if (item.worst < total.worst) { total.worst = item.worst; total.worstSeed = item.worstSeed; }
            }
            Print(1, game.tuning.pings[level], total.trials, total.failures, total.trials > 0 ? total.worst : -1f, total.worstSeed, $"best_tested_landing_distance requested=40 attempted={total.attempted} cancelled={total.cancelled} interrupted={total.interrupted} diverted={total.diverted} placement_failed={total.placement} warp_start_failed={total.warpStart} unknown_invalid={total.unknown} budget_incomplete={total.incomplete} unattempted={40 - total.attempted}", total.elapsed);
            WarpResults.Remove(level);
        }

        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator 予告のないワープの対照()
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            for (int direction = 0; direction < 17; direction++)
            {
                Assert.IsTrue(InBudget, "対照の時間切れ");
                yield return WarpBranch(10, 19000, direction, true);
                Assert.IsTrue(valid && outcome, "予告をなくした着地を検出できない");
            }
        }

        [UnityTest, Explicit, Category("ProbeDiagnostic")]
        public IEnumerator 元のワープ場面の中断原因を記録する([ValueSource(nameof(WarpDiagnosticCases))] int testCase)
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            int level = testCase / 100, chunk = testCase % 100;
            int interrupted = 0, attempted = 0;
            for (int i = chunk * 10; i < (chunk + 1) * 10 && InBudget; i++)
            {
                attempted++;
                for (int direction = 0; direction < 17 && InBudget; direction++)
                {
                    yield return WarpBranch(level, 10000 + level * 100 + i, direction, false, true);
                    if (!valid) { if (invalidReason == "interrupted") interrupted++; break; }
                    if (!outcome) break;
                }
            }
            Debug.Log($"DIAGNOSTIC P1 original_fixture ping={game.tuning.pings[level]} chunk={chunk} attempted={attempted} interrupted={interrupted} elapsed_seconds={clock.Elapsed.TotalSeconds:F1} budget_exhausted={!InBudget}");
            Assert.IsTrue(attempted == 10 && InBudget, "P1 diagnostic did not finish within the budget");
        }

        IEnumerator WarpBranch(int level, int seed, int direction, bool broken, bool originalPlacement = false)
        {
            game.tuning.obstaclesMax = 0;
            game.tuning.lossFromLevel = 99;
            game.tuning.warpFromLevel = 99;
            game.tuning.moveSpeed = 6.5f;
            game.tuning.moveResponse = 14f;
            game.tuning.warpTelegraph = 0.9f;
            StartAt(level, seed);
            yield return null;
            float angle = (seed % 8) * Mathf.PI / 4f;
            command = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            yield return Wait(game.PingSeconds + 0.35f);
            Assert.AreEqual(PlayerRunner.Mode.Running, game.Player.State);
            Vector3 travel = new Vector3(command.x, 0f, command.y);
            Place((originalPlacement ? Vector3.zero : -travel * 4.5f) + Vector3.up * 0.9f);
            if (!originalPlacement)
            {
                int safest = 0;
                float clearance = -1f;
                Vector3 start = game.Player.transform.position;
                Vector3 end = start + travel * game.tuning.moveSpeed * (game.tuning.warpTelegraph + game.PingSeconds);
                for (int i = 0; i < game.Arena.Seats.Count; i++)
                {
                    float distance = DistanceToSegment(game.Arena.Seats[i].point, start, end);
                    if (distance > clearance) { clearance = distance; safest = i; }
                }
                SetField(game, "seatIndex", safest);
                game.Arena.ShowTarget(safest);
            }
            watcher.hit = false;
            watcher.control = null;
            watcher.controlHit = false;
            watcher.surfaceName = null;
            valid = false;
            invalidReason = "placement";
            if (!AddFixtureObstacle(new System.Random(seed * 31 + 1), game.Player.transform.position, false)) yield break;
            Warper warper = game.Arena.Obstacles[0].GetComponent<Warper>();
            if (warper == null) throw new System.InvalidOperationException("Fixture obstacle has no Warper");
            Random.InitState(seed * 31 + 1);
            invalidReason = "warp_start_failed";
            if (!warper.TryStartWarp()) yield break;
            Vector3 destination = warper.Destination;
            if (broken)
            {
                destination = game.Player.transform.position;
                SetField(warper, "<Destination>k__BackingField", destination);
                SetField(warper, "telegraphLeft", 0.001f);
            }
            float warningAt = Time.time;
            int warningLevel = game.Level;
            float deadline = warningAt + game.tuning.warpTelegraph + game.PingSeconds + 1f;
            valid = true;
            invalidReason = "";
            while (warper.IsTelegraphing && Time.time < deadline)
            {
                if (Time.time >= warningAt + 0.35f) command = Direction(direction);
                yield return null;
                if (warper.IsTelegraphing && game.Player.State != PlayerRunner.Mode.Running)
                {
                    valid = false;
                    invalidReason = "interrupted";
                    Debug.Log($"INVALID P1 fixture={(originalPlacement ? "original" : "repaired")} seed={seed} ping={game.tuning.pings[level]} direction={direction} collider={watcher.surfaceName ?? "unknown"} warning_level={warningLevel} level={game.Level} deliveries={game.Deliveries} elapsed={Time.time - warningAt:F3} body={Point(game.Player.transform.position)}");
                    break;
                }
            }
            if (!valid) yield break;
            Assert.IsFalse(warper.IsTelegraphing, "着地しなかった");
            Knockable knockable = warper.GetComponent<Knockable>();
            if (knockable == null) throw new System.InvalidOperationException("Warper has no Knockable");
            if (knockable.IsDown) { valid = false; invalidReason = "cancelled"; yield break; }
            if (Arena.FlatDistance(warper.transform.position, destination) > 0.5f) { valid = false; invalidReason = "diverted"; yield break; }
            measurement = Arena.FlatDistance(game.Player.transform.position, destination);
            outcome = game.Player.State != PlayerRunner.Mode.Running || measurement < 0.9f;
        }

        static Vector2 Direction(int direction)
        {
            if (direction == 16) return Vector2.zero;
            float angle = direction * Mathf.PI * 2f / 16f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator 配達で現れた障害物を送信済みの入力から避ける([ValueSource(nameof(SpawnCases))] int testCase)
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            int level = testCase / 100, chunk = testCase % 100;
            SpawnRow row = new SpawnRow();
            for (int i = chunk * 10; i < (chunk + 1) * 10 && InBudget; i++)
            {
                int seed = 30000 + level * 1000 + i;
                row.attempted++;
                bool escaped = false, usable = true, hitNew = false, hitOld = false, hitSurface = false;
                string detail = null;
                for (int direction = 0; direction < 17; direction++)
                {
                    if (!InBudget) { usable = false; row.incomplete++; break; }
                    yield return SpawnBranch(level, seed, direction == 0 ? 16 : direction - 1, false);
                    if (!valid)
                    {
                        usable = false;
                        if (invalidReason == "fixture_placement") row.fixtureFailed++; else row.interrupted++;
                        Debug.Log($"INVALID P3 seed={seed} ping={game.tuning.pings[level]} branch={direction} reason={invalidReason} collider={watcher.surfaceName ?? "unknown"} game_state={game.State} player_state={game.Player.State} deliveries={game.Deliveries} body={Point(game.Player.transform.position)}");
                        break;
                    }
                    if (sceneNewCount == 0)
                    {
                        usable = false;
                        if (direction == 0) row.noNew++;
                        else { row.inconsistentSpawn++; Debug.Log($"INVALID P3 seed={seed} ping={game.tuning.pings[level]} branch={direction} reason=inconsistent_spawn"); }
                        break;
                    }
                    hitNew |= watcher.newHit;
                    hitOld |= watcher.oldHit;
                    hitSurface |= watcher.surfaceHit;
                    if (watcher.newHit && detail == null) detail = SceneLine(seed, level);
                    if (!outcome) { escaped = true; if (direction == 0) row.firstEscape++; break; }
                }
                if (!usable) continue;
                row.trials++;
                if (hitNew) row.scenesNew++;
                if (hitOld) row.scenesOld++;
                if (hitSurface) row.scenesSurface++;
                if (escaped) continue;
                if (hitNew && !hitOld && !hitSurface)
                {
                    row.failures++;
                    if (row.worstSeverity < 2) { row.worstSeverity = 2; row.worstSeed = seed; row.worstScene = detail; }
                }
                else if (hitNew || (hitOld && hitSurface))
                {
                    row.mixed++;
                    if (hitNew && row.worstSeverity < 1) { row.worstSeverity = 1; row.worstSeed = seed; row.worstScene = detail; }
                }
                else if (hitOld) row.oldOnly++;
                else row.surfaceOnly++;
            }
            row.elapsed = clock.Elapsed.TotalSeconds;
            Debug.Log($"PROBE_CHUNK P3 ping={game.tuning.pings[level]} chunk={chunk} attempted={row.attempted} trials_with_new={row.trials} failures={row.failures} release_escape={row.firstEscape} no_new={row.noNew} scenes_hit_new={row.scenesNew} scenes_hit_old={row.scenesOld} scenes_hit_surface={row.scenesSurface} unavoidable_old_only={row.oldOnly} unavoidable_surface_only={row.surfaceOnly} unavoidable_mixed={row.mixed} interrupted_without_collision={row.interrupted} inconsistent_spawn={row.inconsistentSpawn} fixture_placement_failed={row.fixtureFailed} incomplete={row.incomplete} unattempted={10 - row.attempted} worst_scene_kind={SpawnSeverity(row.worstSeverity)} seed={row.worstSeed} elapsed_seconds={row.elapsed:F1}");
            if (row.worstScene != null) Debug.Log(row.worstScene.Replace("SCENE P3 ", "SCENE_CHUNK P3 "));
            if (!SpawnResults.TryGetValue(level, out SpawnRow[] rows)) SpawnResults[level] = rows = new SpawnRow[level >= 4 ? 20 : 10];
            rows[chunk] = row;
            PrintSpawnTotal(level, rows);
            Assert.IsTrue(row.attempted == 10 && row.incomplete == 0, "P3 chunk did not finish its requested scenes within the budget");
        }

        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator 進路に現れる障害物の対照()
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            for (int direction = 0; direction < 17; direction++)
            {
                Assert.IsTrue(InBudget, "対照の時間切れ");
                yield return SpawnBranch(9, 39000, direction, true);
                Assert.IsTrue(valid && watcher.controlHit, "進路に置いた対照への接触を検出できない");
            }
        }

        [UnityTest, Explicit, Category("ProbeDiagnostic")]
        public IEnumerator 元の配達場面の接触原因を記録する([Values(0, 1, 2, 3, 4, 5, 6, 7)] int level)
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            int surfaces = 0, attempted = 0;
            for (int i = 0; i < 10 && InBudget; i++)
            {
                int seed = 30000 + level * 1000 + i;
                attempted++;
                for (int direction = 0; direction < 17 && InBudget; direction++)
                {
                    yield return SpawnBranch(level, seed, direction, false, true);
                    if (!valid || watcher.surfaceHit)
                    {
                        if (watcher.surfaceHit) surfaces++;
                        Debug.Log($"DIAGNOSTIC P3 original_fixture seed={seed} ping={game.tuning.pings[level]} direction={direction} valid={valid} reason={invalidReason} collider={watcher.surfaceName ?? "unknown"} player_state={game.Player.State} body={Point(game.Player.transform.position)}");
                    }
                    if (!valid) break;
                    if (!outcome) break;
                }
            }
            Debug.Log($"DIAGNOSTIC P3 original_fixture ping={game.tuning.pings[level]} attempted={attempted} surface_contacts={surfaces} elapsed_seconds={clock.Elapsed.TotalSeconds:F1} budget_exhausted={!InBudget}");
            Assert.IsTrue(attempted == 10 && InBudget, "P3 diagnostic did not finish within the budget");
        }

        void PrintSpawnTotal(int level, SpawnRow[] rows)
        {
            foreach (SpawnRow item in rows) if (item == null) return;
            SpawnRow total = new SpawnRow();
            foreach (SpawnRow item in rows)
            {
                total.trials += item.trials; total.failures += item.failures; total.interrupted += item.interrupted; total.inconsistentSpawn += item.inconsistentSpawn;
                total.fixtureFailed += item.fixtureFailed; total.firstEscape += item.firstEscape; total.oldOnly += item.oldOnly; total.surfaceOnly += item.surfaceOnly;
                total.mixed += item.mixed; total.attempted += item.attempted; total.incomplete += item.incomplete;
                total.scenesNew += item.scenesNew; total.scenesOld += item.scenesOld; total.scenesSurface += item.scenesSurface; total.noNew += item.noNew;
                total.elapsed += item.elapsed;
                if (item.worstSeverity > total.worstSeverity) { total.worstSeverity = item.worstSeverity; total.worstScene = item.worstScene; total.worstSeed = item.worstSeed; }
            }
            int requested = rows.Length * 10;
            Print(3, game.tuning.pings[level], total.trials, total.failures, total.trials > 0 ? (total.failures > 0 ? 1f : 0f) : -1f, total.worstSeed, $"collision next_ping={game.tuning.pings[level + 1]} requested={requested} attempted={total.attempted} trials_are_scenes_with_new_obstacle release_escape={total.firstEscape} no_new={total.noNew} scenes_hit_new={total.scenesNew} scenes_hit_old={total.scenesOld} scenes_hit_surface={total.scenesSurface} unavoidable_new_only={total.failures} unavoidable_old_only={total.oldOnly} unavoidable_surface_only={total.surfaceOnly} unavoidable_mixed={total.mixed} worst_scene_kind={SpawnSeverity(total.worstSeverity)} interrupted_without_collision={total.interrupted} inconsistent_spawn={total.inconsistentSpawn} fixture_placement_failed={total.fixtureFailed} incomplete={total.incomplete} unattempted={requested - total.attempted}", total.elapsed);
            if (total.worstScene != null) Debug.Log(total.worstScene);
            SpawnResults.Remove(level);
            int lost = total.fixtureFailed + total.interrupted + total.inconsistentSpawn + total.noNew + total.incomplete + requested - total.attempted;
            Assert.LessOrEqual(lost, requested / 20, "P3 lost more than 5% of its scenes");
        }

        static string SpawnSeverity(int severity) => severity == 2 ? "new_only" : severity == 1 ? "mixed" : "none";

        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator 最後の配達には障害物が増えない()
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            Print(3, game.tuning.pings[10], 0, 0, -1f, 0, "final_delivery_ends_run_without_spawn");
            yield break;
        }

        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator 上限到達後の配達は障害物追加の証拠にしない([Values(8, 9)] int level)
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            Print(3, game.tuning.pings[level], 0, 0, -1f, 0, "not_evidence_fixture_assumes_cap_12_underfilled_arenas_not_sampled");
            yield break;
        }

        string SceneLine(int seed, int level)
        {
            return $"SCENE P3 seed={seed} ping={game.tuning.pings[level]} body={Point(sceneBody)} velocity_direction={Point(sceneVelocity)} ghost={Point(sceneGhost)} obstacle={Point(sceneObstacle)} seat={sceneSeat}";
        }

        static string Point(Vector3 value) => $"({value.x:F3},{value.y:F3},{value.z:F3})";

        IEnumerator SpawnBranch(int level, int seed, int direction, bool broken, bool originalApproach = false)
        {
            game.tuning.obstaclesAtStart = 0;
            game.tuning.obstaclesMax = 0;
            game.tuning.lossFromLevel = 99;
            game.tuning.warpFromLevel = 99;
            game.tuning.moveSpeed = 6.5f;
            game.tuning.moveResponse = 14f;
            StartAt(level, seed);
            yield return null;
            sceneSeat = seed % game.Arena.Seats.Count;
            SetField(game, "seatIndex", sceneSeat);
            Vector3 target = game.TargetPoint;
            float side = Mathf.Sign(target.z);
            int variant = seed / game.Arena.Seats.Count;
            float lateral = originalApproach ? (variant % 2 == 0 ? 1f : -1f) : target.x < -1f ? 1f : target.x > 1f ? -1f : variant % 2 == 0 ? 1f : -1f;
            float depth = originalApproach ? (variant % 6 < 2 ? -0.35f : variant % 6 < 4 ? 0f : 0.35f) : -(variant % 4 < 2 ? 0.1f : 0.25f);
            Vector3 approach = new Vector3(lateral, 0f, side * depth).normalized;
            command = new Vector2(approach.x, approach.z);
            game.Delay.Reset();
            game.Delay.Record(Time.time - game.PingSeconds - 2f, command);
            Place(target - approach * (game.tuning.deliveryRadius - 0.15f) + Vector3.up * 0.9f);
            game.Player.GetComponent<Rigidbody>().linearVelocity = approach * game.tuning.moveSpeed;
            watcher.hit = false;
            watcher.oldHit = false;
            watcher.newHit = false;
            watcher.surfaceHit = false;
            watcher.surfaceName = null;
            watcher.controlHit = false;
            watcher.hitNewObstacle = null;
            watcher.control = null;
            watcher.countSurfaceAsHit = !originalApproach;
            int wanted = broken ? 0 : Mathf.Min(4 + level, 12);
            System.Random layout = new System.Random(seed * 31 + 1);
            for (int n = 0; n < wanted; n++)
            {
                int addedAtLevel = Mathf.Max(0, n - 3);
                bool moving = addedAtLevel >= game.tuning.moversFromLevel && n % 3 == 0;
                if (!AddFixtureObstacle(layout, game.Arena.Seats[(sceneSeat + 3) % game.Arena.Seats.Count].point, moving))
                {
                    valid = false;
                    invalidReason = "fixture_placement";
                    yield break;
                }
            }
            int oldCount = game.Arena.ObstacleCount;
            if (!broken && direction == 16) PrintFixture(seed, level);
            game.tuning.obstaclesAtStart = broken ? 0 : 4;
            game.tuning.obstaclesPerLevel = broken ? 0 : 1;
            game.tuning.obstaclesMax = oldCount;
            watcher.oldCount = oldCount;
            Random.InitState(seed * 31 + 500);
            DeliverAtTarget();
            Assert.AreEqual(1, game.Deliveries, "配達が起きなかった");
            SetField(game, "seatIndex", sceneSeat);
            PickProbeSeat(seed * 31 + 5000);
            game.tuning.obstaclesMax = 12;
            AddSeededObstacles(seed * 31 + 501);
            (typeof(Game).GetMethod("UpdateGhost", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new System.MissingMethodException("Game.UpdateGhost")).Invoke(game, null);
            for (int n = oldCount; n < game.Arena.ObstacleCount; n++) NormalizeGeometry(game.Arena.Obstacles[n], seed * 31 + 1000 + n);
            Physics.SyncTransforms();
            sceneBody = game.Player.GetComponent<Rigidbody>().position;
            Vector3 velocity = game.Player.GetComponent<Rigidbody>().linearVelocity;
            sceneVelocity = new Vector3(velocity.x, 0f, velocity.z).normalized;
            Transform figure = game.Ghost.transform.Find("Figure");
            if (figure == null) throw new System.InvalidOperationException("Ghost Figure not found");
            sceneGhost = figure.position;
            sceneObstacle = Vector3.zero;
            sceneNewCount = game.Arena.ObstacleCount - oldCount;
            spawnPositions.Clear();
            float closest = float.PositiveInfinity;
            Vector3 end = sceneBody + approach * game.tuning.moveSpeed * (0.35f + game.PingSeconds + 0.8f);
            for (int n = oldCount; n < game.Arena.ObstacleCount; n++)
            {
                GameObject obstacle = game.Arena.Obstacles[n];
                Vector3 point = obstacle.transform.position;
                spawnPositions[obstacle] = point;
                float distance = DistanceToSegment(point, sceneBody, end);
                if (distance < closest) { closest = distance; sceneObstacle = point; }
            }
            valid = true;
            invalidReason = "";
            if (!broken && !originalApproach && sceneNewCount == 0) { outcome = false; yield break; }
            if (broken)
            {
                GameObject wall = new GameObject("Spawn control");
                wall.transform.SetParent(game.Arena.transform, false);
                wall.transform.position = game.Player.GetComponent<Rigidbody>().position + approach * 0.95f;
                wall.transform.rotation = Quaternion.LookRotation(approach);
                wall.AddComponent<BoxCollider>().size = new Vector3(3f, 2f, 0.4f);
                wall.AddComponent<Bumpable>().kind = BumpKind.Obstacle;
                watcher.control = wall;
                Physics.SyncTransforms();
            }
            float appeared = Time.time;
            float deadline = appeared + 0.35f + game.PingSeconds + 0.8f;
            while (Time.time < deadline && !watcher.hit)
            {
                if (Time.time >= appeared + 0.35f) command = Direction(direction);
                yield return null;
                if (!watcher.hit && game.Player.State != PlayerRunner.Mode.Running) { valid = false; invalidReason = "interrupted_without_collision"; break; }
            }
            outcome = watcher.hit;
            if (watcher.newHit && watcher.hitNewObstacle != null)
                sceneObstacle = spawnPositions.TryGetValue(watcher.hitNewObstacle, out Vector3 initial) ? initial : watcher.hitNewObstacle.transform.position;
            if (watcher.control != null) Object.Destroy(watcher.control);
        }


        static float DistanceToSegment(Vector3 point, Vector3 start, Vector3 end)
        {
            point.y = start.y = end.y = 0f;
            Vector3 line = end - start;
            float t = line.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - start, line) / line.sqrMagnitude) : 0f;
            return Vector3.Distance(point, start + line * t);
        }

        void PrintFixture(int seed, int level)
        {
            System.Text.StringBuilder line = new System.Text.StringBuilder();
            Rigidbody body = game.Player.GetComponent<Rigidbody>();
            line.Append($"FIXTURE P3 seed={seed} ping={game.tuning.pings[level]} seat={sceneSeat} body={Point(body.position)} velocity={Point(body.linearVelocity)} obstacles=");
            foreach (GameObject obstacle in game.Arena.Obstacles)
            {
                Walker walker = obstacle.GetComponent<Walker>();
                line.Append($"[{obstacle.name}:{Point(obstacle.transform.position)}:yaw={obstacle.transform.eulerAngles.y:F3}");
                if (walker != null)
                {
                    Vector3 axis = GetField<Vector3>(walker, "axis");
                    float phase = GetField<float>(walker, "phase") + Time.time * walker.frequency;
                    line.Append($":axis={Point(axis)}:phase={phase:F3}");
                }
                line.Append(']');
            }
            Debug.Log(line.ToString());
        }


        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator 三回の実衝突で必ず終了するか確かめる([ValueSource(nameof(AllLevels))] int level)
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            if (level == 7)
            {
                yield return CollisionTrial(7, 69000, 100f);
                Assert.IsTrue(outcome, "安全時間中の三回の衝突を検出できない");
            }
            for (int safe = 0; safe <= 1; safe++)
            {
                int trials = 0, failures = 0, worstSeed = 0;
                float worst = -1f;
                for (int i = 0; i < 3; i++)
                {
                    if (!InBudget) break;
                    int seed = 60000 + level * 100 + safe * 10 + i;
                    yield return CollisionTrial(level, seed, safe == 1 ? 1f : 0f);
                    trials++;
                    if (outcome) failures++;
                    if (measurement > worst) { worst = measurement; worstSeed = seed; }
                }
                Print(6, game.tuning.pings[level], trials, failures, worst, worstSeed, (safe == 1 ? "drink_remaining safe_time=1s" : "drink_remaining no_safe_time") + $" budget_exhausted={!InBudget}");
            }
        }

        IEnumerator CollisionTrial(int level, int seed, float safeSeconds)
        {
            game.tuning.obstaclesMax = 0;
            game.tuning.lossFromLevel = 99;
            game.tuning.warpFromLevel = 99;
            game.tuning.moveSpeed = 6.5f;
            game.tuning.moveResponse = 14f;
            game.tuning.slowMoDuration = 0f;
            StartAt(level, seed);
            yield return null;
            GameObject obstacle = new GameObject("Collision control");
            obstacle.transform.SetParent(game.Arena.transform, false);
            obstacle.transform.position = new Vector3(1.5f, 0.9f, 0f);
            obstacle.AddComponent<BoxCollider>().size = new Vector3(0.5f, 1.8f, 2f);
            obstacle.AddComponent<Bumpable>().kind = BumpKind.Obstacle;
            watcher.control = obstacle;
            if (safeSeconds > 0f) game.GrantSafeTime(safeSeconds);
            for (int collision = 0; collision < 3; collision++)
            {
                game.Player.ResetForRun();
                Place(new Vector3(-3f, 0.9f, 0f));
                command = Vector2.zero;
                game.Delay.Reset();
                yield return null;
                yield return null;
                Place(new Vector3(0f, 0.9f, 0f));
                game.Player.GetComponent<Rigidbody>().linearVelocity = Vector3.right * 6.5f;
                game.Delay.Reset();
                game.Delay.Record(Time.time - game.PingSeconds - 1f, Vector2.right);
                command = Vector2.right;
                watcher.hit = false;
                float deadline = Time.time + 1f;
                while (!watcher.hit && Time.time < deadline) yield return null;
                Assert.IsTrue(watcher.hit, "実際の三回の衝突が起きなかった");
                SetField(game, "hitStopLeft", 0f);
            }
            measurement = game.Drink;
            outcome = game.State != GameState.Over || game.Reason != EndReason.DrinkEmpty;
            Object.Destroy(obstacle);
            watcher.control = null;
        }

        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator ロス予告後に離した入力が届いた後の移動を測る([ValueSource(nameof(LossLevels))] int level)
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            if (level == 10)
            {
                yield return LossTrial(10, 29000, true);
                Assert.IsTrue(outcome, "短い予告中の実際のロスを検出できない");
            }
            int trials = 0, failures = 0, worstSeed = 0;
            float worst = -1f;
            for (int i = 0; i < 16 && InBudget; i++)
            {
                int seed = 20000 + level * 100 + i;
                yield return LossTrial(level, seed, false);
                trials++;
                if (outcome) failures++;
                if (measurement > worst) { worst = measurement; worstSeed = seed; }
            }
            Print(2, game.tuning.pings[level], trials, failures, worst, worstSeed, $"meters_after_release_arrival unattempted={16 - trials} budget_exhausted={!InBudget}");
        }

        IEnumerator LossTrial(int level, int seed, bool broken)
        {
            game.tuning.lossFromLevel = 6;
            game.tuning.lossTelegraph = broken ? 0.2f : 1.1f;
            game.tuning.lossDuration = broken ? 2f : 0.6f;
            StartAt(level, seed);
            yield return null;
            Vector2 heading = Direction(seed % 16);
            Vector3 travel = new Vector3(heading.x, 0f, heading.y);
            Place(-travel * 5f + Vector3.up * 0.9f);
            command = heading;
            SetField(game, "nextLossIn", 100f);
            yield return Wait(game.PingSeconds + 0.4f);
            Place(-travel * 5f + Vector3.up * 0.9f);
            SetField(game, "nextLossIn", 0f);
            float timeout = Time.time + 0.5f;
            while (game.LossWarning <= 0f && Time.time < timeout) yield return null;
            Assert.Greater(game.LossWarning, 0f, "予告が出ていない");
            yield return Wait(broken ? 0.35f : 0.35f + (seed % 4) * 0.02f);
            command = Vector2.zero;
            yield return null;
            float released = Time.time;
            yield return Wait(game.PingSeconds + 0.14f);
            timeout = Time.time + 2f;
            while (!game.LossActive && Time.time < timeout) yield return null;
            Assert.IsTrue(game.LossActive, "ロス中の移動を測れない");
            Vector3 from = game.Player.GetComponent<Rigidbody>().position;
            yield return Wait(0.1f);
            Assert.IsTrue(game.LossActive, "測定中にロスが終わった");
            measurement = Vector3.Dot(game.Player.GetComponent<Rigidbody>().position - from, travel);
            Assert.AreEqual(PlayerRunner.Mode.Running, game.Player.State);
            Assert.Greater(Time.time, released + game.PingSeconds);
            outcome = measurement > 0.05f;
        }

        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator 分身の位置と停止した実体の位置を比べる([ValueSource(nameof(AllLevels))] int level)
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            if (level == 10)
            {
                yield return GhostTrial(10, 49000, false, true);
                Assert.IsTrue(outcome, "分身を描いた直後に速さを変える対照を検出できない");
            }
            for (int delivery = 0; delivery <= (level < 10 ? 1 : 0); delivery++)
            {
                int trials = 0, failures = 0, worstSeed = 0;
                float worst = -1f;
                for (int i = 0; i < 16 && InBudget; i++)
                {
                    int seed = 40000 + level * 100 + delivery * 20 + i;
                    yield return GhostTrial(level, seed, delivery == 1, false);
                    trials++;
                    if (outcome) failures++;
                    if (measurement > worst) { worst = measurement; worstSeed = seed; }
                }
                Print(4, game.tuning.pings[level], trials, failures, worst, worstSeed, (delivery == 1 ? "meters delivery_increased_ping" : "meters normal_ping") + $" unattempted={16 - trials} budget_exhausted={!InBudget}");
            }
        }

        IEnumerator GhostTrial(int level, int seed, bool deliver, bool broken)
        {
            game.tuning.lossFromLevel = 99;
            game.tuning.moveResponse = 14f;
            game.tuning.moveSpeed = 6.5f;
            StartAt(level, seed);
            (typeof(Game).GetProperty("ShowGhost", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new System.MissingMemberException("Game.ShowGhost")).SetValue(game, true);
            yield return null;
            Vector2 heading = Direction(seed % 16);
            if (deliver)
            {
                int seat = seed % 2 == 0 ? 1 : 4;
                SetField(game, "seatIndex", seat);
                Vector3 target = game.TargetPoint;
                float lateral = seed % 4 < 2 ? 1f : -1f;
                heading = new Vector2(lateral, Mathf.Sign(target.z) * (seed % 3 - 1) * 0.15f).normalized;
                Place(target - new Vector3(heading.x, 0f, heading.y) * 3.8f + Vector3.up * 0.9f);
            }
            else Place(-new Vector3(heading.x, 0f, heading.y) * 5f + Vector3.up * 0.9f);
            command = heading;
            if (deliver)
            {
                float timeout = Time.time + game.PingSeconds + 2f;
                while (game.Deliveries == 0 && Time.time < timeout) yield return null;
                Assert.AreEqual(1, game.Deliveries, "実際の配達でpingが上がらなかった");
                Assert.AreEqual(level + 1, game.Level);
                yield return Wait(0.02f + seed % 3 * 0.02f);
            }
            else yield return Wait(0.1f + (seed % 8) * 0.1f);

            Transform figure = game.Ghost.transform.Find("Figure");
            if (figure == null) throw new System.InvalidOperationException("Ghost Figure not found");
            Vector3 predicted = figure.position;
            command = Vector2.zero;
            if (broken) game.tuning.moveSpeed = 1f;
            yield return Wait(game.PingSeconds + 0.2f);
            Rigidbody body = game.Player.GetComponent<Rigidbody>();
            float deadline = Time.time + 10f;
            while (new Vector2(body.linearVelocity.x, body.linearVelocity.z).magnitude > 0.02f && Time.time < deadline) yield return null;
            Assert.Less(new Vector2(body.linearVelocity.x, body.linearVelocity.z).magnitude, 0.02f, "実体が停止しなかった");
            Assert.AreEqual(PlayerRunner.Mode.Running, game.Player.State);
            measurement = Arena.FlatDistance(predicted, body.position);
            outcome = measurement > 0.25f;
        }

        [UnityTest, Explicit, Category("Probe")]
        public IEnumerator 実際の障害物と配達範囲の間の経路を探す([ValueSource(nameof(AllLevels))] int level)
        {
            clock = System.Diagnostics.Stopwatch.StartNew();
            game.tuning.obstaclesAtStart = 4;
            game.tuning.obstaclesPerLevel = 1;
            game.tuning.obstaclesMax = 12;
            game.tuning.lossFromLevel = 99;
            game.tuning.warpFromLevel = 99;
            if (level == 0)
            {
                StartAt(0, 59000);
                yield return null;
                GameObject cage = new GameObject("Blocked control");
                cage.transform.SetParent(game.Arena.transform, false);
                MakeWall(cage.transform, new Vector3(1f, 1f, 0f), new Vector3(0.2f, 2f, 2.2f));
                MakeWall(cage.transform, new Vector3(-1f, 1f, 0f), new Vector3(0.2f, 2f, 2.2f));
                MakeWall(cage.transform, new Vector3(0f, 1f, 1f), new Vector3(2.2f, 2f, 0.2f));
                MakeWall(cage.transform, new Vector3(0f, 1f, -1f), new Vector3(2.2f, 2f, 0.2f));
                Physics.SyncTransforms();
                Assert.IsFalse(Reachable(), "閉じ込めた対照を検出できない");
                Object.Destroy(cage);
                yield return null;
            }
            int trials = 0, failures = 0, worstSeed = 0, fixtureFailed = 0;
            for (int i = 0; i < 20 && InBudget; i++)
            {
                int seed = 50000 + level * 100 + i;
                game.tuning.obstaclesMax = 0;
                StartAt(Mathf.Max(0, level - 1), seed);
                yield return null;
                int deliveredSeat = seed % game.Arena.Seats.Count;
                Vector3 reference = level == 0 ? game.Player.transform.position : game.Arena.Seats[deliveredSeat].point;
                System.Random layout = new System.Random(seed * 31 + 1);
                int wanted = Mathf.Min(4 + Mathf.Max(0, level - 1), 12);
                bool complete = true;
                for (int n = 0; n < wanted; n++)
                {
                    int addedAtLevel = Mathf.Max(0, n - 3);
                    bool moving = addedAtLevel >= game.tuning.moversFromLevel && n % 3 == 0;
                    if (!AddFixtureObstacle(layout, reference, moving)) { complete = false; break; }
                }
                if (!complete) { fixtureFailed++; continue; }
                SetField(game, "seatIndex", deliveredSeat);
                if (level > 0)
                {
                    Place(game.TargetPoint + Vector3.up * 0.9f);
                    game.tuning.obstaclesMax = game.Arena.ObstacleCount;
                    Random.InitState(seed * 31 + 500);
                    DeliverAtTarget();
                    Assert.AreEqual(1, game.Deliveries, "配達が起きなかった");
                    int oldCount = game.Arena.ObstacleCount;
                    game.tuning.obstaclesMax = 12;
                    AddSeededObstacles(seed * 31 + 501);
                    for (int n = oldCount; n < game.Arena.ObstacleCount; n++) NormalizeGeometry(game.Arena.Obstacles[n], seed * 31 + 1000 + n);
                }
                SetField(game, "seatIndex", deliveredSeat);
                PickProbeSeat(seed * 31 + 100);
                Physics.SyncTransforms();
                trials++;
                if (worstSeed == 0) worstSeed = seed;
                if (!Reachable()) { failures++; worstSeed = seed; }
            }
            Print(5, game.tuning.pings[level], trials, failures, trials > 0 ? (failures > 0 ? 1f : 0f) : -1f, worstSeed, $"unreachable grid=0.4m delivery={level + 1} fixture_placement_failed={fixtureFailed} unattempted={20 - trials - fixtureFailed} budget_exhausted={!InBudget}");
        }

        static void MakeWall(Transform parent, Vector3 position, Vector3 size)
        {
            GameObject wall = new GameObject("Control wall");
            wall.transform.SetParent(parent, false);
            wall.transform.position = position;
            wall.AddComponent<BoxCollider>().size = size;
        }

        bool Blocked(Vector3 position)
        {
            CapsuleCollider capsule = game.Player.GetComponent<CapsuleCollider>();
            Vector3 center = position + Vector3.up * (capsule.height * 0.5f);
            Vector3 offset = Vector3.up * (capsule.height * 0.5f - capsule.radius);
            int count;
            while ((count = Physics.OverlapCapsuleNonAlloc(center - offset, center + offset, capsule.radius, overlapBuffer, ~0, QueryTriggerInteraction.Ignore)) == overlapBuffer.Length)
                System.Array.Resize(ref overlapBuffer, checked(overlapBuffer.Length * 2));
            Transform floor = game.Arena.transform.Find("Floor");
            if (floor == null) throw new System.InvalidOperationException("Arena Floor not found");
            for (int i = 0; i < count; i++)
            {
                Collider hit = overlapBuffer[i];
                if (hit == null) throw new System.InvalidOperationException("OverlapCapsule returned a null collider");
                if (hit.transform.IsChildOf(game.Arena.transform) && hit.transform != floor) return true;
            }
            return false;
        }

        bool ClearEdge(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            if (direction.sqrMagnitude < 0.000001f) return true;
            CapsuleCollider capsule = game.Player.GetComponent<CapsuleCollider>();
            Vector3 center = from + Vector3.up * (capsule.height * 0.5f);
            Vector3 offset = Vector3.up * (capsule.height * 0.5f - capsule.radius);
            int count;
            while ((count = Physics.CapsuleCastNonAlloc(center - offset, center + offset, capsule.radius, direction.normalized, castBuffer, direction.magnitude, ~0, QueryTriggerInteraction.Ignore)) == castBuffer.Length)
                System.Array.Resize(ref castBuffer, checked(castBuffer.Length * 2));
            Transform floor = game.Arena.transform.Find("Floor");
            if (floor == null) throw new System.InvalidOperationException("Arena Floor not found");
            for (int i = 0; i < count; i++)
            {
                Collider hit = castBuffer[i].collider;
                if (hit == null) throw new System.InvalidOperationException("CapsuleCast returned a null collider");
                if (hit.transform.IsChildOf(game.Arena.transform) && hit.transform != floor) return false;
            }
            return true;
        }

        bool Reachable()
        {
            const float step = 0.4f;
            int width = Mathf.FloorToInt(game.tuning.arenaSize.x / step) + 1;
            int height = Mathf.FloorToInt(game.tuning.arenaSize.y / step) + 1;
            Vector3 origin = new Vector3(-game.tuning.arenaSize.x / 2f, 0f, -game.tuning.arenaSize.y / 2f);
            Vector3 player = game.Player.GetComponent<Rigidbody>().position;
            int sx = Mathf.Clamp(Mathf.RoundToInt((player.x - origin.x) / step), 0, width - 1);
            int sz = Mathf.Clamp(Mathf.RoundToInt((player.z - origin.z) / step), 0, height - 1);
            Vector3 start = origin + new Vector3(sx * step, 0f, sz * step);
            if (Blocked(start) || !ClearEdge(new Vector3(player.x, 0f, player.z), start)) return false;
            bool[,] seen = new bool[width, height];
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(new Vector2Int(sx, sz));
            seen[sx, sz] = true;
            Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                Vector3 from = origin + new Vector3(current.x * step, 0f, current.y * step);
                if (Arena.FlatDistance(from, game.TargetPoint) < game.tuning.deliveryRadius) return true;
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = current + direction;
                    if (next.x < 0 || next.y < 0 || next.x >= width || next.y >= height || seen[next.x, next.y]) continue;
                    Vector3 to = origin + new Vector3(next.x * step, 0f, next.y * step);
                    if (!Blocked(to) && ClearEdge(from, to))
                    {
                        seen[next.x, next.y] = true;
                        queue.Enqueue(next);
                    }
                }
            }
            return false;
        }
    }

    public class ProbeCollisionWatcher : MonoBehaviour
    {
        public Arena arena;
        public GameObject control;
        public GameObject hitNewObstacle;
        public bool hit;
        public bool oldHit, newHit, controlHit;
        public bool surfaceHit;
        public bool countSurfaceAsHit;
        public string surfaceName;
        public int oldCount;

        void OnCollisionEnter(Collision collision)
        {
            Transform other = collision.collider.transform;
            Bumpable bumpable = collision.collider.GetComponentInParent<Bumpable>();
            if (bumpable != null) surfaceName = bumpable.name;
            if (control != null && (other == control.transform || other.IsChildOf(control.transform))) { hit = true; newHit = true; controlHit = true; hitNewObstacle = control; }
            bool obstacleHit = false;
            for (int i = 0; i < arena.Obstacles.Count; i++)
            {
                GameObject obstacle = arena.Obstacles[i];
                if (obstacle == null || (other != obstacle.transform && !other.IsChildOf(obstacle.transform))) continue;
                hit = true;
                obstacleHit = true;
                if (i < oldCount) oldHit = true;
                else { newHit = true; if (hitNewObstacle == null) hitNewObstacle = obstacle; }
            }
            if (!obstacleHit && !controlHit && bumpable != null) { surfaceHit = true; if (countSurfaceAsHit) hit = true; }
        }
    }
}