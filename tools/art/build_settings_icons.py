#!/usr/bin/env python3
"""⚙ 設定画面（音量）で使う仮の UI アイコンを描くスクリプト。

書き出す先：Assets/_Project/Art/Placeholder/UI/ の Music.png・MusicMute.png・VolumeMute.png・Minus.png・Plus.png・Back.png（128×128）
アイコン担当の絵が届いたら、同じファイル名で上書きする（.meta と GUID はそのまま）。

決まり（CLAUDE.md の文字ゼロのルールと意味の5色）
- 文字を描かない。♪（曲）、曲を消した印（♪ と ×）、消音（🔊 に × を重ねた形）、−、＋、←（戻る）の形だけ
- 本体は白、縁取りは暗い色。消音の × も白（赤は危険・攻撃の意味なので使わない）
- 描き方（縁取り・縮小）は build_ui_icons.py の道具を使う

使い方：python3 tools/art/build_settings_icons.py   （Pillow が要る）
"""
import os
import sys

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


ICONS = {"Music": music, "MusicMute": music_mute, "VolumeMute": volume_mute, "Minus": minus, "Plus": plus, "Back": back}


def main():
    for name, build in ICONS.items():
        path = os.path.join(ui.UI_DIR, name + ".png")
        ui.compose(build()).save(path)
    print("書き出した: 設定のアイコン {} 枚".format(len(ICONS)))


if __name__ == "__main__":
    main()
