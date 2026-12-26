"""紹介動画を組み立てる：撮った連番画像に、実況の字幕・解説の一覧・書き込みを重ね、音を混ぜて mp4 にする。
使い方: python compose.py plan | frames <番号,番号,...> | all
"""
import json, os, subprocess, sys
import numpy as np
import soundfile as sf
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
# 作業フォルダ（frames/、audio.f32、voice/ がある場所）。環境変数 SERVER_LAG_VIDEO_WORK で指定する
V = os.environ.get("SERVER_LAG_VIDEO_WORK", "VideoWork").replace("\\", "/")
FONTS = os.path.join(HERE, "..", "..", "Assets", "Resources", "Fonts") + "/"
FPS, RATE = 30, 48000
COLD_FROM, COLD_TO = 1180, 1250          # 冒頭に半分の速さで見せる転倒（元のコマ番号）
COLD = (COLD_TO - COLD_FROM + 1) * 2      # 冒頭のコマ数
OFF = COLD / FPS                          # 本編が始まる時刻
MAIN = len([n for n in os.listdir(V + "/frames") if n.endswith(".jpg")])
TOTAL = COLD + MAIN
END_AT = 2138 / FPS                       # 本編の中で、最後の題名画面に戻る時刻

INK, PANEL, PAPER = (11, 13, 20), (17, 20, 31), (245, 245, 238)
HOT, CYAN, DIM, RED = (255, 214, 31), (70, 208, 255), (92, 100, 128), (255, 70, 90)
SPEAKER = {"marius": ("BYTE", HOT), "javert": ("PATCH", CYAN)}

# 台詞を出したい時刻（本編の中の秒。c00 だけは動画の頭から）
WANT = [("c00", 0.35 - OFF), ("t01", 0.5), ("t02", 0), ("r01", 12.1), ("r02", 16.0), ("r03", 20.3), ("r04", 24.85), ("r05", 29.0),
        ("r06", 34.2), ("r07", 37.7), ("r08", 42.6), ("r09", 45.2), ("r10", 48.6), ("r11", 51.5),
        ("e01", 54.2), ("e02", 58.1), ("e03", 62.6), ("e04", 66.4), ("f01", 71.7), ("f02", 0), ("f03", 0)]
# 解説役の声はゆっくりなので、高さを変えずに少し速める
TEMPO = {"marius": 1.0, "javert": 1.22}
CHECKS = [("t02", "CARRY DRINKS TO THE PLAYERS"), ("r02", "EVERY DELIVERY = WORSE PING"), ("r03", "CAMERA NOW, BODY LATE"),
          ("r05", "PING 300+: PEOPLE TELEPORT"), ("r06", "PING 400+: PACKET LOSS"), ("r07", "CRASH = SPILL"),
          ("e01", "TODAY'S RANKING"), ("e02", "REPLAY OF YOUR LAG"), ("e03", "RESULT CARD + QR DARE")]
# 画面への書き込み（台詞の間だけ出す）: 枠（撮った画像 1600x900 の中の位置）と札
CALLOUTS = {"r02": ((6, 16, 512, 160), "YOUR PING"), "r04": ((12, 168, 300, 262), "KEY PRESSES STILL ON THE WAY")}


def font(size, bold=True):
    return ImageFont.truetype(FONTS + ("BarlowCondensed-ExtraBold.ttf" if bold else "BarlowCondensed-SemiBold.ttf"), size)


def schedule():
    report = json.load(open(V + "/voice/selected.json", encoding="utf-8"))
    plan, free = [], 0.0
    os.makedirs(V + "/voice/timed", exist_ok=True)
    for key, want in WANT:
        r = report[key]
        timed = f"{V}/voice/timed/{key}.wav"
        source = f"{V}/voice/selected/{key}.wav"
        if not os.path.exists(timed) or os.path.getmtime(timed) < os.path.getmtime(source):
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", source, "-af", f"atempo={TEMPO[r['voice']]}", "-ar", str(RATE), "-c:a", "pcm_f32le", timed], check=True)
        seconds = sf.info(timed).duration
        start = max(want + OFF, free)
        plan.append({"key": key, "start": start, "end": start + seconds, "voice": r["voice"], "line": r["line"], "late": start - (want + OFF) if want else 0.0})
        free = start + seconds + 0.18
    return plan


def wrap(draw, text, f, width):
    lines, line = [], ""
    for word in text.split():
        trial = (line + " " + word).strip()
        if draw.textlength(trial, font=f) <= width or not line:
            line = trial
        else:
            lines.append(line)
            line = word
    return lines + [line]


