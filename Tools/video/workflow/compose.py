"""制作過程の動画（約60秒）を組み立てる。使い方: python compose.py <作業フォルダ> sheet|all"""
import json, os, subprocess, sys
import numpy as np, soundfile as sf
from PIL import Image, ImageDraw, ImageFont
W = sys.argv[1].replace("\\", "/"); ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..")).replace("\\", "/")
F = ROOT + "/Assets/Resources/Fonts/"; FPS, RATE, BAR = 30, 48000, 84
INK, PANEL, PAPER, SOFT = (11, 13, 20), (22, 26, 40), (245, 245, 238), (190, 196, 214)
HOT, CYAN, DIM, RED, GREEN = (255, 214, 31), (70, 208, 255), (130, 138, 164), (255, 90, 100), (92, 232, 160)
cache = {}
def font(n, bold=True, mono=False):
    k = (n, bold, mono)
    if k not in cache: cache[k] = ImageFont.truetype("C:/Windows/Fonts/consola.ttf" if mono else F + ("BarlowCondensed-ExtraBold.ttf" if bold else "BarlowCondensed-SemiBold.ttf"), n)
    return cache[k]
SUB = {"w1": ["Junie predicted this.", "The blue ghost shows where you'll stop, and the body slides half a metre past it."],
 "w2": ["All 106 tests passed.", "But the ghost was off in 259 of 336 stops."],
 "w3": ["Junie wrote six predictions from the code, then the tests.", "They found two problems, and Junie's fixes took both to zero."],
 "w4": ["In JetBrains Air, inside Rider, an agent wrote most of the code.", "It previewed this rename before applying it, one of 36 Rider refactorings."],
 "w5": ["Junie also reviewed the code, wrote the naming rules, and built this second screen."],
 "w6": ["JetBrains inspections sent Junie's fix back at 31 findings.", "It passed at 18, down from 830 at the start."],
 "w7": ["Now the body stops at the ghost.", "One developer, with Rider, Air and Junie.", "This is SERVER LAG."]}
PAD = {"w1": (.5, .5), "w2": (.3, .5), "w3": (.2, .6), "w4": (.2, .6), "w5": (.2, .6), "w6": (.3, .8), "w7": (.4, 2.0)}
voice, plan, t = {}, [], 0.0
for k in SUB:
    a, r = sf.read(f"{W}/voice/selected/{k}.wav", dtype="float32"); assert r == RATE
    if os.path.exists(f"{W}/voice/timed/{k}.wav"): a, r = sf.read(f"{W}/voice/timed/{k}.wav", dtype="float32")
    voice[k] = a; b, e = PAD[k]; d = b + len(a) / RATE + e
    plan.append((k, t, b, len(a) / RATE, d)); t += d
TOTAL = int(t * FPS)
def ease(x): x = min(1, max(0, x)); return x * x * (3 - 2 * x)
def blank(head, sub):
    im = Image.new("RGB", (1920, 1080), INK); d = ImageDraw.Draw(im, "RGBA")
    d.text((100, 60), head, font=font(92), fill=PAPER); d.text((104, 168), sub, font=font(42, False), fill=SOFT); return im, d
def game(which, u, hold):
    n = len(os.listdir(f"{W}/{which}")); i = min(n - 1, max(0, int(u * FPS)))
    return Image.open(f"{W}/{which}/{i:04d}.jpg").convert("RGB")
def badge(d, text, sub, color):
    w = max(d.textlength(text, font=font(120)), d.textlength(sub, font=font(48, False)))
    d.rectangle((90, 710, 150 + w, 950), fill=INK + (225,)); d.rectangle((90, 710, 102, 950), fill=color)
    d.text((126, 716), text, font=font(120), fill=color); d.text((128, 870), sub, font=font(48, False), fill=PAPER)
def s1(u, p):
    im = game("old", u * .7, 0); d = ImageDraw.Draw(im, "RGBA")
    if u > p[4] - 2.6: badge(d, "0.51 m", "past the ghost, at ping 500", RED)
    return im
def s2(u, p):
    im, d = blank("30 DECEMBER", "SERVER LAG, before the fix")
    d.text((100, 330), "106", font=font(250), fill=GREEN); d.text((480, 440), "automated tests, all passed", font=font(76, False), fill=PAPER)
    if u > p[2] + 2.0:
        d.text((100, 640), "259 of 336", font=font(250), fill=RED); d.text((1090, 700), "stops: the ghost was more", font=font(68, False), fill=PAPER); d.text((1090, 780), "than 25 cm out of place", font=font(68, False), fill=PAPER)
    return im
