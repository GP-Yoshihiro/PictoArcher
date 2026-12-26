#!/usr/bin/env python3
"""仮の UI アイコン（強化26枚と武器3種と ∞）を描き直すスクリプト。

アイコン担当の絵が届かなくても、そのまま出せる仮の絵にする。届いたら同じファイルに
上書きするだけで済むよう、ファイル名と大きさ（128×128）は変えない（.meta と GUID はそのまま）。

決まり（仕様書「強化」シートの「アイコンの絵」の列と、CLAUDE.md の文字ゼロのルール）
- 文字を描かない。形と色だけで見分ける
- 本体は白、縁取りは暗い色。色は意味のある所だけに使う
  （赤＝攻撃、緑＝回復、黄＝経験値、青＝氷、紫＝レア。毒はゲームの中の色に合わせたくすんだ黄土色）
- 6（弾が増える）は「自機＋向きの矢印」、11（死亡時の爆発）は「爆発＋│／─／◯」で、
  同じ本体に向きの印を重ねて作り分ける
- 「上がる」「下がる」は右下の小さな矢印のバッジにそろえる

使い方：python3 tools/art/build_ui_icons.py   （Pillow が要る）
"""
import math
import os

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
UI_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Placeholder", "UI")
SKILL_DIR = os.path.join(UI_DIR, "Skills")

SIZE = 128          # 書き出す大きさ
S = 4               # 大きく描いてから縮める倍率
OUTLINE = 5         # 縁取りの太さ（128 のときの px）

WHITE = (255, 255, 255, 255)
DARK = (24, 26, 36, 255)
GRAY = (150, 152, 160, 255)       # 敵（灰）と壁
LIGHT = (205, 208, 216, 255)
RED = (232, 64, 56, 255)          # 攻撃・炎
ORANGE = (255, 150, 60, 255)      # 炎と爆発の内側
GREEN = (72, 200, 96, 255)        # 回復
YELLOW = (255, 214, 64, 255)      # 経験値
BLUE = (80, 160, 255, 255)        # 氷
PURPLE = (170, 100, 240, 255)     # レア
POISON = (190, 165, 95, 255)      # 毒（StatusTint の毒に近い黄土色）


# ---------------------------------------------------------------- 描くための道具


def P(x, y):
    return (x * S, y * S)


class Layer:
    """1枚の層。層ごとに縁取りを付けて重ねるので、重なった絵どうしも見分けられる。"""

    def __init__(self):
        self.im = Image.new("RGBA", (SIZE * S, SIZE * S), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)

    def line(self, pts, w, color=WHITE):
        pts = [P(*p) for p in pts]
        self.d.line(pts, fill=color, width=int(w * S), joint="curve")
        r = w * S / 2
        for x, y in (pts[0], pts[-1]):
            self.d.ellipse((x - r, y - r, x + r, y + r), fill=color)

    def poly(self, pts, color=WHITE):
        self.d.polygon([P(*p) for p in pts], fill=color)

    def circle(self, cx, cy, r, color=WHITE):
        self.d.ellipse((P(cx - r, cy - r), P(cx + r, cy + r)), fill=color)

    def ring(self, cx, cy, r, w, color=WHITE):
        self.d.ellipse((P(cx - r, cy - r), P(cx + r, cy + r)), outline=color, width=int(w * S))

    def arc(self, cx, cy, r, start, end, w, color=WHITE):
        self.d.arc((P(cx - r, cy - r), P(cx + r, cy + r)), start, end, fill=color, width=int(w * S))

    def rrect(self, x0, y0, x1, y1, rad, color=WHITE):
        self.d.rounded_rectangle((P(x0, y0), P(x1, y1)), radius=rad * S, fill=color)

    def arrow(self, x0, y0, x1, y1, w=7, head=13, color=WHITE):
        """(x0, y0) から (x1, y1) への矢印。先は三角。"""
        ang = math.atan2(y1 - y0, x1 - x0)
        bx, by = x1 - math.cos(ang) * head * 0.8, y1 - math.sin(ang) * head * 0.8
        self.line([(x0, y0), (bx, by)], w, color)
        self.head(x1, y1, ang, head, color)

    def head(self, x, y, ang, size, color=WHITE):
        a, b = ang + math.radians(150), ang - math.radians(150)
        self.poly([(x, y), (x + math.cos(a) * size, y + math.sin(a) * size),
                   (x + math.cos(b) * size, y + math.sin(b) * size)], color)


