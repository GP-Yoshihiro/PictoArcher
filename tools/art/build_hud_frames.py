#!/usr/bin/env python3
"""バトル中の HUD の枠の絵（設計書 §10）を書き出す。

- HudPlate.png：マスやバーの下地（塗りつぶし）。
- HudFrame.png：縁の線だけ（中は透明）。

どちらも白で描き、Image の色で分類の色などに染める。角は斜めに切った形（四隅を同じだけ落とす）。
線はぼかさない（#161 のオーラのぼかしと見分けるため）。ふちだけは 4 倍で描いて縮め、なめらかにする。

書き出す所：Assets/_Project/Art/UI/Hud/<名前>.png（64×64、9 スライスの幅 20）。
.meta は、同じ名前の .meta がなければこのスクリプトが書く（Sprite、Bilinear、圧縮なし、PPU 100、9 スライスの幅 20、Full Rect）。
ドット絵ではないので PixelArtImportPostprocessor の対象外（Art/UI）。
"""
import os
import random
import uuid

from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Project", "Art", "UI", "Hud")

SIZE = 64        # 絵の大きさ（px）
BORDER = 20      # 9 スライスの幅（四辺とも）。斜めの角と線が収まる幅
CHAMFER = 12     # 角を斜めに落とす長さ
LINE = 5         # 縁の線の太さ
SCALE = 4        # なめらかにするため、この倍で描いて縮める

META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
  isReadable: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 1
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
  spritePixelsToUnits: 100
  spriteBorder: {{x: {border}, y: {border}, z: {border}, w: {border}}}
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


def chamfered(inset):
    """四隅を斜めに落とした八角形の頂点（4 倍の座標）。inset は外から内へ縮める量（px）。"""
    s = SIZE * SCALE
    i = inset * SCALE
    c = (CHAMFER - inset * 0.41421356) * SCALE   # 内側の形も同じ 45° の辺になるよう、角の長さを縮める
    return [(i + c, i), (s - i - c, i), (s - i, i + c), (s - i, s - i - c),
            (s - i - c, s - i), (i + c, s - i), (i, s - i - c), (i, i + c)]


def build(filled):
    big = Image.new("L", (SIZE * SCALE, SIZE * SCALE), 0)
    d = ImageDraw.Draw(big)
    d.polygon(chamfered(0), fill=255)
    if not filled:
        d.polygon(chamfered(LINE), fill=0)
    alpha = big.resize((SIZE, SIZE), Image.LANCZOS)
    out = Image.new("RGBA", (SIZE, SIZE), (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


def write_meta(png, name):
    meta = png + ".meta"
    if os.path.exists(meta):
        return
    guid = uuid.UUID(int=random.Random(name).getrandbits(128)).hex   # 名前から決まる乱数で、作り直しても同じ GUID にする
    with open(meta, "w", encoding="utf-8") as f:
        f.write(META.format(guid=guid, border=BORDER))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    for name, filled in (("HudPlate", True), ("HudFrame", False)):
        png = os.path.join(OUT_DIR, name + ".png")
        build(filled).save(png)
        write_meta(png, name)
    print("書き出した: HudPlate.png、HudFrame.png")


if __name__ == "__main__":
    main()
