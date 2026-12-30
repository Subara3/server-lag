using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 手元の入力がすべて届いたときに着く場所に立つ、半透明の自分。
    /// 体からそこまでを床の点線でつなぎ、ping分の遅れを距離として見せる。見た目だけで、当たり判定は無い。
    /// </summary>
    public class InputGhost : MonoBehaviour
    {
        // 体との距離がこの範囲で、見えない状態からはっきり見える状態へ変わる（pingが低い間は体に重なるので出さない）
        const float FadeFrom = 0.45f, FadeTo = 1.5f;
        const float DashGap = 0.5f;
        const int DashCount = 16;
        // 転んでから消えるまでの秒数
        const float LeaveSeconds = 0.8f;
        // 走りの動きが、等倍でちょうど合う速さ（m/s）
        const float RunSpeed = 5.2f;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int GlitchId = Shader.PropertyToID("_Glitch");

        /// <summary>見えている濃さ（0〜1）。</summary>
        public float Strength { get; private set; }
        /// <summary>体からの距離（m）。</summary>
        public float Distance { get; private set; }

        /// <summary>頭の少し上（名札を出す場所）。</summary>
        public Vector3 LabelPoint => figure.position + Vector3.up * 2.05f;

        readonly List<Vector2> path = new List<Vector2>();
        readonly Transform[] dashes = new Transform[DashCount];
        Transform figure, floor, disc;
        Humanoid human;
        Material bodyMaterial, floorMaterial;
        float leaving;

        public static InputGhost Create(Transform parent)
        {
            InputGhost ghost = new GameObject("Input Ghost").AddComponent<InputGhost>();
            ghost.transform.SetParent(parent, false);
            ghost.Setup();
            return ghost;
        }

        void Setup()
        {
            bodyMaterial = new Material(Look.FindShader("Ghost")) { name = "Input Ghost" };
            floorMaterial = new Material(Look.FindShader("Additive")) { name = "Input Ghost Floor" };

            figure = new GameObject("Figure").transform;
            figure.SetParent(transform, false);
            if (Character.ModelsReady) human = Humanoid.Spawn(figure, Humanoid.StaffModel, null, null, 0f);
            if (human != null) human.UseGhost(bodyMaterial);
            else GrayBox.Capsule("Body", figure, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 1.8f, 0.6f), bodyMaterial, false);

            floor = new GameObject("Floor").transform;
            floor.SetParent(transform, false);
            disc = GrayBox.Cylinder("Disc", floor, Vector3.zero, new Vector3(1f, 0.02f, 1f), floorMaterial, false).transform;
            for (int i = 0; i < DashCount; i++)
            {
                dashes[i] = GrayBox.Box("Dash", floor, Vector3.zero, new Vector3(0.12f, 0.02f, 0.3f), floorMaterial, false).transform;
            }
            Hide();
        }

        void OnDestroy()
        {
            Destroy(bodyMaterial);
            Destroy(floorMaterial);
        }

        public void Hide()
        {
            Strength = 0f;
            leaving = 0f;
            Show(false);
        }

        void Show(bool visible)
        {
            if (human != null) human.Show(visible);
            else figure.gameObject.SetActive(visible);
            floor.gameObject.SetActive(visible);
        }

        /// <summary>走っている間、毎フレーム呼ぶ。half は、会場の中で立てる範囲（中心からの幅）。</summary>
        public void Follow(Vector3 body, InputDelayLine delay, float pingSeconds, float moveSpeed, Vector2 half, bool cut)
        {
            delay.Trace(Time.time, pingSeconds, path);
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 p = path[i] * moveSpeed;
                path[i] = new Vector2(Mathf.Clamp(body.x + p.x, -half.x, half.x), Mathf.Clamp(body.z + p.y, -half.y, half.y));
            }
            Vector2 end = path[^1];
            Distance = Vector2.Distance(end, new Vector2(body.x, body.z));
            leaving = LeaveSeconds;

            figure.position = new Vector3(end.x, 0f, end.y);
            disc.position = new Vector3(end.x, 0.03f, end.y);
            Vector2 dir = delay.Latest;
            bool moving = dir.sqrMagnitude > 0.01f;
            if (moving) figure.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.y));
            human?.Play(moving ? "Run" : "Idle", 0.12f, moving ? moveSpeed / RunSpeed : 1f);

            PlaceDashes();
            Paint(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FadeFrom, FadeTo, Distance)), cut ? Hud.Red : Hud.Cyan, cut ? 0.5f : 0f);
        }

        /// <summary>体が転んだあと、毎フレーム呼ぶ。最後にいた場所で、乱れながら消える。</summary>
        public void Leave()
        {
            if (leaving <= 0f) return;
            leaving -= Time.unscaledDeltaTime;
            float left = Mathf.Clamp01(leaving / LeaveSeconds);
            Paint(Mathf.Min(Strength, left * 1.6f), Hud.Cyan, 1f - left);
        }

        void Paint(float strength, Color color, float glitch)
        {
            Strength = strength;
            bool visible = strength > 0.01f;
            Show(visible);
            if (!visible) return;
            bodyMaterial.SetColor(ColorId, new Color(color.r * 1.4f, color.g * 1.4f, color.b * 1.4f, strength));
            bodyMaterial.SetFloat(GlitchId, glitch);
            floorMaterial.SetColor(ColorId, new Color(color.r, color.g, color.b, strength * 0.8f));
        }

        // 体から分身までの、これから通る道に沿って点線を並べる
        void PlaceDashes()
        {
            int used = 0;
            float next = DashGap;
            float walked = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                Vector2 from = path[i - 1], step = path[i] - from;
                float length = step.magnitude;
                if (length < 0.001f) continue;
                Quaternion turn = Quaternion.LookRotation(new Vector3(step.x, 0f, step.y));
                while (used < DashCount && next <= walked + length)
                {
                    Vector2 p = from + step * ((next - walked) / length);
                    dashes[used].SetPositionAndRotation(new Vector3(p.x, 0.03f, p.y), turn);
                    dashes[used].gameObject.SetActive(true);
                    used++;
                    next += DashGap;
                }
                walked += length;
            }
            for (int i = used; i < DashCount; i++) dashes[i].gameObject.SetActive(false);
        }
    }
}
