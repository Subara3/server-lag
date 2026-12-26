using System.Collections;
using UnityEngine;

namespace PingGame
{
    /// <summary>
    /// 音楽と会場のざわめき・歓声。Resources/Music に音声ファイルがあればそれを流す
    /// （play＝プレイ中の曲、title＝題名と結果の曲、crowd＝ざわめき、cheer・cheer_2…＝歓声、cheer_long＝全部届けたときの歓声）。
    /// 無いものは、起動時に波形を計算して作った音で代える。ファイルの出どころは CREDITS.md。
    /// 以下は、計算して作る音楽の説明。
    /// 音楽は同じ長さの4つの層（ドラム、ベース、分散和音、旋律）を同時に鳴らし、場面とpingの段階で混ぜ方を変える。
    /// pingが上がるほど層が増え、少しずつ速くなる。スローのあいだは、レコードを指で止めたように音程が下がる。
    /// </summary>
    public class Music : MonoBehaviour
    {
        public enum Scene { Title, Play, Result }

        const int Rate = 44100;
        const float Tau = Mathf.PI * 2f;
        const float Bpm = 126f;
        const int Bars = 8;
        const float Beat = 60f / Bpm;
        const int Sixteenths = Bars * 16;

        [Range(0f, 1f)] public float volume = 0.42f;
        [Range(0f, 1f)] public float crowdVolume = 0.22f;
        /// <summary>曲だけを一時的に下げる倍率（実況が話している間）。</summary>
        [Range(0f, 1f)] public float duck = 1f;

        /// <summary>全部の層を作り終えたか。</summary>
        public bool Ready { get; private set; }

        enum Layer { Drums, Bass, Arp, Lead, Count }
        readonly AudioSource[] layers = new AudioSource[(int)Layer.Count];
        readonly float[] gains = new float[(int)Layer.Count];
        AudioSource crowd, cheer;
        AudioClip cheerClip;
        // ファイルの曲を使うとき
        AudioSource playTrack, titleTrack;
        AudioClip crowdFile, cheerLong;
        readonly System.Collections.Generic.List<AudioClip> cheerFiles = new System.Collections.Generic.List<AudioClip>();
        float playGain, titleGain;
        bool wasPlaying;
        /// <summary>曲をファイルから流しているか（無ければ計算して作った曲）。</summary>
        public bool UsesFiles => playTrack != null;
        Scene scene = Scene.Title;
        float intensity;
        float pitch = 1f;
        int samples;

        // 和音は2小節ごとに Am → F → C → G
        static readonly int[] Roots = { 45, 41, 48, 43 };                  // A2, F2, C3, G2
        static readonly int[][] Chords =
        {
            new[] { 57, 60, 64, 69 },   // A3 C4 E4 A4
            new[] { 53, 57, 60, 65 },   // F3 A3 C4 F4
            new[] { 55, 60, 64, 67 },   // G3 C4 E4 G4
            new[] { 55, 59, 62, 67 }    // G3 B3 D4 G4
        };
        static readonly int[] BassSteps = { 0, 0, 12, 0, 0, 12, 0, 7 };    // 8分音符。根音からの半音
        static readonly int[] ArpSteps = { 0, 1, 2, 3, 2, 1, 2, 3, 0, 1, 2, 3, 2, 1, 3, 2 };
        // 旋律（8分音符、-1は休み）
        static readonly int[] Melody =
        {
            76, -1, 76, 74, 76, -1, 79, -1,
            76, -1, 74, 72, 69, -1, -1, -1,
            72, -1, 72, 69, 72, -1, 74, -1,
            72, -1, 69, 67, 65, -1, -1, -1,
            76, -1, 76, 74, 76, -1, 79, -1,
            81, -1, 79, 76, 79, -1, -1, -1,
            74, -1, 74, 71, 74, -1, 76, -1,
            74, -1, 71, 67, 71, -1, 74, 76
        };