def render(n, plan):
    t = n / FPS
    cold = n < COLD
    source = COLD_FROM + n // 2 if cold else n - COLD
    canvas = Image.new("RGB", (1920, 1080), INK)
    canvas.paste(Image.open(f"{V}/frames/f{source:05d}.jpg"), (0, 0))
    d = ImageDraw.Draw(canvas, "RGBA")
    starts = {p["key"]: p["start"] for p in plan}
    now = next((p for p in plan if p["start"] <= t <= p["end"] + 0.35), None)

    # 右の欄：これはどういうゲームか、の一覧
    d.rectangle((1600, 0, 1920, 900), fill=PANEL)
    d.rectangle((1600, 0, 1604, 900), fill=HOT)
    d.text((1624, 22), "WHAT KIND OF", font=font(40), fill=PAPER)
    d.text((1624, 62), "GAME IS THIS?", font=font(40), fill=HOT)
    y = 136
    for key, label in CHECKS:
        lit = t >= starts[key] + 0.4
        fresh = lit and t < starts[key] + 1.3
        if fresh:
            d.rectangle((1616, y - 6, 1908, y + 62), fill=HOT)
        d.rectangle((1624, y + 4, 1656, y + 36), outline=HOT if lit else DIM, width=3, fill=(HOT if lit and not fresh else None))
        if lit:
            d.line((1630, y + 20, 1638, y + 29, 1651, y + 10), fill=INK, width=4)
        words, row = wrap(d, label, font(26), 236), 0
        for part in words:
            d.text((1668, y + 2 + row * 28 - (0 if len(words) > 1 else -6)), part, font=font(26), fill=INK if fresh else (PAPER if lit else DIM))
            row += 1
        y += 76
    for i, voice in enumerate(("marius", "javert")):
        name, color = SPEAKER[voice]
        top = 826 + i * 34 - 6
        active = now is not None and now["voice"] == voice
        d.rectangle((1616, top, 1622, top + 28), fill=color if active else DIM)
        d.text((1632, top - 4), name, font=font(28), fill=color if active else DIM)
        d.text((1716, top + 1), "PLAY-BY-PLAY" if i == 0 else "ANALYST", font=font(20, False), fill=PAPER if active else DIM)

    # 下の帯：字幕
    d.rectangle((0, 900, 1920, 904), fill=HOT)
    if now is not None:
        name, color = SPEAKER[now["voice"]]
        f = font(56, False)
        lines = wrap(d, now["line"], f, 1640)
        top = 990 - len(lines) * 32
        width = d.textlength(name, font=font(34))
        d.rectangle((56, top + 6, 56 + width + 28, top + 52), fill=color)
        d.text((70, top + 6), name, font=font(34), fill=INK)
        for i, part in enumerate(lines):
            d.text((56 + width + 52, top - 6 + i * 62), part, font=f, fill=PAPER)
    main_t = t - OFF
    if cold:
        d.rectangle((40, 730, 372, 798), fill=RED)
        d.text((58, 732), "SLOW MOTION  x0.5", font=font(44), fill=PAPER)
    elif 12.0 <= main_t <= 52.5:
        d.text((1896, 1040), "GAMEPLAY: THE GAME'S OWN BOT, PLAYING THROUGH THE SAME DELAYED INPUT AS A PLAYER", font=font(20, False), fill=DIM, anchor="ra")
    if now is not None and now["key"] in CALLOUTS and t <= now["end"]:
        (x0, y0, x1, y1), label = CALLOUTS[now["key"]]
        d.rectangle((x0, y0, x1, y1), outline=HOT, width=5)
        width = d.textlength(label, font=font(30))
        d.rectangle((x1 + 14, y0 + 8, x1 + 14 + width + 24, y0 + 52), fill=HOT)
        d.polygon(((x1 + 2, y0 + 30), (x1 + 16, y0 + 18), (x1 + 16, y0 + 42)), fill=HOT)
        d.text((x1 + 26, y0 + 9), label, font=font(30), fill=INK)

    # 最後：作り方と入手先
    if main_t >= END_AT + 0.6:
        alpha = int(235 * min(1.0, (main_t - END_AT - 0.6) / 0.4))
        d.rectangle((700, 150, 1560, 760), fill=(11, 13, 20, alpha))
        d.rectangle((700, 150, 1560, 158), fill=HOT + (alpha,))
        rows = [(44, True, HOT, "MADE WITH"), (38, False, PAPER, "Unity 6  /  C#"), (38, False, PAPER, "JetBrains Rider + a JetBrains Air agent session"),
                (30, False, DIM, "63 automated tests. Third-party assets are CC0 or OFL. Code is MIT."), (10, False, DIM, ""),
                (44, True, HOT, "PLAY"), (38, False, PAPER, "subara3.com/freegame/server-lag"), (10, False, DIM, ""),
                (44, True, HOT, "SOURCE"), (38, False, PAPER, "github.com/Subara3/server-lag"), (10, False, DIM, ""),
                (26, False, DIM, "The voices in this video and in the game are synthetic (Kyutai Pocket TTS).")]
        y = 182
        for size, bold, color, text in rows:
            if text:
                d.text((736, y), text, font=font(size, bold), fill=color + (alpha,))
            y += size + 12
    # 冒頭から本編へ移るところを、白く光らせる
    if COLD <= n < COLD + 4:
        d.rectangle((0, 0, 1920, 1080), fill=(255, 255, 255, 220 - (n - COLD) * 55))
    return canvas


