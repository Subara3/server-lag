using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace PingGame
{
    /// <summary>
    /// 会場の看板に出す広告。銘柄はすべて架空で、絵は起動時にコードで描く（画像ファイルは持たない）。
    /// 横長（外周の壁、8:1）と縦長（スクリーン両脇、14:15）の2種類を作る。
    /// ブースの設定で画像ファイルが指定されたときは、その画像に差し替える（StreamingAssets から読む）。
    /// </summary>
    public class Ads : MonoBehaviour
    {
        public const int WideWidth = 1024, WideHeight = 128;
        public const int TallWidth = 560, TallHeight = 600;

        public enum Motif { Mug, Pizza, Pigeon, Wifi, Bolt, Bed, Badge, Keys, Plus, Initial }

        public class Ad
        {
            public string brand, tagline, small;
            public Color back, ink, accent;
            public Motif motif;
        }

        /// <summary>はじめから入っている広告。実在の会社・商品の名前は入れない（どれもラグにちなんだ冗談）。</summary>
        public static readonly Ad[] House =
        {
            new Ad
            {
                brand = "LAGGER", tagline = "THE DRINK THAT ARRIVES LATE", small = "SERVED 999 MS COLD", motif = Motif.Mug,
                back = new Color(0.95f, 0.62f, 0.08f), ink = new Color(0.13f, 0.07f, 0.02f), accent = new Color(1f, 0.96f, 0.86f)
            },
            new Ad
            {
                brand = "PACKET LOSS PIZZA", tagline = "1 IN 5 SLICES NEVER ARRIVES", small = "DELIVERY NOT GUARANTEED", motif = Motif.Pizza,
                back = new Color(0.74f, 0.1f, 0.1f), ink = new Color(1f, 0.95f, 0.84f), accent = new Color(1f, 0.8f, 0.2f)
            },
            new Ad
            {
                brand = "PIGEON NET", tagline = "FIBER IS FAST. BIRDS ARE LOYAL.", small = "CARRIER-GRADE CARRIER PIGEONS", motif = Motif.Pigeon,
                back = new Color(0.04f, 0.42f, 0.45f), ink = new Color(0.95f, 1f, 1f), accent = new Color(1f, 0.82f, 0.2f)
            },
            new Ad
            {
                brand = "HOTEL WI-FI CO.", tagline = "FREE* INTERNET", small = "*LOBBY ONLY. ONE BAR.", motif = Motif.Wifi,
                back = new Color(0.05f, 0.08f, 0.24f), ink = new Color(0.96f, 0.8f, 0.38f), accent = new Color(0.95f, 0.97f, 1f)
            },
            new Ad
            {
                brand = "RUBBERBAND", tagline = "ENERGY THAT SNAPS YOU BACK", small = "NOW IN TELEPORT FLAVOR", motif = Motif.Bolt,
                back = new Color(0.58f, 0.8f, 0.06f), ink = new Color(0.05f, 0.08f, 0.02f), accent = new Color(0.9f, 0.1f, 0.55f)
            },
            new Ad
            {
                brand = "AFK MATTRESS", tagline = "BE RIGHT BACK. IN 8 HOURS.", small = "SLEEP MODE FOR HUMANS", motif = Motif.Bed,
                back = new Color(0.3f, 0.17f, 0.66f), ink = new Color(1f, 1f, 1f), accent = new Color(0.55f, 0.9f, 1f)
            },
            new Ad
            {
                brand = "DIAL-UP TELECOM", tagline = "56K OF PURE SPEED", small = "PLEASE DO NOT PICK UP THE PHONE", motif = Motif.Badge,
                back = new Color(0.82f, 0.8f, 0.7f), ink = new Color(0.08f, 0.16f, 0.5f), accent = new Color(0.82f, 0.12f, 0.1f)
            },
            new Ad
            {
                brand = "CTRL+Z INSURANCE", tagline = "UNDO YOUR LAST CRASH", small = "COVERS SPILLS, TRIPS AND TELEPORTS", motif = Motif.Keys,
                back = new Color(0.07f, 0.07f, 0.09f), ink = new Color(0.96f, 0.96f, 0.93f), accent = new Color(1f, 0.5f, 0.1f)
            },
            new Ad
            {
                brand = "YOUR LOGO HERE", tagline = "THIS SPOT IS OPEN", small = "SPONSORS WANTED", motif = Motif.Plus,
                back = new Color(0.03f, 0.04f, 0.09f), ink = new Color(0.96f, 0.96f, 0.93f), accent = new Color(1f, 0.45f, 0.75f)
            }
        };

        // 名前だけ渡されたスポンサー用の色（背景、文字、差し色）
        static readonly Color[][] Palettes =
        {
            new[] { new Color(0.05f, 0.08f, 0.24f), new Color(0.96f, 0.96f, 0.93f), new Color(1f, 0.82f, 0.2f) },
            new[] { new Color(0.74f, 0.1f, 0.1f), new Color(1f, 0.95f, 0.84f), new Color(1f, 0.8f, 0.2f) },
            new[] { new Color(0.04f, 0.42f, 0.45f), new Color(0.95f, 1f, 1f), new Color(1f, 0.82f, 0.2f) },
            new[] { new Color(0.07f, 0.07f, 0.09f), new Color(0.96f, 0.96f, 0.93f), new Color(1f, 0.5f, 0.1f) }
        };

        /// <summary>横長の広告（外周の壁用）。</summary>
        public readonly List<Texture> Wide = new List<Texture>();
        /// <summary>縦長の広告（スクリーン両脇用）。</summary>
        public readonly List<Texture> Tall = new List<Texture>();
        /// <summary>中身が入れ替わるたびに増える。看板はこれを見て貼り直す。</summary>
        public int Version { get; private set; }

        readonly List<RenderTexture> owned = new List<RenderTexture>();
        readonly List<Texture2D> loaded = new List<Texture2D>();
        Ui ui;

        /// <summary>スポンサーの名前から、広告の中身を作る。small は小さい行（大会名など）。</summary>
        public static Ad[] FromNames(string[] names, string small)
        {
            Ad[] ads = new Ad[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                Color[] palette = Palettes[i % Palettes.Length];
                ads[i] = new Ad
                {
                    brand = names[i],
                    tagline = "OFFICIAL PARTNER",
                    small = string.IsNullOrEmpty(small) ? "PROUD SPONSOR" : small,
                    motif = Motif.Initial,
                    back = palette[0],
                    ink = palette[1],
                    accent = palette[2]
                };
            }
            return ads;
        }

        /// <summary>広告を描き直す。前の絵は捨てる。</summary>
        public void Show(Ad[] ads)
        {
            if (ads == null || ads.Length == 0) return;
            Clear();
            foreach (Ad ad in ads)
            {
                Wide.Add(Render(ad, false));
                Tall.Add(Render(ad, true));
            }
            Version++;
        }

        void Clear()
        {
            Wide.Clear();
            Tall.Clear();
            foreach (RenderTexture texture in owned)
            {
                if (texture != null) texture.Release();
            }
            owned.Clear();
        }

        void OnDestroy()
        {
            Clear();
            foreach (Texture2D texture in loaded)
            {
                if (texture != null) Destroy(texture);
            }
        }

        RenderTexture Render(Ad ad, bool tall)
        {
            RenderTexture target = new RenderTexture(tall ? TallWidth : WideWidth, tall ? TallHeight : WideHeight, 16, RenderTextureFormat.ARGB32)
            {
                name = "Ad " + ad.brand + (tall ? " (tall)" : " (wide)"),
                useMipMap = true,
                autoGenerateMips = true,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                wrapMode = TextureWrapMode.Clamp
            };
            owned.Add(target);

            if (ui == null) ui = Ui.CreateOffscreen(transform, target);
            ui.Eye.targetTexture = target;
            ui.Begin();
            if (tall) DrawTall(ad);
            else DrawWide(ad);
            ui.End();
            ui.Eye.Render();
            return target;
        }

        // ---- 横長（高さ720に対して横幅5760） ----

        void DrawWide(Ad ad)
        {
            const Ui.FontKind Label = Ui.FontKind.Label;
            float w = ui.Width;
            ui.Box(new Rect(0f, 0f, w, Ui.Height), ad.back);
            ui.Slab(new Rect(w * 0.6f, 0f, w * 0.5f, Ui.Height), Shade(ad.back, 0.8f));
            ui.Box(new Rect(0f, 0f, w, Ui.Height), new Color(ad.ink.r, ad.ink.g, ad.ink.b, 0.05f), Ui.Pattern.Halftone, 96f);

            DrawMotif(ad, new Vector2(430f, 360f), 270f, ad.back);

            const float Left = 860f;
            float brandSize = 430f;
            float brandWidth = ui.Measure(ad.brand, brandSize);
            float limit = w * 0.46f;
            if (brandWidth > limit)
            {
                brandSize *= limit / brandWidth;
                brandWidth = limit;
            }
            ui.Text(ad.brand, Left, 360f - brandSize * 0.6f, brandSize, ad.ink);

            float tagLeft = Left + brandWidth + 300f;
            float room = w - 180f - tagLeft;
            float tagSize = 250f;
            float tagWidth = ui.Measure(ad.tagline, tagSize, Label);
            if (tagWidth > room) tagSize *= room / tagWidth;
            ui.Slab(new Rect(tagLeft - 170f, 110f, 34f, 500f), ad.accent);
            ui.Text(ad.tagline, tagLeft, 360f - tagSize * 0.6f, tagSize, ad.ink, TextAnchor.UpperLeft, Label, 0f);
        }

        // ---- 縦長（高さ720に対して横幅672） ----

        void DrawTall(Ad ad)
        {
            const Ui.FontKind Label = Ui.FontKind.Label;
            float w = ui.Width;
            float middle = w * 0.5f;
            ui.Box(new Rect(0f, 0f, w, Ui.Height), ad.back);
            ui.Quad(new Vector2(0f, 0f), new Vector2(w, 0f), new Vector2(w, 344f), new Vector2(0f, 374f), Shade(ad.back, 0.82f));
            ui.Box(new Rect(0f, 0f, w, Ui.Height), new Color(ad.ink.r, ad.ink.g, ad.ink.b, 0.05f), Ui.Pattern.Halftone, 20f);

            DrawMotif(ad, new Vector2(middle, 190f), 150f, Shade(ad.back, 0.82f));

            // 銘柄。長いときは2行に分ける
            string[] lines = { ad.brand };
            float size = Fit(ad.brand, 150f, w - 70f, Ui.FontKind.Display);
            if (size < 96f && ad.brand.IndexOf(' ') > 0)
            {
                lines = TwoLines(ad.brand);
                size = Mathf.Min(Fit(lines[0], 104f, w - 70f, Ui.FontKind.Display), Fit(lines[1], 104f, w - 70f, Ui.FontKind.Display));
            }
            float y = lines.Length == 1 ? 384f : 364f;
            foreach (string line in lines)
            {
                ui.Text(line, middle, y, size, ad.ink, TextAnchor.UpperCenter);
                y += size * 0.98f;
            }

            // 売り文句
            y += 14f;
            string[] tag = ui.Measure(ad.tagline, 46f, Label) > w - 80f ? TwoLines(ad.tagline) : new[] { ad.tagline };
            foreach (string line in tag)
            {
                float tagSize = Fit(line, 46f, w - 60f, Label);
                ui.Text(line, middle, y, tagSize, ad.ink, TextAnchor.UpperCenter, Label, 0f);
                y += 50f;
            }

            // 下の帯
            ui.Quad(new Vector2(0f, 652f), new Vector2(w, 626f), new Vector2(w, Ui.Height), new Vector2(0f, Ui.Height), ad.accent);
            float smallSize = Fit(ad.small, 34f, w - 50f, Label);
            ui.Text(ad.small, middle, 668f, smallSize, Contrast(ad.accent), TextAnchor.UpperCenter, Label, 0f);
        }

        float Fit(string content, float size, float maxWidth, Ui.FontKind kind)
        {
            float width = ui.Measure(content, size, kind);
            return width > maxWidth ? size * maxWidth / width : size;
        }

        // まんなかに近い空白で2行に分ける
        static string[] TwoLines(string text)
        {
            int best = -1;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ' ' && (best < 0 || Mathf.Abs(i - text.Length / 2) < Mathf.Abs(best - text.Length / 2))) best = i;
            }
            return best < 0 ? new[] { text } : new[] { text.Substring(0, best), text.Substring(best + 1) };
        }

        static Color Shade(Color color, float factor)
        {
            return new Color(color.r * factor, color.g * factor, color.b * factor, 1f);
        }

        // 明るい色の上には黒、暗い色の上には白
        static Color Contrast(Color back)
        {
            float light = back.r * 0.3f + back.g * 0.59f + back.b * 0.11f;
            return light > 0.5f ? new Color(0.06f, 0.06f, 0.08f) : new Color(0.97f, 0.97f, 0.94f);
        }

        // ---- しるし（丸・四角・三角だけで描く） ----

        // 円弧（角度は度。0 が右、-90 が上）
        void Arc(Vector2 center, float radius, float from, float to, float thickness, Color color)
        {
            const int Steps = 12;
            Vector2 last = Vector2.zero;
            for (int i = 0; i <= Steps; i++)
            {
                float angle = Mathf.Lerp(from, to, i / (float)Steps) * Mathf.Deg2Rad;
                Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (i > 0) ui.Line(last, point, thickness, color);
                ui.Disc(point, thickness * 0.5f, color);
                last = point;
            }
        }

        // ground は、しるしの後ろの地の色（欠けた形を描くのに使う）
        void DrawMotif(Ad ad, Vector2 c, float r, Color ground)
        {
            Color ink = ad.ink, accent = ad.accent, back = ad.back;
            switch (ad.motif)
            {
                case Motif.Mug:
                {
                    // ジョッキと泡
                    ui.Ring(c + new Vector2(r * 0.5f, r * 0.12f), r * 0.42f, 0.34f, ink);
                    ui.Box(new Rect(c.x - r * 0.62f, c.y - r * 0.5f, r * 1.1f, r * 1.3f), ink);
                    ui.Box(new Rect(c.x - r * 0.5f, c.y - r * 0.3f, r * 0.86f, r * 0.98f), Shade(back, 1.08f));
                    for (int i = 0; i < 4; i++) ui.Disc(c + new Vector2(-r * 0.52f + i * r * 0.3f, -r * 0.52f - (i % 2) * r * 0.1f), r * 0.24f, accent);
                    break;
                }
                case Motif.Pizza:
                {
                    // 1切れ欠けたピザ
                    ui.Disc(c, r, new Color(0.83f, 0.55f, 0.22f));
                    ui.Disc(c, r * 0.84f, accent);
                    Vector2[] spots = { new Vector2(-0.4f, -0.3f), new Vector2(0.1f, -0.52f), new Vector2(-0.45f, 0.3f), new Vector2(0f, 0.1f), new Vector2(-0.1f, 0.55f) };
                    foreach (Vector2 spot in spots) ui.Disc(c + spot * r, r * 0.15f, new Color(0.7f, 0.1f, 0.08f));
                    ui.Triangle(c, c + new Vector2(r * 1.25f, -r * 0.45f), c + new Vector2(r * 1.05f, r * 0.75f), ground);
                    break;
                }
                case Motif.Pigeon:
                {
                    // 鳩：体、頭、くちばし、羽、尾
                    ui.Triangle(c + new Vector2(-r * 0.3f, r * 0.1f), c + new Vector2(-r * 1.05f, r * 0.05f), c + new Vector2(-r * 0.85f, r * 0.55f), ink);
                    ui.Disc(c + new Vector2(-r * 0.05f, r * 0.15f), r * 0.6f, ink);
                    ui.Disc(c + new Vector2(r * 0.48f, -r * 0.42f), r * 0.34f, ink);
                    ui.Triangle(c + new Vector2(r * 0.76f, -r * 0.52f), c + new Vector2(r * 1.14f, -r * 0.36f), c + new Vector2(r * 0.76f, -r * 0.26f), accent);
                    ui.Disc(c + new Vector2(r * 0.56f, -r * 0.48f), r * 0.07f, back);
                    ui.Triangle(c + new Vector2(-r * 0.5f, -r * 0.05f), c + new Vector2(r * 0.25f, r * 0.05f), c + new Vector2(-r * 0.35f, r * 0.55f), Shade(back, 1.25f));
                    ui.Box(new Rect(c.x - r * 0.12f, c.y + r * 0.72f, r * 0.07f, r * 0.26f), accent);
                    ui.Box(new Rect(c.x + r * 0.1f, c.y + r * 0.72f, r * 0.07f, r * 0.26f), accent);
                    break;
                }
                case Motif.Wifi:
                {
                    // 電波のしるし。外側の2本は消えかけ（1本しか立っていない）
                    Vector2 foot = c + new Vector2(0f, r * 0.6f);
                    // 半透明だと継ぎ目が濃く出るので、地の色と混ぜた色で描く
                    Color weak = Color.Lerp(ground, ink, 0.3f);
                    Arc(foot, r * 1.2f, -135f, -45f, r * 0.17f, weak);
                    Arc(foot, r * 0.82f, -135f, -45f, r * 0.17f, weak);
                    Arc(foot, r * 0.44f, -135f, -45f, r * 0.17f, ink);
                    ui.Disc(foot, r * 0.15f, ink);
                    break;
                }
                case Motif.Bolt:
                {
                    // 輪の中のいなずま
                    ui.Ring(c, r, 0.16f, ink);
                    ui.Quad(c + new Vector2(r * 0.18f, -r * 0.72f), c + new Vector2(r * 0.02f, -r * 0.02f), c + new Vector2(-r * 0.42f, r * 0.12f), c + new Vector2(-r * 0.2f, -r * 0.1f), accent);
                    ui.Triangle(c + new Vector2(r * 0.18f, -r * 0.72f), c + new Vector2(-r * 0.42f, r * 0.12f), c + new Vector2(-r * 0.2f, -r * 0.12f), accent);
                    ui.Triangle(c + new Vector2(r * 0.42f, -r * 0.14f), c + new Vector2(-r * 0.2f, r * 0.72f), c + new Vector2(-r * 0.05f, -r * 0.02f), accent);
                    ui.Triangle(c + new Vector2(r * 0.42f, -r * 0.14f), c + new Vector2(-r * 0.3f, -r * 0.02f), c + new Vector2(-r * 0.2f, r * 0.72f), accent);
                    break;
                }
                case Motif.Bed:
                {
                    // ベッドと Z
                    ui.Box(new Rect(c.x - r * 0.95f, c.y + r * 0.2f, r * 1.9f, r * 0.42f), ink);
                    ui.Box(new Rect(c.x - r * 0.95f, c.y - r * 0.25f, r * 0.16f, r * 1.05f), ink);
                    ui.Box(new Rect(c.x + r * 0.79f, c.y + r * 0.2f, r * 0.16f, r * 0.6f), ink);
                    ui.Disc(c + new Vector2(-r * 0.5f, r * 0.04f), r * 0.2f, accent);
                    ui.Text("Z", c.x + r * 0.05f, c.y - r * 0.5f, r * 0.5f, accent);
                    ui.Text("Z", c.x + r * 0.38f, c.y - r * 0.85f, r * 0.66f, accent);
                    break;
                }
                case Motif.Badge:
                {
                    // 丸いしるしに 56K
                    ui.Disc(c, r, accent);
                    ui.Ring(c, r * 0.86f, 0.08f, Contrast(accent));
                    ui.Text("56K", c.x, c.y - r * 0.5f, r * 0.82f, Contrast(accent), TextAnchor.UpperCenter);
                    break;
                }
                case Motif.Keys:
                {
                    // キー2つ
                    ui.Box(new Rect(c.x - r * 0.98f, c.y - r * 0.42f, r * 1.14f, r * 0.9f), Shade(ink, 0.55f));
                    ui.Box(new Rect(c.x - r * 0.98f, c.y - r * 0.5f, r * 1.14f, r * 0.86f), ink);
                    ui.Text("CTRL", c.x - r * 0.41f, c.y - r * 0.36f, r * 0.5f, back, TextAnchor.UpperCenter, Ui.FontKind.Display, 0f);
                    ui.Box(new Rect(c.x + r * 0.3f, c.y - r * 0.42f, r * 0.7f, r * 0.9f), Shade(accent, 0.55f));
                    ui.Box(new Rect(c.x + r * 0.3f, c.y - r * 0.5f, r * 0.7f, r * 0.86f), accent);
                    ui.Text("Z", c.x + r * 0.65f, c.y - r * 0.4f, r * 0.6f, back, TextAnchor.UpperCenter, Ui.FontKind.Display, 0f);
                    break;
                }
                case Motif.Plus:
                {
                    // 輪の中の＋（ここに載せられます）
                    ui.Ring(c, r, 0.1f, accent);
                    ui.Box(new Rect(c.x - r * 0.5f, c.y - r * 0.07f, r, r * 0.14f), accent);
                    ui.Box(new Rect(c.x - r * 0.07f, c.y - r * 0.5f, r * 0.14f, r), accent);
                    break;
                }
                default:
                {
                    // 名前の頭文字
                    ui.Disc(c, r, accent);
                    string initial = string.IsNullOrEmpty(ad.brand) ? "?" : ad.brand.Substring(0, 1);
                    ui.Text(initial, c.x, c.y - r * 0.78f, r * 1.3f, Contrast(accent), TextAnchor.UpperCenter, Ui.FontKind.Display, 0f);
                    break;
                }
            }
        }

        // ---- 画像ファイルへの差し替え ----

        /// <summary>
        /// StreamingAssets にある画像を読み、読めたものがあれば広告を差し替える。
        /// wide は横長（8:1）、tall は縦長（14:15）。片方だけの指定もできる。
        /// </summary>
        public void LoadImages(string[] wide, string[] tall)
        {
            if ((wide == null || wide.Length == 0) && (tall == null || tall.Length == 0)) return;
            StartCoroutine(LoadAll(wide, tall));
        }

        IEnumerator LoadAll(string[] wide, string[] tall)
        {
            List<Texture> newWide = new List<Texture>(), newTall = new List<Texture>();
            if (wide != null) yield return LoadList(wide, newWide);
            if (tall != null) yield return LoadList(tall, newTall);
            if (newWide.Count > 0)
            {
                Wide.Clear();
                Wide.AddRange(newWide);
            }
            if (newTall.Count > 0)
            {
                Tall.Clear();
                Tall.AddRange(newTall);
            }
            if (newWide.Count > 0 || newTall.Count > 0) Version++;
        }

        IEnumerator LoadList(string[] names, List<Texture> into)
        {
            foreach (string name in names)
            {
                using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(UrlFor(name), true))
                {
                    yield return request.SendWebRequest();
                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogWarning("Ad image could not be read: " + name);
                        continue;
                    }
                    Texture2D texture = DownloadHandlerTexture.GetContent(request);
                    texture.name = "Ad " + name;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Trilinear;
                    texture.anisoLevel = 4;
                    loaded.Add(texture);
                    into.Add(texture);
                }
            }
        }

        /// <summary>StreamingAssets の中の名前から、読み込むアドレスを作る。</summary>
        public static string UrlFor(string name)
        {
            string root = Application.streamingAssetsPath;
            if (root.Contains("://")) return root.TrimEnd('/') + "/" + name;
            return new System.Uri(Path.Combine(root, name)).AbsoluteUri;
        }

        /// <summary>
        /// 設定ファイルに書かれた画像の名前を確かめる。StreamingAssets の外を指せないよう、
        /// 英数字・_・-・.・/ だけの相対パスで、png か jpg のものだけを通す。
        /// </summary>
        public static bool IsSafeName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 80) return false;
            if (name.StartsWith("/") || name.Contains("..") || name.Contains("//")) return false;
            foreach (char c in name)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.' || c == '/';
                if (!ok) return false;
            }
            string lower = name.ToLowerInvariant();
            return lower.EndsWith(".png") || lower.EndsWith(".jpg") || lower.EndsWith(".jpeg");
        }
    }
}
