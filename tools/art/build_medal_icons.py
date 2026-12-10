#!/usr/bin/env python3
"""ランキングの 1〜3 位のメダル（仮の UI アイコン）を描くスクリプト。

書き出す先：Assets/_Project/Art/Placeholder/UI/MedalGold.png・MedalSilver.png・MedalBronze.png（128×128）
アイコン担当の絵が届いたら、同じファイル名で上書きする（.meta と GUID はそのまま）。

決まり（CLAUDE.md の文字ゼロのルールと意味の5色）
- 文字は描かない。順位の数字（1 2 3）だけを、ゲームと同じ数字のフォント（Fredoka）で描く
- 金は黄（コイン・経験値）とまぎれないよう、彩度を落とした山吹色と濃い縁にする
- リボンは灰色（赤・青は意味の色なので使わない）
- 描き方（縁取り・縮小）は build_ui_icons.py の道具を使う

使い方：python3 tools/art/build_medal_icons.py   （Pillow が要る）
"""
import os
import sys

from PIL import ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_ui_icons as ui  # noqa: E402

FONT = os.path.join(ui.ROOT, "Assets", "_Project", "Fonts", "Fredoka-Variable.ttf")

RIBBON = (118, 122, 136, 255)
RIBBON_LIGHT = (176, 180, 192, 255)

# 名前: (面の色, 縁と数字の色, 光の色, 数字)
MEDALS = {
    "MedalGold": ((214, 172, 84, 255), (132, 92, 28, 255), (240, 214, 150, 255), "1"),
    "MedalSilver": ((198, 202, 212, 255), (104, 110, 126, 255), (236, 238, 244, 255), "2"),
    "MedalBronze": ((186, 118, 74, 255), (110, 62, 34, 255), (222, 168, 128, 255), "3"),
}


def medal(face, rim, shine, digit):
    ribbon = ui.Layer()
    # 首にかける2本のリボン（左右から下の面へ）
    ribbon.poly([(30, 4), (50, 4), (70, 66), (52, 70)], RIBBON)
    ribbon.poly([(98, 4), (78, 4), (58, 66), (76, 70)], RIBBON_LIGHT)

    disk = ui.Layer()
    cx, cy, r = 64, 80, 40
    disk.circle(cx, cy, r, rim)
    disk.circle(cx, cy, r - 6, face)
    disk.ring(cx, cy, r - 12, 3, rim)
    disk.arc(cx, cy, r - 17, 200, 260, 5, shine)
    font = ImageFont.truetype(FONT, 46 * ui.S)
    try:
        font.set_variation_by_axes([700])
    except (OSError, AttributeError):
        pass
    disk.d.text(ui.P(cx, cy + 2), digit, font=font, fill=rim, anchor="mm")
    return [ribbon, disk]


def main():
    for name, (face, rim, shine, digit) in MEDALS.items():
        path = os.path.join(ui.UI_DIR, name + ".png")
        ui.compose(medal(face, rim, shine, digit)).save(path)
    print("書き出した: メダル {} 枚".format(len(MEDALS)))


if __name__ == "__main__":
    main()
