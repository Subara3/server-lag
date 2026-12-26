"""紹介動画を組み立てる：撮った連番画像に、実況の字幕・解説の一覧・書き込みを重ね、音を混ぜて mp4 にする。
使い方: python compose.py plan | frames <番号,番号,...> | all
"""
import json, os, subprocess, sys
import numpy as np
import soundfile as sf
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
# 作業フォルダ（frames/、lagdemo/、audio.f32、voice/ がある場所）。環境変数 SERVER_LAG_VIDEO_WORK で指定する
V = os.environ.get("SERVER_LAG_VIDEO_WORK", "VideoWork").replace("\\", "/")
FONTS = os.path.join(HERE, "..", "..", "Assets", "Resources", "Fonts") + "/"
FPS, RATE = 30, 48000
COLD_FROM, COLD_TO = 1308, 1378          # 冒頭に半分の速さで見せる転倒（元のコマ番号）
COLD = (COLD_TO - COLD_FROM + 1) * 2      # 冒頭のコマ数
OFF = COLD / FPS                          # 本編が始まる時刻
MAIN = len([n for n in os.listdir(V + "/frames") if n.endswith(".jpg")])
# 「どう作ったか」の札を、担当者向けのまとめのあと（題名へ戻る直前）に差し込む
INS_F, INS_LEN = 2015, 21.0               # 差し込む場所（元のコマ番号）と長さ（秒）
INS_N, INS_AT = int(INS_LEN * FPS), INS_F / FPS
TOTAL = COLD + MAIN + INS_N


def later(t):
    """撮った素材の中の時刻を、札を差し込んだあとの本編の時刻へ直す。"""
    return t + INS_LEN if t >= INS_AT else t


END_AT = later(2017 / FPS)                # 本編の中で、最後の題名画面に戻る時刻
# 題名の説明の間に見せる「このあと起きること」（元のコマ番号から54コマずつ）：最初の配達、人にぶつかる、ping 300、パケットロス
TEASE_FROM, TEASE_EACH, TEASE = 104, 54, [376, 440, 868, 1138]
# 飲み物をこぼした転倒（元のコマ番号）。その瞬間だけ、絵を寄せる
PUNCH = [459, 1159, 1236, 1325, 1416]
# 遅れの見本（ping 500 で、決まった時刻にだけ入力を入れて撮ったもの）：押した時刻（秒）、長さ、キー
LAG_DIR, LAG_FRAMES, LAG_DELAY = V + "/lagdemo", 228, 0.5
LAG_SCRIPT = [(0.6, 1.0, "D"), (2.8, 1.0, "A"), (5.0, 0.6, "W")]

INK, PANEL, PAPER = (11, 13, 20), (17, 20, 31), (245, 245, 238)
HOT, CYAN, DIM, RED = (255, 214, 31), (70, 208, 255), (92, 100, 128), (255, 70, 90)
SPEAKER = {"marius": ("BYTE", HOT), "javert": ("PATCH", CYAN)}

# 台詞を出したい時刻（本編の中の秒。c00 だけは動画の頭から）
WANT = [("c00", 0.35 - OFF), ("t01", 0.5), ("t02", 0), ("r01", 12.1), ("r02", 16.0), ("r03", 20.3), ("r04", 24.9), ("r05", 29.0),
        ("r08", 35.6), ("r06", 37.5), ("r07", 41.0), ("g10", 45.4), ("r11", 47.3),
        ("e01", 50.2), ("e02", 54.0), ("e03", 58.5), ("e04", 62.3),
        ("j01", INS_AT + 0.7), ("j02", 0), ("j03", 0), ("f04", later(68.2)), ("f02", 0), ("f03", 0)]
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


def zoomed(image, zoom, cx=800, cy=540):
    """絵を寄せる（1600x900 のまま、中心のまわりを切り出して拡大する）。"""
    if zoom <= 1.001:
        return image
    w, h = 1600 / zoom, 900 / zoom
    x0, y0 = min(max(cx - w / 2, 0), 1600 - w), min(max(cy - h / 2, 0), 900 - h)
    return image.resize((1600, 900), Image.BILINEAR, box=(x0, y0, x0 + w, y0 + h))