def s3(u, p):
    im, d = blank("JUNIE: PREDICT, TEST, FIX", "Prediction 4 of 6, in its own words, from docs/JUNIE_CHANGES4.md")
    d.rectangle((100, 250, 1820, 440), fill=PANEL); d.rectangle((100, 250, 112, 440), fill=CYAN)
    d.text((150, 270), "\"Ghost: I expect a nonzero error, especially when ping", font=font(62, False), fill=PAPER); d.text((150, 346), "increases with commands pending.\"", font=font(62, False), fill=PAPER)
    done = u > p[2] + p[3] * .8
    for k, (l1, l2, a, b) in enumerate((("The body stops", "where the ghost is", "259 of 336 off", "0 of 336"), ("New obstacles", "can be avoided", "20 of 800 not", "0 of 800"))):
        if u < p[2] + p[3] * (.3 + .14 * k): break
        x = 100 + k * 880; d.rectangle((x, 480, x + 840, 850), fill=PANEL); d.text((x + 40, 500), l1 + " " + l2, font=font(52, False), fill=SOFT)
        d.text((x + 40, 580), a, font=font(76), fill=RED)
        if done: d.text((x + 40, 680), b, font=font(140), fill=GREEN)
    if done: d.text((100, 880), "The other four needed no code change.", font=font(46, False), fill=SOFT)
    return im
def s4(u, p):
    im, d = blank("AIR CALLS RIDER'S RENAME", "From the session log, 26 December 2026. Shortened where marked with ...")
    def box(y, h, title, cmd, out, color):
        d.rectangle((100, y, 1820, y + h), fill=PANEL); d.rectangle((100, y, 112, y + h), fill=color)
        d.text((150, y + 14), title, font=font(48), fill=color); d.text((150, y + 80), cmd, font=font(36, mono=True), fill=SOFT)
        for i, l in enumerate(out): d.text((150, y + 128 + i * 44), l, font=font(41, mono=True), fill=PAPER)
    box(250, 300, "1  PREVIEW", "rename_refactoring ... --symbolName Row.Look --newName LookSpeed --preview true",
        ['"applied":false, "touched":0,', '"affects":{"files":2,"callSites":8},', '"files":["...PauseMenu.cs","...GrayBoxPlayTests.cs"], ... "conflicts":[]'], CYAN)
    if u > p[2] + p[3] * .6: box(580, 215, "2  APPLY", "rename_refactoring ... --symbolName Row.Look --newName LookSpeed", ['"applied":true, "touched":9, "affects":{"files":2,"callSites":8}, ...'], GREEN)
    if u > p[2] + p[3] * .8:
        d.text((100, 812), "36", font=font(150), fill=HOT); d.text((270, 868), "Rider refactorings:  16 Extract Method,  10 Safe Delete,  8 Rename,  2 Change Signature", font=font(48, False), fill=PAPER)
    return im
def s5(u, p):
    im, d = blank("JUNIE BUILT THE SECOND SCREEN", "Live ping for the people in the queue. Works without a network. The names are samples.")
    a = Image.open(ROOT + "/docs/media/audience.jpg").convert("RGB"); w = 1170; a = a.resize((w, int(w * a.height / a.width))); im.paste(a, (100, 260))
    for i, (h, l) in enumerate((("REVIEW", "found two bugs"), ("NAMING RULES", "that Rider reads"), ("SECOND SCREEN", "with 16 tests"))):
        d.text((1320, 290 + i * 200), h, font=font(76), fill=CYAN); d.text((1322, 380 + i * 200), l, font=font(54, False), fill=PAPER)
    return im
def s6(u, p):
    im, d = blank("INSPECTIONS DECIDE", "Tools/inspect.py runs JetBrains inspections and fails on anything new")
    late = u > p[2] + p[3] * .55
    for x, n, c, l1, l2 in ((100, "31", RED, "Junie's fix, as delivered", "SENT BACK"), (1000, "18", GREEN, "after Junie's corrections", "PASSED")):
        if x > 500 and not late: continue
        d.rectangle((x, 300, x + 820, 850), fill=PANEL); d.rectangle((x, 300, x + 820, 312), fill=c)
        d.text((x + 410, 490), n, font=font(300), fill=c, anchor="mm"); d.text((x + 410, 690), l1, font=font(54, False), fill=PAPER, anchor="mm"); d.text((x + 410, 780), l2, font=font(76), fill=c, anchor="mm")
    if u > p[2] + p[3] * .75: d.text((960, 920), "830 findings on the first run, 18 today, each with a written reason", font=font(54, False), fill=SOFT, anchor="mm")
    return im
