using UnityEngine;
using UnityEngine.InputSystem;

namespace PingGame
{
    /// <summary>
    /// 三人称視点のカメラ。マウスと右スティックにはその場で反応する（遅れるのは体の動きだけ）。
    /// 結果画面では、会場全体を真上から見下ろす位置へ移る。
    /// </summary>
    public class OrbitCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 4.6f;
        public float height = 1.1f;
        [Tooltip("マウスを1ピクセル動かしたときに回る角度")]
        public float mouseSensitivity = 0.12f;
        [Tooltip("右スティックを倒しきったときに1秒で回る角度")]
        public float stickSpeed = 150f;
        public float minPitch = 5f;
        public float maxPitch = 70f;
        public float followSharpness = 12f;
        [Tooltip("揺れが収まる速さ（1秒あたりのメートル）")]
        public float shakeDecay = 1.2f;
        [Tooltip("真上からの視点へ移るのにかける秒数")]
        public float overviewTime = 1.2f;
        [Tooltip("真上から見たとき、会場が画面の縦に占める割合")]
        public float overviewFill = 0.55f;

        /// <summary>視点を回す速さの倍率（Escのメニューで選ぶ）。</summary>
        public float lookScale = 1f;
        /// <summary>true の間、マウスとスティックで視点を回さない（Escのメニューを開いている間）。</summary>
        public bool inputOff;

        /// <summary>true の間、会場のまわりをゆっくり回る（タイトル画面で、通りがかった人に会場を見せる）。</summary>
        public bool autoOrbit;

        /// <summary>カメラが向いている水平の角度。移動入力を世界の向きに直すのに使う。</summary>
        public float Yaw { get; private set; }

        // 転んだ瞬間に寄るとき、距離を縮める割合と、寄る・戻るのにかける秒数
        const float CloseAmount = 0.36f, CloseIn = 0.14f, CloseOut = 0.6f;
        const float CameraCollisionRadius = 0.2f;

        // 題名の画面で、どれだけ引いて、どれだけ上から見るか
        const float WideBack = 8.5f, WideLift = 2.2f;

        float pitch = 13f;
        float wide;
        Vector3 focus;
        bool hasFocus;
        float shake;
        float punch;
        float closeLeft, close;
        bool overview;
        float overviewBlend;
        Vector2 overviewSize;
        Camera view;
        InputAction mouseLook, stickLook;

        void Awake()
        {
            view = GetComponent<Camera>();
            if (view != null) view.fieldOfView = 65f;
            mouseLook = new InputAction("Mouse Look", InputActionType.Value, "<Mouse>/delta");
            stickLook = new InputAction("Stick Look", InputActionType.Value, "<Gamepad>/rightStick");
        }

        void OnEnable()
        {
            mouseLook.Enable();
            stickLook.Enable();
        }

        void OnDisable()
        {
            mouseLook.Disable();
            stickLook.Disable();
        }

        void OnDestroy()
        {
            mouseLook.Dispose();
            stickLook.Dispose();
        }

        /// <summary>画面を揺らす。strength は揺れ幅（メートル）。</summary>
        public void Shake(float strength)
        {
            shake = Mathf.Max(shake, strength);
        }

        /// <summary>カメラを一瞬だけ寄せる。amount は、距離を縮める割合（0.1 で1割）。</summary>
        public void Punch(float amount)
        {
            punch = Mathf.Max(punch, amount);
        }

        /// <summary>転んだ体に、seconds 秒だけ寄る。向きは変えない。</summary>
        public void CloseUp(float seconds)
        {
            closeLeft = seconds;
        }

        /// <summary>会場全体（arenaSize は x と z の大きさ）を真上から見る視点へ移る。</summary>
        public void ShowOverview(Vector2 arenaSize)
        {
            overview = true;
            overviewSize = arenaSize;
        }

        /// <summary>視点を最初の向き（プレイヤーの真後ろ）へ戻す。</summary>
        public void ResetView()
        {
            Yaw = 0f;
            pitch = 13f;
        }

        /// <summary>プレイヤーの後ろからの視点へ、すぐ戻す。</summary>
        public void ShowFollow()
        {
            overview = false;
            overviewBlend = 0f;
            wide = autoOrbit ? 1f : 0f;
            shake = 0f;
            closeLeft = 0f;
            close = 0f;
            hasFocus = false;
        }

