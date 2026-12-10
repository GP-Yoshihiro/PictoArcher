#!/usr/bin/env python3
"""タイトル画面の絵（ロゴ・タイトルの文字・背景）を描くスクリプト。

ゲームの名前は「ピクトガンマン」（Pictogunman）。書き出すのは次の3枚。
- TitleLogo.png（512×512）：銃を構えたピクトグラムの人と、狙いの印。文字なし
- TitleWordmark.png（1024×512）：タイトルの文字「PICTO / GUNMAN」。文字を使ってよいのは
  タイトル画面のゲームの名前だけ（設計書 v3 §5）。字は Fredoka（OFL、Fonts/ にあるもの）の Bold
- TitleBackdrop.png（540×960）：暗い地に、真ん中が少し明るいスポットライト

絵の担当の絵が届いたら、同じファイルに上書きするだけで済むよう、ファイル名と大きさ
は変えない（.meta と GUID はそのまま）。

決まり（CLAUDE.md の文字ゼロのルール）
- タイトルの文字のほかは文字を描かない。形と色だけ
- 人と文字は白、縁取りは暗い色。狙いの印だけを赤（攻撃）にする。背景は意味の5色を使わない

使い方：python3 tools/art/build_title_art.py   （Pillow が要る）
"""
import os

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "UI", "Title")
FONT = os.path.join(ROOT, "Assets", "_Project", "Fonts", "Fredoka-Variable.ttf")

SIZE = 512
S = 4               # 大きく描いてから縮める倍率
OUTLINE = 14        # 縁取りの太さ（512 のときの px）

WHITE = (255, 255, 255, 255)
DARK = (24, 26, 36, 255)
RED = (232, 64, 56, 255)
GUN = (128, 132, 148, 255)   # 銃は灰色にして、白い人と縁取りの中で形が見えるようにする


def P(x, y):
    return (x * S, y * S)



class Layer:
    def __init__(self):
        self.im = Image.new("RGBA", (SIZE * S, SIZE * S), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)
        self.offset = 0

    def _p(self, x, y):
        return P(x + self.offset, y)

    def line(self, pts, w, color=WHITE):
        pts = [self._p(*p) for p in pts]
        self.d.line(pts, fill=color, width=int(w * S), joint="curve")
        r = w * S / 2
        for x, y in (pts[0], pts[-1]):
            self.d.ellipse((x - r, y - r, x + r, y + r), fill=color)

    def circle(self, cx, cy, r, color=WHITE):
        self.d.ellipse((*self._p(cx - r, cy - r), *self._p(cx + r, cy + r)), fill=color)

    def ring(self, cx, cy, r, w, color=WHITE):
        self.d.ellipse((*self._p(cx - r, cy - r), *self._p(cx + r, cy + r)), outline=color, width=int(w * S))

    def rect(self, x0, y0, x1, y1, color=WHITE, radius=0):
        self.d.rounded_rectangle((*self._p(x0, y0), *self._p(x1, y1)), radius=radius * S, fill=color)


def outlined(layer, width=OUTLINE):
    """層の形を太らせた暗い縁を下に敷く。"""
    alpha = layer.im.split()[3]
    grown = alpha.filter(ImageFilter.MaxFilter(int(width * S) * 2 + 1))
    edge = Image.new("RGBA", layer.im.size, DARK)
    edge.putalpha(grown)
    return Image.alpha_composite(edge, layer.im)


def draw_gunman(dx=-56):
    """右を向いて両手で銃を構える人。頭は丸、体と手足は太い線（ピクトグラムの線の太さをそろえる）。"""
    g = Layer()
    g.offset = dx
    limb = 46
    # 頭
    g.circle(190, 118, 44)
    # 胴
    g.line([(182, 190), (176, 300)], 64)
    # 脚（片方は前へ踏み出す）
    g.line([(172, 310), (130, 400), (112, 462)], limb)
    g.line([(186, 310), (232, 396), (262, 462)], limb)
    # 腕（両手で前へ伸ばす）
    g.line([(196, 206), (268, 216), (322, 214)], 40)
    g.line([(176, 220), (250, 236), (322, 222)], 36)
    return g


