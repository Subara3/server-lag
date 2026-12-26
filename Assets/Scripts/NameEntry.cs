using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PingGame
{
    /// <summary>
    /// 順位表に入ったときの名前入力。画面に出したキーボードを、マウスで押しても、本物のキーボードで打ってもよい。
    /// ゲームパッドでは十字キーで選んで下のボタンで押す。入れずに飛ばすこともできる（Esc か SKIP）。
    /// 名前は英大文字と数字で6文字まで。しばらく何も押されなければ、名前なしで閉じる（ブースで止まらないように）。
    /// 開いたときは「YOU」が入っている。そのまま OK を押せば YOU で登録され、何か打ち始めると空から入れ直しになる。
    /// </summary>
    public class NameEntry : MonoBehaviour
    {
        const int MaxLength = 6;
        /// <summary>今日の順位がこの位までなら、名前を聞く。</summary>
        public const int TopRanks = 5;
        /// <summary>開いたときに入っている名前。</summary>
        const string DefaultName = "YOU";
        const float IdleSeconds = 20f;

        const float KeyWidth = 58f, KeyHeight = 50f, Gap = 8f;
        static readonly string[] Rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
        // 表に出せない言葉（数字を似た文字に読み替えてから、これを含む名前は断る）
        static readonly string[] Blocked = { "FUCK", "SHIT", "CUNT", "NIGG", "FAG", "RAPE", "NAZI", "HITLER", "BITCH", "DICK", "COCK", "PUSSY", "SLUT", "WHORE" };

        struct Button
        {
            public Rect rect;
            public string label;
            public char letter;
            /// <summary>0 は文字、1 は消す、2 は飛ばす、3 は決定。</summary>
            public int action;
            public int row, column;
        }

        public bool Active { get; private set; }
        public string Text { get; private set; } = "";
        /// <summary>開いたときの名前（YOU）のままで、まだ何も打っていない間は true。</summary>
        public bool Untouched { get; private set; }
        /// <summary>閉じた時刻（Time.unscaledTime）。直後の決定キーで、やり直しが始まらないようにするのに使う。</summary>
        public float ClosedAt { get; private set; } = -100f;
        /// <summary>閉じたときに呼ばれる。名前（飛ばしたときは空）を渡す。</summary>
        public event Action<string> Done;

        Game game;
        readonly List<Button> buttons = new List<Button>();
        float layoutWidth = -1f;
        float openedAt, lastInputAt, refusedAt = -100f, pressedAt = -100f;
        int rank;
        int cursor = -1, pressed = -1;

        public void Setup(Game owner)
        {
            game = owner;
        }

        public void Open(int rankToday)
        {
            if (Active) return;
            Active = true;
            Text = DefaultName;
            Untouched = true;
            rank = rankToday;
            openedAt = lastInputAt = Time.unscaledTime;
            cursor = -1;
            refusedAt = -100f;
        }

        /// <summary>何も決めずに閉じる（回が始まるとき、題名へ戻るとき）。Done は呼ばない。</summary>
        public void Cancel()
        {
            if (!Active) return;
            Active = false;
            ClosedAt = Time.unscaledTime;
        }

        /// <summary>入力された文字列を、名前として使える形にする。使えなければ空を返す。</summary>
        public static string Clean(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            System.Text.StringBuilder name = new System.Text.StringBuilder();
            foreach (char c in raw.ToUpperInvariant())
            {
                if (c is >= 'A' and <= 'Z' or >= '0' and <= '9') name.Append(c);
                if (name.Length >= MaxLength) break;
            }
            string cleaned = name.ToString();
            string read = cleaned.Replace('0', 'O').Replace('1', 'I').Replace('3', 'E').Replace('4', 'A').Replace('5', 'S').Replace('7', 'T').Replace('8', 'B');
            foreach (string word in Blocked)
            {
                if (read.Contains(word)) return "";
            }
            return cleaned;
        }

        public void Type(char c)
        {
            if (!Active) return;
            c = char.ToUpperInvariant(c);
            if (c is not (>= 'A' and <= 'Z' or >= '0' and <= '9')) return;
            lastInputAt = Time.unscaledTime;
            // 最初の1文字で、入っていた名前（YOU）を消して空から始める
            if (Untouched)
            {
                Untouched = false;
                Text = "";
            }
            if (Text.Length >= MaxLength) return;
            Text += c;
            if (game != null) game.Sfx.PlayKey();
        }

        public void Erase()
        {
            if (!Active) return;
            lastInputAt = Time.unscaledTime;
            if (Text.Length == 0) return;
            // 入っていた名前（YOU）は、1回でまとめて消す
            Text = Untouched ? "" : Text.Substring(0, Text.Length - 1);
            Untouched = false;
            if (game != null) game.Sfx.PlayBack();
        }

        /// <summary>決定。1文字も無ければ、飛ばしたのと同じ。使えない名前のときは閉じずに、入れ直してもらう。</summary>
        public void Confirm()
        {
            if (!Active) return;
            lastInputAt = Time.unscaledTime;
            if (Text.Length == 0)
            {
                Skip();
                return;
            }
            string cleaned = Clean(Text);
            if (cleaned.Length == 0)
            {
                Text = "";
                Untouched = false;
                refusedAt = Time.unscaledTime;
                if (game != null) game.Sfx.PlayBack();
                return;
            }
            Close(cleaned);
        }

        public void Skip()
        {
            if (!Active) return;
            Close("");
        }

        void Close(string entered)
        {
            Active = false;
            ClosedAt = Time.unscaledTime;
            Done?.Invoke(entered);
        }

        void Update()
        {
            if (!Active) return;
            float now = Time.unscaledTime;
            if (now - lastInputAt > IdleSeconds)
            {
                Skip();
                return;
            }
            // 開いた直後は、連打していたキーを拾わない
            if (now - openedAt < 0.25f) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                for (int i = 0; i < 26; i++)
                {
                    if (keyboard[Key.A + i].wasPressedThisFrame) Type((char)('A' + i));
                }
                for (int i = 0; i < 10; i++)
                {
                    // Key の並びは 1,2,…,9,0
                    char digit = (char)('0' + (i + 1) % 10);
                    if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + (i == 9 ? -1 : i)].wasPressedThisFrame) Type(digit);
                }
                if (keyboard.backspaceKey.wasPressedThisFrame || keyboard.deleteKey.wasPressedThisFrame) Erase();
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Confirm();
                else if (keyboard.escapeKey.wasPressedThisFrame) Skip();
                if (!Active) return;

                if (keyboard.leftArrowKey.wasPressedThisFrame) MoveCursor(-1, 0);
                if (keyboard.rightArrowKey.wasPressedThisFrame) MoveCursor(1, 0);
                if (keyboard.upArrowKey.wasPressedThisFrame) MoveCursor(0, -1);
                if (keyboard.downArrowKey.wasPressedThisFrame) MoveCursor(0, 1);
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.left.wasPressedThisFrame) MoveCursor(-1, 0);
                if (pad.dpad.right.wasPressedThisFrame) MoveCursor(1, 0);
                if (pad.dpad.up.wasPressedThisFrame) MoveCursor(0, -1);
                if (pad.dpad.down.wasPressedThisFrame) MoveCursor(0, 1);
                if (pad.buttonSouth.wasPressedThisFrame && cursor >= 0) Press(cursor);
                if (pad.buttonEast.wasPressedThisFrame) Erase();
                if (pad.startButton.wasPressedThisFrame) Confirm();
                if (!Active) return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && game != null && game.Ui != null)
            {
                int over = ButtonAt(PointerOnUi(mouse.position.ReadValue(), game.Ui.Scale));
                if (mouse.delta.ReadValue().sqrMagnitude > 0.5f && over >= 0) cursor = over;
                if (mouse.leftButton.wasPressedThisFrame && over >= 0) Press(over);
            }

            // タッチ画面では、触れたキーをそのまま押す
            if (Active && game != null && game.Ui != null && game.Touch.Tapped)
            {
                int touched = ButtonAt(PointerOnUi(game.Touch.TapPoint, game.Ui.Scale));
                if (touched >= 0) Press(touched);
            }
        }

        /// <summary>画面の座標（左下が原点、ピクセル）を、UIの座標（左上が原点、高さ720）へ直す。</summary>
        public static Vector2 PointerOnUi(Vector2 screen, float scale)
        {
            if (scale <= 0f) scale = 1f;
            return new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
        }

        int ButtonAt(Vector2 point)
        {
            EnsureLayout(layoutWidth > 0f ? layoutWidth : 1280f);
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i].rect.Contains(point)) return i;
            }
            return -1;
        }

        /// <summary>UIの座標で指した場所のキーを押す（マウス。自動テストからも使う）。</summary>
        public bool PressAt(Vector2 point)
        {
            int index = ButtonAt(point);
            if (index < 0) return false;
            Press(index);
            return true;
        }

        /// <summary>label の書かれたキーの中心（UIの座標）。無ければ (-1, -1)。</summary>
        public Vector2 CenterOf(string label)
        {
            EnsureLayout(layoutWidth > 0f ? layoutWidth : 1280f);
            foreach (Button button in buttons)
            {
                if (button.label == label) return button.rect.center;
            }
            return new Vector2(-1f, -1f);
        }

        void Press(int index)
        {
            Button button = buttons[index];
            pressed = index;
            pressedAt = Time.unscaledTime;
            switch (button.action)
            {
                case 0: Type(button.letter); break;
                case 1: Erase(); break;
                case 2: Skip(); break;
                default: Confirm(); break;
            }
        }

        void MoveCursor(int dx, int dy)
        {
            lastInputAt = Time.unscaledTime;
            EnsureLayout(layoutWidth > 0f ? layoutWidth : 1280f);
            if (cursor < 0)
            {
                cursor = IndexOf(1, 0);
                return;
            }
            Button from = buttons[cursor];
            if (dx != 0)
            {
                int count = 0;
                foreach (Button button in buttons)
                {
                    if (button.row == from.row) count++;
                }
                cursor = IndexOf(from.row, (from.column + dx + count) % count);
                return;
            }
            // 上下は、いちばん近い横位置のキーへ
            int row = (from.row + dy + 5) % 5;
            float best = float.MaxValue;
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i].row != row) continue;
                float distance = Mathf.Abs(buttons[i].rect.center.x - from.rect.center.x);
                if (distance < best)
                {
                    best = distance;
                    cursor = i;
                }
            }
        }

        int IndexOf(int row, int column)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i].row == row && buttons[i].column == column) return i;
            }
            return 0;
        }

        // キーの並び。画面の幅が変わったら作り直す。
        void EnsureLayout(float width)
        {
            if (Mathf.Abs(width - layoutWidth) < 0.5f && buttons.Count > 0) return;
            layoutWidth = width;
            buttons.Clear();
            float center = width * 0.5f;
            const float Top = 318f;
            for (int r = 0; r < Rows.Length; r++)
            {
                string row = Rows[r];
                float rowWidth = row.Length * KeyWidth + (row.Length - 1) * Gap + (r == 3 ? Gap + 124f : 0f);
                float x = center - rowWidth * 0.5f;
                float y = Top + r * (KeyHeight + Gap);
                for (int c = 0; c < row.Length; c++)
                {
                    buttons.Add(new Button { rect = new Rect(x, y, KeyWidth, KeyHeight), label = row[c].ToString(), letter = row[c], action = 0, row = r, column = c });
                    x += KeyWidth + Gap;
                }
                if (r == 3) buttons.Add(new Button { rect = new Rect(x, y, 124f, KeyHeight), label = "DEL", action = 1, row = r, column = row.Length });
            }
            float bottom = Top + 4f * (KeyHeight + Gap) + 6f;
            buttons.Add(new Button { rect = new Rect(center - 330f, bottom, 240f, 54f), label = "SKIP", action = 2, row = 4, column = 0 });
            buttons.Add(new Button { rect = new Rect(center + 90f, bottom, 240f, 54f), label = "OK", action = 3, row = 4, column = 1 });
        }

        /// <summary>画面に描く（Hud から、UIを描いている最中に呼ぶ）。</summary>
        public void Draw(Ui ui)
        {
            if (!Active) return;
            float now = Time.unscaledTime;
            float w = ui.Width;
            EnsureLayout(w);
            float center = w * 0.5f;
            Color ink = Hud.Ink, paper = Hud.Paper, hot = Hud.Hot;
            const Ui.FontKind Label = Ui.FontKind.Label;

            float appear = Mathf.Clamp01((now - openedAt) / 0.18f);
            // 色はリニア空間で混ざるので、透明度は見た目よりかなり高くしないと後ろが透ける
            ui.Box(new Rect(0f, 0f, w, Ui.Height), new Color(ink.r, ink.g, ink.b, 0.975f * appear));
            ui.Box(new Rect(0f, 0f, w, Ui.Height), new Color(hot.r, hot.g, hot.b, 0.006f * appear), Ui.Pattern.Halftone, 16f);

            // 見出し
            ui.Slab(new Rect(center - 372f, 76f, 760f, 96f), hot);
            ui.Slab(new Rect(center - 380f, 68f, 760f, 96f), paper);
            ui.Text("#" + rank + " TODAY", center - 350f, 72f, 84f, ink);
            ui.Text("YOU MADE THE BOARD", center + 30f, 84f, 30f, ink, TextAnchor.UpperLeft, Label, 0f);
            ui.Text("ENTER YOUR NAME", center + 30f, 118f, 30f, new Color(0.75f, 0.1f, 0.2f), TextAnchor.UpperLeft, Label, 0f);

            // 入れた文字（6つの枠）
            const float Slot = 74f, SlotGap = 12f;
            float slotsWidth = MaxLength * Slot + (MaxLength - 1) * SlotGap;
            float sx = center - slotsWidth * 0.5f;
            bool blink = Mathf.Repeat(now * 2f, 1f) < 0.55f;
            for (int i = 0; i < MaxLength; i++)
            {
                Rect slot = new Rect(sx + i * (Slot + SlotGap), 198f, Slot, 92f);
                bool filled = i < Text.Length;
                bool current = i == Text.Length;
                // まだ打っていない間の名前（YOU）は、黄色の札にして「仮の名前」だと分かるようにする
                ui.Slab(slot, filled ? (Untouched ? hot : paper) : new Color(paper.r, paper.g, paper.b, current ? 0.09f : 0.03f));
                if (filled) ui.Text(Text[i].ToString(), slot.center.x, slot.y + 2f, 80f, ink, TextAnchor.UpperCenter);
                else if (current && blink) ui.Box(new Rect(slot.center.x - 18f, slot.yMax - 18f, 36f, 6f), hot);
            }
            if (now - refusedAt < 2.5f)
            {
                ui.Text("PICK ANOTHER NAME", center, 292f, 22f, Hud.Red, TextAnchor.UpperCenter, Label, 0f);
            }
            else if (Untouched)
            {
                ui.Text("OK KEEPS THIS NAME  /  TYPE TO ENTER YOUR OWN", center, 292f, 20f, hot, TextAnchor.UpperCenter, Label, 0f);
            }

            // キー
            for (int i = 0; i < buttons.Count; i++)
            {
                Button button = buttons[i];
                bool down = i == pressed && now - pressedAt < 0.12f;
                bool hover = i == cursor;
                bool wide = button.action >= 2;
                Color face = button.action == 3 ? hot : button.action == 2 ? new Color(paper.r, paper.g, paper.b, 0.07f) : new Color(paper.r, paper.g, paper.b, 0.035f);
                if (hover) face = button.action == 3 ? Color.Lerp(hot, paper, 0.4f) : new Color(paper.r, paper.g, paper.b, 0.16f);
                if (down) face = paper;
                Rect rect = button.rect;
                if (down) rect.y += 3f;
                ui.Slab(rect, face, Ui.Pattern.Solid, 0f, 0.12f);
                Color text = down || button.action == 3 ? ink : paper;
                float size = wide ? 32f : button.action == 1 ? 26f : 36f;
                ui.Text(button.label, rect.center.x, rect.y + (rect.height - size * 1.08f) * 0.5f, size, text, TextAnchor.UpperCenter);
            }

            ui.Text("TYPE OR CLICK      ENTER: OK      ESC: SKIP (NO NAME)", center, 640f, 18f, Hud.Dim, TextAnchor.UpperCenter, Label, 0f);
            // 残り時間が少なくなったら知らせる
            float left = IdleSeconds - (now - lastInputAt);
            if (left < 8f) ui.Text("CLOSING IN " + Mathf.CeilToInt(left), center, 668f, 18f, hot, TextAnchor.UpperCenter, Label, 0f);
        }
    }
}
