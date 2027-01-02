#!/usr/bin/env python3
"""⚙ 設定画面（音量・操作方法）とコントロールパッドで使う仮の UI アイコンを描くスクリプト。

書き出す先：Assets/_Project/Art/Placeholder/UI/ の Music.png・MusicMute.png・VolumeMute.png・Minus.png・Plus.png・Back.png・
ControlFollow.png・ControlPad.png（128×128）と、PadBase.png・PadKnob.png（256×256。戦いの画面で大きく出すため）
アイコン担当の絵が届いたら、同じファイル名で上書きする（.meta と GUID はそのまま）。

決まり（CLAUDE.md の文字ゼロのルールと意味の5色）
- 文字を描かない。♪（曲）、曲を消した印（♪ と ×）、消音（🔊 に × を重ねた形）、−、＋、←（戻る）、手と矢印（指の追従）、円とつまみ（コントロールパッド）の形だけ
- 本体は白、縁取りは暗い色。消音の × も白（赤は危険・攻撃の意味なので使わない）
- 描き方（縁取り・縮小）は build_ui_icons.py の道具を使う

使い方：python3 tools/art/build_settings_icons.py   （Pillow が要る）
"""
import math
import os
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_ui_icons as ui  # noqa: E402


def music():
    """♪：2つの玉を横の棒でつないだ音符。"""
    L = ui.Layer()
    L.circle(36, 94, 16)
    L.circle(94, 82, 16)
    L.rrect(42, 24, 54, 94, 3)
    L.rrect(100, 12, 112, 82, 3)
    L.poly([(42, 24), (112, 12), (112, 32), (42, 44)])
    return [L]


def music_mute():
    """曲を消した印：小さめの ♪ の右下に ×。"""
    note = ui.Layer()
    note.circle(22, 92, 13)
    note.circle(70, 82, 13)
    note.rrect(27, 30, 37, 92, 3)
    note.rrect(75, 20, 85, 82, 3)
    note.poly([(27, 30), (85, 20), (85, 36), (27, 46)])
    cross = ui.Layer()
    cross.line([(84, 76), (116, 108)], 12)
    cross.line([(116, 76), (84, 108)], 12)
    return [note, cross]


def speaker(L):
    L.rrect(8, 46, 34, 82, 4)
    L.poly([(26, 46), (58, 18), (58, 110), (26, 82)])


def volume_mute():
    """消音：🔊 の箱とラッパの右に ×。"""
    body = ui.Layer()
    speaker(body)
    cross = ui.Layer()
    cross.line([(74, 44), (112, 84)], 13)
    cross.line([(112, 44), (74, 84)], 13)
    return [body, cross]


def minus():
    L = ui.Layer()
    L.rrect(18, 54, 110, 74, 8)
    return [L]


def plus():
    L = ui.Layer()
    L.rrect(18, 54, 110, 74, 8)
    L.rrect(54, 18, 74, 110, 8)
    return [L]


def back():
    """←：閉じて前の画面へ戻る（▶ の向きの反対）。"""
    L = ui.Layer()
    L.arrow(112, 64, 10, 64, w=24, head=66)
    return [L]


def control_follow():
    """指の追従：上に左右の矢印、下に人差し指を伸ばした手。"""
    arrows = ui.Layer()
    arrows.line([(26, 22), (102, 22)], 9)
    arrows.head(8, 22, math.pi, 26)
    arrows.head(120, 22, 0, 26)
    hand = ui.Layer()
    hand.rrect(50, 42, 66, 96, 8)        # 人差し指
    hand.rrect(50, 74, 102, 118, 14)     # 手のひらと、たたんだ3本の指
    hand.line([(34, 80), (54, 104)], 14)  # 親指
    return [arrows, hand]


def control_pad():
    """コントロールパッド：円の中に、右へ倒したつまみ。外に4方向の三角。"""
    L = ui.Layer()
    L.ring(64, 64, 42, 8)
    for deg in (0, 90, 180, 270):
        a = math.radians(deg)
        L.head(64 + math.cos(a) * 61, 64 + math.sin(a) * 61, a, 15)
    knob = ui.Layer()
    knob.circle(74, 64, 17)
    return [L, knob]


def pad_image(alpha_fill, edge_alpha, edge):
    """戦いの画面に重ねる、半透明の白い円。盤面が透けて見えるように、縁だけを濃くする。"""
    size, s = 256, 4
    im = Image.new("RGBA", (size * s, size * s), (255, 255, 255, 0))
    d = ImageDraw.Draw(im)
    box = (2 * s, 2 * s, (size - 2) * s, (size - 2) * s)
    d.ellipse(box, fill=(255, 255, 255, alpha_fill), outline=(255, 255, 255, edge_alpha), width=edge * s)
    return im.resize((size, size), Image.LANCZOS)


PAD_IMAGES = {"PadBase": (36, 150, 8), "PadKnob": (150, 220, 10)}

ICONS = {"Music": music, "MusicMute": music_mute, "VolumeMute": volume_mute, "Minus": minus, "Plus": plus, "Back": back,
         "ControlFollow": control_follow, "ControlPad": control_pad}


def main():
    for name, build in ICONS.items():
        path = os.path.join(ui.UI_DIR, name + ".png")
        ui.compose(build()).save(path)
    for name, look in PAD_IMAGES.items():
        pad_image(*look).save(os.path.join(ui.UI_DIR, name + ".png"))
    print("書き出した: 設定のアイコン {} 枚、パッド {} 枚".format(len(ICONS), len(PAD_IMAGES)))


if __name__ == "__main__":
    main()
