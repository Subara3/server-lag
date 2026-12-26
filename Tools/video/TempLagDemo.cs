// 写しのプロジェクトだけに置く：紹介動画の「遅れの見本」の素材を書き出す。
// ping 500 で、決まった時刻にだけ入力を入れ、体がその分だけ遅れて動くところを撮る。音は取らない。
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PingGame.Tests
{
    public class TempLagDemo
    {
        static readonly string Root = (System.Environment.GetEnvironmentVariable("SERVER_LAG_VIDEO_WORK") ?? "VideoWork").Replace("\\", "/") + "/lagdemo";
        const int Fps = 30, W = 960, H = 540;
        // 入力の台本：始まり（秒）、長さ（秒）、向き（世界のx, z）
        static readonly float[][] Script =
        {
            new[] { 0.6f, 1.0f, 1f, 0f },
            new[] { 2.8f, 1.0f, -1f, 0f },
            new[] { 5.0f, 0.6f, 0f, 1f },
        };
        const float Length = 7.6f;

        Game game;
        Camera view;
        RenderTexture target;
        Texture2D image;
        StreamWriter log;
        List<Task> writes = new List<Task>();
        UnityEngine.Experimental.Rendering.GraphicsFormat format;
        float startAt = -1f;

        [UnityTest, Timeout(600000)]
        public IEnumerator Capture()
        {
            if (Directory.Exists(Root)) Directory.Delete(Root, true);
            Directory.CreateDirectory(Root);
            Random.InitState(7);
            Leaderboard.Persist = false;
            Time.captureFramerate = Fps;
            game = new GameObject("Game").AddComponent<Game>();
            game.tuning.obstaclesAtStart = 0;
            game.tuning.obstaclesMax = 0;
            game.tuning.lossFromLevel = 99;
            game.tuning.warpFromLevel = 99;
            game.tuning.demoAfterSeconds = 0f;
            game.tuning.debugKeys = false;
            yield return null;
            view = game.Orbit.GetComponent<Camera>();
            target = new RenderTexture(W, H, 24);
            view.targetTexture = target;
            image = new Texture2D(W, H, TextureFormat.RGB24, false);
            format = image.graphicsFormat;
            log = new StreamWriter(Root + "/log.txt", false);

            game.StartRun();
            game.Announcer.on = false;
            yield return null;
            game.SetLevel(7);
            typeof(Game).GetProperty("ShowGhost", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(game, true);
            game.Autopilot = Steer;
            // 段階が上がったときの帯が消えるまで待つ
            for (int i = 0; i < Fps * 4; i++)
            {
                game.Announcer.on = false;
                yield return null;
            }

            log.WriteLine("INFO ping=" + game.Ping + " yaw=" + game.Orbit.Yaw.ToString("0.0") + " at=" + game.Player.transform.position);
            startAt = Time.time;
            Rigidbody body = game.Player.GetComponent<Rigidbody>();
            int frames = Mathf.RoundToInt(Length * Fps);
            for (int frame = 0; frame < frames; frame++)
            {
                game.Announcer.on = false;
                yield return null;
                view.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                RenderTexture.active = null;
                byte[] raw = image.GetRawTextureData<byte>().ToArray();
                string file = Root + "/f" + frame.ToString("D5") + ".jpg";
                UnityEngine.Experimental.Rendering.GraphicsFormat f = format;
                writes.Add(Task.Run(() => File.WriteAllBytes(file, ImageConversion.EncodeArrayToJPG(raw, f, (uint)W, (uint)H, 0, 92))));
                Vector2 command = Steer();
                Vector3 v = body.linearVelocity;
                log.WriteLine("F " + frame + " t=" + (Time.time - startAt).ToString("0.000") + " cmd=" + command.x.ToString("0") + "," + command.y.ToString("0")
                    + " vel=" + v.x.ToString("0.00") + "," + v.z.ToString("0.00") + " state=" + game.State + " mode=" + game.Player.State + " drink=" + game.Drink.ToString("0"));
            }
            log.WriteLine("END");
        }

        Vector2 Steer()
        {
            if (startAt < 0f) return Vector2.zero;
            float t = Time.time - startAt;
            foreach (float[] step in Script)
            {
                if (t >= step[0] && t < step[0] + step[1]) return new Vector2(step[2], step[3]);
            }
            return Vector2.zero;
        }

        [TearDown]
        public void Finish()
        {
            Time.captureFramerate = 0;
            try { Task.WaitAll(writes.ToArray()); } catch (System.Exception) { }
            if (log != null) log.Dispose();
            if (view != null) view.targetTexture = null;
            if (game != null)
            {
                Object.Destroy(game.Player.gameObject);
                Object.Destroy(game.Orbit.gameObject);
                Object.Destroy(game.gameObject);
            }
        }
    }
}
