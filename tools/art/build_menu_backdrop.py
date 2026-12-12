#!/usr/bin/env python3
"""Title と Home の背景（MenuBackdrop のプレハブ）の絵を描くスクリプト。

暗い灰青の地の上を、ピクトグラムの人とロボットの影が2段（奥は小さく暗く、手前は大きく少し明るく）で
右へ歩いていく。白い粒が漂う。書き出すのは Art/UI/Menu/ の次の絵。
- MenuBackdrop.png（540×960）：暗い灰青の地（上が少し明るい）、周りを暗くするぼかし、奥と手前の床の線
- MenuWalker_0〜3.png（128×256）：歩くピクトグラムの人の4コマ（広く開く → 半分 → 足が揃って膝が上がる → 半分）
- MenuRobot_Chaser / Bomber / Shooter.png（128×128）：敵の絵（Art/Characters/Enemies の1コマ目）の形だけを抜いた影
- MenuDust.png（32×32）：ぼかした白い粒

人・ロボット・粒は白で描き、色はプレハブの Image.color で付ける（灰色だけ。意味の5色は使わない）。
プレイヤーの絵は使わない。文字は描かない。

使い方：python3 tools/art/build_menu_backdrop.py   （Pillow が要る）
"""
import os

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "UI", "Menu")
ENEMY_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Characters", "Enemies")

W, H = 540, 960
TOP = (36, 39, 50)        # 地の上の色（暗い灰青。今のタイトルの地に合わせる）
BOTTOM = (16, 17, 24)     # 地の下の色
EDGE = (8, 9, 14)         # 周りを暗くするぼかしの色
FAR_FLOOR_Y = 330         # 奥の床の線（540×960 のときの px。上から）
NEAR_FLOOR_Y = 886        # 手前の床の線
FLOOR = (64, 68, 84)

WHITE = (255, 255, 255, 255)
S = 4                     # 大きく描いてから縮める倍率


def build_backdrop():
    im = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(im)
    for y in range(H):
        t = y / (H - 1)
        d.line([(0, y), (W, y)], fill=tuple(int(TOP[i] * (1 - t) + BOTTOM[i] * t) for i in range(3)))
    # 周りを暗くする（真ん中の楕円の外ほど暗い）
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).ellipse((-W * 0.25, -H * 0.1, W * 1.25, H * 1.1), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(120)).point(lambda p: int((255 - p) * 0.5))
    im = Image.composite(Image.new("RGB", (W, H), EDGE), im, mask)
    # 床の線。奥は細く暗く、手前は太く少し明るい。端は消えるようにぼかす
    lines = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ld = ImageDraw.Draw(lines)
    ld.line([(0, FAR_FLOOR_Y), (W, FAR_FLOOR_Y)], fill=FLOOR + (150,), width=2)
    ld.line([(0, NEAR_FLOOR_Y), (W, NEAR_FLOOR_Y)], fill=(78, 82, 100, 220), width=3)
    fade = Image.new("L", (W, 1))
    for x in range(W):
        edge = min(x, W - 1 - x) / 80.0
        fade.putpixel((x, 0), int(255 * min(1.0, edge)))
    fade = fade.resize((W, H))
    lines.putalpha(Image.composite(lines.getchannel("A"), Image.new("L", (W, H), 0), fade))
    im = im.convert("RGBA")
    im.alpha_composite(lines)
    return im


def limb(d, a, b, width):
    """丸い端の太い線（ピクトグラムの手足）。"""
    d.line([a, b], fill=WHITE, width=int(width))
    r = width / 2
    for x, y in (a, b):
        d.ellipse((x - r, y - r, x + r, y + r), fill=WHITE)


def build_walker(swing, knee_up):
    """右を向いて歩く人。swing は手足の開き（0〜1）。knee_up なら片足を揃え、もう片方の膝を前に上げる。"""
    w, h = 128 * S, 256 * S
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    u = h                       # 背の高さを 1 とした長さ
    cx = w / 2
    lift = 0.02 * u * (1 - swing)   # 足を揃えたときは体が少し上がる
    limb_w = 0.075 * u
    head_r = 0.085 * u
    head_y = 0.10 * u - lift
    neck = (cx, 0.21 * u - lift)
    hip = (cx, 0.56 * u - lift)
    shoulder = (cx, 0.27 * u - lift)
    foot_y = 0.965 * u
    d.ellipse((cx - head_r, head_y - head_r, cx + head_r, head_y + head_r), fill=WHITE)
    limb(d, neck, hip, limb_w * 1.25)
    # 腕は足と逆に振る
    hand_dx = 0.12 * u * swing
    limb(d, shoulder, (cx + hand_dx, 0.52 * u - lift), limb_w)
    limb(d, shoulder, (cx - hand_dx, 0.52 * u - lift), limb_w)
    if knee_up:
        limb(d, hip, (cx - 0.01 * u, foot_y), limb_w)               # 体を支える足
        knee = (cx + 0.09 * u, 0.74 * u - lift)
        limb(d, hip, knee, limb_w)                                   # 前に上げた膝
        limb(d, knee, (cx + 0.03 * u, 0.90 * u - lift), limb_w)
    else:
        foot_dx = 0.17 * u * swing
        limb(d, hip, (cx + foot_dx, foot_y), limb_w)
        limb(d, hip, (cx - foot_dx, foot_y), limb_w)
    return im.resize((128, 256), Image.LANCZOS)


def build_robot(name):
    """敵の絵の1コマ目（左上の 32×32）の形だけを、白い影にして 4 倍にする。"""
    sprite = Image.open(os.path.join(ENEMY_DIR, "Enemy_" + name + ".png")).convert("RGBA").crop((0, 0, 32, 32))
    alpha = sprite.getchannel("A").point(lambda p: 255 if p > 0 else 0)
    shadow = Image.new("RGBA", sprite.size, WHITE)
    shadow.putalpha(alpha)
    return shadow.resize((128, 128), Image.NEAREST)


def build_dust():
    im = Image.new("RGBA", (32, 32), (255, 255, 255, 0))
    mask = Image.new("L", (32, 32), 0)
    ImageDraw.Draw(mask).ellipse((8, 8, 24, 24), fill=255)
    im.putalpha(mask.filter(ImageFilter.GaussianBlur(3)))
    return im


def save(im, name):
    path = os.path.join(OUT_DIR, name)
    im.save(path)
    print("書き出した:", os.path.relpath(path, ROOT))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    save(build_backdrop(), "MenuBackdrop.png")
    poses = [(1.0, False), (0.5, False), (0.0, True), (0.5, False)]
    for i, (swing, knee_up) in enumerate(poses):
        save(build_walker(swing, knee_up), "MenuWalker_%d.png" % i)
    for name in ("Chaser", "Bomber", "Shooter"):
        save(build_robot(name), "MenuRobot_%s.png" % name)
    save(build_dust(), "MenuDust.png")


if __name__ == "__main__":
    main()
