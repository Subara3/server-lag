using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PingGame
{
    /// <summary>受け取った表示用の状態を、観客用の画面へ描く。</summary>
    public class AudienceScreen : MonoBehaviour
    {
        const int Width = 1920, Height = 1080;
        const float PageWidth = 1280f;
        static readonly int UiScaleId = Shader.PropertyToID("_PingUiScale");
        static float nextPosition = 30000f;

        public RenderTexture Texture { get; private set; }
        Camera DisplayCamera { get; set; }

        Ui ui;
        Mesh displayMesh;
        Material displayMaterial;
        readonly List<TextMesh> textMeshes = new List<TextMesh>();

        /// <summary>二台目が無ければ何も作らず null を返す。</summary>
        public static AudienceScreen Create(Transform parent)
        {
            if (Display.displays.Length < 2) return null;
            // Unity は一度有効にしたディスプレイを閉じられない。
            Display.displays[1].Activate();
            AudienceScreen screen = CreateOffscreen(parent);
            try
            {
                screen.SetupDisplay();
                return screen;
            }
            catch
            {
                Destroy(screen.gameObject);
                throw;
            }
        }

        /// <summary>ディスプレイを有効にせず、テスト用の描画先だけを作る。</summary>
        public static AudienceScreen CreateOffscreen(Transform parent)
        {
            GameObject go = new GameObject("Audience Screen");
            go.transform.SetParent(parent, false);
            AudienceScreen screen = go.AddComponent<AudienceScreen>();
            try
            {
                screen.Texture = new RenderTexture(Width, Height, 16, RenderTextureFormat.ARGB32) { name = "Audience Screen Target" };
                screen.Texture.Create();
                screen.ui = Ui.CreateOffscreen(go.transform, screen.Texture);
                // 他のオフスクリーン描画と同じレイヤーなので、互いの部品が写らない距離に置く。
                screen.ui.transform.SetParent(null, true);
                screen.ui.transform.position = new Vector3(nextPosition, -1000f, 0f);
                screen.ui.transform.rotation = Quaternion.identity;
                screen.ui.transform.localScale = Vector3.one;
                nextPosition += 20000f;
                screen.ui.Eye.useOcclusionCulling = false;
                return screen;
            }
            catch
            {
                Destroy(go);
                throw;
            }
        }

        void SetupDisplay()
        {
            GameObject cameraObject = new GameObject("Audience Display Camera")
            {
                transform =
                {
                    position = ui.transform.position + new Vector3(0f, -20000f, -10f),
                    rotation = Quaternion.identity
                }
            };
            DisplayCamera = cameraObject.AddComponent<Camera>();
            DisplayCamera.targetDisplay = 1;
            DisplayCamera.orthographic = true;
            DisplayCamera.orthographicSize = 4.5f;
            DisplayCamera.nearClipPlane = 0.1f;
            DisplayCamera.farClipPlane = 100f;
            DisplayCamera.cullingMask = 1 << Ui.Layer;
            DisplayCamera.clearFlags = CameraClearFlags.SolidColor;
            DisplayCamera.backgroundColor = Color.black;
            DisplayCamera.allowHDR = false;
            DisplayCamera.useOcclusionCulling = false;
            UniversalAdditionalCameraData data = DisplayCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;

            GameObject picture = new GameObject("Audience Picture") { layer = Ui.Layer };
            picture.transform.SetParent(cameraObject.transform, false);
            picture.transform.localPosition = new Vector3(0f, 0f, 10f);
            displayMesh = new Mesh
            {
                name = "Audience Picture",
                vertices = new[] { new Vector3(-8f, -4.5f, 0f), new Vector3(8f, -4.5f, 0f), new Vector3(8f, 4.5f, 0f), new Vector3(-8f, 4.5f, 0f) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                uv2 = new[] { Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            picture.AddComponent<MeshFilter>().sharedMesh = displayMesh;
            MeshRenderer pictureRenderer = picture.AddComponent<MeshRenderer>();
            displayMaterial = new Material(Look.FindShader("UiShape")) { name = "Audience Picture", mainTexture = Texture };
            pictureRenderer.sharedMaterial = displayMaterial;
            pictureRenderer.shadowCastingMode = ShadowCastingMode.Off;
            pictureRenderer.receiveShadows = false;
        }

        void LateUpdate()
        {
            if (DisplayCamera == null) return;
            // 画面の形が16:9と違っても、黒い余白を残して全体を見せる。
            float aspect = Mathf.Max(0.001f, DisplayCamera.aspect);
            DisplayCamera.orthographicSize = Mathf.Max(4.5f, 8f / aspect);
        }

        /// <summary>描画とカメラの実行をまとめて行う。レンダリング中ではなく通常の更新から呼ぶ。</summary>
        public void Draw(AudienceState state)
        {
            if (state == null || ui == null) return;
            float previousScale = Shader.GetGlobalFloat(UiScaleId);
            RenderTexture previousTarget = RenderTexture.active;
            try
            {
                ui.Begin();
                DrawPage(state);
                ui.End();
                // 来場者の名前を装飾タグとして解釈しない。
                ui.GetComponentsInChildren(false, textMeshes);
                foreach (TextMesh text in textMeshes) text.richText = false;
                ui.Eye.Render();
            }
            finally
            {
                Shader.SetGlobalFloat(UiScaleId, previousScale);
                RenderTexture.active = previousTarget;
            }
        }

        void DrawPage(AudienceState state)
        {
            Color ink = Hud.Ink, paper = Hud.Paper, hot = Hud.Hot, dim = Hud.Dim;
            ui.Box(new Rect(0f, 0f, PageWidth, Ui.Height), ink);
            ui.Slab(new Rect(-40f, 26f, 700f, 58f), hot);
            ui.Text("SERVER LAG", 42f, 30f, 44f, ink);
            ui.Text("TODAY'S BEST", 754f, 35f, 39f, paper);
            ui.Box(new Rect(720f, 26f, 3f, 660f), dim);
            ui.Text(state.runsToday + (state.runsToday == 1 ? " RUN TODAY" : " RUNS TODAY"), 1228f, 93f, 21f, dim, TextAnchor.UpperRight, Ui.FontKind.Label, 0f);

            if (state.mode == "playing") DrawPlaying(state);
            else if (state.mode == "result") DrawResult(state);
            else DrawIdle();

            DrawRows(state);
            if (state.paused)
            {
                ui.Slab(new Rect(410f, 32f, 205f, 44f), Hud.Purple);
                ui.Text("PAUSED", 520f, 35f, 30f, paper, TextAnchor.UpperCenter);
            }
        }

        void DrawIdle()
        {
            FitText("DELIVER DRINKS. EVERY DELIVERY RAISES YOUR PING.", 48f, 221f, 36f, 600f, Hud.Paper);
            ui.Slab(new Rect(28f, 375f, 620f, 125f), Hud.Hot);
            FitText("YOUR TURN", 56f, 382f, 100f, 560f, Hud.Ink);
        }

        void DrawPlaying(AudienceState state)
        {
            ui.Text("CURRENT PING", 48f, 115f, 30f, Hud.Dim, TextAnchor.UpperLeft, Ui.FontKind.Label, 0f);
            string ping = state.ping.ToString();
            float pingWidth = ui.Measure(ping, 300f);
            float pingSize = pingWidth > 520f ? 300f * 520f / pingWidth : 300f;
            ui.Text(ping, 60f, 132f, pingSize, Color.Lerp(Hud.Paper, Hud.Red, Mathf.InverseLerp(400f, 999f, state.ping)));
            ui.Text("MS", 72f + ui.Measure(ping, pingSize), 365f, 32f, Hud.Dim);
            ui.Text(state.seconds + " SECONDS LEFT", 48f, 435f, 30f, Hud.Paper);
            ui.Text(state.deliveries + " DELIVERIES", 360f, 435f, 30f, Hud.Paper);
            ui.Text("DRINK LEFT", 48f, 477f, 24f, Hud.Paper, TextAnchor.UpperLeft, Ui.FontKind.Label, 0f);
            ui.Box(new Rect(48f, 508f, 592f, 26f), Hud.Dim);
            ui.Box(new Rect(48f, 508f, 592f * Mathf.Clamp01(state.drink / 100f), 26f), Hud.Cyan);
            ui.Slab(new Rect(28f, 552f, 620f, 116f), Hud.Hot);
            const string prefix = "NEXT TO BEAT: ";
            string next = state.nextToBeat ?? "";
            if (next.StartsWith(prefix, System.StringComparison.Ordinal))
            {
                ui.Text("NEXT TO BEAT", 50f, 558f, 26f, Hud.Ink, TextAnchor.UpperLeft, Ui.FontKind.Label, 0f);
                FitText(next.Substring(prefix.Length), 50f, 590f, 48f, 570f, Hud.Ink);
            }
            else FitText(next, 50f, 579f, 45f, 570f, Hud.Ink);
        }

        void DrawResult(AudienceState state)
        {
            ui.Text("RESULT", 48f, 120f, 34f, Hud.Hot);
            ui.Text("PING", 48f, 171f, 39f, Hud.Dim);
            ui.Text(state.ping.ToString(), 38f, 207f, 150f, Hud.Paper);
            FitText(state.rankName, 50f, 389f, 42f, 600f, Hud.Cyan);
            ui.Slab(new Rect(28f, 495f, 600f, 82f), Hud.Hot);
            FitText("#" + state.resultRank + " OF " + state.runsToday + " TODAY", 55f, 508f, 46f, 550f, Hud.Ink);
        }

        void DrawRows(AudienceState state)
        {
            if (state.rows == null) return;
            int count = Mathf.Min(8, state.rows.Length);
            for (int i = 0; i < count; i++)
            {
                AudienceRow row = state.rows[i];
                if (ReferenceEquals(row, null)) continue;
                float y = 132f + i * 67f;
                if (row.highlighted) ui.Slab(new Rect(736f, y - 3f, 493f, 55f), Hud.Hot);
                Color color = row.highlighted ? Hud.Ink : Hud.Paper;
                ui.Text("#" + row.place, 758f, y + 3f, 34f, color);
                FitText(row.name, 818f, y + 3f, 34f, 195f, color);
                ui.Text(row.ping.ToString(), 1115f, y + 3f, 34f, color, TextAnchor.UpperRight);
                ui.Text(row.seconds.ToString("0.0", CultureInfo.InvariantCulture) + "s", 1225f, y + 3f, 34f, color, TextAnchor.UpperRight);
            }
        }

        static string SingleLine(string text)
        {
            return string.IsNullOrEmpty(text) ? "" : text.Replace('\r', ' ').Replace('\n', ' ');
        }

        void FitText(string text, float x, float y, float size, float width, Color color)
        {
            text = SingleLine(text);
            float measured = ui.Measure(text, size);
            if (measured > width) size *= width / measured;
            ui.Text(text, x, y, size, color, TextAnchor.UpperLeft, Ui.FontKind.Display, 0f);
        }

        void OnDestroy()
        {
            if (DisplayCamera != null)
            {
                DisplayCamera.enabled = false;
                Destroy(DisplayCamera.gameObject);
            }
            if (ui != null)
            {
                if (ui.Eye != null) ui.Eye.targetTexture = null;
                Destroy(ui.gameObject);
            }
            if (displayMaterial != null) Destroy(displayMaterial);
            if (displayMesh != null) Destroy(displayMesh);
            if (Texture != null)
            {
                Texture.Release();
                Destroy(Texture);
            }
        }
    }
}
