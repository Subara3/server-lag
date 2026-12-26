"""SERVER LAG の実況の声を作る。

1. 台詞（Assets/Scripts/Announcer.cs の Lines と同じもの）を、音声合成 Kyutai Pocket TTS で何通りか読ませる。
2. 文字起こし（faster-whisper）で、台詞どおりに読めたものだけを残す。
3. 残った中でいちばん元気なもの（声が大きいもの）を選び、無音を切って音量をそろえ、
   Ogg Vorbis にして Assets/Resources/Voice/ に置く。

声は「marius」（Pocket TTS に付いている声。もとは Kyutai の voice-donations の録音で、CC0）。
モデルの重みは CC BY 4.0（Kyutai）。出どころとライセンスは CREDITS.md と ThirdParty/Voice-NOTICE.txt。

使い方:
  python Tools/make_voice.py generate <作業フォルダ> [声] [通りの数] [台詞の名前,名前,...]
  python Tools/make_voice.py select   <作業フォルダ> [声] [聞き取りのモデル tiny|large-v3] [cpu|cuda] [台詞の名前,名前,...]
要るもの: pocket-tts、faster-whisper（tiny か large-v3 のモデル）、numpy、soundfile、ffmpeg。
聞き取りは large-v3 のほうが厳しい（tiny で通っても、出だしが不明瞭な読みを落とせる）。
どちらも、手元に落としてあるモデルだけを使う（HF_HUB_OFFLINE=1）。
"""
import difflib
import glob
import json
import os
import re
import subprocess
import sys

os.environ["HF_HUB_OFFLINE"] = "1"
import numpy as np
import soundfile as sf

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Assets", "Resources", "Voice")
SOURCE = os.path.join(HERE, "..", "Assets", "Scripts", "Announcer.cs")


def read_lines():
    """Announcer.cs の Lines から、ファイル名と台詞の対応を読む。"""
    text = open(SOURCE, encoding="utf-8").read()
    table = text[text.index("Lines = new Dictionary"):text.index("};", text.index("Lines = new Dictionary"))]
    lines = {}
    for group, body in re.findall(r'\{ "([a-z0-9_]+)", new\[\] \{ (.*?) \} \}', table):
        for i, line in enumerate(re.findall(r'"((?:[^"\\]|\\.)*)"', body)):
            lines[group if i == 0 else f"{group}_{i + 1}"] = line
    return lines


def generate(work, voice, seeds, only=None):
    import torch
    import sentencepiece
    import pocket_tts.conditioners.text as text_module
    import pocket_tts.utils.utils as utils

    # 手元のキャッシュだけを使う（声の複製つきのモデルは使わない）
    weights = glob.glob(os.path.expanduser(
        "~/.cache/huggingface/hub/models--kyutai--pocket-tts-without-voice-cloning/snapshots/*/tts_b6369a24.safetensors"))[0]
    root = os.path.dirname(weights)

    def local(repo_id, filename, revision=None, **kw):
        path = os.path.join(root, filename)
        if repo_id != "kyutai/pocket-tts-without-voice-cloning" or not os.path.exists(path):
            raise FileNotFoundError(repo_id + "/" + filename)
        return path

    utils.hf_hub_download = local

    # sentencepiece は英数字以外を含むパスを開けないことがあるので、中身を読んで渡す
    original = sentencepiece.SentencePieceProcessor

    class Shim:
        @staticmethod
        def SentencePieceProcessor(path=None, **kw):
            return original(model_proto=open(path, "rb").read()) if path is not None else original(**kw)

    text_module.sentencepiece = Shim
    from pocket_tts import TTSModel

    torch.set_num_threads(4)
    model = TTSModel.load_model()
    state = model.get_state_for_audio_prompt(voice)
    os.makedirs(work, exist_ok=True)
    for key, line in read_lines().items():
        if only and key not in only:
            continue
        for seed in range(seeds):
            path = os.path.join(work, f"{voice}__{key}__{seed}.wav")
            if os.path.exists(path):
                continue
            torch.manual_seed(1000 + seed)
            audio = model.generate_audio(state, line).detach().cpu().numpy().astype(np.float32).reshape(-1)
            sf.write(path, audio, model.sample_rate)
            print(os.path.basename(path), round(len(audio) / model.sample_rate, 2), "s")


def words(text):
    text = text.lower().replace("gotta", "got to").replace("ohh", "oh")
    # 文字起こしは数を数字で書くので、読みにそろえる
    for digits, spoken in (("100", "one hundred"), ("300", "three hundred"), ("640", "six forty"), ("999", "nine nine nine"), ("10", "ten"), ("5", "five")):
        text = re.sub(r"\b" + digits + r"\b", spoken, text)
    return re.sub(r"[^a-z0-9 ]", "", text).split()