def punch(source):
    """こぼした転倒の前後だけ 1 より大きい倍率を返す。"""
    for at in PUNCH:
        k = source - (at - 2)
        if 0 <= k < 4: return 1 + 0.3 * (k + 1) / 4
        if 4 <= k < 22: return 1.3
        if 22 <= k < 34: return 1 + 0.3 * (1 - (k - 22) / 12)
    return 1.0


def keycap(d, x, y, letter, lit, color):
    d.rectangle((x, y, x + 46, y + 36), fill=color if lit else (30, 34, 50), outline=color if lit else DIM, width=2)
    d.text((x + 23, y + 17), letter, font=font(28), fill=INK if lit else DIM, anchor="mm")


def lag_demo(canvas, d, k):
    """左下に、遅れの見本を小さく出す：押したキーと、体が動いた時刻を並べて見せる。"""
    x0, y0, w = 24, 462, 520
    h = w * 9 // 16
    clip = Image.open(f"{LAG_DIR}/f{min(max(k, 0), LAG_FRAMES - 1):05d}.jpg").resize((w, h), Image.BILINEAR)
    d.rectangle((x0 - 5, y0 - 5, x0 + w + 5, y0 + 44 + h + 96 + 5), fill=HOT)
    d.rectangle((x0, y0 + 44, x0 + w, y0 + 44 + h + 96), fill=INK)
    d.text((x0 + 14, y0 + 3), "PING 500:  KEYS  vs  BODY", font=font(32), fill=INK)
    canvas.paste(clip, (x0, y0 + 44))
    at = (k + 1) / FPS
    top = y0 + 44 + h + 8
    for row, (label, delay, color) in enumerate((("YOU PRESS", 0.0, HOT), ("BODY MOVES", LAG_DELAY, CYAN))):
        y = top + row * 42
        d.text((x0 + 14, y + 3), label, font=font(26), fill=PAPER)
        for i, letter in enumerate("AWD"):
            lit = any(key == letter and start + delay <= at < start + delay + length for start, length, key in LAG_SCRIPT)
            keycap(d, x0 + 170 + i * 54, y, letter, lit, color)
    d.text((x0 + 344, top + 4), "the same keys,", font=font(24, False), fill=DIM)
    d.text((x0 + 344, top + 44), "half a second later", font=font(24, False), fill=CYAN)


