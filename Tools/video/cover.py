"""表紙と動画の見出し画像を作る。ゲームの中で撮った絵に、題名と ping の数字だけを載せる。
使い方: python cover.py <撮った絵> <書き出し先のフォルダ>
"""
import os, sys
from PIL import Image, ImageDraw, ImageEnhance, ImageFont

FONTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Fonts")
HOT, PAPER, INK, RED, CYAN = (255, 214, 31), (247, 247, 240), (9, 10, 18), (255, 51, 69), (70, 208, 255)


def slanted(text, size, color, shadow, depth, slant=0.2):
    """ゲームの題名と同じ、傾けた太字と影。"""
    font = ImageFont.truetype(os.path.join(FONTS, "BarlowCondensed-ExtraBold.ttf"), size)
    x0, y0, x1, y1 = font.getbbox(text)
    w, h = x1 - x0 + depth + 20, y1 - y0 + depth + 20
    layer = Image.new("RGBA", (w + int(h * slant), h), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.text((10 - x0 + depth, 10 - y0 + depth), text, font=font, fill=shadow)
    d.text((10 - x0, 10 - y0), text, font=font, fill=color)
    return layer.transform(layer.size, Image.AFFINE, (1, slant, -h * slant, 0, 1, 0), Image.BICUBIC)


def compose(source, size, box):
    W, H = size
    im = Image.open(source).convert("RGB")
    im = im.crop(box).resize(size, Image.LANCZOS)
    im = ImageEnhance.Contrast(ImageEnhance.Brightness(im).enhance(1.45)).enhance(1.08)
    shade = Image.new("L", (1, H))
    for y in range(H):
        shade.putpixel((0, y), int(215 * max(0.0, 1 - y / (H * 0.46)) ** 0.8))
    im.paste(Image.new("RGB", size, INK), (0, 0), shade.resize(size))
    u = H / 1000
    server, lag = slanted("SERVER", int(300 * u), PAPER, HOT, int(12 * u)), slanted("LAG", int(300 * u), HOT, INK, int(12 * u))
    x, y = int(38 * u), int(34 * u)
    im.paste(server, (x, y), server)
    im.paste(lag, (x + server.width - int(10 * u), y), lag)
    ms = slanted("999 MS", int(180 * u), RED, INK, int(10 * u))
    d = ImageDraw.Draw(im)
    left, top = W - ms.width - int(70 * u), H - ms.height - int(44 * u)
    d.polygon([(left - 10 * u, top - 14 * u), (W, top - 14 * u), (W, H - 30 * u), (left - 60 * u, H - 30 * u)], fill=INK)
    d.polygon([(left - 10 * u, top - 14 * u), (W, top - 14 * u), (W, top - 4 * u), (left - 12 * u, top - 4 * u)], fill=RED)
    im.paste(ms, (left, top), ms)
    return im


if __name__ == "__main__":
    source, out = sys.argv[1], sys.argv[2]
    compose(source, (1500, 1000), (0, 0, 2400, 1600)).save(out + "/cover-3x2.jpg", quality=92)
    compose(source, (1280, 720), (0, 150, 2400, 1500)).save(out + "/youtube-thumb.jpg", quality=92)
