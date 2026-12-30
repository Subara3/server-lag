"""紹介動画を組み立てる（3つ目の版）：撮った 1920x1080 の連番画像に字幕と札を重ね、音を混ぜて mp4 にする。
使い方: python compose.py plan | frames <番号,番号,...> | audio | all
先に audience.py で、観客用画面の絵（audience/）を作っておく。
"""
import json, os, re, subprocess, sys
import numpy as np
import soundfile as sf
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
# 作業フォルダ（frames/、audience/、audio.f32、events.txt、voice/ がある場所）
V = os.environ.get("SERVER_LAG_VIDEO_WORK", "VideoWork").replace("\\", "/")
FONTS = os.path.join(HERE, "..", "..", "Assets", "Resources", "Fonts") + "/"
ASSETS = os.path.join(HERE, "..", "..", "Assets", "Resources").replace("\\", "/")
MEDIA = os.path.join(HERE, "..", "..", "docs", "media").replace("\\", "/")
FPS, RATE = 30, 48000
BAR = 64                                  # 下の字幕の帯の高さ
CROP_TOP = 26                             # 絵の上から切る分（残りの 38 は下から切る。どちらもゲームの表示の外）

INK, PANEL, PAPER, SOFT = (11, 13, 20), (17, 20, 31), (245, 245, 238), (190, 196, 214)
HOT, CYAN, DIM, RED = (255, 214, 31), (70, 208, 255), (112, 120, 148), (255, 70, 90)
SPEAKER = {"marius": ("BYTE", HOT), "javert": ("PATCH", CYAN)}
TEMPO = {"marius": 1.0, "javert": 1.22}   # 解説役の声はゆっくりなので、高さを変えずに少し速める


def read_events():
    """録画の記録から、場面の目印になるコマを拾う。"""
    rows = []
    for line in open(V + "/events.txt", encoding="utf-8"):
        m = re.match(r"EVT f=(\d+) (\w+) ping=(\d+) del=(\d+) crash=(\d+) .*warn=(\d) loss=(\d) result=(\d) name=(\d) stats=(\d) drink=(\d+)", line)
        if m:
            n = [int(x) if x.isdigit() else x for x in m.groups()]
            rows.append(dict(zip(("f", "state", "ping", "del", "crash", "warn", "loss", "result", "name", "stats", "drink"), n)))
    spills = [b["f"] for a, b in zip(rows, rows[1:]) if b["drink"] < a["drink"]]
    first = lambda test: next((r["f"] for r in rows if test(r)), None)
    title = next(r["f"] for r in rows if r["f"] > 400 and r["state"] == "Title")
    return {"start": first(lambda r: r["state"] == "Playing"), "spills": spills, "ping300": first(lambda r: r["ping"] >= 300),
            "loss": first(lambda r: r["loss"]), "ping999": first(lambda r: r["ping"] == 999 and r["state"] == "Playing"),
            "over": first(lambda r: r["state"] == "Over" or r["result"]), "result": first(lambda r: r["result"]),
            "name": first(lambda r: r["name"]), "stats": first(lambda r: r["stats"]), "title": title}


E = read_events()
MAIN = len([n for n in os.listdir(V + "/frames") if n.endswith(".jpg")])
COLD_FROM, COLD_TO = E["spills"][0] - 16, E["spills"][0] + 48   # 冒頭に半分の速さで見せる
COLD = (COLD_TO - COLD_FROM + 1) * 2
OFF = COLD / FPS                          # 本編が始まる時刻
INS_F, INS_LEN = E["title"] - 2, 25.5     # 「どう作ったか」の札を差し込む場所（元のコマ番号）と長さ（秒）
INS_N, INS_AT = int(INS_LEN * FPS), INS_F / FPS
TOTAL = COLD + MAIN + INS_N


def later(t):
    """撮った素材の中の時刻を、札を差し込んだあとの本編の時刻へ直す。"""
    return t + INS_LEN if t >= INS_AT else t


