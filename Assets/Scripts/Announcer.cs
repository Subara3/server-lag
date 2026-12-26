using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 実況の声。Assets/Resources/Voice の音声ファイルを、出来事に合わせて1つずつ流す。
    /// 台詞は「crash」「crash_2」…のように組になっていて、その中から前と違うものを選ぶ。
    /// 同時に2つは流さない。話している間に来た台詞は、大事なもの（priority が高い）だけ割り込み、
    /// そうでなければ少しだけ待って、間に合わなければ捨てる。
    /// 音声は、音声合成（Kyutai Pocket TTS）でこのゲームのために作った。作り方は Tools/make_voice.py、出どころは CREDITS.md。
    /// </summary>
    public class Announcer : MonoBehaviour
    {
        /// <summary>台詞の組と、その中身（字幕にも使う）。音声ファイルの名前は、組の名前に番号をつけたもの。</summary>
        public static readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>
        {
            { "start", new[] { "Here we go!", "And we're off!", "Drinks are up! Go, go, go!" } },
            { "deliver_a", new[] { "Nice!", "Great!", "Delivered!", "Smooth!", "Good job!", "Easy!" } },
            { "deliver_b", new[] { "Great delivery!", "What a run!", "Still standing!", "Beautiful!", "Now that's service!" } },
            { "deliver_c", new[] { "Unbelievable!", "How is that even possible?", "Absolutely unreal!", "The crowd goes wild!" } },
            { "ping_100", new[] { "One hundred ping! It's getting laggy." } },
            { "ping_300", new[] { "Three hundred ping! Good luck out there." } },
            { "ping_640", new[] { "Six forty! That's dial-up territory!" } },
            { "ping_999", new[] { "Nine nine nine! The server is on fire!" } },
            { "warp", new[] { "Careful! People are teleporting now!" } },
            { "loss", new[] { "Packet loss! Your keys aren't getting through!" } },
            { "crash", new[] { "Ohh!", "Ouch!", "That's gotta hurt!", "Oh no!", "The lag strikes again!", "Blame the server!", "Right into it!", "Down goes the waiter!", "Clean up on aisle five!", "And there goes the drink!" } },
            { "wall", new[] { "Into the wall!", "The wall wins!" } },
            { "hurry", new[] { "Ten seconds!", "Hurry up!" } },
            { "empty", new[] { "Not a drop left! Game over!", "It's all gone! Game over!" } },
            { "timeup", new[] { "Time's up!" } },
            { "clear", new[] { "Every drink delivered! What a legend!", "Nine nine nine ping, and still delivered! Unreal!" } },
            { "rank_1", new[] { "We have a new number one!" } },
            { "rank_in", new[] { "You made the leaderboard!" } },
            { "thanks", new[] { "Thanks for playing!", "Better luck next time!" } },
            { "title", new[] { "Step right up! Can you beat the lag?" } },
            // 何も起きていないときの雑談（いつでも）
            { "chat", new[] { "What do you think is in that drink, anyway?", "I could really go for one of those right now.", "Fun fact: that drink is mostly ice.", "Remember, folks: always tip your waiter.", "No pressure. Only the whole arena is watching.", "Stay hydrated, everybody!", "I have been told not to touch the router.", "My mom is watching. Hi, mom!" } },
            // 雑談（pingが上がってから）
            { "chat_lag", new[] { "Is it just me, or is the connection kind of laggy?", "Who is downloading something back there?", "Somebody turn the router off and on again!", "They said the Wi-Fi here was great. They lied.", "Have we tried plugging in a cable?", "I once lagged so hard, I arrived yesterday." } },
            // 意味のないジャンプに
            { "jump", new[] { "What a jump! That was totally necessary.", "Why are we jumping?", "Style points! Zero actual points.", "Even the jump is lagging." } }
        };

        class Waiting
        {
            public string group;
            public int priority;
            public float at, until;
        }

        [Range(0f, 1f)] public float volume = 0.9f;
        /// <summary>false にすると、実況を流さない（ブースの設定）。</summary>
        public bool on = true;

        readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, int> last = new Dictionary<string, int>();
        // 組ごとの、まだ話していない台詞の番号。空になったら全部戻す（一巡するまで同じ台詞を出さない）。
        readonly Dictionary<string, List<int>> unused = new Dictionary<string, List<int>>();
        readonly List<Waiting> queue = new List<Waiting>();
        Game game;
        AudioSource voice;
        int playingPriority;
        float busyUntil;

        /// <summary>音声ファイルが読めた台詞の数。</summary>
        public int LoadedLines { get; private set; }
        /// <summary>いま話している（または話し終えたばかりの）台詞。字幕に使う。</summary>
        public string Caption { get; private set; } = "";
        /// <summary>字幕を出しておく時刻の終わり（Time.unscaledTime）。</summary>
        public float CaptionUntil { get; private set; }
        /// <summary>話している間は true（音楽を少し下げるのに使う）。</summary>
        public bool Speaking => Time.unscaledTime < busyUntil;
        /// <summary>最後の台詞が終わってからの秒数（話している間は0以下）。</summary>
        public float SilentFor => Time.unscaledTime - busyUntil;
        /// <summary>最後に話した台詞の組（自動テスト用）。</summary>
        public string LastGroup { get; private set; } = "";

        void Awake()
        {
            game = GetComponent<Game>();
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            foreach (KeyValuePair<string, string[]> group in Lines)
            {
                AudioClip[] set = new AudioClip[group.Value.Length];
                for (int i = 0; i < set.Length; i++)
                {
                    set[i] = Resources.Load<AudioClip>("Voice/" + FileName(group.Key, i));
                    if (set[i] != null) LoadedLines++;
                }
                clips[group.Key] = set;
            }
        }

        /// <summary>組の i 番目（0始まり）の台詞の、音声ファイルの名前。</summary>
        public static string FileName(string group, int index)
        {
            return index == 0 ? group : group + "_" + (index + 1);
        }

        /// <summary>
        /// 台詞を1つ話す。delay 秒後に話し始める。priority が、いま話している台詞より高ければ割り込む。
        /// patience は、前の台詞が終わるのを待てる秒数（過ぎたら捨てる）。
        /// </summary>
        public void Say(string group, int priority = 1, float delay = 0f, float patience = 1.2f)
        {
            if (!on || !clips.ContainsKey(group)) return;
            float now = Time.unscaledTime;
            queue.Add(new Waiting { group = group, priority = priority, at = now + delay, until = now + delay + patience });
        }

        /// <summary>待っている台詞を捨て、話している声も止める（回の始まり）。</summary>
        public void Hush()
        {
            queue.Clear();
            if (voice != null) voice.Stop();
            busyUntil = 0f;
            CaptionUntil = 0f;
        }

        void Update()
        {
            if (game != null && game.Pause != null && game.Pause.Active
                && (game.State == GameState.Playing || game.State == GameState.Over && !game.ResultShown)) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < queue.Count; i++)
            {
                Waiting waiting = queue[i];
                if (now < waiting.at) continue;
                if (now > waiting.until)
                {
                    queue.RemoveAt(i--);
                    continue;
                }
                if (now < busyUntil && waiting.priority <= playingPriority) continue;
                queue.RemoveAt(i--);
                Speak(waiting.group, waiting.priority);
            }
        }

        void Speak(string group, int priority)
        {
            AudioClip[] set = clips[group];
            // 一巡するまで同じ台詞を出さず、巡り目でも同じ台詞が続かないようにする
            int before = last.GetValueOrDefault(group, -1);
            if (!unused.TryGetValue(group, out List<int> bag)) unused[group] = bag = new List<int>();
            if (bag.Count == 0)
            {
                for (int i = 0; i < set.Length; i++) bag.Add(i);
                if (set.Length > 1) bag.Remove(before);
            }
            int slot = Random.Range(0, bag.Count);
            int pick = bag[slot];
            bag.RemoveAt(slot);
            last[group] = pick;
            LastGroup = group;

            float now = Time.unscaledTime;
            float length = set[pick] != null ? set[pick].length : 1.2f;
            if (set[pick] != null)
            {
                voice.Stop();
                voice.clip = set[pick];
                voice.volume = volume;
                voice.Play();
            }
            playingPriority = priority;
            busyUntil = now + length;
            Caption = Lines[group][pick];
            CaptionUntil = now + Mathf.Max(1.4f, length + 0.5f);
        }
    }
}
