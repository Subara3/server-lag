// 紹介動画の素材（連番の画像と、ゲームの音）を書き出す PlayMode テスト。
// ふだんのテストには入れない。撮るときだけ Assets/Tests/PlayMode/ に写して、unity test --filter PingGame.Tests.TempVideo で動かす。
// 音は AudioRenderer で取り出す。取り出している間、Unity は機械のスピーカーへは無音を出す。
using System.Collections;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.TestTools;

namespace PingGame.Tests
{
    public class TempVideo
    {
        // 書き出し先。環境変数 SERVER_LAG_VIDEO_WORK で指定する
        static readonly string Root = (System.Environment.GetEnvironmentVariable("SERVER_LAG_VIDEO_WORK") ?? "VideoWork").Replace("\\", "/");
        const int Fps = 30, W = 1920, H = 1080;
        Game game;
        Camera view;
        RenderTexture target;
        Texture2D image;
        FileStream audio;
        StreamWriter log, audience;
        // VIDEO_DRY=1 のときは絵と音を書かず、どんな展開になるかの記録だけを取る（よい種を探すため）
        static readonly bool Dry = System.Environment.GetEnvironmentVariable("VIDEO_DRY") == "1";
        string lastAudience = "";
        int frame, channels;
        bool recording;
        string last = "";
        byte[] bytes = new byte[0];
        List<Task> writes = new List<Task>();
        UnityEngine.Experimental.Rendering.GraphicsFormat format;
        float realStart;

