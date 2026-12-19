#!/usr/bin/env python3
"""主人公のドット絵（届いた 32×32 の4枚）から、プレイヤーの見た目の表に入れる横並びの絵を作るスクリプト。

元の絵：チームの描き下ろし（待機・武器持ち待機・歩き1・歩き2 の4枚。各 32×32）。
元の絵はリポジトリに入れない。4枚の場所を引数で渡す。

書き出す先：Assets/_Project/Art/Characters/Player/Player_Hero.png（32×32 のコマを横に8つ並べる）
  0 待機／1〜2 歩き／3 武器持ち待機（攻撃）／4〜7 倒れ（待機を暗くしながら足元へ潰したもの）
  .meta は、同じ名前の .meta がなければこのスクリプトが書く（コマの切り分けつき。Point・圧縮なし・PPU 16 は
  PixelArtImportPostprocessor がそろえる）。

決まり
- 届いた絵は左向き。見た目の表のコマは右向き（左向きは flipX で出す）なので、左右を反転する
- 縁の半透明の点は、透明度 128 未満を透明、それ以上を不透明にそろえる（Point で出したときのもやを消す）
- 色は描き下ろしのまま。大きさは縮めない

使い方：python3 tools/art/build_player_hero.py <待機.png> <武器持ち待機.png> <歩き1.png> <歩き2.png>   （Pillow が要る）
"""
import os
import random
import sys

from PIL import Image, ImageOps

from build_enemy_robots import write_meta

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT_PNG = os.path.join(ROOT, "Assets", "_Project", "Art", "Characters", "Player", "Player_Hero.png")

FRAME = 32
ALPHA_CUT = 128


def load(path):
    img = Image.open(path).convert("RGBA")
    if img.size != (FRAME, FRAME):
        sys.exit(f"{path} は {img.size[0]}×{img.size[1]} です。32×32 の絵を渡してください")
    px = img.load()
    for y in range(FRAME):
        for x in range(FRAME):
            r, g, b, a = px[x, y]
            px[x, y] = (0, 0, 0, 0) if a < ALPHA_CUT else (r, g, b, 255)
    return ImageOps.mirror(img)  # 左向き → 右向き


def shade(img, factor):
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (int(r * factor), int(g * factor), int(b * factor), a)
    return out


def squash(img, ratio):
    """足元を基準に縦に潰す（倒れ）。"""
    bbox = img.getbbox()
    h = max(1, int((bbox[3] - bbox[1]) * ratio))
    body = img.crop((0, bbox[1], FRAME, bbox[3])).resize((FRAME, h), Image.NEAREST)
    out = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))
    out.alpha_composite(body, (0, bbox[3] - h))
    return out


def main():
    if len(sys.argv) != 5:
        sys.exit(__doc__)
    idle, armed, walk1, walk2 = (load(p) for p in sys.argv[1:])
    frames = [idle, walk1, walk2, armed,
              shade(idle, 0.85), shade(squash(idle, 0.8), 0.7),
              shade(squash(idle, 0.55), 0.55), shade(squash(idle, 0.3), 0.45)]
    strip = Image.new("RGBA", (FRAME * len(frames), FRAME), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        strip.alpha_composite(f, (FRAME * i, 0))
    strip.save(OUT_PNG)
    meta = OUT_PNG + ".meta"
    if not os.path.exists(meta):
        write_meta(meta, "Player_Hero", len(frames), random.Random("Player_Hero"))  # 作り直しても同じ ID にする
    print(OUT_PNG, len(frames))


if __name__ == "__main__":
    main()
