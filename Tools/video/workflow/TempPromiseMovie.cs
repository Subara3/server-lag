using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PingGame.Tests
{
    // 手を離した瞬間に分身が立っていた場所と、体が止まった場所を1枚に写す
    public class TempPromiseMovie
    {
        static readonly string Dir = System.Environment.GetEnvironmentVariable("SERVER_LAG_VIDEO_WORK") + "/";
        Game game; Camera view; RenderTexture target; Vector2 dir;

        int tick, saved;

        void Frame(string version, Transform mark)
        {
            if (tick++ % 2 != 0) return;
            float x = game.Player.transform.position.x;
            if (mark != null) x = Mathf.Min(x, mark.position.x + 0.3f);
            Vector3 middle = new Vector3(x, 0.95f, 0f);
            view.transform.position = middle + new Vector3(0f, 0.7f, -6.2f);
            view.transform.LookAt(middle);
            view.targetTexture = target;
            view.Render();
            RenderTexture small = RenderTexture.GetTemporary(1920, 1080, 0);
            Graphics.Blit(target, small);
            RenderTexture.active = small;
            Texture2D shot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            shot.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(small);
            File.WriteAllBytes(Dir + version + "/" + (saved++).ToString("0000") + ".jpg", shot.EncodeToJPG(92));
            Object.Destroy(shot);
            view.targetTexture = null;
        }

        [UnityTest]
        public IEnumerator Shots()
        {
            float fade = (float)typeof(InputGhost).GetField("FadeFrom", BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue();
            string version = fade < 0.5f ? "old" : "new";
            Random.InitState(7);
            Leaderboard.Persist = false;
            game = new GameObject("Game").AddComponent<Game>();
            game.tuning.demoAfterSeconds = 0f;
            game.tuning.obstaclesAtStart = 0; game.tuning.obstaclesMax = 0;
            game.tuning.lossFromLevel = 99; game.tuning.warpFromLevel = 99;
            yield return null;
            view = game.Orbit.GetComponent<Camera>();
            target = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            foreach (Ui ui in Object.FindObjectsByType<Ui>(FindObjectsSortMode.None)) ui.Eye.enabled = false;
            game.GetComponent<Hud>().enabled = false;
            game.Autopilot = () => dir;
            Time.captureDeltaTime = 1f / 60f;
            foreach (int level in new[] { 7 })
            {
                dir = Vector2.zero;
                game.StartRun();
                game.SetLevel(level);
                Vector3 at = new Vector3(-6f, 0.9f, 0f);
                game.Player.transform.position = at;
                game.Player.GetComponent<Rigidbody>().position = at;
                yield return new WaitForSeconds(0.6f);
                game.Orbit.enabled = false;
                float fov = view.fieldOfView;
                view.fieldOfView = 30f;
                dir = Vector2.right;
                float until = Time.time + game.PingSeconds + 0.7f;
                while (Time.time < until) { yield return null; Frame(version, null); }
                Transform figure = game.Ghost.transform.Find("Figure");
                typeof(InputGhost).GetMethod("Paint", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(game.Ghost, new object[] { 1f, Hud.Cyan, 0f });
                Transform mark = Object.Instantiate(figure.gameObject).transform;
                mark.SetPositionAndRotation(figure.position, figure.rotation);
                foreach (Animator a in mark.GetComponentsInChildren<Animator>()) a.enabled = false;
                foreach (Renderer r in mark.GetComponentsInChildren<Renderer>()) { r.enabled = true; r.sharedMaterial = new Material(r.sharedMaterial); }
                Vector3 predicted = figure.position;
                dir = Vector2.zero;
                Debug.Log($"GSHOT {version} release frame={saved}");
                until = Time.time + game.PingSeconds + 1.8f;
                while (Time.time < until) { yield return null; Frame(version, mark); }
                Vector3 body = game.Player.transform.position;
                Debug.Log($"GSHOT {version} ping={game.tuning.pings[level]} predicted={predicted.x:F3} body={body.x:F3} miss={Arena.FlatDistance(predicted, body):F3}");
                view.targetTexture = null;
                view.fieldOfView = fov;
                game.Orbit.enabled = true;
                Object.Destroy(mark.gameObject);
            }
            Time.captureDeltaTime = 0f;
            Object.Destroy(game.Player.gameObject); Object.Destroy(game.Orbit.gameObject); Object.Destroy(game.gameObject);
            yield return null;
        }
    }
}
