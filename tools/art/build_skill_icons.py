#!/usr/bin/env python3
"""強化26枚のアイコンを、Asset Store の素材から組み立てて書き出すスクリプト。

素材：Rasterloom「60 Free Game UI Icons - SVG, PNG & Tintable Sprites」（Asset Store 407082）。
白い線の絵（256×256、24 マスの格子に太さ 2 の線）を、意味の色に塗って組み合わせる。
素材にない形（矢印、自機、壁、雪の結晶、渦など）は、同じ太さ・丸い端の線で描き足す。

素材のファイルはリポジトリに入れない（ライセンスで、ファイルそのものを配るのが禁じられている）。
このスクリプトは、Unity の Package Manager でダウンロードした .unitypackage を、
展開せずに読む（置き場所は下の PACKAGE。違う所にあるときは引数で渡す）。

決まり（仕様書「強化」シートの「アイコンの絵」の列と、CLAUDE.md の文字ゼロのルール）
- 文字を描かない。形と色だけで見分ける
- 線は白、縁取りは暗い色。色は意味のある所だけに使う
  （赤＝攻撃、緑＝回復、黄＝経験値、青＝氷、紫＝レア。毒はゲームの中の色に合わせたくすんだ黄土色）
- 敵は灰色のどくろ、自機は線の矢じり
- 「上がる」「下がる」は右下の小さな矢印のバッジにそろえる

書き出す所：Assets/_Project/Art/UI/Skills/<名前>.png（128×128。.meta はそのまま）
使い方：python3 tools/art/build_skill_icons.py [.unitypackage の場所]   （Pillow が要る）
"""
import io
import math
import os
import sys
import tarfile

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SKILL_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "UI", "Skills")
PACKAGE = os.path.expanduser(
    "~/Library/Unity/Asset Store-5.x/Rasterloom/Textures MaterialsIcons UI/"
    "60 Free Game UI Icons - SVG PNG Tintable Sprites.unitypackage")
WHITE_DIR = "Assets/Rasterloom/FreeIconSampler/Textures/White/"

SIZE = 128          # 書き出す大きさ
S = 4               # 大きく描いてから縮める倍率
OUTLINE = 4         # 縁取りの太さ（128 のときの px）
W = 128 * 2 / 24    # 素材を 128 に広げたときの線の太さ

WHITE = (255, 255, 255, 255)
DARK = (24, 26, 36, 255)
GRAY = (165, 168, 176, 255)       # 敵（灰）と壁
RED = (238, 72, 60, 255)          # 攻撃・炎
GREEN = (80, 206, 104, 255)       # 回復
YELLOW = (255, 214, 64, 255)      # 経験値
BLUE = (90, 168, 255, 255)        # 氷
PURPLE = (178, 110, 245, 255)     # レア
POISON = (196, 172, 100, 255)     # 毒（StatusTint の毒に近い黄土色）


# ---------------------------------------------------------------- 素材を読む


def load_pack(path):
    """.unitypackage（tar.gz）から、白い絵の PNG を {名前: 画像} で読む。展開はしない。"""
    with tarfile.open(path, "r:gz") as tar:
        names, blobs = {}, {}
        for m in tar.getmembers():
            if not m.isfile():
                continue
            guid, leaf = os.path.split(m.name)
            if leaf == "pathname":
                names[guid] = tar.extractfile(m).read().decode("utf-8").splitlines()[0]
            elif leaf == "asset":
                blobs[guid] = tar.extractfile(m).read()
    icons = {}
    for guid, p in names.items():
        if p.startswith(WHITE_DIR) and p.endswith(".png") and guid in blobs:
            key = os.path.basename(p)[2:-4]          # T_heart.png → heart
            icons[key] = Image.open(io.BytesIO(blobs[guid])).convert("RGBA")
    return icons


PACK = {}

# このスクリプトが使う素材の絵の名前（素材の版が変わって無くなったら、名前つきで止める）
USED = ("crossroads", "dye", "fire", "gun", "heart", "kick", "lightning", "skull", "sword", "wand")


# ---------------------------------------------------------------- 描くための道具


def P(x, y):
    return (x * S, y * S)


