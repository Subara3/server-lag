using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PingGame
{
    /// <summary>
    /// タッチ画面の操作。QRコードはスマホで読まれるので、挑戦のリンクを開いた人がそのまま遊べるようにする。
    /// 画面の左半分をなぞると移動、右半分をなぞると視点。触れた瞬間は「押した」として、開始・やり直し・メニューに使う。
    /// </summary>
    public class TouchPad
    {
        /// <summary>移動のつまみが届く半径（画面の高さに対する割合）。</summary>
        public const float StickRadius = 0.13f;
        /// <summary>画面の幅いっぱいになぞったときに視点が回る角度。</summary>
        public const float DegreesPerWidth = 220f;
        const float DeadZone = 0.18f;

        /// <summary>タッチで遊んでいる（操作の説明をタッチ用に変える）。スマホでは最初から true。</summary>
        public bool Used { get; private set; } = Application.isMobilePlatform;

        /// <summary>移動の入力（長さ1まで）。</summary>
        public Vector2 Move { get; private set; }

        /// <summary>このフレームに視点を回す量（度）。</summary>
        public Vector2 Look { get; private set; }

        /// <summary>このフレームに画面へ触れた。</summary>
        public bool Tapped { get; private set; }

        /// <summary>触れた場所（画面の座標、左下が原点）。</summary>
        public Vector2 TapPoint { get; private set; }

        public bool StickActive => moveId >= 0;
        public Vector2 StickFrom { get; private set; }
        public Vector2 StickTo { get; private set; }

        readonly HashSet<int> known = new HashSet<int>();
        readonly HashSet<int> seen = new HashSet<int>();
        int moveId = -1, lookId = -1;
        Vector2 lookLast;

        /// <summary>
        /// メニューを開くボタンの場所（UIの座標）。キーボードの無い端末には Esc が無い。
        /// 遊んでいる間は残り時間の下、題名の画面では右下（右上にはその日の順位が出る）。
        /// </summary>
        public static Rect MenuButton(float uiWidth, bool title)
        {
            return new Rect(uiWidth - 124f, title ? Ui.Height - 82f : 112f, 104f, 40f);
        }

        /// <summary>題名に戻ったら、キーボードの説明に戻す（タッチ画面つきのPCで、次の人がキーボードで遊べるように）。</summary>
        public void Reset()
        {
            Used = Application.isMobilePlatform;
            Release();
        }

        /// <summary>移動と視点に使っている指を放したことにする（メニューを開いたときなど）。</summary>
        public void Release()
        {
            moveId = lookId = -1;
            Move = Look = Vector2.zero;
        }

        /// <summary>毎フレーム1回読む。steer が false の間は、移動と視点には使わない（メニューや結果の画面）。</summary>
        public void Step(bool steer)
        {
            Tapped = false;
            Look = Vector2.zero;
            Touchscreen screen = Touchscreen.current;
            if (screen == null)
            {
                Release();
                known.Clear();
                return;
            }

            if (!steer) Release();
            bool moveHeld = false, lookHeld = false;
            seen.Clear();
            foreach (TouchControl touch in screen.touches)
            {
                bool pressed = touch.press.isPressed;
                int id = touch.touchId.ReadValue();
                if (pressed) seen.Add(id);
                // 1フレームの中で触れて離れた指も、押した1回として数える
                bool began = !known.Contains(id) && (pressed || touch.press.wasPressedThisFrame);
                if (!pressed && !began) continue;

                Vector2 at = touch.position.ReadValue();
                if (began)
                {
                    Used = true;
                    Tapped = true;
                    TapPoint = at;
                    if (steer && pressed)
                    {
                        if (at.x < Screen.width * 0.5f)
                        {
                            if (moveId < 0)
                            {
                                moveId = id;
                                StickFrom = StickTo = at;
                            }
                        }
                        else if (lookId < 0)
                        {
                            lookId = id;
                            lookLast = at;
                        }
                    }
                }

                if (!pressed) continue;
                if (id == moveId)
                {
                    moveHeld = true;
                    StickTo = at;
                }
                else if (id == lookId)
                {
                    lookHeld = true;
                    Look += (at - lookLast) * (DegreesPerWidth / Mathf.Max(1f, Screen.width));
                    lookLast = at;
                }
            }

            known.Clear();
            known.UnionWith(seen);
            if (!moveHeld) moveId = -1;
            if (!lookHeld) lookId = -1;

            Move = Vector2.zero;
            if (moveId >= 0)
            {
                Vector2 pull = (StickTo - StickFrom) / Mathf.Max(1f, Screen.height * StickRadius);
                if (pull.magnitude > DeadZone) Move = Vector2.ClampMagnitude(pull, 1f);
            }
        }
    }
}