def trim(a, rate):
    """前後の無音を切る（いちばん大きいところから 38dB 下を無音とみなす）。"""
    hop = rate // 100
    n = len(a) // hop
    level = np.sqrt(np.mean(a[:n * hop].reshape(n, hop) ** 2, axis=1))
    loud = np.where(level > level.max() * 10 ** (-38 / 20))[0]
    start = max(0, loud[0] * hop - int(rate * 0.02))
    end = min(len(a), (loud[-1] + 1) * hop + int(rate * 0.08))
    return a[start:end]


def select(work, voice, listener_name="tiny", device="cpu", only=None):
    if device == "cuda":
        # GPU で動かすときは、PyTorch に付いている CUDA のライブラリを借りる
        import torch
        library = os.path.join(os.path.dirname(torch.__file__), "lib")
        os.environ["PATH"] = library + os.pathsep + os.environ["PATH"]
        os.add_dll_directory(library)
    from faster_whisper import WhisperModel

    snapshot = glob.glob(os.path.expanduser(f"~/.cache/huggingface/hub/models--Systran--faster-whisper-{listener_name}/snapshots/*"))[0]
    listener = WhisperModel(snapshot, device=device, compute_type="int8" if device == "cpu" else "float16")
    os.makedirs(OUT, exist_ok=True)
    report = {}
    for key, line in read_lines().items():
        if only and key not in only:
            continue
        best = None
        for path in sorted(glob.glob(os.path.join(work, f"{voice}__{key}__*.wav"))):
            a, rate = sf.read(path, dtype="float32")
            a = trim(a, rate)
            heard_audio = np.interp(np.arange(0, len(a), rate / 16000), np.arange(len(a)), a).astype(np.float32)
            segments, _ = listener.transcribe(heard_audio, language="en", beam_size=5)
            heard = " ".join(s.text.strip() for s in segments)
            match = difflib.SequenceMatcher(None, words(line), words(heard)).ratio()
            seconds = len(a) / rate
            loudness = 20 * np.log10(np.sqrt(np.mean(a ** 2)) + 1e-9)
            # 読めていること、だらだら長くないことを先に見て、その中でいちばん声の大きいものを選ぶ
            per_word = seconds / max(1, len(words(line)))
            score = match * 100 + loudness - max(0.0, per_word - 0.55) * 30
            if best is None or score > best[0]:
                best = (score, path, a, rate, heard, match, seconds, loudness)
        if best is None:
            print("NO CANDIDATE", key)
            continue
        score, path, a, rate, heard, match, seconds, loudness = best
        # 始まりと終わりをなめらかにし、大きさをそろえる（平均 -17dB、山は -1.5dB まで）
        fade_in, fade_out = int(rate * 0.005), int(rate * 0.06)
        a = a.copy()
        a[:fade_in] *= np.linspace(0, 1, fade_in)
        a[-fade_out:] *= np.linspace(1, 0, fade_out)
        a = np.tanh(a / (np.sqrt(np.mean(a ** 2)) + 1e-9) * 10 ** (-17 / 20) * 1.6) / 1.6
        peak = np.max(np.abs(a))
        if peak > 10 ** (-1.5 / 20):
            a *= 10 ** (-1.5 / 20) / peak
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(rate), "-ac", "1", "-i", "-",
                        "-af", "highpass=f=80", "-c:a", "libvorbis", "-q:a", "5", os.path.join(OUT, key + ".ogg")],
                       input=a.astype(np.float32).tobytes(), check=True)
        report[key] = {"line": line, "heard": heard, "match": round(match, 2), "seconds": round(seconds, 2), "take": os.path.basename(path)}
        flag = "" if match >= 0.99 else "   <-- CHECK"
        print(f"{key:12s} {seconds:4.1f}s {loudness:6.1f}dB match {match:.2f} | {line} | heard: {heard}{flag}")
    name = f"selected-{voice}.json" if not only else f"selected-{voice}-part.json"
    json.dump(report, open(os.path.join(work, name), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    mode, work = sys.argv[1], sys.argv[2]
    voice = sys.argv[3] if len(sys.argv) > 3 else "marius"
    if mode == "generate":
        generate(work, voice, int(sys.argv[4]) if len(sys.argv) > 4 else 6, set(sys.argv[5].split(",")) if len(sys.argv) > 5 else None)
    else:
        select(work, voice, sys.argv[4] if len(sys.argv) > 4 else "tiny", sys.argv[5] if len(sys.argv) > 5 else "cpu",
               set(sys.argv[6].split(",")) if len(sys.argv) > 6 else None)
