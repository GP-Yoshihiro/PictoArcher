#!/usr/bin/env python3
"""戦いのフィールド（床・壁・ネオンの線・障害物3つ）の絵を、Industrial Tileset - Free の工場のタイルから作るスクリプト。

元の素材：Atomic Realm「Industrial Tileset - Free」v1.1.0（Unity Asset Store、標準 Unity Asset Store EULA、表記は不要）
  https://assetstore.unity.com/packages/2d/environments/industrial-tileset-free-418542
素材のファイルはリポジトリに入れない。Unity の Package Manager（My Assets）でダウンロードすると
  ~/Library/Unity/Asset Store-5.x/Atomic Realm/Textures Materials2D Isometric Tiles/Industrial Tileset - Free.unitypackage
に置かれる。これを別のフォルダに展開し、Sprites/32p/A_Factory/ の次の2枚を引数で渡す。
  1_Industrial_Tileset_1.png             前景（壁と障害物の元）
  2_Industrial_Tileset_1_Background.png  背景の層（床の元）

書き出す先：Assets/_Project/Art/Tiles/（--out で変えられる）
  Field_Floor.png       64×128  背景の層の (128,0,192,128) を灰色に直し、暗くしたもの
  Field_Wall.png        64×128  前景の (128,0,192,128) を、明るさを保ったまま灰色に直したもの
  Field_Neon.png        1×1     青緑のネオンの線 (40,215,190)
  Obstacle_Container.png  32×32  前景 (128,32,160,64)
  Obstacle_MachineBox.png 32×32  前景 (160,64,192,96)
  Obstacle_Pillar.png     16×32  前景 (96,48,112,80)
  障害物も明るさを保ったまま灰色に直し、外周 1px を明るい灰 (150,154,162)、上の縁の1つ内側の行を青緑にし、
  透明な画素を残さない。
  前景の絵はわずかに青・紫に寄った灰で、紺の画素もあるので、壁と障害物も灰色に直す（意味の青・紫に見せない）。
.meta は Unity が作る（PixelArtImportPostprocessor が Point・圧縮なし・PPU 16 にする）。
床と壁の 16×16 への切り分けは、エディタのメニュー PictoArcher/Field/Rebuild Field Tiles が行う。

決まり（CLAUDE.md の文字ゼロのルールと意味の5色）
- 素材に字はない（取り込む前に目で確かめた）。切り出す所も字のない所だけ
- 照明・フィールドに意味の5色（赤・緑・黄・青・紫）を使わない。使うのは灰と青緑 (40,215,190) だけ
- 最後に、灰（R・G・B の差が 12 以下）と青緑のほかの画素を数え、0 でなければ終了コード 1

使い方：python3 tools/art/build_field_art.py <前景の PNG> <背景の層の PNG> [--out <フォルダ>]   （Pillow が要る）
"""
import argparse
import os
import sys

from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
DEFAULT_OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Tiles")

NEON = (40, 215, 190)
EDGE = (150, 154, 162)
GREY_TOLERANCE = 12

BLOCK = (128, 0, 192, 128)
FLOOR_LOW, FLOOR_HIGH = 0.06, 0.26
FLOOR_TINT = (0.97, 0.98, 1.03)
NEUTRAL = (1.0, 1.0, 1.0)
OBSTACLES = {
    "Obstacle_Container.png": (128, 32, 160, 64),
    "Obstacle_MachineBox.png": (160, 64, 192, 96),
    "Obstacle_Pillar.png": (96, 48, 112, 80),
}


def to_grey(image, low, high, tint):
    """明るさだけを残した灰にし、low〜high の範囲に収める。透明な所はそのまま。"""
    out = image.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            v = low + (high - low) * (0.3 * r + 0.59 * g + 0.11 * b) / 255.0
            px[x, y] = tuple(min(255, int(255 * v * t)) for t in tint) + (255,)
    return out


def obstacle(image):
    """外周を明るい灰、上の縁の1つ内側の行を青緑にし、透明な画素をなくす。"""
    out = image.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, _ = px[x, y]
            px[x, y] = (r, g, b, 255)
    draw = ImageDraw.Draw(out)
    draw.rectangle((0, 0, out.width - 1, out.height - 1), outline=EDGE + (255,))
    draw.line((1, 1, out.width - 2, 1), fill=NEON + (255,))
    return out


def stray_pixels(image):
    """灰と青緑のほかの色の画素の数（透明な所は数えない）。"""
    count = 0
    for r, g, b, a in image.getdata():
        if a == 0 or (r, g, b) == NEON:
            continue
        if max(r, g, b) - min(r, g, b) > GREY_TOLERANCE:
            count += 1
    return count


def main():
    parser = argparse.ArgumentParser(description="戦いのフィールドの絵を工場のタイルから作る")
    parser.add_argument("foreground", help="1_Industrial_Tileset_1.png のパス")
    parser.add_argument("background", help="2_Industrial_Tileset_1_Background.png のパス")
    parser.add_argument("--out", default=DEFAULT_OUT, help="書き出すフォルダ")
    args = parser.parse_args()

    foreground = Image.open(args.foreground).convert("RGBA")
    background = Image.open(args.background).convert("RGBA")

    images = {
        "Field_Floor.png": to_grey(background.crop(BLOCK), FLOOR_LOW, FLOOR_HIGH, FLOOR_TINT),
        "Field_Wall.png": to_grey(foreground.crop(BLOCK), 0.0, 1.0, NEUTRAL),
        "Field_Neon.png": Image.new("RGBA", (1, 1), NEON + (255,)),
    }
    for name, box in OBSTACLES.items():
        images[name] = obstacle(to_grey(foreground.crop(box), 0.0, 1.0, NEUTRAL))

    os.makedirs(args.out, exist_ok=True)
    stray = 0
    for name, image in images.items():
        image.save(os.path.join(args.out, name))
        stray += stray_pixels(image)
        print("wrote %s %dx%d" % (name, image.width, image.height))

    print("灰と青緑のほかの画素 %d" % stray)
    return 0 if stray == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
