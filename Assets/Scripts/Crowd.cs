using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 観客の反応（「おおっ」「あー」、拍手、口笛）。Assets/Resources/Crowd の音声ファイルを鳴らす。
    /// 「ouch」「ouch_2」…と番号つきで置くと、その中から毎回、前と違うものを選ぶ。
    /// ファイルが無い種類は鳴らさない。出どころとライセンスは CREDITS.md に書く。
    /// </summary>
    public class Crowd : MonoBehaviour
    {
        public static readonly string[] Kinds = { "ouch", "shock", "aww", "ooh", "applause", "whistle" };

        [Range(0f, 1f)] public float volume = 0.6f;

        readonly Dictionary<string, AudioClip[]> sets = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, int> last = new Dictionary<string, int>();
        AudioSource[] voices;
        int nextVoice;

        /// <summary>音声ファイルが1つでも読めた種類の数。</summary>
        public int LoadedKinds { get; private set; }
        /// <summary>最後に鳴らした種類（自動テスト用）。</summary>
        public string LastPlayed { get; private set; } = "";

        void Awake()
        {
            // 反応どうしが重なっても切れないよう、3つを順に使う
            voices = new AudioSource[3];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
            }
            foreach (string kind in Kinds)
            {
                List<AudioClip> clips = new List<AudioClip>();
                for (int n = 1; n <= 9; n++)
                {
                    AudioClip clip = Resources.Load<AudioClip>("Crowd/" + (n == 1 ? kind : kind + "_" + n));
                    if (clip == null) break;
                    clips.Add(clip);
                }
                sets[kind] = clips.ToArray();
                if (clips.Count > 0) LoadedKinds++;
            }
        }

        /// <summary>ぶつかったときの「おおっ…」。</summary>
        public void Ouch() { Play("ouch", 0.9f); }

        /// <summary>飲み物が空になったときの、息をのむ声。</summary>
        public void Shock() { Play(Random.value < 0.5f ? "shock" : "aww", 1f); }

        /// <summary>感心した「おおー」。</summary>
        public void Ooh() { Play("ooh", 0.85f); }

        /// <summary>拍手。size は 0〜1（大きいほど大きく鳴らす）。</summary>
        public void Applause(float size) { Play("applause", Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(size))); }

        public void Whistle() { Play("whistle", 0.7f); }

        void Play(string kind, float gain)
        {
            if (!sets.TryGetValue(kind, out AudioClip[] clips) || clips.Length == 0) return;
            // 同じ音が続かないようにする
            last.TryGetValue(kind, out int before);
            int pick = Random.Range(0, clips.Length);
            if (clips.Length > 1 && pick == before) pick = (pick + 1) % clips.Length;
            last[kind] = pick;

            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.pitch = Random.Range(0.96f, 1.04f);
            voice.PlayOneShot(clips[pick], gain * volume);
            LastPlayed = kind;
        }
    }
}