def job(args):
    n, plan = args
    render(n, plan).save(f"{V}/out/o{n:05d}.jpg", quality=92)
    return n


def audio(plan):
    game = np.fromfile(V + "/audio.f32", dtype=np.float32).reshape(-1, 2)
    per = RATE // FPS
    piece = game[COLD_FROM * per:(COLD_TO + 1) * per]
    slow = np.stack([np.interp(np.arange(0, len(piece), 0.5), np.arange(len(piece)), piece[:, c]) for c in range(2)], axis=1).astype(np.float32)
    bed = np.concatenate([slow * 0.7, game])[:TOTAL * per]
    bed = np.concatenate([bed, np.zeros((max(0, TOTAL * per - len(bed)), 2), np.float32)])
    level = np.sqrt(np.mean(game ** 2))
    bed *= 10 ** (-24 / 20) / (level + 1e-9)           # ゲームの音は平均 -24dB にそろえる
    duck = np.ones(len(bed), np.float32)
    voice = np.zeros_like(bed)
    for p in plan:
        a, rate = sf.read(f"{V}/voice/timed/{p['key']}.wav", dtype="float32")
        i = int(p["start"] * RATE)
        a = a[:max(0, len(bed) - i)]
        voice[i:i + len(a)] += a[:, None] * 1.25
        lo, hi = max(0, i - int(0.15 * RATE)), min(len(bed), i + len(a) + int(0.25 * RATE))
        duck[lo:hi] = 0.4
    kernel = np.ones(int(0.12 * RATE), np.float32) / int(0.12 * RATE)
    duck = np.convolve(duck, kernel, mode="same")
    mix = bed * duck[:, None] + voice
    fade = int(1.5 * RATE)
    mix[-fade:] *= np.linspace(1, 0, fade)[:, None]
    mix[:int(0.05 * RATE)] *= np.linspace(0, 1, int(0.05 * RATE))[:, None]
    mix = np.tanh(mix * 1.1) / 1.1
    peak = np.max(np.abs(mix))
    print("game level dB", round(20 * np.log10(level + 1e-9), 1), "mix peak", round(float(peak), 3), "seconds", round(len(mix) / RATE, 2))
    sf.write(V + "/mix.wav", mix, RATE)


if __name__ == "__main__":
    mode = sys.argv[1]
    plan = schedule()
    if mode == "plan":
        print("cold frames", COLD, "offset", OFF, "main frames", MAIN, "total s", round(TOTAL / FPS, 2))
        for p in plan:
            print(f"{p['key']} {SPEAKER[p['voice']][0]:5s} {p['start'] - OFF:6.2f} -> {p['end'] - OFF:6.2f} late {p['late']:4.2f} | {p['line']}")
    elif mode == "frames":
        os.makedirs(V + "/preview", exist_ok=True)
        for n in [int(x) for x in sys.argv[2].split(",")]:
            render(n, plan).resize((960, 540)).save(f"{V}/preview/v{n:05d}.jpg", quality=88)
    else:
        from multiprocessing import Pool
        os.makedirs(V + "/out", exist_ok=True)
        with Pool(6) as pool:
            for n in pool.imap_unordered(job, [(n, plan) for n in range(TOTAL)], chunksize=20):
                pass
        audio(plan)
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-framerate", str(FPS), "-i", V + "/out/o%05d.jpg", "-i", V + "/mix.wav",
                        "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k",
                        "-movflags", "+faststart", "-shortest", V + "/server-lag-video.mp4"], check=True)
        print("done", TOTAL / FPS)
