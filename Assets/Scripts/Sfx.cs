using System;
using System.Collections.Generic;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 効果音。Assets/Resources/Sfx に同じ名前の音声ファイルがあればそれを使い、
    /// 無ければ起動時に波形を計算して作った音で代用する。
    /// 「crash」「crash_2」「crash_3」…と番号つきで置くと、その中から毎回ランダムに選ぶ。
    /// ファイルの出どころとライセンスは CREDITS.md に書く。
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        const float Tau = Mathf.PI * 2f;

        [Range(0f, 1f)] public float volume = 0.6f;
        [Range(0f, 1f)] public float crowdVolume = 0.25f;

        AudioSource steady, varied, ambience;
        AudioClip[] crash, splash, bonk, fly, deliver, pingUp, tick, step, lose, win, warp, warn;
        // 自作の電子音（Tools/make_sfx.py）と、水の音。ファイルが無ければ鳴らさない。
        AudioClip[] glitch, stutter, zap, sparkle, thump, wet, go, fanfare, key, back, ok, jump;

        void Awake()
        {
            steady = AddSource();
            varied = AddSource();
            ambience = AddSource();

            crash = LoadSet("crash", () => Build("Crash", 0.4f, Crash));
            splash = LoadSet("splash", () => Build("Splash", 0.5f, Splash));
            bonk = LoadSet("bonk", () => Build("Bonk", 0.16f, (t, _) => Mathf.Sin(Tau * (220f * t + 180f * (1f - Mathf.Exp(-t * 20f)) / 20f)) * Mathf.Exp(-t * 22f) * 0.5f));
            fly = LoadSet("fly", () => Build("Fly", 0.35f, Whoosh));
            deliver = LoadSet("deliver", () => Build("Deliver", 0.6f, (t, _) => Bell(t, 1046.5f) * 0.3f + Bell(t - 0.1f, 1568f) * 0.3f));
            pingUp = LoadSet("pingup", () => Build("Ping Up", 0.45f, (t, _) => Mathf.Sin(Tau * (700f - 500f * t) * t) * Mathf.Exp(-t * 6f) * 0.3f));
            tick = LoadSet("tick", () => Build("Tick", 0.06f, (t, _) => Mathf.Sin(Tau * 1200f * t) * Mathf.Exp(-t * 60f) * 0.3f));
            step = LoadSet("step", () => Build("Step", 0.08f, (t, _) => Mathf.Sin(Tau * (70f * t + 120f * (1f - Mathf.Exp(-t * 30f)) / 30f)) * Mathf.Exp(-t * 40f) * 0.35f));
            lose = LoadSet("lose", () => Build("Lose", 1.5f, (t, _) => Melody(t, new[] { 392f, 370f, 349f, 330f }, 0.28f, 0.66f, true)));
            win = LoadSet("win", () => Build("Win", 1.1f, (t, _) => Melody(t, new[] { 523.3f, 659.3f, 784f, 1046.5f }, 0.12f, 0.7f, false)));
            warp = LoadSet("warp", () => Build("Warp", 0.12f, (t, _) => Mathf.Sin(Tau * (900f + 2400f * t) * t) * Mathf.Exp(-t * 25f) * 0.3f));
            // ワープの予告：短い高い音を2回
            warn = LoadSet("warn", () => Build("Warn", 0.2f, (t, _) => (Blip(t, 1500f) + Blip(t - 0.09f, 1900f)) * 0.22f));

            glitch = LoadOptional("glitch");
            stutter = LoadOptional("stutter");
            zap = LoadOptional("zap");
            sparkle = LoadOptional("sparkle");
            thump = LoadOptional("thump");
            wet = LoadOptional("wet");
            go = LoadOptional("go");
            fanfare = LoadOptional("fanfare");
            key = LoadOptional("key");
            back = LoadOptional("back");
            ok = LoadOptional("ok");
            jump = LoadOptional("jump");

            // 会場のざわめきは、ファイル（Sfx/crowd）があるときだけ流す
            AudioClip crowd = Resources.Load<AudioClip>("Sfx/crowd");
            if (crowd != null)
            {
                ambience.clip = crowd;
                ambience.loop = true;
                ambience.volume = crowdVolume * volume;
                ambience.Play();
            }
        }

        void Update()
        {
            ambience.volume = crowdVolume * volume;
        }

        /// <summary>ぶつかった音。低い「ドゴッ」を土台に、打撃音を重ねる。</summary>
        public void PlayCrash()
        {
            Play(steady, thump, 1f, 1f, 1f);
            Play(varied, crash, 0.9f, 0.9f, 1.1f);
        }

        /// <summary>こぼれた音。水がはねる音に、グラスの音を重ねる。</summary>
        public void PlaySplash()
        {
            Play(varied, wet, 1f, 0.92f, 1.12f);
            Play(varied, splash, 0.6f, 0.9f, 1.15f);
        }

        public void PlayBonk() { Play(varied, bonk, 0.8f, 0.85f, 1.2f); }
        public void PlayFly() { Play(varied, fly, 0.5f, 0.9f, 1.2f); }
        public void PlayStep() { Play(varied, step, 0.45f, 0.9f, 1.1f); }

        public void PlayDeliver()
        {
            Play(steady, deliver, 0.8f, 1f, 1f);
            Play(steady, sparkle, 0.75f, 1f, 1f);
        }

        /// <summary>pingが上がった音。「ビビビビ」と刻む電子音を、下がっていく音に重ねる。</summary>
        public void PlayPingUp()
        {
            Play(steady, pingUp, 0.55f, 1f, 1f);
            Play(steady, glitch, 0.6f, 1f, 1f);
        }

        /// <summary>パケットロスが始まった音（短い刻み）。</summary>
        public void PlayStutter() { Play(steady, stutter, 0.6f, 1f, 1f); }

        public void PlayGo() { Play(steady, go, 0.7f, 1f, 1f); }
        public void PlayFanfare() { Play(steady, fanfare, 0.75f, 1f, 1f); }
        public void PlayJump() { Play(varied, jump, 0.5f, 0.94f, 1.08f); }
        public void PlayKey() { Play(varied, key, 0.5f, 0.97f, 1.03f); }
        public void PlayBack() { Play(steady, back, 0.5f, 1f, 1f); }
        public void PlayOk() { Play(steady, ok, 0.7f, 1f, 1f); }
        public void PlayTick() { Play(steady, tick, 1f, 1f, 1f); }
        public void PlayWarn() { Play(steady, warn, 0.5f, 1f, 1f); }

        public void PlayWarp()
        {
            Play(steady, warp, 0.5f, 1f, 1f);
            Play(varied, zap, 0.45f, 0.92f, 1.1f);
        }

        public void PlayLose() { Play(steady, lose, 1f, 1f, 1f); }
        public void PlayWin() { Play(steady, win, 1f, 1f, 1f); }

        /// <summary>読めた音の種類の数（自動テスト用）。ファイルが欠けていると減る。</summary>
        public int OptionalSets
        {
            get
            {
                int count = 0;
                foreach (AudioClip[] set in new[] { glitch, stutter, zap, sparkle, thump, wet, go, fanfare, key, back, ok, jump })
                {
                    if (set.Length > 0) count++;
                }
                return count;
            }
        }

        void Play(AudioSource source, AudioClip[] clips, float gain, float pitchMin, float pitchMax)
        {
            if (clips.Length == 0) return;
            source.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
            source.PlayOneShot(clips[UnityEngine.Random.Range(0, clips.Length)], gain * volume);
        }

        AudioSource AddSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        // 「name」「name_2」「name_3」…を、途切れるまで読む。1つも無ければ計算で作った音を使う。
        static AudioClip[] LoadSet(string clipName, Func<AudioClip> fallback)
        {
            List<AudioClip> clips = new List<AudioClip>();
            for (int n = 1; n <= 9; n++)
            {
                AudioClip clip = Resources.Load<AudioClip>("Sfx/" + (n == 1 ? clipName : clipName + "_" + n));
                if (clip == null) break;
                clips.Add(clip);
            }
            if (clips.Count == 0) clips.Add(fallback());
            return clips.ToArray();
        }

        // ファイルがあるものだけ読む。無ければ空（鳴らさない）。
        static AudioClip[] LoadOptional(string clipName)
        {
            List<AudioClip> clips = new List<AudioClip>();
            for (int n = 1; n <= 9; n++)
            {
                AudioClip clip = Resources.Load<AudioClip>("Sfx/" + (n == 1 ? clipName : clipName + "_" + n));
                if (clip == null) break;
                clips.Add(clip);
            }
            return clips.ToArray();
        }

        static AudioClip Build(string clipName, float seconds, Func<float, int, float> sample)
        {
            int count = Mathf.CeilToInt(Rate * seconds);
            float[] data = new float[count];
            // 終わりの20ミリ秒は必ず0へ落として、切れ目の雑音を防ぐ
            int fade = Rate / 50;
            for (int i = 0; i < count; i++)
            {
                float edge = Mathf.Min(1f, (count - 1 - i) / (float)fade);
                data[i] = Mathf.Clamp(sample(i / (float)Rate, i), -1f, 1f) * edge;
            }
            AudioClip clip = AudioClip.Create(clipName, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 以下は、ファイルが無いときに使う音の波形。雑音を使うものは、1サンプル前の値を覚えてこもらせる。
        static readonly System.Random Noise = new System.Random(7);
        static float filtered;

        static float NextNoise(int i, float openness)
        {
            if (i == 0) filtered = 0f;
            filtered += ((float)Noise.NextDouble() * 2f - 1f - filtered) * openness;
            return filtered;
        }

        // ぶつかった音：低い「ドン」に、短い雑音を重ねる
        static float Crash(float t, int i)
        {
            float thud = Mathf.Sin(Tau * (50f * t + 110f * (1f - Mathf.Exp(-t * 12f)) / 12f)) * Mathf.Exp(-t * 9f) * 0.6f;
            return thud + NextNoise(i, 0.25f) * Mathf.Exp(-t * 18f) * 0.5f;
        }

        // こぼれた音：雑音を、時間とともにこもらせていく
        static float Splash(float t, int i)
        {
            float openness = Mathf.Lerp(0.6f, 0.08f, Mathf.Clamp01(t / 0.4f));
            return NextNoise(i, openness) * Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 7f) * 0.45f;
        }

        // 物が飛ぶ音：雑音がふくらんで消える
        static float Whoosh(float t, int i)
        {
            float swell = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.35f));
            return NextNoise(i, Mathf.Lerp(0.05f, 0.35f, swell)) * swell * swell * 0.6f;
        }

        static float Blip(float t, float frequency)
        {
            if (t < 0f) return 0f;
            return Mathf.Sin(Tau * frequency * t) * Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 45f);
        }

        static float Bell(float t, float frequency)
        {
            if (t < 0f) return 0f;
            return (Mathf.Sin(Tau * frequency * t) + 0.3f * Mathf.Sin(Tau * frequency * 2f * t)) * Mathf.Exp(-t * 8f);
        }

        // 音を順に鳴らす。最後の音だけ長くのばす。wobble は負けたときの「わーん」という揺れ。
        static float Melody(float t, float[] notes, float noteLength, float lastLength, bool wobble)
        {
            int index = Mathf.Min((int)(t / noteLength), notes.Length - 1);
            float local = t - index * noteLength;
            bool last = index == notes.Length - 1;
            float length = last ? lastLength : noteLength;
            if (local > length) return 0f;

            float phase = Tau * notes[index] * local;
            if (wobble && last) phase += Mathf.Sin(Tau * 6f * local) * 0.6f;
            float tone = Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f) + 0.15f * Mathf.Sin(phase * 3f);
            float envelope = Mathf.Clamp01(local / 0.01f) * (last ? Mathf.Exp(-local * 3f) : Mathf.Clamp01((length - local) / 0.03f));
            return tone * envelope * 0.22f;
        }
    }
}