class Layer:
    """1枚の層。層ごとに縁取りを付けて重ねるので、重なった絵どうしも見分けられる。"""

    def __init__(self):
        self.im = Image.new("RGBA", (SIZE * S, SIZE * S), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)

    def icon(self, name, cx, cy, size, color=WHITE):
        """素材の絵 name を、幅 size（128 のときの px）で (cx, cy) を中心に置く。"""
        src = PACK[name]
        px = int(size * S)
        a = src.getchannel("A").resize((px, px), Image.LANCZOS)
        tile = Image.new("RGBA", (px, px), color)
        tile.putalpha(a)
        self.im.alpha_composite(tile, (int(cx * S - px / 2), int(cy * S - px / 2)))

    def line(self, pts, w=W, color=WHITE):
        """端が丸い折れ線（素材の線と同じ形）。"""
        pts = [P(*p) for p in pts]
        self.d.line(pts, fill=color, width=int(w * S), joint="curve")
        r = w * S / 2
        for x, y in pts:
            self.d.ellipse((x - r, y - r, x + r, y + r), fill=color)

    def ring(self, cx, cy, r, w=W, color=WHITE):
        self.d.ellipse((P(cx - r, cy - r), P(cx + r, cy + r)), outline=color, width=int(w * S))

    def dot(self, cx, cy, r, color=WHITE):
        self.d.ellipse((P(cx - r, cy - r), P(cx + r, cy + r)), fill=color)

    def arrow(self, x0, y0, x1, y1, head=14, w=W, color=WHITE):
        """(x0, y0) から (x1, y1) への矢印。先は素材の矢印と同じ「く」の字の線。"""
        ang = math.atan2(y1 - y0, x1 - x0)
        self.line([(x0, y0), (x1, y1)], w, color)
        for side in (1, -1):
            a = ang + math.pi - side * math.radians(42)
            self.line([(x1, y1), (x1 + math.cos(a) * head, y1 + math.sin(a) * head)], w, color)

    def ship(self, cx, cy, s=1.0, w=W, color=WHITE):
        """自機（上向きの矢じり）を線で描く。"""
        pts = [(0, -18), (15, 14), (0, 6), (-15, 14), (0, -18)]
        self.line([(cx + x * s, cy + y * s) for x, y in pts], w, color)