def draw_gun(dx=-56):
    """銃（握りと銃身）。人の手の先に、人とは別の灰色で描く。"""
    g = Layer()
    g.offset = dx
    g.rect(306, 192, 386, 226, GUN, radius=8)
    g.rect(312, 212, 340, 262, GUN, radius=8)
    return g


def draw_target():
    """狙いの印：赤い輪と十字。人の銃口の先に置く。"""
    t = Layer()
    cx, cy, r = 436, 209, 38
    t.ring(cx, cy, r, 14, RED)
    for (x0, y0, x1, y1) in ((cx - r - 16, cy, cx - r + 18, cy), (cx + r - 18, cy, cx + r + 16, cy),
                             (cx, cy - r - 16, cx, cy - r + 18), (cx, cy + r - 18, cx, cy + r + 16)):
        t.line([(x0, y0), (x1, y1)], 12, RED)
    t.circle(cx, cy, 10, RED)
    return t


def build_logo():
    im = Image.new("RGBA", (SIZE * S, SIZE * S), (0, 0, 0, 0))
    for layer in (draw_target(), draw_gunman(), draw_gun()):
        im = Image.alpha_composite(im, outlined(layer))
    # 足もとの影（暗い色を薄く）
    shadow = Layer()
    shadow.d.ellipse((*P(28, 462), *P(248, 490)), fill=(DARK[0], DARK[1], DARK[2], 110))
    im = Image.alpha_composite(shadow.im, im)
    return im.resize((SIZE, SIZE), Image.LANCZOS)


def bold(size):
    font = ImageFont.truetype(FONT, size)
    font.set_variation_by_name("Bold")
    return font


def text_layer(w, h, lines):
    """lines は (文字, 大きさ, 中心の y, 字間)。白い字を真ん中にそろえて描く。"""
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for text, size, cy, tracking in lines:
        font = bold(size)
        widths = [d.textlength(c, font=font) for c in text]
        total = sum(widths) + tracking * (len(text) - 1)
        x = (w - total) / 2
        for c, cw in zip(text, widths):
            d.text((x, cy), c, font=font, fill=WHITE, anchor="lm")
            x += cw + tracking
    return im


def build_wordmark():
    """PICTO を小さく上に、GUNMAN を大きく下に。暗い縁取りと、下へずらした灰色の影を付ける。"""
    w, h = 1024 * 2, 512 * 2
    body = text_layer(w, h, [("PICTO", 300, 300, 18), ("GUNMAN", 400, 690, 10)])
    alpha = body.split()[3]
    edge = Image.new("RGBA", body.size, DARK)
    edge.putalpha(alpha.filter(ImageFilter.MaxFilter(OUTLINE * 2 * 2 + 1)))
    shadow = Image.new("RGBA", body.size, GUN)
    shadow.putalpha(ImageChops.offset(edge.split()[3], 0, 28))
    im = Image.alpha_composite(shadow, edge)
    im = Image.alpha_composite(im, body)
    return im.resize((1024, 512), Image.LANCZOS)


def build_backdrop():
    """暗い地。真ん中の上（人の後ろ）を少し明るくし、下へ行くほど暗くする。"""
    w, h = 540, 960
    base = (18, 20, 28)
    light = (52, 58, 78)
    im = Image.new("RGB", (w, h), base)
    glow = Image.new("L", (w, h), 0)
    ImageDraw.Draw(glow).ellipse((-120, 220, w + 120, 820), fill=255)
    glow = glow.filter(ImageFilter.GaussianBlur(120))
    im = Image.composite(Image.new("RGB", (w, h), light), im, glow)
    # 足もとの床の線（ごく薄く）
    d = ImageDraw.Draw(im)
    d.line((40, 640, w - 40, 640), fill=(60, 66, 88), width=3)
    return im.convert("RGBA")


def save(im, name):
    path = os.path.join(OUT_DIR, name)
    im.save(path)
    print("書き出した:", os.path.relpath(path, ROOT))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    save(build_logo(), "TitleLogo.png")
    save(build_wordmark(), "TitleWordmark.png")
    save(build_backdrop(), "TitleBackdrop.png")


if __name__ == "__main__":
    main()
