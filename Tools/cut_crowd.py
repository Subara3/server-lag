"""観客の反応と水の音を、Freesound の音源（どれも CC0）から切り出す。

使い方:  python Tools/cut_crowd.py <元の音源を置いたフォルダ>
元の音源は、Freesound の各ページにある試聴用 MP3（高音質版）を「<番号>.mp3」の名前で置く。
出どころと作者は CREDITS.md、ライセンスの確認の記録は ThirdParty/Crowd-and-Water-NOTICE.txt。
numpy と ffmpeg が要る。
"""
import os
import subprocess
import sys

import numpy as np

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources")

# (出力先, 名前, Freesoundの番号, 開始秒, 終了秒, 終わりのフェード秒, チャンネル数)
CUTS = [
    # ぶつかったときの「おおっ…」（Crowd Ouch。4回分が1本に入っている）
    ("Crowd", "ouch", 324897, 0.90, 3.50, 0.35, 2),
    ("Crowd", "ouch_2", 324897, 6.90, 9.70, 0.35, 2),
    ("Crowd", "ouch_3", 324897, 11.50, 13.50, 0.30, 2),
    ("Crowd", "ouch_4", 324897, 15.30, 17.70, 0.30, 2),
    # 飲み物が空になったときの、息をのむ声
    ("Crowd", "shock", 324898, 0.55, 3.45, 0.40, 2),
    ("Crowd", "aww", 124996, 0.00, 1.99, 0.30, 2),
    # 感心した「おおー」
    ("Crowd", "ooh", 264499, 5.95, 8.00, 0.30, 2),
    ("Crowd", "ooh_2", 264499, 0.05, 1.60, 0.25, 2),
    ("Crowd", "ooh_3", 264499, 2.25, 4.20, 0.30, 2),
    ("Crowd", "ooh_4", 264499, 11.25, 13.10, 0.30, 2),
    ("Crowd", "ooh_5", 264499, 22.05, 24.70, 0.40, 2),
    ("Crowd", "ooh_6", 870651, 0.30, 2.85, 0.30, 2),
    # 拍手
    ("Crowd", "applause", 221567, 0.00, 6.50, 2.50, 2),
    ("Crowd", "applause_2", 455659, 0.00, 5.50, 2.20, 2),
    ("Crowd", "applause_3", 455659, 9.50, 15.00, 2.20, 2),
    # 口笛
    ("Crowd", "whistle", 109748, 5.45, 8.35, 0.40, 2),
    ("Crowd", "whistle_2", 109748, 11.25, 12.95, 0.35, 2),
    # 水がはねる音
    ("Sfx", "wet", 9508, 0.00, 1.70, 0.40, 1),
    ("Sfx", "wet_2", 442773, 0.00, 2.05, 0.50, 1),
    ("Sfx", "wet_3", 398032, 0.00, 1.25, 0.30, 1),
]


def main():
    source = sys.argv[1]
    for folder, name, number, start, end, release, channels in CUTS:
        raw = subprocess.run(
            ["ffmpeg", "-v", "error", "-ss", str(start), "-to", str(end), "-i", os.path.join(source, f"{number}.mp3"),
             "-ac", str(channels), "-ar", "44100", "-f", "f32le", "-"], capture_output=True, check=True).stdout
        a = np.frombuffer(raw, dtype=np.float32).reshape(-1, channels).copy()
        n = len(a)
        attack, tail = int(44100 * 0.02), int(44100 * release)
        a[:attack] *= np.linspace(0.0, 1.0, attack)[:, None]
        a[n - tail:] *= (np.linspace(1.0, 0.0, tail) ** 2)[:, None]
        # 大きさをそろえる：全体の平均を -20dB にし、山が -1.5dB を超えるなら下げる
        rms = np.sqrt(np.mean(a ** 2)) + 1e-9
        a *= (10 ** (-20 / 20)) / rms
        peak = np.max(np.abs(a))
        if peak > 10 ** (-1.5 / 20):
            a *= 10 ** (-1.5 / 20) / peak
        out = os.path.join(ROOT, folder)
        os.makedirs(out, exist_ok=True)
        subprocess.run(
            ["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", "44100", "-ac", str(channels), "-i", "-",
             "-c:a", "libvorbis", "-q:a", "4", os.path.join(out, name + ".ogg")], input=a.tobytes(), check=True)
        print(f"{folder}/{name:11s} {n / 44100:4.1f}s  rms {20 * np.log10(np.sqrt(np.mean(a ** 2))):5.1f}dB  peak {20 * np.log10(np.max(np.abs(a))):5.1f}dB")


if __name__ == "__main__":
    main()