def how_built(d, u, s2, s3):
    """「どう作ったか」の札。u は札が出てからの秒、s2・s3 は2つ目・3つ目の台詞が始まる秒。"""
    d.rectangle((0, 0, 1600, 900), fill=INK)
    for i in range(-900, 1600, 64):
        d.line((i, 900, i + 900, 0), fill=(17, 20, 31), width=18)
    d.rectangle((70, 54, 70 + 318, 54 + 46), fill=HOT)
    d.text((86, 54), "HOW IT WAS BUILT", font=font(38), fill=INK)

    def row(y, shown, big, small, head, lines, color=HOT):
        if u < shown:
            return
        slide = int(40 * max(0.0, 1 - (u - shown) / 0.25))
        d.rectangle((70 + slide, y, 1530 + slide, y + 172), fill=PANEL)
        d.rectangle((70 + slide, y, 78 + slide, y + 172), fill=color)
        d.text((250 + slide, y + 70), big, font=font(104), fill=color, anchor="mm")
        d.text((250 + slide, y + 140), small, font=font(26, False), fill=PAPER, anchor="mm")
        d.text((450 + slide, y + 18), head, font=font(44), fill=PAPER)
        for i, line in enumerate(lines):
            d.text((450 + slide, y + 74 + i * 38), line, font=font(32, False), fill=(190, 196, 214))

    if u < s3 - 0.45:
        d.text((70, 112), "INSIDE JETBRAINS RIDER", font=font(92), fill=PAPER)
        row(236, s2 + 0.2, "AIR", "AGENT SESSION", "AN AI AGENT WROTE THE CODE",
            ["In an Air agent session inside Rider: the game, its tests, the build scripts.", "One developer set the direction, playtested, and made the calls."])
        row(430, s2 + 3.7, "31", "REFACTORINGS", "APPLIED BY RIDER, NOT BY TEXT EDITS",
            ["Extract Method 16  /  Safe Delete 10  /  Rename 3  /  Change Signature 2", "Every usage updated in one step, tests included."], CYAN)
        if u >= s2 + 7.6:
            grow = min(1.0, (u - s2 - 7.6) / 0.6)
            row(624, s2 + 7.6, "830", "INSPECTION FINDINGS", "DOWN TO 20, AND A SCRIPT GUARDS IT", [])
            x = 450
            for value, label, color in ((830, "830  at first", DIM), (114, "114", HOT), (20, "20  now", CYAN)):
                width = max(6, int(560 * value / 830 * grow))
                top = 624 + 76 + (0 if value == 830 else 30 if value == 114 else 60)
                d.rectangle((x, top, x + width, top + 22), fill=color)
                d.text((x + width + 14, top - 6), label, font=font(28, False), fill=PAPER)
    else:
        v = u - (s3 - 0.45)
        d.text((70, 112), "THEN JUNIE", font=font(92), fill=PAPER)
        d.text((560, 150), "JetBrains' coding agent: first a second pair of eyes, then of hands", font=font(34, False), fill=(190, 196, 214))
        steps = [("1", "REVIEWED", "A read-only review of the finished code found 2 real bugs.", HOT),
                 ("2", "FIXED", "Both were fixed the same day, with the tests updated to cover them.", HOT),
                 ("3", "WROTE", "Then Junie wrote 10 Play Mode tests and 2 fixes in the pause menu.", CYAN),
                 ("4", "SENT BACK", "Tests passed, but the inspection found 5 new findings. Junie fixed them in about a minute.", CYAN)]
        for i, (number, head, text, color) in enumerate(steps):
            shown = 0.35 + i * 0.75
            if v < shown:
                continue
            slide = int(40 * max(0.0, 1 - (v - shown) / 0.25))
            y = 238 + i * 150
            d.rectangle((70 + slide, y, 1530 + slide, y + 132), fill=PANEL)
            d.rectangle((70 + slide, y, 78 + slide, y + 132), fill=color)
            d.text((140 + slide, y + 62), number, font=font(92), fill=color, anchor="mm")
            d.text((220 + slide, y + 14), head, font=font(46), fill=PAPER)
            d.text((220 + slide, y + 74), text, font=font(34, False), fill=(190, 196, 214))
        if v >= 3.6:
            d.text((70, 850), "The review, the task and Junie's report are in the repository:  docs/JUNIE_REVIEW.md   docs/JUNIE_CHANGES.md   AI_SHOWCASE.md",
                   font=font(26, False), fill=DIM)