        void Awake()
        {
            samples = Mathf.RoundToInt(Bars * 4 * Beat * Rate);
            for (int i = 0; i < layers.Length; i++) layers[i] = AddSource(true);
            crowd = AddSource(true);
            cheer = AddSource(false);

            AudioClip play = Resources.Load<AudioClip>("Music/play");
            if (play != null)
            {
                AudioClip title = Resources.Load<AudioClip>("Music/title");
                playTrack = AddSource(true);
                playTrack.clip = play;
                titleTrack = AddSource(true);
                titleTrack.clip = title != null ? title : play;
            }
            crowdFile = Resources.Load<AudioClip>("Music/crowd");
            cheerLong = Resources.Load<AudioClip>("Music/cheer_long");
            for (int n = 1; n <= 6; n++)
            {
                AudioClip clip = Resources.Load<AudioClip>("Music/" + (n == 1 ? "cheer" : "cheer_" + n));
                if (clip == null) break;
                cheerFiles.Add(clip);
            }
            StartCoroutine(BuildAll());
        }

        AudioSource AddSource(bool loop)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        // 起動のひっかかりを小さくするため、1フレームに1つずつ作る
        IEnumerator BuildAll()
        {
            yield return null;
            if (UsesFiles)
            {
                // 曲はファイルから。ざわめきと歓声だけ、無ければ作る
                crowd.clip = crowdFile != null ? crowdFile : ToClip("Crowd", Crowd());
                if (cheerFiles.Count == 0) cheerClip = ToClip("Cheer", Cheer());
                yield return null;
                titleTrack.Play();
                crowd.Play();
                Ready = true;
                yield break;
            }
            float[] drums = Drums();
            yield return null;
            float[] bass = Bass();
            yield return null;
            float[] arp = Arp();
            yield return null;
            float[] lead = Lead();
            yield return null;

            layers[(int)Layer.Drums].clip = ToClip("Music Drums", drums);
            layers[(int)Layer.Bass].clip = ToClip("Music Bass", bass);
            layers[(int)Layer.Arp].clip = ToClip("Music Arp", arp);
            layers[(int)Layer.Lead].clip = ToClip("Music Lead", lead);
            crowd.clip = crowdFile != null ? crowdFile : ToClip("Crowd", Crowd());
            if (cheerFiles.Count == 0) cheerClip = ToClip("Cheer", Cheer());
            yield return null;

            // 同じフレームで始めて、ずれないようにする
            foreach (AudioSource source in layers) source.Play();
            crowd.Play();
            Ready = true;
        }

        static AudioClip ToClip(string clipName, float[] data)
        {
            AudioClip clip = AudioClip.Create(clipName, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>場面と、pingの段階（0〜1）を伝える。</summary>
        public void Set(Scene newScene, float newIntensity)
        {
            scene = newScene;
            intensity = Mathf.Clamp01(newIntensity);
        }

        /// <summary>届けたときの歓声。</summary>
        public void PlayCheer()
        {
            if (cheerFiles.Count > 0)
            {
                cheer.pitch = Random.Range(0.97f, 1.04f);
                cheer.PlayOneShot(cheerFiles[Random.Range(0, cheerFiles.Count)], crowdVolume * 2.6f);
                return;
            }
            if (cheerClip == null) return;
            cheer.pitch = Random.Range(0.94f, 1.08f);
            cheer.PlayOneShot(cheerClip, crowdVolume * 2.2f);
        }

        /// <summary>全部届けたときの、長い歓声。</summary>
        public void PlayBigCheer()
        {
            if (cheerLong == null)
            {
                PlayCheer();
                return;
            }
            cheer.pitch = 1f;
            cheer.PlayOneShot(cheerLong, crowdVolume * 3f);
        }

        // ファイルの曲：場面で2曲を入れ替える。プレイ中の曲は、回の始まりで頭から流す
        void UpdateTracks()
        {
            float dt = Time.unscaledDeltaTime;
            bool playing = scene == Scene.Play;
            if (playing && !wasPlaying)
            {
                playTrack.time = 0f;
                playTrack.Play();
            }
            wasPlaying = playing;

            playGain = Mathf.MoveTowards(playGain, playing ? 1f : 0f, dt * (playing ? 2.5f : 0.8f));
            titleGain = Mathf.MoveTowards(titleGain, scene == Scene.Title ? 0.8f : scene == Scene.Result ? 0.6f : 0f, dt * 1.2f);
            if (!playing && playGain <= 0f && playTrack.isPlaying) playTrack.Stop();
            if (titleGain > 0f && !titleTrack.isPlaying) titleTrack.Play();
            if (titleGain <= 0f && titleTrack.isPlaying) titleTrack.Pause();

            // pingが上がるほど少し速く高く。スロー中は、一緒に遅く低くなる
            float wanted = (1f + 0.06f * intensity) * Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.3f, 1f, Time.timeScale));
            pitch = Mathf.MoveTowards(pitch, wanted, dt * (wanted < pitch ? 4f : 0.8f));
            float level = Mathf.Min(1f, volume * 1.25f) * duck;
            playTrack.pitch = pitch;
            playTrack.volume = playGain * level;
            titleTrack.volume = titleGain * level;
            crowd.volume = crowdVolume * (crowdFile != null ? 2.2f : 1f) * (scene == Scene.Play ? 1f : 0.75f);
        }

