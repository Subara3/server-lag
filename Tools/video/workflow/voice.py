"""紹介動画の実況の声を作る。ゲームの実況と同じ道具（Tools/make_voice.py、Kyutai Pocket TTS）を借りる。
声は marius（実況役）と javert（解説役）。どちらも kyutai/tts-voices の voice-donations（CC0）。
使い方: python make_commentary.py generate|select <作業フォルダ> [通りの数]
"""
import difflib, glob, importlib.util, json, os, re, sys
import numpy as np
import soundfile as sf

TOOL = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "make_voice.py")
spec = importlib.util.spec_from_file_location("mv", TOOL)
mv = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mv)

B, P = "marius", "javert"
LINES = {
    "w1": (P, "Junie predicted this. The blue ghost shows where you'll stop, and the body slides half a metre past it."),
    "w2": (P, "All one hundred and six tests passed. But the ghost was off in two hundred fifty-nine of three hundred thirty-six stops."),
    "w3": (P, "Junie wrote six predictions from the code, then the tests. They found two problems, and Junie's fixes took both to zero."),
    "w4": (P, "In JetBrains Air, inside Rider, an agent wrote most of the code. It previewed this rename before applying it, one of thirty-six Rider refactorings."),
    "w5": (P, "Junie also reviewed the code, wrote the naming rules, and built this second screen."),
    "w6": (P, "JetBrains inspections sent Junie's fix back at thirty-one findings. It passed at eighteen, down from eight hundred thirty at the start."),
    "w7": (P, "Now the body stops at the ghost. One developer, with Rider, Air and Junie. This is Server Lag."),
}

def norm(text):
    text = text.lower()
    for digits, spoken in (("999", "nine nine nine"), ("500", "five hundred"), ("800", "eight hundred"), ("11", "eleven"), ("300", "three hundred"), ("640", "six forty"), ("20%", "twenty percent"), ("20", "twenty"), ("5", "five"), ("2", "two"), ("1", "one"), ("%", " percent")):
        text = text.replace(digits, spoken)
    text = text.replace("ohh", "oh").replace("e-sports", "esports").replace("someones", "someone is").replace("someone's", "someone is")
    return re.sub(r"[^a-z0-9 ]", "", text).split()

if __name__ == "__main__":
    mode, work = sys.argv[1], sys.argv[2]
    only = set(sys.argv[4].split(",")) if len(sys.argv) > 4 else None
    if mode == "generate":
        takes = int(sys.argv[3]) if len(sys.argv) > 3 else 4
        for voice in (P,):
            subset = {k: t for k, (v, t) in LINES.items() if v == voice and (not only or k in only)}
            if not subset:
                continue
            mv.read_lines = lambda s=subset: s
            mv.generate(work, voice, takes)
    else:
        import torch
        library = os.path.join(os.path.dirname(torch.__file__), "lib")
        os.environ["PATH"] = library + os.pathsep + os.environ["PATH"]
        os.add_dll_directory(library)
        from faster_whisper import WhisperModel
        snapshot = glob.glob(os.path.expanduser("~/.cache/huggingface/hub/models--Systran--faster-whisper-large-v3/snapshots/*"))[0]
        try:
            listener = WhisperModel(snapshot, device="cuda", compute_type="float16")
            list(listener.transcribe(np.zeros(16000, dtype=np.float32), language="en")[0])
        except Exception as error:
            print("cuda not usable, using cpu:", str(error)[:80])
            listener = WhisperModel(snapshot, device="cpu", compute_type="int8")
        out = os.path.join(work, "selected")
        os.makedirs(out, exist_ok=True)
        report_path = os.path.join(work, "selected.json")
        report = json.load(open(report_path, encoding="utf-8")) if os.path.exists(report_path) else {}
        for key, (voice, line) in LINES.items():
            if only and key not in only:
                continue
            best = None
            for path in sorted(glob.glob(os.path.join(work, f"{voice}__{key}__*.wav"))):
                a, rate = sf.read(path, dtype="float32")
                a = mv.trim(a, rate)
                heard_audio = np.interp(np.arange(0, len(a), rate / 16000), np.arange(len(a)), a).astype(np.float32)
                segments, _ = listener.transcribe(heard_audio, language="en", beam_size=5)
                heard = " ".join(s.text.strip() for s in segments)
                match = difflib.SequenceMatcher(None, norm(line), norm(heard)).ratio()
                seconds = len(a) / rate
                loudness = 20 * np.log10(np.sqrt(np.mean(a ** 2)) + 1e-9)
                per_word = seconds / max(1, len(norm(line)))
                score = match * 100 + loudness - max(0.0, per_word - 0.5) * 40
                if best is None or score > best[0]:
                    best = (score, path, a, rate, heard, match, seconds)
            score, path, a, rate, heard, match, seconds = best
            fade_in, fade_out = int(rate * 0.005), int(rate * 0.06)
            a = a.copy()
            a[:fade_in] *= np.linspace(0, 1, fade_in)
            a[-fade_out:] *= np.linspace(1, 0, fade_out)
            a = np.tanh(a / (np.sqrt(np.mean(a ** 2)) + 1e-9) * 10 ** (-17 / 20) * 1.6) / 1.6
            wide = np.interp(np.arange(0, len(a), rate / 48000), np.arange(len(a)), a).astype(np.float32)
            sf.write(os.path.join(out, key + ".wav"), wide, 48000)
            report[key] = {"voice": voice, "line": line, "heard": heard, "match": round(match, 2), "seconds": round(seconds, 2), "take": os.path.basename(path)}
            print(f"{key} {voice:7s} {seconds:4.1f}s match {match:.2f} | {heard}" + ("" if match >= 0.95 else "   <-- CHECK"))
        json.dump(report, open(report_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