def compose(layers):
    """層ごとに縁取りを付け、下から順に重ねて 128×128 に縮める。"""
    out = Image.new("RGBA", (SIZE * S, SIZE * S), (0, 0, 0, 0))
    k = OUTLINE * S
    for layer in layers:
        alpha = layer.im.getchannel("A").point(lambda v: 255 if v > 0 else 0)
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
    cx, cy = 101, 100
    if direction > 0:
        L.poly([(cx, cy - 22), (cx + 16, cy - 3), (cx + 7, cy - 3), (cx + 7, cy + 18),
                (cx - 7, cy + 18), (cx - 7, cy - 3), (cx - 16, cy - 3)])
    else:
        L.poly([(cx, cy + 20), (cx + 16, cy + 1), (cx + 7, cy + 1), (cx + 7, cy - 20),
                (cx - 7, cy - 20), (cx - 7, cy + 1), (cx - 16, cy + 1)])
    return L


def ship(L, cx, cy, s=1.0, color=WHITE):
    """自機（上向き）。丸い胴に、肩の張った矢じりの形。"""
    pts = [(0, -20), (16, 12), (8, 8), (0, 16), (-8, 8), (-16, 12)]
    L.poly([(cx + x * s, cy + y * s) for x, y in pts], color)


def rotated(layer, deg):
    layer.im = layer.im.rotate(deg, resample=Image.BICUBIC, center=(64 * S, 64 * S))
    return layer


def heart(L, cx, cy, s, color):
    L.circle(cx - 13 * s, cy - 8 * s, 15 * s, color)
    L.circle(cx + 13 * s, cy - 8 * s, 15 * s, color)
    L.poly([(cx - 27.5 * s, cy - 3 * s), (cx + 27.5 * s, cy - 3 * s), (cx, cy + 28 * s)], color)


def burst(L, cx, cy, r_out, r_in, n=8, color=ORANGE):
    pts = []
    for i in range(n * 2):
        r = r_out if i % 2 == 0 else r_in
        a = math.pi * i / n - math.pi / 2
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    L.poly(pts, color)


def enemy(L, cx, cy, r, color=GRAY):
    """敵（灰色の丸に目）。"""
    L.circle(cx, cy, r, color)
    L.circle(cx - r * 0.35, cy - r * 0.1, r * 0.18, DARK)
    L.circle(cx + r * 0.35, cy - r * 0.1, r * 0.18, DARK)


def explosion_body():
    """11（死亡時の爆発）の本体。左上に寄せた爆発。"""
    L = Layer()
    burst(L, 64, 64, 34, 20, 8, RED)
    burst(L, 64, 64, 22, 13, 8, ORANGE)
    L.circle(64, 64, 8, WHITE)
    return L


# ---------------------------------------------------------------- 強化のアイコン


def heal():
    a = Layer()
    heart(a, 58, 64, 1.45, GREEN)
    b = Layer()
    b.rrect(48, 40, 68, 88, 3)
    b.rrect(34, 54, 82, 74, 3)
    return [a, b]


def max_hp_up():
    a = Layer()
    heart(a, 56, 60, 1.45, GREEN)
    return [a, badge(+1)]


def sword(L, deg, color):
    """剣1本を (64, 64) を中心に deg 度回して L に重ねる。刃・つば・柄。"""
    one = Layer()
    one.poly([(64, 6), (73, 20), (73, 80), (55, 80), (55, 20)], color)
    one.rrect(40, 78, 88, 89, 5, color)
    one.rrect(58, 88, 70, 116, 4, color)
    rotated(one, deg)
    L.im = Image.alpha_composite(L.im, one.im)


def attack_up():
    # ⚔：交差した2本の剣
    a = Layer()
    sword(a, 40, RED)
    sword(a, -40, RED)
    return [a, badge(+1)]


def move_speed_up():
    a = Layer()
    # 足（横から見た靴）。かかとが左、つま先が右
    a.poly([(40, 30), (64, 30), (66, 58), (94, 66), (106, 76), (106, 90), (34, 90), (34, 60)])
    b = Layer()
    b.rrect(30, 88, 110, 100, 5, GRAY)   # 靴底
    c = Layer()
    for y, x0 in ((44, 6), (62, 2), (80, 6)):
        c.line([(x0, y), (x0 + 18, y)], 6)
    return [a, b, c, badge(+1)]


