#!/usr/bin/env python3
"""キャラの足元の影と縁取り（オーラ）の絵（#161、設計書 §5・§11）を書き出す。

- CharacterAura.png：48×48。真ん中から外へ滑らかに透明になる丸（縁取り）。
- CharacterShadow.png：32×12。縁をぼかした横長の楕円（影）。

どちらも白で描き、SpriteRenderer の色（CharacterAuraSettings）で色と濃さを付ける。
ぼかしは絵に描き込む（16 PPU、Point）。体のドット絵はにじまない。

書き出す所：Assets/_Project/Art/Effects/<名前>.png。
.meta は、同じ名前の .meta がなければこのスクリプトが書く（Sprite、Point、圧縮なし、PPU 16、ピボットは真ん中）。
Art/Effects は PixelArtImportPostprocessor の対象（Point・圧縮なし・ミップマップなし）。
"""
import math
import os
import random
import uuid

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "Effects")

AURA_SIZE = 48           # 縁取りの絵の大きさ（px）
AURA_CORE = 0.35         # 真ん中のこの割合（半径）までは濃さ 1 のまま
SHADOW_SIZE = (32, 12)   # 影の絵の大きさ（px）
SHADOW_CORE = 0.45       # 真ん中のこの割合（楕円の半径）までは濃さ 1 のまま

META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
  isReadable: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 16
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def falloff(r, core):
    """真ん中からの距離 r（0〜1）に対する濃さ。core までは 1、そこから外へ滑らかに 0 へ。"""
    if r <= core:
        return 1.0
    if r >= 1.0:
        return 0.0
    t = (r - core) / (1.0 - core)
    return 0.5 * (1.0 + math.cos(math.pi * t))   # なめらかに消える（コサインの山）


def build(width, height, core):
    out = Image.new("RGBA", (width, height), (255, 255, 255, 0))
    px = out.load()
    cx, cy = width / 2.0, height / 2.0
    for y in range(height):
        for x in range(width):
            dx = (x + 0.5 - cx) / cx
            dy = (y + 0.5 - cy) / cy
            a = falloff(math.sqrt(dx * dx + dy * dy), core)
            px[x, y] = (255, 255, 255, int(round(a * 255)))
    return out


def write_meta(png, name):
    meta = png + ".meta"
    if os.path.exists(meta):
        return
    guid = uuid.UUID(int=random.Random(name).getrandbits(128)).hex   # 名前から決まる乱数で、作り直しても同じ GUID にする
    with open(meta, "w", encoding="utf-8") as f:
        f.write(META.format(guid=guid))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    items = (
        ("CharacterAura", build(AURA_SIZE, AURA_SIZE, AURA_CORE)),
        ("CharacterShadow", build(SHADOW_SIZE[0], SHADOW_SIZE[1], SHADOW_CORE)),
    )
    for name, image in items:
        png = os.path.join(OUT_DIR, name + ".png")
        image.save(png)
        write_meta(png, name)
    print("書き出した: CharacterAura.png、CharacterShadow.png")


if __name__ == "__main__":
    main()