END_AT = later(E["title"] / FPS)
at = lambda name: E[name] / FPS
# 題名の説明の間に見せる場面（元のコマ番号から54コマずつ）
TEASE_FROM, TEASE_EACH = 104, 54
TEASE = [E["start"] + 30, E["spills"][1] - 14, E["ping999"], E["result"] + 40]
# 台詞を出したい時刻（本編の中の秒。c00 だけは動画の頭から）。0 は前の台詞のすぐあと
WANT = [("c00", 0.5 - OFF), ("t01", 0.4), ("t02", 0), ("r01", at("start") + 0.2), ("r02", 0), ("v01", at("ping300") - 1.7),
        ("r07", 0), ("r06", at("loss")), ("a01", 0), ("a02", 0), ("v02", at("ping999") + 0.3),
        ("w11", at("over") + 0.3), ("e02", at("result") + 1.5), ("e03", 0), ("s01", 0),
        ("k01", INS_AT + 0.6), ("k02", 0), ("k03", 0), ("k04", 0), ("f04", END_AT + 0.6), ("f02", 0), ("f03", 0)]
# 字幕に出す表記（声は数字を読み下すため、台詞の原文は綴りで書いてある）
SHOW = [("nine nine nine", "999"), ("thirty-six times", "36 times"), ("eight hundred thirty", "830"), ("eighteen", "18"), ("ping twenty", "ping 20")]


def font(size, bold=True):
    return ImageFont.truetype(FONTS + ("BarlowCondensed-ExtraBold.ttf" if bold else "BarlowCondensed-SemiBold.ttf"), size)


def schedule():
    report = json.load(open(V + "/voice/selected.json", encoding="utf-8"))
    plan, free = [], 0.0
    os.makedirs(V + "/voice/timed", exist_ok=True)
    for key, want in WANT:
        r = report[key]
        timed, source = f"{V}/voice/timed/{key}.wav", f"{V}/voice/selected/{key}.wav"
        if not os.path.exists(timed) or os.path.getmtime(timed) < os.path.getmtime(source):
            subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", source, "-af", f"atempo={TEMPO[r['voice']]}", "-ar", str(RATE), "-c:a", "pcm_f32le", timed], check=True)
        seconds = sf.info(timed).duration
        start = max(want + OFF, free)
        line = r["line"]
        for a, b in SHOW:
            line = line.replace(a, b)
        plan.append({"key": key, "start": start, "end": start + seconds, "voice": r["voice"], "line": line, "late": start - (want + OFF) if want else 0.0})
        free = start + seconds + 0.18
    return plan


def subtitle(p, t):
    """長い台詞は文ごとに分け、字数の割合で順に出す。"""
    parts = re.findall(r"[^.!?]+[.!?]+", p["line"])
    joined = []
    for part in parts:                            # 短い文は、次の文とつなげる
        if joined and len(joined[-1]) + len(part) < 72: joined[-1] += part
        else: joined.append(part)
    k = min(1.0, max(0.0, (t - p["start"]) / (p["end"] - p["start"]))) * sum(map(len, joined))
    for part in joined:
        if k <= len(part): return part.strip()
        k -= len(part)
    return joined[-1].strip()


def zoomed(image, zoom, cx=960, cy=640):
    if zoom <= 1.001: return image
    w, h = 1920 / zoom, 1080 / zoom
    x0, y0 = min(max(cx - w / 2, 0), 1920 - w), min(max(cy - h / 2, 0), 1080 - h)
    return image.resize((1920, 1080), Image.BILINEAR, box=(x0, y0, x0 + w, y0 + h))


def tag(d, x, y, text, size=40, fill=HOT, ink=INK):
    w = d.textlength(text, font=font(size))
    d.rectangle((x, y, x + w + 32, y + size + 12), fill=fill)
    d.text((x + 16, y + (size + 12) / 2), text, font=font(size), fill=ink, anchor="lm")
    return x + w + 32


def stripes(d, h=1080):
    d.rectangle((0, 0, 1920, h), fill=INK)
    for i in range(-1080, 1920, 72):
        d.line((i, 1080, i + 1080, 0), fill=(15, 18, 28), width=22)


AUD = {}


def audience_at(source):
    """そのコマに観客用画面が出していた絵。"""
    if not AUD:
        AUD["index"] = json.load(open(V + "/audience/index.json"))
    best = [row for row in AUD["index"] if row[0] <= source][-1]
    return Image.open(f"{V}/audience/{best[1]}")


