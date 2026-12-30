using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PingGame.Tests
{
    // 表紙の素材：ping 999 で、先に進んだ半透明の自分と、転ぶ体を、いくつかの角度から撮る。文字の表示は消す。
    public class TempCover
    {
        static readonly string Dir = (System.Environment.GetEnvironmentVariable("SERVER_LAG_VIDEO_WORK") ?? "VideoWork").Replace("\\", "/") + "/cover";
        Game game; Camera view; RenderTexture target; Vector2 dir;

        [UnityTest, Timeout(600000)]
        public IEnumerator Shots()
        {
            Directory.CreateDirectory(Dir);
            Random.InitState(5);
            Leaderboard.Persist = false;
            game = new GameObject("Game").AddComponent<Game>();
            game.tuning.debugKeys = false;
            game.tuning.demoAfterSeconds = 0f;
            game.tuning.lossFromLevel = 99;
            yield return null;
            view = game.Orbit.GetComponent<Camera>();
            target = new RenderTexture(2400, 1600, 24) { antiAliasing = 4 };
            view.targetTexture = target;
            foreach (Ui ui in Object.FindObjectsByType<Ui>(FindObjectsSortMode.None)) ui.Eye.enabled = false;
            game.StartRun();
            game.Autopilot = () => dir;
            yield return new WaitForSeconds(1f);
            game.SetLevel(10);
            for (int take = 0; take < 3; take++)
            {
                dir = Vector2.zero;
                yield return new WaitForSeconds(3.2f);
                Vector3 from = new Vector3(-7f, 0.9f, -2f + take * 1.5f);
                game.Player.transform.position = from;
                game.Player.GetComponent<Rigidbody>().position = from;
                dir = Vector2.right;
                yield return new WaitForSeconds(game.PingSeconds + 0.55f);
                yield return Burst("t" + take + "_run");
                game.Player.Knock(Vector3.left, BumpKind.Obstacle);
                for (int i = 0; i < 7; i++)
                {
                    yield return new WaitForSecondsRealtime(0.06f);
                    yield return Burst("t" + take + "_fall" + i);
                }
            }
            view.targetTexture = null;
            Object.Destroy(game.Player.gameObject);
            Object.Destroy(game.Orbit.gameObject);
            Object.Destroy(game.gameObject);
            yield return null;
        }

        IEnumerator Burst(string name)
        {
            float scale = Time.timeScale;
            Hud hud = game.GetComponent<Hud>();
            hud.enabled = false;
            yield return null;
            Vector3 old = view.transform.position; Quaternion turn = view.transform.rotation; float fov = view.fieldOfView;
            Vector3 body = game.Player.transform.position;
            // 進む向き（+x）の斜め前、低い位置から。分身は体の先にいる
            Vector3[] eyes = { new Vector3(-2.3f, -0.1f, -1.9f), new Vector3(-1.6f, 0f, -2.7f), new Vector3(-2.6f, 0.5f, -1.3f) };
            for (int i = 0; i < eyes.Length; i++)
            {
                view.transform.position = body + eyes[i];
                view.transform.LookAt(body + new Vector3(1.6f, 0.45f, -0.1f));
                view.fieldOfView = 52f;
                // 転ぶと消えていく分身を、表紙では走っているときの濃さで残す
                typeof(InputGhost).GetMethod("Paint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(game.Ghost, new object[] { 1f, Hud.Cyan, 0f });
                view.Render();
                RenderTexture small = RenderTexture.GetTemporary(target.width, target.height, 0);
                Graphics.Blit(target, small);
                RenderTexture.active = small;
                Texture2D image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(small);
                File.WriteAllBytes(Dir + "/" + name + "_c" + i + ".jpg", image.EncodeToJPG(95));
                Object.Destroy(image);
            }
            view.transform.SetPositionAndRotation(old, turn);
            view.fieldOfView = fov;
            hud.enabled = true;
            Debug.Log("GSHOT " + name + " ghost=" + game.Ghost.Strength.ToString("0.00") + " dist=" + game.Ghost.Distance.ToString("0.00") + " state=" + game.Player.State + " ts=" + scale);
        }
    }
}
