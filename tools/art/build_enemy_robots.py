#!/usr/bin/env python3
"""仮の絵のままだった敵5体の絵を、0x72「16x16+ Robot Tileset」のロボットから作るスクリプト。

元の素材：https://0x72.itch.io/16x16-robot-tileset のファイル 0x72_16x16RobotTileset.v1.png（CC0、表記不要）
素材のファイルはリポジトリに入れない。落としたファイルの場所を引数で渡す。

書き出す先：Assets/_Project/Art/Characters/Enemies/Enemy_Robot<名前>.png（32×32 のコマを横に並べる）
  0〜3 待機（元の4コマ）／4〜11 歩き（元の8コマ。Spinner だけ4コマで 4〜7）／その次の2コマが攻撃、最後の4コマが倒れ
  .meta は Unity が作る（PixelArtImportPostprocessor が Point・圧縮なし・PPU 16 にする）。コマの切り分けは
  同じ名前の .meta がなければこのスクリプトが書く。

決まり（CLAUDE.md の文字ゼロのルールと意味の5色）
- シートの左上の見出しの字（IDLE・WALK）の所は使わない。使うのはロボットのコマだけ
- 体の灰はそのまま。差し色（目・ランプ）は意味の5色（赤・緑・黄・青・紫）を避け、白・桃・茶に塗り替える
- 灰の床に沈まないよう、外側に1pxの濃い縁を付ける
- 16×32 のロボットを縮めずに 32×32 の枠の真ん中・下寄せに置く。元の絵は右向き

使い方：python3 tools/art/build_enemy_robots.py <0x72_16x16RobotTileset.v1.png のパス>   （Pillow が要る）
"""
import os
import sys
import uuid
import random

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Characters", "Enemies")

CELL_W, CELL_H = 16, 32
IDLE_X, WALK_X, TOP_Y = 208, 288, 16
FRAME = 32

# 体の灰（元のまま残す色）
GREYS = {(0x82, 0x88, 0x84), (0x62, 0x62, 0x62), (0x51, 0x51, 0x51), (0x40, 0x40, 0x40)}

WHITE = ((244, 244, 240), (168, 170, 172))
PINK = ((250, 192, 206), (206, 146, 166))  # 暗い方も赤に見えないよう明るめにする
OUTLINE = (30, 30, 36, 255)  # 灰の体が灰の床に沈まないよう、外側に1pxの縁を付ける
BROWN = ((214, 168, 120), (138, 98, 70))

# 名前: (シートの行（0〜8）, 差し色（明るい・暗い）)
ROBOTS = {
    "BossA": (6, PINK),       # 背の高いロボ。見た目の表で2倍にする
    "Burner": (0, BROWN),     # 横にタンクを背負ったロボ（地面燃焼型）
    "Striker": (8, WHITE),    # 頭にアンテナのロボ（落雷型）
    "Spinner": (3, PINK),     # 丸い胴と多脚のロボ（ハンマー回転型）
    "Countdown": (5, WHITE),  # 小さくて目の大きいロボ（時間制限型）
}


def luminance(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]


def recolor(cell, accent):
    """灰以外の色を、明るさで差し色の明るい方・暗い方に置き換える。"""
    others = sorted({p[:3] for p in cell.getdata() if p[3] > 0 and p[:3] not in GREYS}, key=luminance)
    if not others:
        return cell
    mid = (luminance(others[0]) + luminance(others[-1])) / 2
    out = cell.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            p = px[x, y]
            if p[3] == 0 or p[:3] in GREYS:
                continue
            light, dark = accent
            c = light if (len(others) == 1 or luminance(p) >= mid) else dark
            px[x, y] = c + (p[3],)
    return out