def two_screens(canvas, d, picture, source, u):
    """遊んでいる人の画面と、並んでいる人が見る2台目の画面を並べる（同じ回の同じコマ）。"""
    stripes(d)
    ease = 1 - (1 - min(1.0, u / 0.35)) ** 3
    left, right = 36 - int(500 * (1 - ease)), 834 + int(500 * (1 - ease))
    for x, y, w, img, text, color in ((left, 330, 750, picture, "THE PLAYER'S SCREEN", HOT), (right, 196, 1050, audience_at(source), "THE QUEUE'S SCREEN  /  2ND MONITOR", CYAN)):
        h = w * 9 // 16
        d.rectangle((x - 10, y - 10, x + w + 10, y + h + 10), fill=(44, 50, 70))
        canvas.paste(img.resize((w, h), Image.BILINEAR), (x, y))
        d.rectangle((x + w // 2 - 50, y + h + 10, x + w // 2 + 50, y + h + 46), fill=(44, 50, 70))
        d.rectangle((x + w // 2 - 130, y + h + 46, x + w // 2 + 130, y + h + 56), fill=(44, 50, 70))
        tag(d, x - 10, y - 74, text, 38, color)
    d.text((884, 890), "Runs on the booth machine. No Wi-Fi, no server.", font=font(40, False), fill=PAPER)


def how_built(canvas, d, u, s2, s3, s4):
    """「どう作ったか」の札。u は札が出てからの秒、s2〜s4 は k02〜k04 が始まる秒。"""
    stripes(d)
    tag(d, 80, 52, "HOW IT WAS BUILT", 42)
    slide = lambda shown: int(50 * max(0.0, 1 - (u - shown) / 0.25))
    if u < s3 - 0.3:
        d.text((80, 116), "JETBRAINS RIDER", font=font(110), fill=PAPER)
        rows = [(s2 + 0.1, "AIR", "AGENT SESSION", "MOST OF THE CODE", "An AI agent in a JetBrains Air session inside Rider. One developer directs and playtests.", HOT),
                (s2 + 3.6, "36", "REFACTORINGS", "RUN BY RIDER ITSELF", "Extract Method 16   /   Safe Delete 10   /   Rename 8   /   Change Signature 2", CYAN),
                (s2 + 6.3, "830", "FINDINGS AT FIRST", "18 NOW, EACH WITH A WRITTEN REASON", "", HOT)]
        for i, (shown, big, small, title, line, color) in enumerate(rows):
            if u < shown: continue
            x, y = 80 + slide(shown), 276 + i * 226
            d.rectangle((x, y, x + 1760, y + 200), fill=PANEL)
            d.rectangle((x, y, x + 10, y + 200), fill=color)
            d.text((x + 210, y + 84), big, font=font(130), fill=color, anchor="mm")
            d.text((x + 210, y + 168), small, font=font(30, False), fill=PAPER, anchor="mm")
            d.text((x + 440, y + 24), title, font=font(54), fill=PAPER)
            if line: d.text((x + 440, y + 104), line, font=font(38, False), fill=SOFT)
            else:
                grow = min(1.0, (u - shown) / 0.7)
                d.rectangle((x + 440, y + 104, x + 440 + 1240, y + 132), fill=(40, 46, 66))
                d.rectangle((x + 440, y + 104, x + 440 + int(1240 * (1 - grow * (1 - 18 / 830))), y + 132), fill=color)
                d.text((x + 440, y + 144), "Tools/inspect.py fails the check when a new finding appears.", font=font(36, False), fill=SOFT)
        return
    d.text((80, 116), "JUNIE", font=font(110), fill=PAPER)
    d.text((345, 172), "built the audience screen, from a written task", font=font(46, False), fill=SOFT)
    shot = Image.open(MEDIA + "/audience.jpg").convert("RGB")
    w = 800
    h = w * shot.height // shot.width
    d.rectangle((72, 292, 72 + w + 16, 292 + h + 16), fill=(44, 50, 70))
    canvas.paste(shot.resize((w, h), Image.LANCZOS), (80, 300))
    steps = [(s3 + 0.6, "BUILT", "The second screen, with its own tests", CYAN), (s3 + 2.1, "100 / 100", "Every test passed", (120, 230, 140)),
             (s3 + 3.5, "SENT BACK", "The inspections found 11 new findings", RED), (s4 + 0.2, "FIXED", "By Junie, in its own code", CYAN)]
    for i, (shown, title, line, color) in enumerate(steps):
        if u < shown: continue
        x, y = 940 + slide(shown), 292 + i * 158
        d.rectangle((x, y, x + 900, y + 138), fill=PANEL)
        d.rectangle((x, y, x + 10, y + 138), fill=color)
        d.text((x + 36, y + 12), title, font=font(60), fill=color)
        d.text((x + 36, y + 84), line, font=font(38, False), fill=PAPER)
    d.text((80, 944), "The tasks, the reports and the commits are linked from AI_SHOWCASE.md in the repository.", font=font(34, False), fill=DIM)


def end_card(d, alpha):
    d.rectangle((960, 150, 1850, 850), fill=(11, 13, 20, alpha))
    d.rectangle((960, 150, 1850, 160), fill=HOT + (alpha,))
    rows = [(46, True, HOT, "PLAY IT NOW"), (52, True, PAPER, "subara3.com/freegame/server-lag"), (14, False, DIM, ""),
            (46, True, HOT, "SOURCE"), (46, False, PAPER, "github.com/Subara3/server-lag"), (14, False, DIM, ""),
            (46, True, HOT, "MADE WITH"), (42, False, PAPER, "Unity 6  /  JetBrains Rider, Air, Junie"), (30, False, SOFT, "106 automated tests. Code is MIT. Third-party assets are CC0 or OFL."),
            (14, False, DIM, ""), (28, False, DIM, "The voices here and in the game are synthetic (Kyutai Pocket TTS).")]
    y = 190
    for size, bold, color, text in rows:
        if text: d.text((1000, y), text, font=font(size, bold), fill=color + (alpha,))
        y += size + 14


def render(n, plan):
    t = n / FPS
    cold = n < COLD
    m = n - COLD
    card = not cold and INS_F <= m < INS_F + INS_N
    tease = not cold and TEASE_FROM <= m < TEASE_FROM + TEASE_EACH * len(TEASE)
    source = COLD_FROM + n // 2 if cold else m if m < INS_F else INS_F - 1 if card else m - INS_N
    start, end = {p["key"]: p["start"] for p in plan}, {p["key"]: p["end"] for p in plan}
    queue = start["a01"] - 0.2 <= t < end["a02"] + 0.25
    if tease:
        which, k = divmod(m - TEASE_FROM, TEASE_EACH)
        picture = zoomed(Image.open(f"{V}/frames/f{TEASE[which] + k:05d}.jpg"), 1.25)
    else:
        picture = Image.open(f"{V}/frames/f{source:05d}.jpg")
    canvas = Image.new("RGB", (1920, 1080), INK)
    if E["result"] <= source < E["title"] and not tease:
        w = 1920 * (1080 - BAR) // 1080
        canvas.paste(picture.resize((w, 1080 - BAR), Image.LANCZOS), ((1920 - w) // 2, 0))
    else: canvas.paste(picture, (0, -CROP_TOP))
    d = ImageDraw.Draw(canvas, "RGBA")
    if tease:
        tag(d, 48, 48, "IN THIS VIDEO", 44)
        if k < 3: d.rectangle((0, 0, 1920, 1080), fill=(255, 255, 255, 200 - k * 66))
    if card: how_built(canvas, d, (m - INS_F) / FPS, *(start[k] - OFF - INS_AT for k in ("k02", "k03", "k04")))
    if queue: two_screens(canvas, d, picture, source, t - start["a01"] + 0.2)
    if start["v01"] <= t <= end["v01"] + 0.15:      # 半透明の自分の見方。横から撮った1枚（TempCover.cs）を、ゆっくり寄せて見せる
        u = (t - start["v01"]) / (end["v01"] - start["v01"])
        w = 2400 - 120 * u
        h = w * (1080 - BAR) / 1920
        canvas.paste(Image.open(V + "/explain.jpg").resize((1920, 1080 - BAR), Image.BICUBIC, box=(60 * u, 230 + 30 * u, 60 * u + w, 230 + 30 * u + h)), (0, 0))
        tag(d, 60, 50, "PING 999", 64, RED, PAPER)
        if u > 0.08:
            x = tag(d, 1160, 350, "BLUE GHOST", 48, CYAN)
            d.text((x + 18, 356), "where your keys say you are", font=font(44, False), fill=PAPER, stroke_width=4, stroke_fill=INK)
        if u > 0.62:
            x = tag(d, 850, 240, "BODY", 48, (255, 140, 50))
            d.text((x + 18, 246), "where you really are", font=font(44, False), fill=PAPER, stroke_width=4, stroke_fill=INK)
    now = next((p for p in plan if p["start"] <= t <= p["end"] + 0.25), None)
    main_t = t - OFF
    if cold: tag(d, 60, 880, "SLOW MOTION x0.5", 48, RED, PAPER)
    elif main_t >= END_AT + 0.4: end_card(d, int(238 * min(1.0, (main_t - END_AT - 0.4) / 0.4)))
    d.rectangle((0, 1080 - BAR, 1920, 1080), fill=INK)
    d.rectangle((0, 1080 - BAR, 1920, 1080 - BAR + 3), fill=HOT)
    if now is not None:
        name, color = SPEAKER[now["voice"]]
        f, text = font(46, False), subtitle(now, t)
        w0 = d.textlength(name, font=font(34)) + 28
        width = w0 + 20 + d.textlength(text, font=f)
        assert width < 1880, text
        x, y = 960 - width / 2, 1080 - BAR / 2 + 1
        d.rectangle((x, y - 21, x + w0, y + 21), fill=color)
        d.text((x + 14, y), name, font=font(34), fill=INK, anchor="lm")
        d.text((x + w0 + 20, y - 1), text, font=f, fill=PAPER, anchor="lm")
    elif not cold and not card and E["start"] <= source < E["over"]:
        d.text((960, 1080 - BAR / 2 + 1), "Played by the game's own bot, through the same delayed input as a player", font=font(30, False), fill=DIM, anchor="mm")
    if COLD <= n < COLD + 4: d.rectangle((0, 0, 1920, 1080), fill=(255, 255, 255, 220 - (n - COLD) * 55))
    return canvas


def job(args):
    n, plan = args
    render(n, plan).save(f"{V}/out/o{n:05d}.jpg", quality=92)
    return n


# 足す歓声と拍手。どれもゲームに入っている CC0 の素材（CREDITS.md）。(時刻, 時刻の基準, 素材, 大きさdB, 長さ秒。0 は最後まで)
ACCENTS = [(0.8, "video", "Crowd/ouch_2", -18, 0), (at("start") - 0.1, "main", "Music/cheer", -19, 0),
           (at("over"), "main", "Music/cheer_long", -18, 5.0),
           (INS_AT + INS_LEN - 1.6, "card", "Crowd/applause_2", -21, 1.5), (END_AT + 9.0, "card", "Music/cheer_long", -18, 0)]
# 静かな題名と結果の画面で、曲が聞こえるように持ち上げる（本編の時刻, dB）
BED_GAIN = [(0.0, 4.5), (at("start") - 0.5, 4.5), (at("start") + 0.5, 0.0), (at("over"), 0.0), (at("over") + 1.2, 3.5),
            (at("title") - 0.5, 3.5), (at("title") + 0.5, 5.0), (999.0, 5.0)]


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
    for when, base, name, level, seconds in ACCENTS:
        a = clip(name)
        if seconds > 0: a = a[:int(seconds * RATE)]
        a = a * (10 ** (level / 20) / (np.sqrt(np.mean(a ** 2)) + 1e-9))
        edge = int(0.04 * RATE)
        a[:edge] *= np.linspace(0, 1, edge)[:, None]
        tail = min(len(a), int(0.5 * RATE))
        a[-tail:] *= np.linspace(1, 0, tail)[:, None]
        # main＝撮った素材の中の時刻、card＝札を差し込んだあとの本編の時刻、video＝動画の頭からの時刻
        i = int((later(when) + OFF if base == "main" else when + OFF if base == "card" else when) * RATE)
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
        print(E)
        print("cold frames", COLD, "offset", OFF, "main frames", MAIN, "total s", round(TOTAL / FPS, 2))
        for p in plan:
            print(f"{p['key']} {SPEAKER[p['voice']][0]:5s} {p['start'] - OFF:6.2f} -> {p['end'] - OFF:6.2f} late {p['late']:4.2f} | {p['line']}")
    elif mode == "audio":      # 絵はそのままで、音だけ作り直す
        audio(plan)
        mux()
    elif mode == "frames":
        os.makedirs(V + "/preview", exist_ok=True)
        for n in [int(x) for x in sys.argv[2].split(",")]:
            render(n, plan).resize((1280, 720)).save(f"{V}/preview/v{n:05d}.jpg", quality=88)
    else:
        from multiprocessing import Pool
        os.makedirs(V + "/out", exist_ok=True)
        with Pool(8) as pool:
            for n in pool.imap_unordered(job, [(n, plan) for n in range(TOTAL)], chunksize=20):
                pass
        audio(plan)
        mux()
        print("done", TOTAL / FPS)
