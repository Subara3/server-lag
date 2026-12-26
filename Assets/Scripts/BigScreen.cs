using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PingGame
{
    /// <summary>
    /// 会場の大型スクリーン。中継カメラがプレイヤーのまわりをゆっくり回り、その映像といまのpingを映す。
    /// 原点はスクリーンの中心で、-Z 側（会場側）から見る。
    /// </summary>
    public class BigScreen : MonoBehaviour
    {
        const int FeedWidth = 896, FeedHeight = 384;

        /// <summary>中継カメラ。転んだ瞬間の写真を撮るのにも使う。</summary>
        public Camera Eye { get; private set; }
        public RenderTexture Feed { get; private set; }
        /// <summary>最後に撮った写真。まだ撮っていなければ null。</summary>
        public RenderTexture Photo { get; private set; }

        Game game;
        TextMesh pingText;
        int shownPing = -1;
        float angle;
        Vector3 focus;
        bool hasFocus;

        /// <param name="owner">映す内容（ping など）を読むゲーム</param>
        /// <param name="size">スクリーンの幅と高さ（メートル）</param>
        /// <param name="cameraParent">中継カメラを置く親（スクリーンの傾きを受けないもの）</param>
        public void Setup(Game owner, Vector2 size, Transform cameraParent)
        {
            game = owner;
            Feed = new RenderTexture(FeedWidth, FeedHeight, 16) { name = "Big Screen Feed" };

            GrayBox.Box("Frame", transform, new Vector3(0f, 0f, 0.2f), new Vector3(size.x + 0.5f, size.y + 0.5f, 0.3f), Look.Lit(Look.Ink, 0.5f), false);
            GrayBox.Box("Edge Top", transform, new Vector3(0f, size.y * 0.5f + 0.12f, 0.03f), new Vector3(size.x + 0.3f, 0.07f, 0.06f), Look.AccentGlow, false);
            GrayBox.Box("Edge Bottom", transform, new Vector3(0f, -size.y * 0.5f - 0.12f, 0.03f), new Vector3(size.x + 0.3f, 0.07f, 0.06f), Look.AccentGlow, false);

            GameObject panel = Look.Shape("Panel", transform, Look.PrimitiveMesh(PrimitiveType.Quad), Look.Screen(Feed), new Vector3(0f, 0f, 0.02f), false);
            panel.transform.localScale = new Vector3(size.x, size.y, 1f);

            // 左下にpingの表示、左上に「LIVE」
            Vector3 corner = new Vector3(-size.x * 0.5f + 2.6f, -size.y * 0.5f + 0.95f, 0f);
            GrayBox.Box("Ping Plate", transform, corner + new Vector3(0f, 0f, -0.02f), new Vector3(4.8f, 1.3f, 0.02f), Look.Lit(Look.Ink, 0.4f), false);
            pingText = Look.Text("Ping", transform, corner + new Vector3(0f, 0f, -0.05f), "PING 20", 1.0f, Color.white, Look.AccentText);

            Vector3 live = new Vector3(-size.x * 0.5f + 1.1f, size.y * 0.5f - 0.6f, 0f);
            GrayBox.Box("Live Plate", transform, live + new Vector3(0f, 0f, -0.02f), new Vector3(1.6f, 0.6f, 0.02f), Look.Glow(Look.Alert, 1.6f), false);
            Look.Text("Live", transform, live + new Vector3(0f, 0f, -0.05f), "LIVE", 0.45f, Color.white);

            GameObject cameraObject = new GameObject("Broadcast Camera");
            cameraObject.transform.SetParent(cameraParent, false);
            Eye = cameraObject.AddComponent<Camera>();
            Eye.targetTexture = Feed;
            Eye.fieldOfView = 30f;
            Eye.clearFlags = CameraClearFlags.SolidColor;
            Eye.backgroundColor = Look.Night;
            Eye.nearClipPlane = 0.3f;
            Eye.farClipPlane = 90f;
            Eye.depth = -5f;
            Eye.cullingMask = ~(1 << Ui.Layer);
            UniversalAdditionalCameraData data = Eye.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
        }

        void LateUpdate()
        {
            if (game == null || game.Player == null) return;

            float dt = Time.unscaledDeltaTime;
            Vector3 target = game.Player.transform.position;
            target.y = 1f;
            focus = hasFocus ? Vector3.Lerp(focus, target, 1f - Mathf.Exp(-6f * dt)) : target;
            hasFocus = true;

            angle += dt * 12f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 1.2f, -5.4f);
            Eye.transform.position = focus + offset;
            Eye.transform.rotation = Quaternion.LookRotation(focus + Vector3.up * 0.1f - Eye.transform.position);

            if (game.Ping != shownPing)
            {
                shownPing = game.Ping;
                pingText.text = "PING " + shownPing;
            }
        }

        /// <summary>いまの中継映像を写真として残す（成績カードに使う）。</summary>
        public void Snap()
        {
            if (Photo == null) Photo = new RenderTexture(FeedWidth, FeedHeight, 0) { name = "Highlight Photo" };
            // その瞬間の体の位置で撮り直してから写す
            Eye.Render();
            Graphics.Blit(Feed, Photo);
        }

        /// <summary>前の回の写真を捨てる。</summary>
        public void ClearPhoto()
        {
            if (Photo == null) return;
            Photo.Release();
            Destroy(Photo);
            Photo = null;
        }

        void OnDestroy()
        {
            ClearPhoto();
            if (Feed == null) return;
            if (Eye != null) Eye.targetTexture = null;
            Feed.Release();
            Destroy(Feed);
        }
    }
}
