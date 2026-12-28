#!/usr/bin/env python3
"""iPad の画面比率（3:4）で、盤面の左右の余りを埋める背景の絵を描く（#163）。

使い方: python3 tools/art/build_side_backdrop.py
出力: Assets/_Project/Art/UI/SideBackdrop.png（432×1920）

地下の工場の壁。暗い灰と、控えめな青緑の細い線だけで描く（赤・緑・黄・青・紫は意味のある色なので使わない）。文字なし。
絵の右端が盤面に接する側。右側の余りには、ゲームの中で左右を反転して使う。
3:4 の画面で見えるのは右から 180px ほど。もっと幅の広い画面では、その外側（左）も見える。
"""
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/_Project/Art/UI/SideBackdrop.png"

W, H = 432, 1920
SS = 2                      # 2倍で描いて縮める（ふちをなめらかにする）

BASE = (20, 21, 24)         # 壁の地
PANEL = (28, 29, 33)        # 壁の板
LIGHT = (42, 44, 49)        # 板の上のふち
DARK = (12, 13, 15)         # 溝と影
PIPE = (36, 38, 42)
PIPE_LIGHT = (54, 57, 62)
NEON = (40, 215, 190)       # 戦いの床の縁と同じ青緑
NEON_DIM = 0.34             # 目立たせないための明るさ


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def box(d, x0, y0, x1, y1, fill):
    d.rectangle([x0 * SS, y0 * SS, x1 * SS - 1, y1 * SS - 1], fill=fill)


def panel(d, x0, y0, x1, y1, rng):
    """壁の板1枚。上のふちを明るく、下のふちを暗くして、四隅にねじを打つ。"""
    face = mix(PANEL, BASE, rng.random() * 0.7)
    box(d, x0, y0, x1, y1, face)
    box(d, x0, y0, x1, y0 + 2, mix(LIGHT, face, 0.35))
    box(d, x0, y1 - 3, x1, y1, DARK)
    for sx in (x0 + 8, x1 - 12):
        for sy in (y0 + 9, y1 - 14):
            box(d, sx, sy, sx + 4, sy + 4, mix(LIGHT, face, 0.2))
    kind = rng.choice(["plain", "plain", "vent", "inset"])
    if kind == "vent":
        for i in range(6):
            y = y0 + 34 + i * 13
            if y + 6 < y1 - 24:
                box(d, x0 + 24, y, x1 - 24, y + 6, DARK)
    elif kind == "inset" and y1 - y0 > 90:
        box(d, x0 + 22, y0 + 28, x1 - 22, y1 - 30, mix(face, DARK, 0.45))
        box(d, x0 + 22, y1 - 32, x1 - 22, y1 - 30, mix(LIGHT, face, 0.5))


def pipe(d, x, width):
    """上から下まで通る管。まん中より左が明るい。"""
    box(d, x - 5, 0, x + width + 5, H, DARK)
    for i in range(width):
        t = 1 - abs(i - width * 0.35) / (width * 0.65)
        box(d, x + i, 0, x + i + 1, H, mix(DARK, mix(PIPE, PIPE_LIGHT, 0.5), max(0.0, t)))
    for y in range(110, H, 300):
        box(d, x - 4, y, x + width + 4, y + 26, PIPE)
        box(d, x - 4, y, x + width + 4, y + 3, PIPE_LIGHT)
        box(d, x - 4, y + 23, x + width + 4, y + 26, DARK)


def main():
    rng = random.Random(163)
    image = Image.new("RGB", (W * SS, H * SS), BASE)
    d = ImageDraw.Draw(image)

    # 板の列（右の列が盤面のとなり）
    for x0, x1 in ((0, 112), (112, 236), (290, 412)):
        y = -rng.randrange(0, 90)
        while y < H:
            height = rng.choice([110, 150, 190, 240])
            panel(d, x0 + 2, y + 2, x1 - 2, y + height - 2, rng)
            y += height

    pipe(d, 246, 34)

    # 盤面との境の柱
    box(d, 412, 0, W, H, mix(PANEL, DARK, 0.5))
    box(d, 412, 0, 414, H, DARK)
    box(d, W - 4, 0, W, H, DARK)

    # 青緑の細い線（にじみを先に重ねる）
    lines = [(421, 0, 424, H), (112, 0, 114, H)]
    glow = Image.new("L", image.size, 0)
    g = ImageDraw.Draw(glow)
    for x0, y0, x1, y1 in lines:
        box(g, x0, y0, x1, y1, 255)
    halo = glow.filter(ImageFilter.GaussianBlur(9 * SS)).point(lambda v: int(v * 0.42))
    neon = Image.new("RGB", image.size, NEON)
    image = Image.composite(neon, image, halo.point(lambda v: int(v * NEON_DIM)))
    image = Image.composite(neon, image, glow.point(lambda v: int(v * NEON_DIM)))

    # 上は少し明るく、下は床の影で暗くする
    shade = Image.linear_gradient("L").resize(image.size).point(lambda v: int(v * 0.38))
    image = Image.composite(Image.new("RGB", image.size, (6, 7, 9)), image, shade)

    image = image.resize((W, H), Image.LANCZOS)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    image.save(OUT)
    print(OUT.relative_to(ROOT), image.size)


if __name__ == "__main__":
    main()