def bullet(L, x, y, length, h, color):
    """右向きの弾。丸い尻と、とがった先。(x, y) は先の位置。"""
    L.rrect(x - length, y - h / 2, x - h * 0.6, y + h / 2, h / 2, color)
    L.poly([(x - h * 0.9, y - h / 2), (x, y), (x - h * 0.9, y + h / 2)], color)


def attack_speed_up():
    # 連射：同じ向きに間をつめて続く赤い弾3つと、うしろの速さの線。右下に「上がる」のバッジ
    a = Layer()
    for x, y in ((118, 30), (92, 56), (66, 82)):
        bullet(a, x, y, 34, 20, RED)
    b = Layer()
    for x, y in ((118, 30), (92, 56), (66, 82)):
        b.line([(x - 58, y), (x - 44, y)], 6)
    return [b, a, badge(+1)]


def front_shot():
    a = Layer()
    ship(a, 64, 92, 1.3)
    b = Layer()
    b.arrow(50, 64, 50, 14)
    b.arrow(78, 64, 78, 14)
    return [b, a]


def diagonal_shot():
    a = Layer()
    ship(a, 64, 86, 1.3)
    b = Layer()
    b.arrow(52, 62, 18, 22)
    b.arrow(76, 62, 110, 22)
    return [b, a]


def side_shot():
    a = Layer()
    ship(a, 64, 64, 1.3)
    b = Layer()
    b.arrow(46, 64, 10, 64)
    b.arrow(82, 64, 118, 64)
    return [b, a]


def rear_shot():
    a = Layer()
    ship(a, 64, 46, 1.3)
    b = Layer()
    b.arrow(64, 70, 64, 118)
    return [b, a]


def multi_shot():
    a = Layer()
    ship(a, 64, 98, 1.2)
    b = Layer()
    # 同じ向きに続く弾（矢じりが3つ縦に並ぶ）
    for y in (16, 38, 60):
        b.head(64, y, -math.pi / 2, 20)
    return [b, a]


def wall_bounce():
    a = Layer()
    a.rrect(100, 10, 116, 118, 3, GRAY)  # 壁
    b = Layer()
    # 壁に当たって跳ね返る弾の道すじ
    b.line([(14, 108), (92, 64)], 8)
    b.arrow(92, 64, 22, 22, 8, 22)
    return [a, b]


def enemy_bounce():
    a = Layer()
    enemy(a, 34, 40, 15)
    enemy(a, 94, 92, 15)
    b = Layer()
    # 折れ線：左下から上の敵に当たり、右下の敵へ
    b.line([(12, 104), (34, 58)], 6)
    b.arrow(46, 46, 80, 82, 6, 16)
    c = Layer()
    c.rrect(6, 98, 24, 116, 9)  # 弾
    return [a, b, c]


def shield_half(left, color=GRAY):
    """盾（上が平らで下がとがった形）の左か右の半分。割れ目はぎざぎざで、外へ傾けて開く。"""
    L = Layer()
    crack = [(64, 30), (58, 46), (68, 60), (58, 76), (66, 92), (64, 116)]
    if left:
        pts = [(24, 30)] + crack + [(40, 100), (24, 70)]
    else:
        pts = [(104, 30), (104, 70), (88, 100)] + crack[::-1]
    dx = -10 if left else 10
    L.poly([(x + dx, y) for x, y in pts], color)
    # 割れて外へ開く（下のとがった所を軸に、左は左へ、右は右へ傾ける）
    L.im = L.im.rotate(8 if left else -8, resample=Image.BICUBIC, center=((64 + dx) * S, 116 * S))
    return L


def pierce():
    # 盾を割って突き抜ける矢印（灰色の盾が左右に割れ、割れ目を白い矢印が下から上へ通る）
    c = Layer()
    for x, y, r in ((22, 20, 5), (106, 22, 4), (44, 10, 3), (86, 8, 3)):   # 割れたかけら
        c.circle(x, y, r, LIGHT)
    d = Layer()
    d.arrow(64, 124, 64, 8, 10, 28)
    return [shield_half(True), shield_half(False), c, d]


def fire():
    a = Layer()
    a.poly([(64, 8), (88, 40), (100, 72), (92, 100), (64, 118), (36, 100), (28, 72), (44, 48),
            (52, 64), (56, 36)], RED)
    b = Layer()
    b.poly([(64, 54), (78, 74), (80, 96), (64, 108), (48, 96), (50, 76)], ORANGE)
    return [a, b]


