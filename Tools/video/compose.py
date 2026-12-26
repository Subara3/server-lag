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
COLD_FROM, COLD_TO = 1308, 1378          # 冒頭に半分の速さで見せる転倒（元のコマ番号）
COLD = (COLD_TO - COLD_FROM + 1) * 2      # 冒頭のコマ数
OFF = COLD / FPS                          # 本編が始まる時刻
MAIN = len([n for n in os.listdir(V + "/frames") if n.endswith(".jpg")])
TOTAL = COLD + MAIN
END_AT = 2017 / FPS                       # 本編の中で、最後の題名画面に戻る時刻

INK, PANEL, PAPER = (11, 13, 20), (17, 20, 31), (245, 245, 238)
HOT, CYAN, DIM, RED = (255, 214, 31), (70, 208, 255), (92, 100, 128), (255, 70, 90)
SPEAKER = {"marius": ("BYTE", HOT), "javert": ("PATCH", CYAN)}

# 台詞を出したい時刻（本編の中の秒。c00 だけは動画の頭から）
WANT = [("c00", 0.35 - OFF), ("t01", 0.5), ("t02", 0), ("r01", 12.1), ("r02", 16.0), ("r03", 20.3), ("r04", 24.9), ("r05", 29.0),
        ("r08", 35.6), ("r06", 37.5), ("r07", 41.0), ("g10", 45.4), ("r11", 47.3),
        ("e01", 50.2), ("e02", 54.0), ("e03", 58.5), ("e04", 62.3), ("f01", 67.6), ("f02", 0), ("f03", 0)]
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
    elif 12.0 <= main_t <= 48.3:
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
                (30, False, DIM, "64 automated tests. Third-party assets are CC0 or OFL. Code is MIT."), (10, False, DIM, ""),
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


# 盛り上げのために足す歓声と拍手。どれもゲームに入っている CC0 の素材（CREDITS.md に出どころがある）。
# (時刻, 冒頭からの時刻か本編の時刻か, 素材, 大きさdB)
ASSETS = os.path.join(HERE, "..", "..", "Assets", "Resources").replace("\\", "/")
# 拍手は、台詞のすき間に置く。台詞に重なる分は下で小さくする
ACCENTS = [(1.15, "video", "Crowd/ouch_2", -18, 0),          # 冒頭の転倒
           (3.45, "video", "Crowd/applause_2", -19, 1.7), (3.7, "video", "Crowd/whistle", -22, 1.4),   # 題名へ切り替わる
           (12.0, "main", "Music/cheer", -19, 0),             # 走り出す
           (36.8, "main", "Crowd/ooh_3", -18, 0),             # ping 500
           (49.3, "main", "Crowd/applause", -19, 3.5),        # 1回が終わる
           (65.1, "main", "Crowd/applause_3", -21, 2.7),      # 最後の題名の前
           (75.5, "main", "Music/cheer_long", -17, 0), (76.0, "main", "Crowd/whistle", -21, 0)]     # しめくくり
# 区間ごとの、ゲームの音（曲と会場）の持ち上げ（本編の時刻, dB）。静かな題名と結果の画面で曲が聞こえるようにする
BED_GAIN = [(0.0, 4.5), (11.5, 4.5), (12.5, 0.0), (46.8, 0.0), (48.0, 3.5), (66.5, 3.5), (67.5, 5.0), (999.0, 5.0)]


def clip(name):
    from scipy.signal import resample_poly
    a, rate = sf.read(f"{ASSETS}/{name}.ogg", dtype="float32", always_2d=True)
    if a.shape[1] == 1: a = np.repeat(a, 2, axis=1)
    if rate != RATE: a = resample_poly(a, RATE, rate, axis=0).astype(np.float32)
    return a[:, :2]


def bands(x):
    """低い音・声の帯域・高い音に分ける。3つを足すと元に戻る。"""
    from scipy.signal import butter, sosfiltfilt
    low = sosfiltfilt(butter(2, 220, "low", fs=RATE, output="sos"), x, axis=0).astype(np.float32)
    high = sosfiltfilt(butter(2, 4500, "high", fs=RATE, output="sos"), x, axis=0).astype(np.float32)
    return low, x - low - high, high


def db(x):
    return round(float(20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9)), 1)


