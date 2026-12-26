"""SERVER LAG の自作効果音を作る。

波形を計算して WAV に書き、ffmpeg で Ogg Vorbis にして Assets/Resources/Sfx/ に置く。
外部の音素材は使っていない（このスクリプトの出力は、リポジトリのほかのコードと同じ MIT License）。

使い方:  python Tools/make_sfx.py            （リポジトリのフォルダで実行。numpy と ffmpeg が要る）
         python Tools/make_sfx.py --wav DIR  （確認用に WAV も DIR に残す）
"""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

RATE = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Sfx")
rng = np.random.default_rng(20261226)


def t_of(seconds):
    return np.arange(int(RATE * seconds)) / RATE


def square(phase, duty=0.5):
    return np.where((phase % 1.0) < duty, 1.0, -1.0)


def tri(phase):
    return 2.0 * np.abs(2.0 * (phase % 1.0) - 1.0) - 1.0


def saw(phase):
    return 2.0 * (phase % 1.0) - 1.0


def phase_of(freq):
    """周波数の列から位相（周期の数）を出す。"""
    return np.cumsum(freq) / RATE


def lowpass(x, cutoff):
    """1次のローパス。cutoff は数でも列でもよい。"""
    a = 1.0 - np.exp(-2.0 * np.pi * np.broadcast_to(cutoff, x.shape) / RATE)
    y = np.empty_like(x)
    s = 0.0
    for i in range(len(x)):
        s += (x[i] - s) * a[i]
        y[i] = s
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def crush(x, bits, hold):
    """ビットを落とし、hold サンプルごとに値を止める（古いゲーム機のざらつき）。"""
    steps = 2 ** bits
    y = np.round(x * steps) / steps
    idx = (np.arange(len(y)) // hold) * hold
    return y[idx]


def fade(x, attack=0.002, release=0.02):
    y = x.copy()
    a, r = int(RATE * attack), int(RATE * release)
    if a > 0:
        y[:a] *= np.linspace(0.0, 1.0, a)
    if r > 0:
        y[-r:] *= np.linspace(1.0, 0.0, r)
    return y


def place(total, pieces):
    """(開始秒, 波形) の組を、長さ total 秒の中に足し合わせる。"""
    y = np.zeros(int(RATE * total))
    for start, piece in pieces:
        i = int(RATE * start)
        n = min(len(piece), len(y) - i)
        if n > 0:
            y[i:i + n] += piece[:n]
    return y


def echo(x, delay, gain, repeats=3):
    d = int(RATE * delay)
    y = np.concatenate([x, np.zeros(d * repeats)])
    for k in range(1, repeats + 1):
        y[d * k:d * k + len(x)] += x * (gain ** k)
    return y


def soft(x, drive=1.0):
    return np.tanh(x * drive)


def finish(x, peak=0.89):
    x = x - np.mean(x)
    m = np.max(np.abs(x))
    return x / m * peak if m > 0 else x


# ---- 音 ----

def glitch(base, bursts, step, tail=True):
    """「ビビビビ」：短い矩形波を細かく刻み、最後に下へ落とす。回線が詰まる感じの音。"""
    on, gap = 0.030, 0.016
    pieces = []
    for k in range(bursts):
        t = t_of(on)
        f = base * (step ** k) * (1.0 - 0.06 * t / on)
        body = square(phase_of(np.full_like(t, 1.0) * f), 0.5) * 0.7
        body += square(phase_of(np.full_like(t, 1.0) * f * 1.5), 0.25) * 0.3
        click = rng.uniform(-1, 1, len(t)) * np.exp(-t * 900.0) * 0.8
        pieces.append((k * (on + gap), fade(body + click, 0.0005, 0.004)))
    length = bursts * (on + gap)
    if tail:
        t = t_of(0.26)
        f = base * (step ** bursts) * np.exp(-t * 9.0) + 90.0
        drop = square(phase_of(f), 0.5) * np.exp(-t * 7.0) * 0.6
        gate = (np.sin(2 * np.pi * 38.0 * t) > -0.2).astype(float)
        pieces.append((length, fade(drop * gate, 0.001, 0.03)))
        length += 0.26
    return finish(crush(place(length + 0.02, pieces), 5, 4))


def zap(start, end, seconds):
    """「ビシュッ」：高いところから落ちるのこぎり波に、うなりと雑音を掛ける。"""
    t = t_of(seconds)
    f = end + (start - end) * np.exp(-t * 16.0)
    body = saw(phase_of(f)) * (0.6 + 0.4 * square(phase_of(np.full_like(t, 96.0))))
    hiss = highpass(rng.uniform(-1, 1, len(t)), 3000.0) * np.exp(-t * 26.0) * 0.7
    return finish(crush(fade((body * np.exp(-t * 11.0) + hiss), 0.001, 0.03), 6, 3))


def sparkle(root):
    """届けたとき：上へ駆け上がる4音に、きらきらした響きを足す。"""
    notes = [root, root * 5 / 4, root * 3 / 2, root * 2, root * 3]
    pieces = []
    for k, f in enumerate(notes):
        t = t_of(0.30 if k == len(notes) - 1 else 0.11)
        ph = phase_of(np.full_like(t, 1.0) * f)
        tone = tri(ph) * 0.65 + square(ph * 2.0, 0.5) * 0.18 + np.sin(2 * np.pi * ph * 3.0) * 0.17
        pieces.append((k * 0.052, fade(tone * np.exp(-t * (9.0 if k < len(notes) - 1 else 6.0)), 0.001, 0.03)))
    dry = place(0.7, pieces)
    return finish(echo(dry, 0.085, 0.38, 3))


def thump():
    """ぶつかったときの土台：低い音が一気に落ちる「ドゴッ」と、短い雑音の破裂。"""
    t = t_of(0.5)
    f = 36.0 + 150.0 * np.exp(-t * 26.0)
    body = np.sin(2 * np.pi * phase_of(f)) * np.exp(-t * 7.5)
    # 小さいスピーカーでも聞こえるよう、200Hz台の「コツ」と中域の雑音をしっかり入れる
    knock = np.sin(2 * np.pi * phase_of(160.0 + 220.0 * np.exp(-t * 40.0))) * np.exp(-t * 28.0) * 1.3
    burst = lowpass(rng.uniform(-1, 1, len(t)), 6000.0 * np.exp(-t * 22.0) + 200.0) * np.exp(-t * 16.0) * 3.2
    return finish(soft(fade(body * 1.1 + knock + burst, 0.0005, 0.06), 1.5), 0.93)


def go():
    """始まるとき：下から上へ駆け上がって、はじける。"""
    t = t_of(0.34)
    f = 180.0 * (2.0 ** (t / 0.34 * 3.0))
    rise = square(phase_of(f), 0.5) * (0.25 + 0.75 * t / 0.34)
    rise = crush(rise, 6, 3) * 0.6
    t2 = t_of(0.42)
    ph = phase_of(np.full_like(t2, 1.0) * 1318.5)
    hit = (tri(ph) + 0.4 * square(ph * 1.5, 0.5)) * np.exp(-t2 * 8.0)
    hit += highpass(rng.uniform(-1, 1, len(t2)), 5000.0) * np.exp(-t2 * 30.0) * 0.6
    return finish(place(0.8, [(0.0, fade(rise, 0.002, 0.004)), (0.34, fade(hit, 0.0005, 0.05))]))


def fanfare(up=1.0, long_end=0.55):
    """ランクインしたとき・全部届けたとき：短い吹奏。タ・タ・タ・ターン。"""
    seq = [(523.25, 0.10), (523.25, 0.10), (523.25, 0.10), (659.25, 0.16), (587.33, 0.10), (783.99, long_end)]
    seq = [(f * up, d) for f, d in seq]
    pieces, at = [], 0.0
    for f, d in seq:
        t = t_of(d + 0.06)
        ph = phase_of(np.full_like(t, 1.0) * f * (1.0 + 0.004 * np.sin(2 * np.pi * 6.0 * t)))
        tone = square(ph, 0.5) * 0.45 + saw(ph * 1.005) * 0.3 + tri(ph * 2.0) * 0.25
        low = square(ph * 0.5, 0.5) * 0.25
        env = np.minimum(1.0, t / 0.006) * np.exp(-t * (2.2 if d > 0.3 else 5.0))
        pieces.append((at, fade((tone + low) * env, 0.001, 0.05)))
        at += d + 0.012
    return finish(echo(lowpass(place(at + 0.25, pieces), 6500.0), 0.11, 0.3, 2))


def powerdown():
    """負けたとき：電源が落ちるように、音がふるえながら下がっていく。"""
    t = t_of(1.05)
    f = 55.0 + 420.0 * np.exp(-t * 3.2)
    body = saw(phase_of(f)) * 0.6 + square(phase_of(f * 0.5), 0.5) * 0.4
    wobble = 0.65 + 0.35 * np.sign(np.sin(2 * np.pi * (24.0 - 16.0 * t) * t))
    y = lowpass(body * wobble, 300.0 + 4200.0 * np.exp(-t * 3.0)) * np.exp(-t * 1.6)
    return finish(crush(fade(y, 0.002, 0.2), 6, 3))


def key(freq, seconds=0.045):
    """名前入力のキーの音。"""
    t = t_of(seconds)
    ph = phase_of(np.full_like(t, 1.0) * freq)
    return finish(fade((square(ph, 0.5) * 0.6 + tri(ph * 2.0) * 0.4) * np.exp(-t * 55.0), 0.0005, 0.01), 0.7)


def jump():
    """ジャンプ：短く上へ跳ねる「ピョン」。"""
    t = t_of(0.2)
    f = 330.0 + 620.0 * (1.0 - np.exp(-t * 16.0))
    ph = phase_of(f)
    tone = tri(ph) * 0.8 + square(ph, 0.3) * 0.2
    return finish(fade(tone * np.exp(-t * 9.0), 0.002, 0.05), 0.8)


def ok():
    """決定の音：2音を上へ。"""
    a, b = key(987.77, 0.09), key(1479.98, 0.2)
    return finish(place(0.32, [(0.0, a), (0.075, b)]), 0.8)


SOUNDS = {
    "glitch": lambda: glitch(1320.0, 5, 1.0),
    "glitch_2": lambda: glitch(1100.0, 6, 1.06),
    "glitch_3": lambda: glitch(1568.0, 4, 0.94),
    "stutter": lambda: glitch(880.0, 3, 1.0, tail=False),
    "zap": lambda: zap(5200.0, 240.0, 0.22),
    "zap_2": lambda: zap(3900.0, 420.0, 0.18),
    "sparkle": lambda: sparkle(1046.5),
    "sparkle_2": lambda: sparkle(1174.66),
    "thump": thump,
    "go": go,
    "fanfare": fanfare,
    "win": lambda: fanfare(4.0 / 3.0, 0.9),
    "lose": powerdown,
    "key": lambda: key(1760.0),
    "key_2": lambda: key(1975.53),
    "back": lambda: key(660.0, 0.07),
    "ok": ok,
    "jump": jump,
}


def write_wav(path, x):
    data = (np.clip(x, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(data.tobytes())


def main():
    keep = sys.argv[sys.argv.index("--wav") + 1] if "--wav" in sys.argv else None
    os.makedirs(OUT, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        for name, make in SOUNDS.items():
            x = make()
            wav = os.path.join(keep or tmp, name + ".wav")
            write_wav(wav, x)
            ogg = os.path.join(OUT, name + ".ogg")
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", wav, "-c:a", "libvorbis", "-q:a", "5", ogg], check=True)
            print(f"{name:10s} {len(x) / RATE:5.2f}s  rms {20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9):6.1f}dB")


if __name__ == "__main__":
    main()