def place(cell, dy=0):
    """16×32 のコマを 32×32 の枠の真ん中に置く（dy で下へずらす）。"""
    frame = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))
    frame.alpha_composite(cell, ((FRAME - CELL_W) // 2, dy))
    return outline(frame)


def outline(frame):
    """不透明な所の上下左右の透明な所を縁の色にする。"""
    out = frame.copy()
    src, px = frame.load(), out.load()
    for y in range(FRAME):
        for x in range(FRAME):
            if src[x, y][3]:
                continue
            if any(0 <= x + dx < FRAME and 0 <= y + dy < FRAME and src[x + dx, y + dy][3]
                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = OUTLINE
    return out


def shade(img, factor):
    out = img.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (int(r * factor), int(g * factor), int(b * factor), a)
    return out


def flash(cell, accent):
    """攻撃の構え：差し色を一段明るく（白寄りに）する。"""
    light = tuple(min(255, c + 40) for c in accent[0])
    out = cell.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            p = px[x, y]
            if p[3] and p[:3] in (accent[0], accent[1]):
                px[x, y] = light + (p[3],)
    return out


def squash(cell, ratio):
    """足元を基準に縦に潰す（倒れ）。"""
    bbox = cell.getbbox()
    h = max(1, int((bbox[3] - bbox[1]) * ratio))
    body = cell.crop((0, bbox[1], CELL_W, bbox[3])).resize((CELL_W, h), Image.NEAREST)
    out = Image.new("RGBA", (CELL_W, CELL_H), (0, 0, 0, 0))
    out.alpha_composite(body, (0, bbox[3] - h))
    return out


def build(sheet, row, accent):
    y = TOP_Y + CELL_H * row
    idle = [recolor(sheet.crop((IDLE_X + CELL_W * i, y, IDLE_X + CELL_W * (i + 1), y + CELL_H)), accent) for i in range(4)]
    walk = [recolor(sheet.crop((WALK_X + CELL_W * i, y, WALK_X + CELL_W * (i + 1), y + CELL_H)), accent) for i in range(8)]
    walk = [c for c in walk if c.getbbox()]  # 歩きが8コマに満たないロボ（Spinner は4コマ）は空のコマを使わない
    frames = [place(c) for c in idle] + [place(c) for c in walk]
    frames += [place(flash(idle[0], accent)), place(flash(idle[1], accent), dy=-1)]
    frames += [place(shade(idle[0], 0.85)), place(shade(squash(idle[0], 0.8), 0.7)),
               place(shade(squash(idle[0], 0.55), 0.55)), place(shade(squash(idle[0], 0.3), 0.45))]
    strip = Image.new("RGBA", (FRAME * len(frames), FRAME), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        strip.alpha_composite(f, (FRAME * i, 0))
    return strip, len(frames)


META_HEAD = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable:
{table}  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 2
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 16
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
{platforms}  spriteSheet:
    serializedVersion: 2
    sprites:
{sprites}    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: {sheet_id}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable:
{names}  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

PLATFORM = """  - serializedVersion: 4
    buildTarget: {target}
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: {compression}
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
"""

SPRITE = """    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {x}
        y: 0
        width: 32
        height: 32
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sprite_id}
      internalID: {internal_id}
      vertices: []
      indices:
      edges: []
      weights: []
"""


def write_meta(path, base, count, rng):
    names = [f"{base}_{i}" for i in range(count)]
    ids = [rng.randrange(-(2 ** 62), 2 ** 62) for _ in names]
    table = "".join(f"  - first:\n      213: {i}\n    second: {n}\n" for n, i in zip(names, ids))
    platforms = "".join(PLATFORM.format(target=t, compression=c) for t, c in
                        (("DefaultTexturePlatform", 0), ("Standalone", 0), ("Android", 0), ("iOS", 0)))
    sprites = "".join(SPRITE.format(name=n, x=FRAME * k, sprite_id=uuid.UUID(int=rng.getrandbits(128)).hex,
                                    internal_id=i) for k, (n, i) in enumerate(zip(names, ids)))
    name_table = "".join(f"      {n}: {i}\n" for n, i in sorted(zip(names, ids)))
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(META_HEAD.format(guid=uuid.UUID(int=rng.getrandbits(128)).hex, table=table, platforms=platforms,
                                 sprites=sprites, sheet_id=uuid.UUID(int=rng.getrandbits(128)).hex, names=name_table))


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    sheet = Image.open(sys.argv[1]).convert("RGBA")
    if sheet.size != (512, 512):
        sys.exit("0x72_16x16RobotTileset.v1.png（512×512）を渡してください")
    for name, (row, accent) in ROBOTS.items():
        base = f"Enemy_Robot{name}"
        png = os.path.join(OUT_DIR, base + ".png")
        strip, count = build(sheet, row, accent)
        strip.save(png)
        meta = png + ".meta"
        if not os.path.exists(meta):
            write_meta(meta, base, count, random.Random(base))  # 名前から決まる乱数で、作り直しても同じ ID にする
        print(png, count)


if __name__ == "__main__":
    main()
