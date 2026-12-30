"""紹介動画の実況の声を作る。ゲームの実況と同じ道具（Tools/make_voice.py、Kyutai Pocket TTS）を借りる。
声は marius（実況役）と javert（解説役）。どちらも kyutai/tts-voices の voice-donations（CC0）。
使い方: python make_commentary.py generate|select <作業フォルダ> [通りの数]
"""
import difflib, glob, importlib.util, json, os, re, sys
import numpy as np
import soundfile as sf

TOOL = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "make_voice.py")
spec = importlib.util.spec_from_file_location("mv", TOOL)
mv = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mv)

B, P = "marius", "javert"
LINES = {
    "c00": (B, "Ohh! And our runner let go of that key half a second ago!"),
    "t01": (B, "Welcome to Server Lag! Patch, what kind of game is this?"),
    "t02": (P, "Simple. You're the drink runner at an esports final. One job: get the drinks to the players."),
    "r01": (B, "And we're off! First delivery at ping twenty. Easy."),
    "r02": (P, "Here's the catch. Every delivery makes your own ping worse."),
    "r03": (P, "The camera answers at once. Only your body obeys late."),
    "r04": (B, "Look at that input delay bar! Those key presses are still on the way!"),
    "r05": (P, "Past ping three hundred, the others lag too. Purple circle? Someone is teleporting in."),
    "r06": (B, "Packet loss! For a moment, the keys aren't even sent!"),
    "r07": (P, "Every crash spills the drink. Empty glass, game over."),
    "r08": (B, "Still standing! Barely!"),
    "r09": (B, "Six forty! That's dial-up territory!"),
    "r10": (P, "Twenty percent left."),
    "r11": (B, "And it's all gone! What a run!"),
    "w09": (B, "Eight hundred! That's dial-up territory!"),
    "x09": (B, "Ping five hundred! That's dial-up territory!"),
    "w10": (P, "Ping nine nine nine. That is a full second of delay."),
    "w11": (B, "All eleven delivered! What a run!"),
    "g10": (P, "The glass is almost empty."),
    "e01": (P, "Top five of the day? Put your name on the board."),
    "e02": (P, "The replay shows where your input was, and where you actually were."),
    "e03": (B, "You leave with a result card, and a QR code that dares a friend to beat your ping!"),
    "e04": (P, "And booth staff get the day's numbers on one key."),
    "f01": (B, "Server Lag. Built in Unity, with JetBrains Rider and an AI agent."),
    "f02": (P, "Two minutes at the booth. No instructions needed."),
    "f03": (B, "Thanks for watching!"),
    "j01": (B, "So how was it built? All of it inside JetBrains Rider."),
    "j02": (P, "An AI agent in an Air session wrote the code. Rider's refactorings and inspections cleaned it up. Eight hundred thirty findings, down to twenty."),
    "j03": (B, "Then Junie reviewed it, found two real bugs, and wrote ten new tests itself!"),
    "f04": (B, "This is Server Lag! Open source, and playable in your browser right now."),
    # 3つ目の版（2026-12-30）で足した台詞
    "c01": (B, "Ohh! And our runner let go of that key a full second ago!"),
    "v01": (P, "See the blue ghost? That is where your keys say you are. Your body gets there later."),
    "v02": (B, "Ping nine nine nine! The body is a full second behind!"),
    "a01": (B, "And on the second screen, the whole queue is watching!"),
    "a02": (P, "Live ping, drink left, and a new best for the day. No Wi-Fi needed."),
    "s01": (P, "So you learn to read ahead. Steer for where you will be, not where you are."),
    "k01": (B, "So how was it built? With JetBrains Rider, and Junie."),
    "k02": (P, "An AI agent in an Air session wrote most of the code. Rider refactored it thirty-six times. Inspection findings went from eight hundred thirty down to eighteen."),
    "k03": (B, "Then Junie built that second screen! Every test passed, and the inspections still sent it back!"),
    "k04": (P, "So Junie went back, and fixed its own code."),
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
        for voice in (B, P):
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