def s7(u, p):
    cut = p[2] + p[3] * .36
    if u < cut + .3:
        n = len(os.listdir(f"{W}/new")); im = game("new", max(0, n / FPS - cut - .3) + u, 0); d = ImageDraw.Draw(im, "RGBA")
        badge(d, "0 of 336", "stops more than 25 cm off", GREEN); return im
    im = game("new", 99, 0); im = Image.blend(im, Image.new("RGB", im.size, INK), .78); d = ImageDraw.Draw(im)
    d.text((960, 300), "SERVER LAG", font=font(230), fill=PAPER, anchor="mm")
    d.text((960, 480), "One developer, with Rider, Air and Junie", font=font(80, False), fill=HOT, anchor="mm")
    d.text((960, 650), "subara3.com/freegame/server-lag", font=font(62), fill=PAPER, anchor="mm"); d.text((960, 740), "github.com/Subara3/server-lag", font=font(62), fill=PAPER, anchor="mm")
    d.text((960, 880), "The voice is synthetic (Kyutai Pocket TTS). The ghost is drawn stronger than in the game.", font=font(34, False), fill=SOFT, anchor="mm"); return im
SC = [s1, s2, s3, s4, s5, s6, s7]
def frame(n):
    t = n / FPS; i = max(j for j, p in enumerate(plan) if p[1] <= t + 1e-6); p = plan[i]; u = t - p[1]
    im = SC[i](u, p); d = ImageDraw.Draw(im)
    if p[2] - .1 <= u <= p[2] + p[3] + .4:
        s = SUB[p[0]]; c = np.cumsum([len(x) for x in s]) / sum(map(len, s)); q = (u - p[2]) / p[3]; line = s[min(len(s) - 1, int(np.searchsorted(c, min(q, .999))))]
        d.rectangle((0, 1080 - BAR, 1920, 1080), fill=INK); d.text((960, 1080 - BAR / 2), line, font=font(50, False), fill=PAPER, anchor="mm")
    return im
def audio():
    v = np.zeros((int(TOTAL / FPS * RATE), 2), np.float32); duck = np.zeros(len(v), np.float32)
    for k, s, b, l, _ in plan:
        i = int((s + b) * RATE); a = voice[k][:len(v) - i]; v[i:i + len(a)] += a[:, None]; duck[max(0, i - 7000):i + len(a) + 12000] = 1
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", MUSIC, "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"], capture_output=True, check=True).stdout
    m = np.frombuffer(raw, np.float32).reshape(-1, 2); m = np.concatenate([m] * (len(v) // len(m) + 1))[:len(v)].copy(); m *= 10 ** (-24 / 20) / (np.sqrt(np.mean(m ** 2)) + 1e-9)
    k = np.ones(9600, np.float32) / 9600; duck = np.convolve(duck, k, mode="same")[:, None]; x = v + m * (1 - .6 * duck)
    x[-RATE:] *= np.linspace(1, 0, RATE)[:, None]; sf.write(W + "/mix.wav", (np.tanh(x * 1.1) / 1.1 * .93).astype(np.float32), RATE)
import glob
MUSIC = [f for f in glob.glob(ROOT + "/Assets/Resources/Music/title.*") if not f.endswith(".meta")][0]
if __name__ == "__main__":
    for p in plan: print(p[0], "start %.1f voice %.1f total %.1f" % (p[1], p[3], p[4]))
    print("全体 %.1f秒" % (TOTAL / FPS))
    if sys.argv[2] == "sheet":
        sheet = Image.new("RGB", (1920, 1620))
        picks = [f for p in plan for f in (p[1] + p[4] * .45, p[1] + p[4] * .93)][:14]
        for i, x in enumerate(picks[:12] if len(sys.argv) < 4 else picks[2:]): sheet.paste(frame(min(TOTAL - 1, int(x * FPS))).resize((640, 360)), (i % 3 * 640, i // 3 * 360))
        sheet.save(W + "/sheet.jpg", quality=90)
    else:
        audio()
        q = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "1920x1080", "-r", str(FPS), "-i", "-", "-i", W + "/mix.wav", "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "224k", "-movflags", "+faststart", "-shortest", W + "/workflow.mp4"], stdin=subprocess.PIPE)
        for n in range(TOTAL): q.stdin.write(frame(n).tobytes())
        q.stdin.close(); sys.exit(q.wait())
