using System.IO;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 持ち帰れる成績カード（1200×630の画像）。転んだ瞬間の写真に、届けたping・呼び名・成績・その日の順位を重ねる。
    /// 画面の表示と同じ描き方（Ui）で、画面には出さずに画像へ描く。
    /// </summary>
    public class ResultCard : MonoBehaviour
    {
        const int Width = 1200, Height = 630;

        public Texture2D Texture { get; private set; }

        RenderTexture target;
        Ui ui;

        /// <param name="game">結果を読むゲーム。</param>
        /// <param name="photo">転んだ瞬間（または最後）の写真。無ければ文字だけのカードになる。</param>
        public void Render(Game game, Texture photo)
        {
            if (ui == null)
            {
                target = new RenderTexture(Width, Height, 16, RenderTextureFormat.ARGB32) { name = "Result Card Target" };
                ui = Ui.CreateOffscreen(transform, target);
            }
            Color ink = Hud.Ink, paper = Hud.Paper, hot = Hud.Hot, dim = Hud.Dim;
            const Ui.FontKind Label = Ui.FontKind.Label;

            ui.Begin();
            float w = ui.Width; // 高さを720としたときの横幅（約1371）
            ui.Box(new Rect(0f, 0f, w, Ui.Height), ink);

            // 写真は上に、横幅いっぱいに置く（中継カメラと同じ縦横比）。下のほうは文字が読めるよう暗くする。
            float photoHeight = w * 384f / 896f;
            if (photo != null) ui.Image(new Rect(0f, 0f, w, photoHeight), photo);
            Color clear = new Color(ink.r, ink.g, ink.b, 0f), shade = new Color(ink.r, ink.g, ink.b, 0.8f);
            ui.Quad(new Vector2(0f, 300f), new Vector2(w, 300f), new Vector2(w, photoHeight + 2f), new Vector2(0f, photoHeight + 2f), clear, clear, shade, shade);

            // 下の斜めの帯
            ui.Quad(new Vector2(0f, 548f), new Vector2(w, 488f), new Vector2(w, Ui.Height), new Vector2(0f, Ui.Height), ink);
            ui.Quad(new Vector2(0f, 536f), new Vector2(w, 476f), new Vector2(w, 488f), new Vector2(0f, 548f), hot);
            ui.Quad(new Vector2(w - 330f, 500f), new Vector2(w, 488f), new Vector2(w, Ui.Height), new Vector2(w - 330f, Ui.Height),
                new Color(hot.r, hot.g, hot.b, 0.16f), Ui.Pattern.Stripes, 26f);

            // 左上：ゲームの名前
            string title = string.IsNullOrEmpty(game.tuning.title) ? "PING" : game.tuning.title.ToUpperInvariant();
            float titleWidth = ui.Measure(title, 44f) + 90f;
            ui.Slab(new Rect(-34f, 34f, titleWidth, 58f), hot);
            ui.Slab(new Rect(-40f, 26f, titleWidth, 58f), ink);
            ui.Text(title, 30f, 30f, 44f, hot);
            if (game.Booth != null && game.Booth.eventName.Length > 0)
            {
                ui.Text("AT " + game.Booth.eventName, 34f, 98f, 24f, paper, TextAnchor.UpperLeft, Label, 0f);
            }

            // 左下：届けたping
            bool delivered = game.ClearedPing > 0;
            string headline = delivered ? "PING " + game.ClearedPing : "NO DELIVERY";
            ui.Text(delivered ? "I SURVIVED UP TO" : "NOT A SINGLE DRINK ARRIVED", 44f, 378f, 28f, paper, TextAnchor.UpperLeft, Label, 0f);
            ui.TextShadow(headline, 34f, 372f, 196f, paper, hot, TextAnchor.UpperLeft, Ui.FontKind.Display, Ui.Slant, 9f);
            string connection = "CONNECTION: " + Hud.RankName(game.ClearedPing).ToUpperInvariant();
            float nameWidth = ui.Measure(connection, 34f) + 56f;
            ui.Slab(new Rect(38f, 610f, nameWidth, 50f), hot);
            ui.Text(connection, 70f, 615f, 34f, ink);
            string stats = game.Deliveries + " DELIVERED   /   " + Count(game.Crashes, "CRASH", "CRASHES") + "   /   " + game.PeopleKnocked + " KNOCKED OVER";
            ui.Text(stats, 46f, 672f, 24f, dim, TextAnchor.UpperLeft, Label, 0f);

            // 右下：その日の順位
            if (game.Rank > 0)
            {
                ui.Text("#" + game.Rank + " TODAY", w - 40f, 536f, 92f, paper, TextAnchor.UpperRight);
                string count = "OF " + game.RankOutOf + (game.RankOutOf == 1 ? " RUN" : " RUNS") + "   /   RUN #" + game.LastRun.number;
                if (game.PlayerName.Length > 0) count = game.PlayerName + "   /   " + count;
                ui.Text(count, w - 44f, 648f, 24f, hot, TextAnchor.UpperRight, Label, 0f);
            }

            // 右上：挑戦用のQRコード
            if (game.ShareCode != null)
            {
                const float Code = 196f;
                Rect code = new Rect(w - Code - 44f, 40f, Code, Code);
                ui.Box(new Rect(code.x - 12f, code.y - 12f, code.width + 24f, code.height + 24f), paper);
                ui.Image(code, game.ShareCode);
                ui.Slab(new Rect(code.x - 22f, code.yMax + 20f, Code + 40f, 40f), hot);
                ui.Text("BEAT THIS RUN", code.center.x + 4f, code.yMax + 24f, 28f, ink, TextAnchor.UpperCenter);
            }
            ui.End();
            ui.Eye.Render();

            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            if (Texture == null) Texture = new Texture2D(Width, Height, TextureFormat.RGB24, false) { name = "Result Card" };
            Texture.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
            Texture.Apply();
            RenderTexture.active = before;

            // 描き終えたら、部品を全部しまう
            ui.Begin();
            ui.End();
        }

        void OnDestroy()
        {
            if (target != null) target.Release();
        }

        /// <summary>カードをPNGで保存し、保存先を返す。失敗したら null。</summary>
        public string Save(string directory, string fileName)
        {
            if (Texture == null) return null;
            try
            {
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, fileName);
                File.WriteAllBytes(path, Texture.EncodeToPNG());
                return path;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Result card could not be saved: " + e.Message);
                return null;
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void PingGameDownload(string fileName, byte[] data, int length);
#endif

        /// <summary>ブラウザ版かどうか。ブラウザ版ではファイルに保存できないので、ダウンロードで渡す。</summary>
        public static bool CanDownload
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>ブラウザ版で、カードの画像をダウンロードさせる。ほかの環境では何もしない。</summary>
        public void Download(string fileName)
        {
            if (Texture == null) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            byte[] png = Texture.EncodeToPNG();
            PingGameDownload(fileName, png, png.Length);
#endif
        }

        static string Count(int count, string one, string many)
        {
            return count + " " + (count == 1 ? one : many);
        }
    }
}
