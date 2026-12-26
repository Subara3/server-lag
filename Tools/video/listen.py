"""できた動画の音を文字起こしして、実況が聞き取れるかを確かめる。"""
import glob, os, sys
import numpy as np
import soundfile as sf
import torch
library = os.path.join(os.path.dirname(torch.__file__), "lib")
os.environ["PATH"] = library + os.pathsep + os.environ["PATH"]
os.add_dll_directory(library)
os.environ["HF_HUB_OFFLINE"] = "1"
from faster_whisper import WhisperModel
snapshot = glob.glob(os.path.expanduser("~/.cache/huggingface/hub/models--Systran--faster-whisper-large-v3/snapshots/*"))[0]
try:
    listener = WhisperModel(snapshot, device="cuda", compute_type="float16")
    list(listener.transcribe(np.zeros(16000, dtype=np.float32), language="en")[0])
except Exception:
    listener = WhisperModel(snapshot, device="cpu", compute_type="int8")
a, rate = sf.read(sys.argv[1], dtype="float32")
mono = a.mean(axis=1)
heard = np.interp(np.arange(0, len(mono), rate / 16000), np.arange(len(mono)), mono).astype(np.float32)
segments, _ = listener.transcribe(heard, language="en", beam_size=5)
for s in segments:
    print(f"{s.start:6.2f} {s.end:6.2f} {s.text.strip()}")