        /// <summary>視点を回す（度）。タッチでなぞった分を Game が渡す。</summary>
        public void AddLook(Vector2 degrees)
        {
            if (inputOff) return;
            Yaw += degrees.x * lookScale;
            pitch = Mathf.Clamp(pitch - degrees.y * lookScale, minPitch, maxPitch);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime;

            // マウスはカーソルを捕まえている間だけ効かせる（Escで外したあと画面が回らないように）
            if (Cursor.lockState == CursorLockMode.Locked && !inputOff)
            {
                Vector2 mouse = mouseLook.ReadValue<Vector2>();
                Yaw += mouse.x * mouseSensitivity * lookScale;
                pitch -= mouse.y * mouseSensitivity * lookScale;
            }
            Vector2 stick = inputOff ? Vector2.zero : stickLook.ReadValue<Vector2>();
            Yaw += stick.x * stickSpeed * lookScale * dt;
            pitch -= stick.y * stickSpeed * lookScale * dt;
            // 題名の画面では、引いた位置から会場全体（2階席と屋根まで）を見せる
            wide = Mathf.MoveTowards(wide, autoOrbit ? 1f : 0f, dt * 1.5f);
            if (autoOrbit)
            {
                Yaw += 6f * dt;
                pitch = Mathf.MoveTowards(pitch, 9f, 20f * dt);
            }
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            // 転んで体が跳ねても画面が揺れないよう、高さは固定で追う
            float ease = Mathf.SmoothStep(0f, 1f, wide);
            Vector3 want = new Vector3(target.position.x, 0.9f, target.position.z);
            focus = hasFocus ? Vector3.Lerp(focus, want, 1f - Mathf.Exp(-followSharpness * dt)) : want;
            hasFocus = true;

            Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
            punch = Mathf.MoveTowards(punch, 0f, dt * 0.6f);
            closeLeft -= dt;
            close = Mathf.MoveTowards(close, closeLeft > 0f ? 1f : 0f, dt / (closeLeft > 0f ? CloseIn : CloseOut));
            float near = Mathf.SmoothStep(0f, 1f, close);
            // 寄るときは見る高さも下げ、体を画面の中ほどに保つ
            float lift = height * (1f - 0.5f * near) + WideLift * ease;
            Vector3 position = focus + Vector3.up * lift - rotation * Vector3.forward * ((distance + WideBack * ease) * (1f - punch) * (1f - CloseAmount * near));

            // 壁や箱の向こうへカメラが抜けないよう、視点までの線を少し太くして調べる。
            Vector3 offset = position - focus;
            float cameraDistance = offset.magnitude;
            if (cameraDistance > 0f && Physics.SphereCast(focus, CameraCollisionRadius, offset / cameraDistance,
                    out RaycastHit obstruction, cameraDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                position = focus + offset / cameraDistance * Mathf.Max(0.1f, obstruction.distance - CameraCollisionRadius);
            }

            overviewBlend = overview ? Mathf.MoveTowards(overviewBlend, 1f, dt / overviewTime) : 0f;
            if (overviewBlend > 0f)
            {
                float t = Mathf.SmoothStep(0f, 1f, overviewBlend);
                position = Vector3.Lerp(position, new Vector3(0f, OverviewHeight(), 0f), t);
                rotation = Quaternion.Slerp(rotation, Quaternion.Euler(90f, 0f, 0f), t);
            }

            shake = Mathf.MoveTowards(shake, 0f, shakeDecay * dt);
            transform.SetPositionAndRotation(position + Random.insideUnitSphere * shake, rotation);
        }

        // 会場が画面の中央に、上下の文字とかぶらない大きさで収まる高さ
        float OverviewHeight()
        {
            float fieldOfView = view != null ? view.fieldOfView : 60f;
            float aspect = view != null ? view.aspect : 16f / 9f;
            float tangent = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            float forDepth = (overviewSize.y * 0.5f + 1f) / (tangent * overviewFill);
            float forWidth = (overviewSize.x * 0.5f + 1f) / (tangent * aspect * 0.8f);
            return Mathf.Max(forDepth, forWidth);
        }
    }
}
