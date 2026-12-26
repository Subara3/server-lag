using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PingGame
{
    /// <summary>
    /// Escで開くメニュー。遊んでいる途中なら時間を止め、「続ける」か「題名へ戻る」を選べる
    /// （まちがって始めたとき、次の人に替わるとき）。音量と視点の速さもここで変えられる。
    /// キーボード、マウス、ゲームパッドのどれでも操作できる。入力を読むのは Game（Step を毎フレーム呼ぶ）。
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public enum Row { Resume, Volume, LookSpeed, Quit }

        /// <summary>音量と視点の速さの段階の数。</summary>
        public const int Steps = 10;
        /// <summary>開いたまま触られないと、この秒数で閉じる（遊んでいる途中なら題名へ戻る。ブースで放置されたとき用）。</summary>
        public const float IdleSeconds = 40f;

        const float RowWidth = 660f, RowHeight = 62f, RowGap = 14f, RowTop = 262f;
        const float Segment = 24f, SegmentGap = 6f;

        public bool Active { get; private set; }
        /// <summary>閉じた時刻（Time.unscaledTime）。閉じた直後の決定キーで、やり直しが始まらないようにするのに使う。</summary>
        public float ClosedAt { get; private set; } = -10f;
        /// <summary>選んでいる行。</summary>
        public int Selected { get; private set; }
        public Row[] Rows { get; private set; } = { Row.Resume, Row.Volume, Row.LookSpeed };

        Game game;
        float openedAt, lastInputAt;
        float resumeScale = 1f;
        float layoutWidth = 1280f;
        bool midRun;
        bool resumeInputOff;

        public void Setup(Game owner)
        {
            game = owner;
        }

        /// <summary>開く。遊んでいる途中なら、時間が止まる。</summary>
        public void Open()
        {
            if (Active) return;
            Active = true;
            openedAt = lastInputAt = Time.unscaledTime;
            Selected = 0;
            midRun = game.State == GameState.Playing;
            // 題名の画面には「題名へ戻る」が要らない
            Rows = game.State == GameState.Title
                ? new[] { Row.Resume, Row.Volume, Row.LookSpeed }
                : new[] { Row.Resume, Row.Volume, Row.LookSpeed, Row.Quit };
            resumeScale = Time.timeScale;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            resumeInputOff = game.Orbit.inputOff;
            game.Orbit.inputOff = true;
            game.Sfx.PlayKey();
        }

        /// <summary>閉じて、止める前の続きへ戻る。</summary>
        public void Close()
        {
            if (!Active) return;
            FinishClosing();
            if (game.State == GameState.Playing && !game.IsDemo) Cursor.lockState = CursorLockMode.Locked;
            game.Sfx.PlayBack();
        }

        /// <summary>その回をやめて、題名へ戻る。終わった回だけ記録に残す。</summary>
        public void Quit()
        {
            if (!Active) return;
            FinishClosing();
            game.ReturnToTitle();
            Cursor.lockState = CursorLockMode.None;
            game.Sfx.PlayBack();
        }

        internal void FinishClosing()
        {
            if (!Active) return;
            Active = false;
            ClosedAt = Time.unscaledTime;
            Time.timeScale = resumeScale;
            game.Orbit.inputOff = resumeInputOff;
        }

        /// <summary>選んでいる行を上下に動かす。</summary>
        public void Move(int by)
        {
            Selected = (Selected + by + Rows.Length) % Rows.Length;
            game.Sfx.PlayKey();
        }

        /// <summary>選んでいる行の値を変える（音量、視点の速さ）。</summary>
        public void Adjust(int by)
        {
            if (Rows[Selected] == Row.Volume)
            {
                // 消音している間は、0 から数える
                int from = game.Muted ? 0 : game.VolumeStep;
                game.SetVolumeStep(from + by);
                game.Sfx.PlayTick();
            }
            else if (Rows[Selected] == Row.LookSpeed)
            {
                game.SetLookStep(game.LookStep + by);
                game.Sfx.PlayKey();
            }
        }

        /// <summary>選んでいる行を決定する。</summary>
        public void Confirm()
        {
            switch (Rows[Selected])
            {
                case Row.Resume: Close(); break;
                case Row.Quit: Quit(); break;
            }
        }

        /// <summary>row の行を選ぶ（その行が無ければ false）。</summary>
        public bool Select(Row row)
        {
            int index = System.Array.IndexOf(Rows, row);
            if (index < 0) return false;
            Selected = index;
            return true;
        }

        /// <summary>入力を読む。開いている間、Game が毎フレーム呼ぶ。</summary>
        public void Step()
        {
            if (!Active) return;
            float now = Time.unscaledTime;
            if (now - lastInputAt > IdleSeconds)
            {
                if (midRun) Quit();
                else Close();
                return;
            }
            // 開いた直後は、開くのに使ったキーを拾わない
            if (now - openedAt < 0.2f) return;

            if (ReadKeyboard()) return;
            if (ReadGamepad()) return;
            ReadMouse(now);
            ReadTouch(now);
        }

        /// <summary>キーボードを読む。メニューを閉じたら true（その後の入力は読まない）。</summary>
        bool ReadKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    Close();
                    return true;
                }
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) Touch(() => Move(-1));
                if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) Touch(() => Move(1));
                if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) Touch(() => Adjust(-1));
                if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) Touch(() => Adjust(1));
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                {
                    Touch(Confirm);
                    if (!Active) return true;
                }
            }

            return false;
        }

        /// <summary>ゲームパッドを読む。メニューを閉じたら true。</summary>
        bool ReadGamepad()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.buttonEast.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)
                {
                    Close();
                    return true;
                }
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) Touch(() => Move(-1));
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) Touch(() => Move(1));
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) Touch(() => Adjust(-1));
                if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) Touch(() => Adjust(1));
                if (pad.buttonSouth.wasPressedThisFrame)
                {
                    Touch(Confirm);
                    if (!Active) return true;
                }
            }

            return false;
        }

        /// <summary>マウスを読む。指した行を選び、押したらその行を実行する。</summary>
        void ReadMouse(float now)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && game.Ui != null)
            {
                Vector2 point = NameEntry.PointerOnUi(mouse.position.ReadValue(), game.Ui.Scale);
                int over = RowAt(point);
                if (mouse.delta.ReadValue().sqrMagnitude > 0.5f)
                {
                    lastInputAt = now;
                    if (over >= 0 && over != Selected) Selected = over;
                }
                if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame
                    || mouse.forwardButton.wasPressedThisFrame || mouse.backButton.wasPressedThisFrame) lastInputAt = now;
                if (mouse.leftButton.wasPressedThisFrame && over >= 0) ClickAt(point);
            }
        }

        /// <summary>タッチを読む。触れた行を、マウスで押したのと同じに扱う。</summary>
        void ReadTouch(float now)
        {
            if (!Active || !game.Touch.Tapped || game.Ui == null) return;
            lastInputAt = now;
            Vector2 point = NameEntry.PointerOnUi(game.Touch.TapPoint, game.Ui.Scale);
            if (RowAt(point) >= 0) ClickAt(point);
        }

        void Touch(System.Action action)
        {
            lastInputAt = Time.unscaledTime;
            action();
        }

        /// <summary>UIの座標で指した場所を押す（マウス。自動テストからも使う）。行の外なら false。</summary>
        public bool ClickAt(Vector2 point)
        {
            int index = RowAt(point);
            if (index < 0) return false;
            Selected = index;
            Row row = Rows[index];
            if (row == Row.Volume || row == Row.LookSpeed)
            {
                // 目盛りを押すと、その段階になる（目盛りの左は 0）
                Rect bar = BarRect(index);
                if (point.x >= bar.x - Segment && point.x <= bar.xMax + 4f)
                {
                    int step = Mathf.Clamp(Mathf.CeilToInt((point.x - bar.x) / (Segment + SegmentGap)), 0, Steps);
                    if (row == Row.Volume)
                    {
                        game.SetVolumeStep(step);
                        game.Sfx.PlayTick();
                    }
                    else
                    {
                        game.SetLookStep(step);
                        game.Sfx.PlayKey();
                    }
                }
                return true;
            }
            Confirm();
            return true;
        }

        /// <summary>行の位置（UIの座標）。</summary>
        public Rect RowRect(int index)
        {
            return new Rect(layoutWidth * 0.5f - RowWidth * 0.5f, RowTop + index * (RowHeight + RowGap), RowWidth, RowHeight);
        }

        Rect BarRect(int index)
        {
            Rect row = RowRect(index);
            float width = Steps * Segment + (Steps - 1) * SegmentGap;
            return new Rect(row.xMax - width - 104f, row.y + 16f, width, row.height - 32f);
        }

        int RowAt(Vector2 point)
        {
            for (int i = 0; i < Rows.Length; i++)
            {
                if (RowRect(i).Contains(point)) return i;
            }
            return -1;
        }

        /// <summary>画面に描く（Hud から、UIを描いている最中に呼ぶ）。</summary>
        public void Draw(Ui ui)
        {
            if (!Active) return;
            float now = Time.unscaledTime;
            float w = layoutWidth = ui.Width;
            float center = w * 0.5f;
            Color ink = Hud.Ink, paper = Hud.Paper, hot = Hud.Hot, dim = Hud.Dim;
            const Ui.FontKind Label = Ui.FontKind.Label;

            float appear = Mathf.Clamp01((now - openedAt) / 0.15f);
            // 色はリニア空間で混ざるので、透明度は見た目よりかなり高くしないと後ろが透ける
            ui.Box(new Rect(0f, 0f, w, Ui.Height), new Color(ink.r, ink.g, ink.b, 0.955f * appear));
            ui.Box(new Rect(0f, 0f, w, Ui.Height), new Color(hot.r, hot.g, hot.b, 0.006f * appear), Ui.Pattern.Halftone, 16f);

            // 見出し
            string title = midRun ? "PAUSED" : "SETTINGS";
            ui.Slab(new Rect(center - RowWidth * 0.5f + 8f, 112f, RowWidth, 96f), hot);
            ui.Slab(new Rect(center - RowWidth * 0.5f, 104f, RowWidth, 96f), paper);
            ui.Text(title, center - RowWidth * 0.5f + 30f, 108f, 84f, ink);
            if (midRun)
            {
                ui.Text("THE CLOCK IS STOPPED", center + RowWidth * 0.5f - 36f, 122f, 24f, ink, TextAnchor.UpperRight, Label, 0f);
                ui.Text("THE LAG IS NOT", center + RowWidth * 0.5f - 36f, 152f, 24f, new Color(0.75f, 0.1f, 0.2f), TextAnchor.UpperRight, Label, 0f);
            }

            for (int i = 0; i < Rows.Length; i++)
            {
                Rect row = RowRect(i);
                bool selected = i == Selected;
                Color back = selected ? hot : new Color(0.13f, 0.15f, 0.22f, 1f);
                Color text = selected ? ink : paper;
                if (selected) ui.Slab(new Rect(row.x + 6f, row.y + 6f, row.width, row.height), new Color(ink.r, ink.g, ink.b, 0.9f));
                ui.Slab(row, back);
                ui.Text(LabelOf(Rows[i]), row.x + 30f, row.y + 9f, 38f, text);

                if (Rows[i] != Row.Volume && Rows[i] != Row.LookSpeed) continue;
                int step = Rows[i] == Row.Volume ? (game.Muted ? 0 : game.VolumeStep) : game.LookStep;
                Rect bar = BarRect(i);
                for (int s = 0; s < Steps; s++)
                {
                    Rect segment = new Rect(bar.x + s * (Segment + SegmentGap), bar.y, Segment, bar.height);
                    ui.Slab(segment, s < step ? text : new Color(text.r, text.g, text.b, 0.2f), Ui.Pattern.Solid, 0f, 0.12f);
                }
                string value = Rows[i] == Row.Volume
                    ? (step == 0 ? "OFF" : step * 10 + "%")
                    : Game.LookScaleOf(step).ToString("0.0", CultureInfo.InvariantCulture) + "X";
                ui.Text(value, row.xMax - 24f, row.y + 16f, 26f, text, TextAnchor.UpperRight, Label, 0f);
            }

            float bottom = RowTop + Rows.Length * (RowHeight + RowGap) + 14f;
            ui.Text("UP / DOWN: SELECT      LEFT / RIGHT: CHANGE      ENTER: OK      ESC: BACK", center, bottom, 17f, dim, TextAnchor.UpperCenter, Label, 0f);
            // 放置されたときに戻るまでの残りを、最後の10秒だけ知らせる
            float left = IdleSeconds - (now - lastInputAt);
            if (left < 10f)
            {
                string notice = (midRun ? "BACK TO THE TITLE IN " : "CLOSING IN ") + Mathf.CeilToInt(Mathf.Max(0f, left));
                ui.Text(notice, center, bottom + 30f, 20f, hot, TextAnchor.UpperCenter, Label, 0f);
            }
        }

        string LabelOf(Row row)
        {
            switch (row)
            {
                case Row.Resume: return midRun ? "RESUME" : "CLOSE";
                case Row.Volume: return "VOLUME";
                case Row.LookSpeed: return "LOOK SPEED";
                default: return midRun ? "QUIT TO TITLE" : "BACK TO TITLE";
            }
        }
    }
}