def render(n, plan):
    t = n / FPS
    cold = n < COLD
    m = n - COLD                                   # 本編のコマ（札を差し込んだあと）
    card = not cold and INS_F <= m < INS_F + INS_N
    tease = not cold and TEASE_FROM <= m < TEASE_FROM + TEASE_EACH * len(TEASE)
    source = COLD_FROM + n // 2 if cold else m if m < INS_F else INS_F - 1 if card else m - INS_N
    starts = {p["key"]: p["start"] for p in plan}
    ends = {p["key"]: p["end"] for p in plan}
    if tease:
        which, k = divmod(m - TEASE_FROM, TEASE_EACH)
        picture = zoomed(Image.open(f"{V}/frames/f{TEASE[which] + k:05d}.jpg"), 1.45)
    else:
        picture = Image.open(f"{V}/frames/f{source:05d}.jpg")
        if not cold and not card:
            picture = zoomed(picture, punch(source))
    canvas = Image.new("RGB", (1920, 1080), INK)
    canvas.paste(picture, (0, 0))
    d = ImageDraw.Draw(canvas, "RGBA")
    if tease:
        which, k = divmod(m - TEASE_FROM, TEASE_EACH)
        d.rectangle((40, 40, 40 + 250, 40 + 50), fill=HOT)
        d.text((56, 40), "IN THIS VIDEO", font=font(40), fill=INK)
        if k < 3:                                    # 切り替わりを白く光らせる
            d.rectangle((0, 0, 1600, 900), fill=(255, 255, 255, 200 - k * 66))
    if card:
        how_built(d, (m - INS_F) / FPS, starts["j02"] - OFF - INS_AT, starts["j03"] - OFF - INS_AT)
    if starts["r03"] <= t <= ends["r04"] + 0.3:
        lag_demo(canvas, d, int((t - starts["r03"]) * FPS))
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
    elif 12.0 <= main_t <= 48.3 and not (starts["r03"] <= t <= ends["r04"] + 0.3):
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
        rows = [(44, True, HOT, "MADE WITH"), (38, False, PAPER, "Unity 6  /  C#"), (38, False, PAPER, "JetBrains Rider, an Air agent session, Junie"),
                (30, False, DIM, "78 automated tests. Third-party assets are CC0 or OFL. Code is MIT."), (10, False, DIM, ""),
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
# (時刻, 時刻の基準, 素材, 大きさdB, 長さ秒。0 は最後まで)
ASSETS = os.path.join(HERE, "..", "..", "Assets", "Resources").replace("\\", "/")
# 拍手は、台詞のすき間に置く。台詞に重なる分は下で小さくする
ACCENTS = [(1.15, "video", "Crowd/ouch_2", -18, 0),          # 冒頭の転倒
           (3.45, "video", "Crowd/applause_2", -19, 1.7), (3.7, "video", "Crowd/whistle", -22, 1.4),   # 題名へ切り替わる
           (12.0, "main", "Music/cheer", -19, 0),             # 走り出す
           (36.8, "main", "Crowd/ooh_3", -18, 0),             # ping 500
           (49.3, "main", "Crowd/applause", -19, 3.5),        # 1回が終わる
           (65.1, "main", "Crowd/applause_3", -21, 2.0),      # 「どう作ったか」の札の前
           (INS_AT + INS_LEN - 2.2, "card", "Crowd/applause_2", -21, 1.9),   # 札の終わり（最後の題名の台詞の前に鳴り終える）
           (75.5, "main", "Music/cheer_long", -17, 0), (76.0, "main", "Crowd/whistle", -21, 0)]     # しめくくり
# 区間ごとの、ゲームの音（曲と会場）の持ち上げ（本編の時刻, dB）。静かな題名と結果の画面で曲が聞こえるようにする
BED_GAIN = [(0.0, 4.5), (11.5, 4.5), (12.5, 0.0), (46.8, 0.0), (48.0, 3.5), (66.5, 3.5), (67.2, 1.5), (72.2, 1.5), (73.2, 5.0), (999.0, 5.0)]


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
    # 「どう作ったか」の札の間は、題名の曲（ゲームに入っている CC0 の曲）を最初から流す
    quiet = game[int(1.0 * RATE):int(10.0 * RATE)]
    music = clip("Music/title")
    music = np.concatenate([music] * (INS_N * per // len(music) + 1))[:INS_N * per].copy()
    music *= np.sqrt(np.mean(quiet ** 2)) / (np.sqrt(np.mean(music ** 2)) + 1e-9)
    ramp_in, ramp_out, edge = int(0.5 * RATE), int(0.7 * RATE), int(0.12 * RATE)
    music[:ramp_in] *= np.linspace(0, 1, ramp_in)[:, None]
    music[-ramp_out:] *= np.linspace(1, 0, ramp_out)[:, None]
    before, after = game[:INS_F * per].copy(), game[INS_F * per:].copy()
    before[-edge:] *= np.linspace(1, 0, edge)[:, None]
    after[:edge] *= np.linspace(0, 1, edge)[:, None]
    bed = np.concatenate([slow * 0.7, before, music, after])[:TOTAL * per]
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
        # main＝撮った素材の中の時刻、card＝札を差し込んだあとの本編の時刻、video＝動画の頭からの時刻
        i = int((later(at) + OFF if base == "main" else at + OFF if base == "card" else at) * RATE)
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