def audio(plan):
    game = np.fromfile(V + "/audio.f32", dtype=np.float32).reshape(-1, 2)
    per = RATE // FPS
    # 曲が小さい題名・結果の画面は、ゲームの音を持ち上げる
    t = np.arange(len(game)) / RATE
    game = game * (10 ** (np.interp(t, [g[0] for g in BED_GAIN], [g[1] for g in BED_GAIN]) / 20))[:, None].astype(np.float32)
    piece = game[COLD_FROM * per:(COLD_TO + 1) * per]
    slow = np.stack([np.interp(np.arange(0, len(piece), 0.5), np.arange(len(piece)), piece[:, c]) for c in range(2)], axis=1).astype(np.float32)
    bed = np.concatenate([slow * 0.7, game])[:TOTAL * per]
    bed = np.concatenate([bed, np.zeros((max(0, TOTAL * per - len(bed)), 2), np.float32)])
    bed *= 10 ** (-20.5 / 20) / (np.sqrt(np.mean(bed ** 2)) + 1e-9)       # ゲームの音は平均 -20.5dB にそろえる
    # 足す歓声と拍手
    crowd = np.zeros_like(bed)
    for at, base, name, level, seconds in ACCENTS:
        a = clip(name)
        if seconds > 0: a = a[:int(seconds * RATE)]
        a = a * (10 ** (level / 20) / (np.sqrt(np.mean(a ** 2)) + 1e-9))
        edge = int(0.04 * RATE)
        a[:edge] *= np.linspace(0, 1, edge)[:, None]
        tail = min(len(a), int(0.5 * RATE))
        a[-tail:] *= np.linspace(1, 0, tail)[:, None]
        i = int((at + (OFF if base == "main" else 0.0)) * RATE)
        a = a[:max(0, len(crowd) - i)]
        crowd[i:i + len(a)] += a
    duck = np.zeros(len(bed), np.float32)          # 1 のとき、声が鳴っている
    voice = np.zeros_like(bed)
    for p in plan:
        a, rate = sf.read(f"{V}/voice/timed/{p['key']}.wav", dtype="float32")
        i = int(p["start"] * RATE)
        a = a[:max(0, len(bed) - i)]
        voice[i:i + len(a)] += a[:, None] * 1.25
        lo, hi = max(0, i - int(0.15 * RATE)), min(len(bed), i + len(a) + int(0.25 * RATE))
        duck[lo:hi] = 1.0
    kernel = np.ones(int(0.12 * RATE), np.float32) / int(0.12 * RATE)
    duck = np.convolve(duck, kernel, mode="same")[:, None]
    # 声が鳴っている間は、声と重なる帯域だけを深く下げる。低い音（拍）と高い音は残して、曲が聞こえ続けるようにする
    low, mid, high = bands(bed)
    under = low * (1 - 0.25 * duck) + mid * (1 - 0.62 * duck) + high * (1 - 0.4 * duck)
    # 拍手や歓声は子音を隠しやすいので、声の間は全体を下げる
    under = under + crowd * (1 - 0.72 * duck)
    mix = under + voice
    fade = int(1.5 * RATE)
    mix[-fade:] *= np.linspace(1, 0, fade)[:, None]
    mix[:int(0.05 * RATE)] *= np.linspace(0, 1, int(0.05 * RATE))[:, None]
    mix = np.tanh(mix * 1.1) / 1.1 * 0.93      # 圧縮したあとの山が -1dB を超えないように、少し下げておく
    speaking = duck[:, 0] > 0.9
    _, under_mid, _ = bands(under)
    print("while speaking: voice dB", db(voice[speaking]), "everything else dB", db(under[speaking]), "its voice band dB", db(under_mid[speaking]))
    print("between lines: everything else dB", db(under[duck[:, 0] < 0.1]), "| mix peak", round(float(np.max(np.abs(mix))), 3), "seconds", round(len(mix) / RATE, 2))
    sf.write(V + "/mix.wav", mix.astype(np.float32), RATE)


def mux():
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-framerate", str(FPS), "-i", V + "/out/o%05d.jpg", "-i", V + "/mix.wav",
                    "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "256k",
                    "-movflags", "+faststart", "-shortest", V + "/server-lag-video.mp4"], check=True)


if __name__ == "__main__":
    mode = sys.argv[1]
    plan = schedule()
    if mode == "plan":
        print("cold frames", COLD, "offset", OFF, "main frames", MAIN, "total s", round(TOTAL / FPS, 2))
        for p in plan:
            print(f"{p['key']} {SPEAKER[p['voice']][0]:5s} {p['start'] - OFF:6.2f} -> {p['end'] - OFF:6.2f} late {p['late']:4.2f} | {p['line']}")
    elif mode == "audio":      # 絵はそのままで、音だけ作り直す
        audio(plan)
        mux()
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
        mux()
        print("done", TOTAL / FPS)