        void Update()
        {
            if (!Ready) return;
            if (UsesFiles)
            {
                UpdateTracks();
                return;
            }

            float drums, bass, arp, lead, wantedPitch, room;
            switch (scene)
            {
                case Scene.Play:
                    // 段階が上がるほど層が増える
                    drums = 1f;
                    bass = 0.9f;
                    arp = Mathf.SmoothStep(0f, 0.8f, Mathf.InverseLerp(0.08f, 0.3f, intensity));
                    lead = Mathf.SmoothStep(0f, 0.75f, Mathf.InverseLerp(0.35f, 0.6f, intensity));
                    wantedPitch = 1f + 0.12f * intensity;
                    room = 1f;
                    break;
                case Scene.Result:
                    drums = 0.35f;
                    bass = 0.6f;
                    arp = 0.5f;
                    lead = 0f;
                    wantedPitch = 0.94f;
                    room = 0.7f;
                    break;
                default:
                    drums = 0.55f;
                    bass = 0.7f;
                    arp = 0.6f;
                    lead = 0.35f;
                    wantedPitch = 1f;
                    room = 0.8f;
                    break;
            }
            // スロー中は、音楽も一緒に遅く低くなる
            wantedPitch *= Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.3f, 1f, Time.timeScale));

            float dt = Time.unscaledDeltaTime;
            gains[(int)Layer.Drums] = Mathf.MoveTowards(gains[(int)Layer.Drums], drums, dt * 1.5f);
            gains[(int)Layer.Bass] = Mathf.MoveTowards(gains[(int)Layer.Bass], bass, dt * 1.5f);
            gains[(int)Layer.Arp] = Mathf.MoveTowards(gains[(int)Layer.Arp], arp, dt * 1.5f);
            gains[(int)Layer.Lead] = Mathf.MoveTowards(gains[(int)Layer.Lead], lead, dt * 1.5f);
            pitch = Mathf.MoveTowards(pitch, wantedPitch, dt * (wantedPitch < pitch ? 4f : 0.8f));

            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].volume = gains[i] * volume * duck;
                layers[i].pitch = pitch;
            }
            // 層どうしが少しずつずれていかないよう、ドラムの位置に合わせ直す
            int at = layers[0].timeSamples;
            for (int i = 1; i < layers.Length; i++)
            {
                int diff = Mathf.Abs(layers[i].timeSamples - at);
                if (diff > 1500 && diff < samples - 1500) layers[i].timeSamples = at;
            }
            crowd.volume = crowdVolume * room;
        }

        // ---- 層を作る ----

        float[] Drums()
        {
            float[] data = new float[samples];
            System.Random random = new System.Random(11);
            for (int beat = 0; beat < Bars * 4; beat++)
            {
                int start = Mathf.RoundToInt(beat * Beat * Rate);
                // キック：高いところから一気に下がる低い音
                int length = (int)(0.32f * Rate);
                for (int i = 0; i < length; i++)
                {
                    float t = i / (float)Rate;
                    float phase = Tau * (48f * t + (150f - 48f) * (1f - Mathf.Exp(-t * 28f)) / 28f);
                    Add(data, start + i, Mathf.Sin(phase) * Mathf.Exp(-t * 10f) * 0.8f * Attack(t, 0.002f));
                }
                // 2拍目と4拍目に手拍子（雑音を短く3回重ねる）
                if (beat % 2 == 1)
                {
                    for (int burst = 0; burst < 3; burst++)
                    {
                        int offset = start + (int)(burst * 0.011f * Rate);
                        float low = 0f, band = 0f;
                        int clapLength = (int)(0.16f * Rate);
                        for (int i = 0; i < clapLength; i++)
                        {
                            float t = i / (float)Rate;
                            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                            low += 0.35f * (noise - low);
                            band += 0.08f * (low - band);
                            Add(data, offset + i, (low - band) * Mathf.Exp(-t * (burst == 2 ? 22f : 60f)) * 0.95f);
                        }
                    }
                }
            }
            // ハイハット：裏拍を強く、16分を弱く
            for (int step = 0; step < Sixteenths; step++)
            {
                int inBeat = step % 4;
                float level = inBeat == 2 ? 0.5f : inBeat == 0 ? 0.12f : 0.2f;
                int start = Mathf.RoundToInt(step * Beat * 0.25f * Rate);
                int length = (int)((inBeat == 2 ? 0.09f : 0.04f) * Rate);
                float previous = 0f;
                for (int i = 0; i < length; i++)
                {
                    float t = i / (float)Rate;
                    float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                    float high = noise - previous;    // 低い成分を引いて、しゃりっとさせる
                    previous = noise;
                    Add(data, start + i, high * Mathf.Exp(-t * (inBeat == 2 ? 38f : 90f)) * level);
                }
            }
            return Normalize(data, 0.9f);
        }

        float[] Bass()
        {
            float[] data = new float[samples];
            for (int step = 0; step < Bars * 8; step++)
            {
                int chord = step / 16 % 4;
                // 小さいスピーカーでも聞こえる高さにする
                float frequency = Midi(Roots[chord] + BassSteps[step % 8]);
                int start = Mathf.RoundToInt(step * Beat * 0.5f * Rate);
                int length = (int)(Beat * 0.5f * 0.92f * Rate);
                float phase = 0f, filtered = 0f;
                for (int i = 0; i < length; i++)
                {
                    float t = i / (float)Rate;
                    phase += frequency / Rate;
                    if (phase >= 1f) phase -= 1f;
                    float saw = Saw(phase, frequency / Rate) + 0.5f * Mathf.Sin(Tau * phase);
                    // 鳴り始めだけ明るく、すぐこもる
                    float cutoff = 0.07f + 0.3f * Mathf.Exp(-t * 14f);
                    filtered += cutoff * (saw - filtered);
                    float envelope = Attack(t, 0.004f) * Mathf.Min(1f, (length - i) / (0.01f * Rate));
                    Add(data, start + i, filtered * envelope * 0.7f);
                }
            }
            Pump(data, 0.6f);
            return Normalize(data, 0.85f);
        }

        float[] Arp()
        {
            float[] dry = new float[samples];
            for (int step = 0; step < Sixteenths; step++)
            {
                int chord = step / 32 % 4;
                float frequency = Midi(Chords[chord][ArpSteps[step % 16]] + 12);
                int start = Mathf.RoundToInt(step * Beat * 0.25f * Rate);
                int length = (int)(0.22f * Rate);
                float phase = 0f;
                float accent = step % 4 == 0 ? 1f : 0.7f;
                for (int i = 0; i < length; i++)
                {
                    float t = i / (float)Rate;
                    phase += frequency / Rate;
                    if (phase >= 1f) phase -= 1f;
                    // 角のある音と丸い音を混ぜた、はじくような音
                    float tone = 0.55f * Square(phase, frequency / Rate) + 0.45f * Mathf.Sin(Tau * phase * 2f);
                    Add(dry, start + i, tone * Mathf.Exp(-t * 20f) * Attack(t, 0.003f) * 0.3f * accent);
                }
            }
            float[] data = Echo(dry, Beat * 0.75f, 0.38f, 3);
            Pump(data, 0.35f);
            return Normalize(data, 0.7f);
        }

        float[] Lead()
        {
            float[] dry = new float[samples];
            for (int step = 0; step < Melody.Length; step++)
            {
                int note = Melody[step];
                if (note < 0) continue;
                // 次の音までのばす（最長で4分音符2つ分）
                int hold = 1;
                while (hold < 4 && Melody[(step + hold) % Melody.Length] < 0) hold++;
                float frequency = Midi(note);
                int start = Mathf.RoundToInt(step * Beat * 0.5f * Rate);
                int length = (int)(hold * Beat * 0.5f * Rate);
                float phaseA = 0f, phaseB = 0f, filtered = 0f;
                for (int i = 0; i < length; i++)
                {
                    float t = i / (float)Rate;
                    float vibrato = 1f + 0.006f * Mathf.Sin(Tau * 5.5f * t) * Mathf.Clamp01(t * 4f);
                    phaseA += frequency * vibrato / Rate;
                    phaseB += frequency * 1.007f * vibrato / Rate;
                    if (phaseA >= 1f) phaseA -= 1f;
                    if (phaseB >= 1f) phaseB -= 1f;
                    float tone = Saw(phaseA, frequency / Rate) + Saw(phaseB, frequency / Rate);
                    filtered += 0.6f * (tone - filtered);
                    float envelope = Attack(t, 0.008f) * Mathf.Exp(-t * 2.2f) * Mathf.Min(1f, (length - i) / (0.02f * Rate));
                    Add(dry, start + i, filtered * envelope * 0.25f);
                }
            }
            float[] data = Echo(dry, Beat * 0.75f, 0.33f, 3);
            Pump(data, 0.3f);
            return Normalize(data, 0.6f);
        }

        // 会場のざわめき：中くらいの高さに絞った雑音を、ゆっくり大きくしたり小さくしたりする
        float[] Crowd()
        {
            // つなぎ目で途切れないよう、少し長く作って、はみ出した分を頭に混ぜる
            int length = 9 * Rate, overlap = Rate / 2;
            float[] raw = new float[length + overlap];
            System.Random random = new System.Random(23);
            float low = 0f, high = 0f, slow = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                low += 0.16f * (noise - low);
                high += 0.03f * (low - high);
                slow += 0.0006f * ((float)(random.NextDouble() * 2.0 - 1.0) - slow);
                // 長さのちょうど整数分の1の周期にして、つなぎ目で途切れないようにする
                float swell = 0.75f + 0.14f * Mathf.Sin(Tau * t / 9f) + 0.08f * Mathf.Sin(Tau * t / 3f + 1f) + 0.05f * Mathf.Sin(Tau * t / 1.5f + 2f);
                raw[i] = (low - high) * (swell + slow * 6f);
            }
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                if (i < overlap)
                {
                    float mix = i / (float)overlap;
                    data[i] = raw[i] * mix + raw[length + i] * (1f - mix);
                }
                else data[i] = raw[i];
            }
            return Normalize(data, 0.7f);
        }

        // 歓声：雑音のうねりに、高く上がっていく声のような音をいくつか重ねる
        float[] Cheer()
        {
            int length = (int)(1.7f * Rate);
            float[] data = new float[length];
            System.Random random = new System.Random(37);
            float low = 0f, high = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                low += 0.3f * (noise - low);
                high += 0.05f * (low - high);
                float envelope = Mathf.Clamp01(t / 0.12f) * Mathf.Exp(-Mathf.Max(0f, t - 0.5f) * 2.6f);
                float flutter = 0.8f + 0.2f * Mathf.Sin(Tau * 9f * t) * Mathf.Sin(Tau * 2.3f * t);
                data[i] = (low - high) * envelope * flutter;
            }
            for (int voice = 0; voice < 7; voice++)
            {
                float begin = (float)random.NextDouble() * 0.35f;
                float from = 420f + (float)random.NextDouble() * 380f;
                float rise = 1.25f + (float)random.NextDouble() * 0.5f;
                float span = 0.5f + (float)random.NextDouble() * 0.5f;
                float phase = 0f;
                int start = (int)(begin * Rate), voiceLength = (int)(span * Rate);
                for (int i = 0; i < voiceLength && start + i < length; i++)
                {
                    float u = i / (float)voiceLength;
                    float frequency = from * Mathf.Lerp(1f, rise, Mathf.SmoothStep(0f, 1f, u)) * (1f + 0.02f * Mathf.Sin(Tau * 6f * u * span));
                    phase += frequency / Rate;
                    float tone = Mathf.Sin(Tau * phase) + 0.4f * Mathf.Sin(Tau * phase * 2f) + 0.2f * Mathf.Sin(Tau * phase * 3f);
                    data[start + i] += tone * Mathf.Sin(Mathf.PI * u) * 0.05f;
                }
            }
            return Normalize(data, 0.8f);
        }

        // ---- 波形の部品 ----

        void Add(float[] data, int index, float value)
        {
            // 終わりからはみ出した分は頭へ回して、つなぎ目で途切れないようにする
            data[index % data.Length] += value;
        }

        static float Midi(int note)
        {
            return 440f * Mathf.Pow(2f, (note - 69) / 12f);
        }

        static float Attack(float t, float seconds)
        {
            return Mathf.Clamp01(t / seconds);
        }

        // のこぎり波（角を丸めて、耳ざわりな高い雑音を減らす）
        static float Saw(float phase, float step)
        {
            return 2f * phase - 1f - Blep(phase, step);
        }

        static float Square(float phase, float step)
        {
            float value = phase < 0.5f ? 1f : -1f;
            value += Blep(phase, step);
            float shifted = phase + 0.5f;
            if (shifted >= 1f) shifted -= 1f;
            value -= Blep(shifted, step);
            return value;
        }

        static float Blep(float phase, float step)
        {
            if (phase < step)
            {
                float x = phase / step;
                return x + x - x * x - 1f;
            }
            if (phase > 1f - step)
            {
                float x = (phase - 1f) / step;
                return x * x + x + x + 1f;
            }
            return 0f;
        }

        // やまびこ。終わりからはみ出す分は頭へ回す。
        static float[] Echo(float[] dry, float seconds, float feedback, int repeats)
        {
            int n = dry.Length, delay = (int)(seconds * Rate);
            float[] data = (float[])dry.Clone();
            float gain = feedback;
            for (int r = 1; r <= repeats; r++)
            {
                int shift = delay * r % n;
                for (int i = 0; i < n; i++)
                {
                    int from = i - shift;
                    if (from < 0) from += n;
                    data[i] += dry[from] * gain;
                }
                gain *= feedback;
            }
            return data;
        }

        // キックが鳴るたびに、ほかの層を一瞬だけ下げる（拍にのって膨らむ感じが出る）
        static void Pump(float[] data, float depth)
        {
            float beatSamples = Beat * Rate;
            for (int i = 0; i < data.Length; i++)
            {
                float inBeat = i % beatSamples / beatSamples;
                data[i] *= 1f - depth * Mathf.Exp(-inBeat * 5f);
            }
        }

        static float[] Normalize(float[] data, float peak)
        {
            float max = 0.0001f;
            foreach (float value in data) max = Mathf.Max(max, Mathf.Abs(value));
            float gain = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
            return data;
        }

        /// <summary>確認用：作った層をそのまま取り出す（テストで音声ファイルに書き出して調べる）。</summary>
        public float[][] RenderForTest()
        {
            samples = Mathf.RoundToInt(Bars * 4 * Beat * Rate);
            return new[] { Drums(), Bass(), Arp(), Lead(), Crowd(), Cheer() };
        }
    }
}