def ice():
    a = Layer()
    for i in range(6):
        ang = math.radians(90 + 60 * i)
        ex, ey = 64 + math.cos(ang) * 50, 64 + math.sin(ang) * 50
        a.line([(64, 64), (ex, ey)], 8, BLUE)
        for t in (0.55,):
            mx, my = 64 + math.cos(ang) * 50 * t, 64 + math.sin(ang) * 50 * t
            for da in (40, -40):
                ba = ang + math.radians(da)
                a.line([(mx, my), (mx + math.cos(ba) * 18, my + math.sin(ba) * 18)], 7, BLUE)
    return [a]


def drop(L, cx, cy, r, color):
    """水のしずく（上がとがった丸）。(cx, cy) は丸の中心。"""
    L.circle(cx, cy, r, color)
    L.poly([(cx - r * 0.87, cy - r * 0.5), (cx, cy - r * 2.1), (cx + r * 0.87, cy - r * 0.5)], color)


def lightning():
    # 感電：水のしずく×雷。しずくは色の意味（青＝氷）とまぎれないよう明るい灰、雷は白
    a = Layer()
    drop(a, 50, 82, 32, LIGHT)
    b = Layer()
    drop(b, 104, 112, 9, LIGHT)
    c = Layer()
    c.poly([(92, 4), (58, 58), (80, 58), (62, 122), (112, 46), (88, 46), (106, 4)])
    return [a, b, c]


def poison():
    a = Layer()
    # しずく
    a.poly([(54, 10), (80, 56), (28, 56)], POISON)
    a.circle(54, 74, 28, POISON)
    b = Layer()
    b.circle(96, 36, 10, POISON)
    b.circle(104, 70, 7, POISON)
    c = Layer()
    c.circle(44, 74, 7, WHITE)  # つや
    return [a, b, c]


def area_up():
    a = Layer()
    a.ring(58, 60, 40, 9)
    a.circle(58, 60, 12)
    return [a, badge(+1)]


def shrink():
    a = Layer()
    # 元の大きさ（点線の形）と、小さくなった自機
    big = [(0, -20), (16, 12), (8, 8), (0, 16), (-8, 8), (-16, 12), (0, -20)]
    pts = [(56 + x * 2.4, 60 + y * 2.4) for x, y in big]
    for i in range(len(pts) - 1):
        (x0, y0), (x1, y1) = pts[i], pts[i + 1]
        for t0 in (0.0, 0.5):
            t1 = t0 + 0.3
            a.line([(x0 + (x1 - x0) * t0, y0 + (y1 - y0) * t0), (x0 + (x1 - x0) * t1, y0 + (y1 - y0) * t1)],
                   5, LIGHT)
    b = Layer()
    ship(b, 56, 62, 1.0)
    return [a, b, badge(-1)]


def death_blast_vertical():
    m = Layer()
    m.arrow(64, 50, 64, 8, 9, 18)
    m.arrow(64, 78, 64, 120, 9, 18)
    return [m, explosion_body()]


def death_blast_horizontal():
    m = Layer()
    m.arrow(50, 64, 8, 64, 9, 18)
    m.arrow(78, 64, 120, 64, 9, 18)
    return [m, explosion_body()]


def death_blast_ring():
    m = Layer()
    m.ring(64, 64, 54, 9)
    return [m, explosion_body()]


def death_pull():
    a = Layer()
    # 渦（中心へ巻き込む線）
    pts = []
    for i in range(90):
        t = i / 89
        ang = t * math.pi * 3.2
        r = 50 * (1 - t) + 4
        pts.append((64 + math.cos(ang) * r, 64 + math.sin(ang) * r))
    a.line(pts, 7)
    return [a]


def exp_gain_up():
    a = Layer()
    for cx, cy, r in ((40, 44, 18), (74, 34, 13), (52, 82, 14)):
        a.poly([(cx, cy - r), (cx + r * 0.75, cy), (cx, cy + r), (cx - r * 0.75, cy)], YELLOW)
    return [a, badge(+1)]


def orbiter():
    a = Layer()
    a.ring(64, 64, 44, 4, LIGHT)
    b = Layer()
    ship(b, 64, 66, 1.1)
    c = Layer()
    # 周りを回る小型機（小さな菱形）
    for ang in (-40, 140):
        r = math.radians(ang)
        cx, cy = 64 + math.cos(r) * 44, 64 + math.sin(r) * 44
        c.poly([(cx, cy - 13), (cx + 10, cy), (cx, cy + 13), (cx - 10, cy)])
    return [a, b, c]