        [UnityTest, Timeout(3000000)]
        public IEnumerator Capture()
        {
            string frames = Root + "/frames";
            if (!Dry && Directory.Exists(frames)) Directory.Delete(frames, true);
            Directory.CreateDirectory(frames);
            int seed = 1;
            int.TryParse(System.Environment.GetEnvironmentVariable("VIDEO_SEED"), out seed);
            Random.InitState(seed);
            Leaderboard.Persist = false;
            Time.captureFramerate = Fps;
            // 実時間でも1コマ1/30秒になるようにする（実時間で動く演出を、動画の時間とそろえるため）
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Fps;
            game = new GameObject("Game").AddComponent<Game>();
            game.tuning.shareUrl = "https://subara3.com/freegame/server-lag/";
            game.tuning.demoAfterSeconds = 0f;
            game.tuning.debugKeys = false;
            yield return null;
            view = game.Orbit.GetComponent<Camera>();
            target = new RenderTexture(W, H, 24);
            view.targetTexture = target;
            image = new Texture2D(W, H, TextureFormat.RGB24, false);
            format = image.graphicsFormat;
            log = new StreamWriter(Root + (Dry ? "/dry" + seed + ".txt" : "/events.txt"), false);
            audio = new FileStream(Root + (Dry ? "/dry.f32" : "/audio.f32"), FileMode.Create);
            if (!Dry) audience = new StreamWriter(Root + "/audience.jsonl", false);

            // 順位表に見本の記録を入れておく
            string today = Leaderboard.Today;
            game.Board.Add(new RunRecord { ping = 300, seconds = 62.4f, crashes = 4, knocked = 3, date = today, name = "AAA" });
            game.Board.Add(new RunRecord { ping = 150, seconds = 41.0f, crashes = 5, knocked = 2, date = today, name = "BOB" });
            game.Board.Add(new RunRecord { ping = 60, seconds = 19.5f, crashes = 6, knocked = 1, date = today });

            channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            bool started = AudioRenderer.Start();
            log.WriteLine("INFO seed=" + seed + " rate=" + AudioSettings.outputSampleRate + " mode=" + AudioSettings.speakerMode + " audioStarted=" + started + " unscaled0=" + Time.unscaledTime.ToString("0.000"));
            log.Flush();
            Assert.IsTrue(started, "AudioRenderer を始められない");
            recording = true;
            // 取り出しを始めてから音量を上げる（スピーカーには出ない）
            game.AllowSoundForCapture(true);      // 取り出している間だけ。スピーカーへは無音が出ている
            game.SetMuted(false, false);

            // 題名
            realStart = Time.realtimeSinceStartup;
            for (int i = 0; i < Fps * 12; i++) yield return Frame();
            log.WriteLine("INFO realPerFrameMs=" + ((Time.realtimeSinceStartup - realStart) * 1000f / (Fps * 12)).ToString("0.0"));
            log.WriteLine("INFO unscaledAfterTitle=" + Time.unscaledTime.ToString("0.000") + " time=" + Time.time.ToString("0.000"));

            // 1回ぶんを、ゲーム自身の自動操作で遊ぶ
            Random.InitState(seed);
            game.StartRun();
            float foresight = 0.5f, reaction = 0.3f;
            float.TryParse(System.Environment.GetEnvironmentVariable("VIDEO_FORESIGHT"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out foresight);
            float.TryParse(System.Environment.GetEnvironmentVariable("VIDEO_REACTION"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out reaction);
            Bot bot = new Bot(game) { foresight = foresight, reaction = reaction };
            log.WriteLine("INFO foresight=" + foresight + " reaction=" + reaction);
            game.Autopilot = bot.Steer;
            PropertyInfo yaw = typeof(OrbitCamera).GetProperty("Yaw");
            int guard = Fps * 200;
            while (game.State == GameState.Playing && guard-- > 0)
            {
                // 人がマウスで向きを変えるように、視点を届け先のほうへゆっくり回す
                Vector3 to = game.TargetPoint - game.Player.transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 9f)
                {
                    float want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    yaw.SetValue(game.Orbit, Mathf.LerpAngle(game.Orbit.Yaw, want, 1f - Mathf.Exp(-1.5f / Fps)));
                }
                yield return Frame();
            }
            game.Autopilot = null;

            // 結果
            guard = Fps * 12;
            while (!game.ResultShown && guard-- > 0) yield return Frame();
            for (int i = 0; i < Fps * 3; i++) yield return Frame();
            if (game.Rank >= 1 && game.Rank <= 5)
            {
                game.Names.Open(game.Rank);
                for (int i = 0; i < Fps * 1; i++) yield return Frame();
                foreach (char c in "LAG")
                {
                    game.Names.Type(c);
                    for (int i = 0; i < 12; i++) yield return Frame();
                }
                for (int i = 0; i < 15; i++) yield return Frame();
                game.Names.Confirm();
            }
            for (int i = 0; i < Fps * 8; i++) yield return Frame();

            // 担当者向けのまとめ
            game.GetComponent<Hud>().showStats = true;
            for (int i = 0; i < Fps * 5; i++) yield return Frame();
            game.GetComponent<Hud>().showStats = false;
            for (int i = 0; i < 10; i++) yield return Frame();
            // 最後に題名へ戻る（ここに、作り方と入手先の文字を重ねる）
            game.ReturnToTitle();
            log.WriteLine("END f=" + frame);
            for (int i = 0; i < Fps * 11; i++) yield return Frame();
            Task.WaitAll(writes.ToArray());
            log.WriteLine("INFO realPerFrameMsAll=" + ((Time.realtimeSinceStartup - realStart) * 1000f / Mathf.Max(1, frame)).ToString("0.0"));
            log.WriteLine("INFO frames=" + frame + " ping=" + game.Ping + " deliveries=" + game.Deliveries + " crashes=" + game.Crashes + " rank=" + game.Rank + " elapsed=" + game.Elapsed.ToString("0.0"));
        }

        [TearDown]
        public void Finish()
        {
            // 先に音を消してから、取り出しをやめる
            AudioListener.volume = 0f;
            if (game != null)
            {
                game.SetMuted(true, false);
                game.AllowSoundForCapture(false);
            }
            if (recording) AudioRenderer.Stop();
            recording = false;
            Time.captureFramerate = 0;
            Application.targetFrameRate = -1;
            try { Task.WaitAll(writes.ToArray()); } catch (System.Exception) { }
            if (log != null) log.Dispose();
            if (audio != null) audio.Dispose();
            if (audience != null) audience.Dispose();
            if (view != null) view.targetTexture = null;
            if (game != null)
            {
                Object.Destroy(game.Player.gameObject);
                Object.Destroy(game.Orbit.gameObject);
                Object.Destroy(game.gameObject);
            }
        }

        IEnumerator Frame()
        {
            // 動画では、ゲーム内の実況は切る（動画の実況の声と重なるため）
            game.Announcer.on = false;
            yield return null;
            if (!Dry)
            {
                view.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                RenderTexture.active = null;
                // 画像の圧縮と保存は、別のスレッドに任せる
                byte[] raw = image.GetRawTextureData<byte>().ToArray();
                string file = Root + "/frames/f" + frame.ToString("D5") + ".jpg";
                UnityEngine.Experimental.Rendering.GraphicsFormat f = format;
                writes.RemoveAll(t => t.IsCompleted);
                if (writes.Count > 90) Task.WaitAll(writes.ToArray());
                writes.Add(Task.Run(() => File.WriteAllBytes(file, ImageConversion.EncodeArrayToJPG(raw, f, (uint)W, (uint)H, 0, 90))));
            }

            int samples = AudioRenderer.GetSampleCountForCaptureFrame();
            NativeArray<float> buffer = new NativeArray<float>(samples * channels, Allocator.Temp);
            if (AudioRenderer.Render(buffer))
            {
                float[] data = buffer.ToArray();
                if (bytes.Length != data.Length * 4) bytes = new byte[data.Length * 4];
                System.Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
                audio.Write(bytes, 0, bytes.Length);
            }
            buffer.Dispose();

            // 観客用画面に送られる中身を、変わったコマだけ書いておく（同じ回の観客用画面を、あとで描くため）
            if (audience != null && game.Audience != null)
            {
                string json = JsonUtility.ToJson(game.Audience);
                if (json != lastAudience) audience.WriteLine(frame + "\t" + json);
                lastAudience = json;
            }

            bool warp = false;
            if (frame % 5 == 0)
            {
                foreach (Warper w in Object.FindObjectsByType<Warper>(FindObjectsSortMode.None)) warp |= w.IsTelegraphing;
            }
            string now = game.State + " ping=" + game.Ping + " del=" + game.Deliveries + " crash=" + game.Crashes + " knocked=" + game.PeopleKnocked
                + " warn=" + (game.LossWarning > 0f ? 1 : 0) + " loss=" + (game.LossActive ? 1 : 0) + " result=" + (game.ResultShown ? 1 : 0)
                + " name=" + (game.Names.Active ? 1 : 0) + " stats=" + (game.GetComponent<Hud>().showStats ? 1 : 0);
            if (now != last)
            {
                log.WriteLine("EVT f=" + frame + " " + now + " drink=" + game.Drink.ToString("0") + " t=" + game.Elapsed.ToString("0.0"));
                log.Flush();
                last = now;
            }
            if (warp) { log.WriteLine("WARP f=" + frame); }
            frame++;
        }
    }
}
