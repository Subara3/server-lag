"""録画と同じ回の観客用画面を描く：audience.jsonl（コマ番号と、ゲームが観客用画面に送った中身）を、本物の audience.html に渡して撮る。
使い方: python audience.py <ブラウザ版を配っている場所。例 http://127.0.0.1:8123>
"""
import json, os, sys
from playwright.sync_api import sync_playwright

V = os.environ.get("SERVER_LAG_VIDEO_WORK", "VideoWork").replace("\\", "/")
os.makedirs(V + "/audience", exist_ok=True)
index = []
with sync_playwright() as p:
    browser = p.chromium.launch()
    context = browser.new_context(viewport={"width": 1280, "height": 720})
    page, sender = context.new_page(), context.new_page()
    page.goto(sys.argv[1] + "/audience.html")
    sender.goto(sys.argv[1] + "/audience.html")
    page.add_style_tag(content="#fullscreen { display: none !important; }")
    for line in open(V + "/audience.jsonl", encoding="utf-8"):
        frame, state = line.rstrip("\n").split("\t", 1)
        if json.loads(state)["mode"] != "playing": continue
        sender.evaluate("s => { const c = new BroadcastChannel('ping-game-audience'); c.postMessage(s); setTimeout(() => c.close(), 50); }", state)
        page.wait_for_timeout(60)
        name = f"a{int(frame):05d}.png"
        page.screenshot(path=f"{V}/audience/{name}")
        index.append([int(frame), name])
    browser.close()
json.dump(index, open(V + "/audience/index.json", "w"))
print(len(index), "states")