def compose(layers):
    """層ごとに縁取りを付け、下から順に重ねて 128×128 に縮める。"""
    out = Image.new("RGBA", (SIZE * S, SIZE * S), (0, 0, 0, 0))
    k = OUTLINE * S
    for layer in layers:
        alpha = layer.im.getchannel("A").point(lambda v: 255 if v > 40 else 0)
        grown = alpha
        step = 9
        for _ in range(max(1, k // (step // 2))):
            grown = grown.filter(ImageFilter.MaxFilter(step))
        edge = Image.new("RGBA", out.size, DARK)
        edge.putalpha(grown)
        out = Image.alpha_composite(out, edge)
        out = Image.alpha_composite(out, layer.im)
    return out.resize((SIZE, SIZE), Image.LANCZOS)


# ---------------------------------------------------------------- 共通の部品


def badge(direction):
    """右下の「上がる／下がる」の矢印のバッジ。"""
    L = Layer()
    if direction > 0:
        L.arrow(104, 122, 104, 84, head=13, w=9)
    else:
        L.arrow(104, 82, 104, 120, head=13, w=9)
    return L


def main_icon(name, color, size=104, cx=58, cy=56):
    """バッジと並べるときの、左上に寄せた本体。"""
    L = Layer()
    L.icon(name, cx, cy, size, color)
    return L


def skull(L, cx, cy, size=56):
    """敵（灰色のどくろ）。"""
    L.icon("skull", cx, cy, size, GRAY)


# ---------------------------------------------------------------- 強化のアイコン


def heal():
    a = Layer()
    a.icon("heart", 64, 66, 124, GREEN)
    b = Layer()
    b.icon("crossroads", 64, 62, 58, WHITE)
    return [a, b]


def max_hp_up():
    return [main_icon("heart", GREEN), badge(1)]


def attack_up():
    return [main_icon("sword", RED), badge(1)]


def move_speed_up():
    a = Layer()
    a.icon("kick", 56, 56, 104, WHITE)
    return [a, badge(1)]


def attack_speed_up():
    return [main_icon("gun", RED), badge(1)]


def front_shot():
    a = Layer()
    a.ship(64, 98, 1.1)
    b = Layer()
    b.arrow(44, 66, 44, 14)
    b.arrow(84, 66, 84, 14)
    return [a, b]


def diagonal_shot():
    a = Layer()
    a.ship(64, 92, 1.1)
    b = Layer()
    b.arrow(46, 58, 16, 22)
    b.arrow(82, 58, 112, 22)
    return [a, b]


def side_shot():
    a = Layer()
    a.ship(64, 66, 1.1)
    b = Layer()
    b.arrow(36, 66, 8, 66)
    b.arrow(92, 66, 120, 66)
    return [a, b]


def rear_shot():
    a = Layer()
    a.ship(64, 34, 1.1)
    b = Layer()
    b.arrow(64, 66, 64, 118)
    return [a, b]


def multi_shot():
    a = Layer()
    a.ship(64, 100, 1.0)
    b = Layer()
    b.line([(64, 70), (64, 58)])
    b.line([(64, 44), (64, 32)])
    b.arrow(64, 20, 64, 8, head=14)
    return [a, b]


def wall_bounce():
    a = Layer()
    a.line([(112, 10), (112, 118)], w=12, color=GRAY)
    b = Layer()
    b.line([(20, 112), (96, 64)])
    b.arrow(96, 64, 24, 18)
    return [a, b]


def enemy_bounce():
    a = Layer()
    skull(a, 92, 92, 66)
    skull(a, 32, 30, 60)
    b = Layer()
    b.line([(10, 122), (64, 96)])
    b.arrow(64, 96, 100, 30, head=13)
    return [a, b]


def pierce():
    a = Layer()
    skull(a, 64, 74, 76)
    b = Layer()
    b.line([(64, 124), (64, 112)])
    b.arrow(64, 36, 64, 6, head=14)
    return [a, b]


def fire():
    a = Layer()
    a.icon("fire", 64, 64, 128, RED)
    return [a]


def ice():
    a = Layer()
    cx, cy, r = 64, 64, 50
    for k in range(3):
        ang = math.radians(90 + k * 60)
        dx, dy = math.cos(ang) * r, math.sin(ang) * r
        a.line([(cx - dx, cy - dy), (cx + dx, cy + dy)], color=BLUE)
    for k in range(6):
        ang = math.radians(90 + k * 60)
        mx, my = cx + math.cos(ang) * r * 0.62, cy + math.sin(ang) * r * 0.62
        for side in (1, -1):
            b = ang + side * math.radians(45)
            a.line([(mx, my), (mx + math.cos(b) * 18, my + math.sin(b) * 18)], color=BLUE)
    return [a]


def lightning():
    a = Layer()
    a.icon("lightning", 64, 64, 128, WHITE)
    return [a]


def poison():
    a = Layer()
    a.icon("dye", 54, 62, 112, POISON)
    b = Layer()
    b.ring(106, 98, 9, w=8, color=POISON)
    b.ring(104, 64, 6, w=7, color=POISON)
    return [a, b]


def area_up():
    a = Layer()
    a.ring(56, 56, 42)
    a.dot(56, 56, 9)
    return [a, badge(1)]


def shrink():
    a = Layer()
    a.ship(54, 58, 1.8)
    return [a, badge(-1)]


def death_blast_vertical():
    a = Layer()
    skull(a, 64, 64, 80)
    b = Layer()
    b.arrow(64, 26, 64, 4, head=13, color=RED)
    b.arrow(64, 102, 64, 124, head=13, color=RED)
    return [a, b]


def death_blast_horizontal():
    a = Layer()
    skull(a, 64, 64, 80)
    b = Layer()
    b.arrow(26, 64, 4, 64, head=13, color=RED)
    b.arrow(102, 64, 124, 64, head=13, color=RED)
    return [a, b]


def death_blast_ring():
    a = Layer()
    a.ring(64, 64, 56, color=RED)
    b = Layer()
    skull(b, 64, 64, 76)
    return [a, b]


def death_pull():
    a = Layer()
    pts = []
    for i in range(80):
        t = i / 79 * 2.6 * math.pi
        r = 8 + t * 6.0
        pts.append((64 + math.cos(t) * r, 64 + math.sin(t) * r))
    a.line(pts)
    return [a]


def exp_gain_up():
    a = Layer()
    for cx, cy, r in ((50, 62, 44), (98, 22, 16)):
        a.line([(cx, cy - r), (cx + r * 0.72, cy), (cx, cy + r), (cx - r * 0.72, cy), (cx, cy - r)],
               color=YELLOW)
    return [a, badge(1)]


def orbiter():
    a = Layer()
    a.ring(64, 64, 50, w=7)
    b = Layer()
    b.ship(64, 66, 0.95)
    c = Layer()
    c.dot(99, 29, 13)
    return [a, b, c]


def wildcard():
    a = Layer()
    a.icon("wand", 64, 64, 128, PURPLE)
    return [a]


SKILLS = {
    "Heal": heal, "MaxHpUp": max_hp_up, "AttackUp": attack_up, "MoveSpeedUp": move_speed_up,
    "AttackSpeedUp": attack_speed_up, "FrontShot": front_shot, "DiagonalShot": diagonal_shot,
    "SideShot": side_shot, "RearShot": rear_shot, "MultiShot": multi_shot, "WallBounce": wall_bounce,
    "EnemyBounce": enemy_bounce, "Pierce": pierce, "Fire": fire, "Ice": ice, "Lightning": lightning,
    "Poison": poison, "AreaUp": area_up, "Shrink": shrink, "DeathBlastVertical": death_blast_vertical,
    "DeathBlastHorizontal": death_blast_horizontal, "DeathBlastRing": death_blast_ring,
    "DeathPull": death_pull, "ExpGainUp": exp_gain_up, "Orbiter": orbiter, "Wildcard": wildcard,
}


def main():
    package = sys.argv[1] if len(sys.argv) > 1 else PACKAGE
    if not os.path.exists(package):
        sys.exit("素材が見つからない: {}\nPackage Manager の My Assets でダウンロードしてから流す".format(package))
    PACK.update(load_pack(package))
    missing = [n for n in USED if n not in PACK]
    if missing:
        sys.exit("素材に次の絵がない（素材の版が違う？）: {}".format(", ".join(missing)))
    out_dir = sys.argv[2] if len(sys.argv) > 2 else SKILL_DIR
    os.makedirs(out_dir, exist_ok=True)
    for name, build in SKILLS.items():
        compose(build()).save(os.path.join(out_dir, name + ".png"))
    print("書き出した: 強化 {} 枚（{}）".format(len(SKILLS), out_dir))


if __name__ == "__main__":
    main()