def wildcard():
    a = Layer()
    a.poly([(64, 8), (76, 52), (120, 64), (76, 76), (64, 120), (52, 76), (8, 64), (52, 52)], PURPLE)
    b = Layer()
    b.poly([(100, 14), (104, 26), (116, 30), (104, 34), (100, 46), (96, 34), (84, 30), (96, 26)], PURPLE)
    return [a, b]


SKILLS = {
    "Heal": heal, "MaxHpUp": max_hp_up, "AttackUp": attack_up, "MoveSpeedUp": move_speed_up,
    "AttackSpeedUp": attack_speed_up, "FrontShot": front_shot, "DiagonalShot": diagonal_shot,
    "SideShot": side_shot, "RearShot": rear_shot, "MultiShot": multi_shot, "WallBounce": wall_bounce,
    "EnemyBounce": enemy_bounce, "Pierce": pierce, "Fire": fire, "Ice": ice, "Lightning": lightning,
    "Poison": poison, "AreaUp": area_up, "Shrink": shrink, "DeathBlastVertical": death_blast_vertical,
    "DeathBlastHorizontal": death_blast_horizontal, "DeathBlastRing": death_blast_ring,
    "DeathPull": death_pull, "ExpGainUp": exp_gain_up, "Orbiter": orbiter, "Wildcard": wildcard,
}


# ---------------------------------------------------------------- 武器のアイコン（右上を向く）


def weapon_gun():
    a = Layer()
    # 拳銃：銃身と握り（L字）
    a.rrect(20, 40, 108, 62, 5)
    a.poly([(30, 56), (58, 56), (52, 104), (24, 104)])
    a.rrect(56, 60, 72, 76, 4)
    b = Layer()
    b.rrect(100, 44, 112, 58, 3, LIGHT)
    return [rotated(a, 20), rotated(b, 20)]


def weapon_laser():
    a = Layer()
    # 光線銃：短い本体と握り、先から太い光の線
    a.rrect(10, 44, 58, 70, 8)
    a.poly([(18, 66), (36, 66), (32, 94), (14, 94)])
    a.rrect(56, 48, 66, 66, 3, LIGHT)
    b = Layer()
    b.rrect(64, 46, 126, 68, 11, LIGHT)
    c = Layer()
    c.rrect(64, 52, 126, 62, 5)
    return [rotated(b, 25), rotated(c, 25), rotated(a, 25)]


def weapon_launcher():
    a = Layer()
    # 肩にかつぐ太い筒。後ろが広がり、下に握り
    a.rrect(16, 42, 92, 80, 8)
    a.poly([(4, 34), (22, 44), (22, 78), (4, 88)], LIGHT)
    a.rrect(40, 78, 54, 100, 3)
    b = Layer()
    # 先から出ている弾頭
    b.rrect(88, 48, 106, 74, 3, LIGHT)
    b.poly([(104, 46), (124, 61), (104, 76)], LIGHT)
    return [rotated(a, 25), rotated(b, 25)]


WEAPONS = {"WeaponGun": weapon_gun, "WeaponLaser": weapon_laser, "WeaponLauncher": weapon_launcher}


# ---------------------------------------------------------------- ほかの UI のアイコン


def endless():
    """∞（エンドレス。ウェーブ 50 のあと）。横に寝た 8 の字の太い線。"""
    L = Layer()
    # レムニスケート（∞ の曲線）。横 100px ほどに収め、細かく丸を並べて太い線にする（つなぎ目にとがりが出ないように）
    for i in range(720):
        t = 2 * math.pi * i / 720
        d = 1 + math.sin(t) ** 2
        L.circle(64 + 48 * math.cos(t) / d, 64 + 48 * math.sin(t) * math.cos(t) / d, 8)
    return [L]


OTHERS = {"Endless": endless}


def main():
    for name, build in SKILLS.items():
        path = os.path.join(SKILL_DIR, name + ".png")
        assert os.path.exists(path), path
        compose(build()).save(path)
    for name, build in WEAPONS.items():
        path = os.path.join(UI_DIR, name + ".png")
        assert os.path.exists(path), path
        compose(build()).save(path)
    for name, build in OTHERS.items():
        compose(build()).save(os.path.join(UI_DIR, name + ".png"))
    print("書き出した: 強化 {} 枚、武器 {} 枚、ほか {} 枚".format(len(SKILLS), len(WEAPONS), len(OTHERS)))


if __name__ == "__main__":
    main()
