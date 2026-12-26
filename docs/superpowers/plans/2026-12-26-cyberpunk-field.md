# 戦いの背景と障害物をサイバーパンク風にする（#164 / W8-16）の計画

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 戦いの床・壁・障害物の絵を、Industrial Tileset - Free の工場のタイルと青緑のネオンの線に替え、世界観の文書・設計書・仕様書を同じブランチで直す。

**Architecture:** 床と壁は今の Tilemap と塗りのまま、`FloorTile.asset`・`WallTile.asset` の中身を、マスの位置で切れ端を選ぶ `PatternTile` に替える（guid はそのまま）。余りの計算は Core の `TilePattern`。絵は `tools/art/build_field_art.py` が素材の PNG から作り、エディタのスクリプト `FieldTilemapRefresher` が切り分け・タイルと見た目の表への付け替え・ネオンの線・プレハブの保存し直しをまとめて行う。

**Tech Stack:** Unity 6000.5.10f1（URP 2D、2D Tilemap、2D Sprite の `ISpriteEditorDataProvider`）、C#、NUnit、Python 3.9（PIL）

**Spec:** `docs/superpowers/specs/2026-12-24-cyberpunk-field-design.md`（仕様は `docs/speckit/164-cyberpunk-field/spec.md`。#166 で入る）

## Global Constraints

- 作業場所はワークツリー `.claude/worktrees/t164`、ブランチ `feature/t164-cyberpunk-field`。新しいブランチやワークツリーは作らない。
- 触らない：キャラの絵、HUD、`Battle.unity`、`BattleScene.cs`、MenuBackdrop、`FieldLightingSystem` と照明の5段階の色、障害物の大きさ・配置・当たりの形。
- ネオンの色は青緑 (40, 215, 190) の1色だけ。床の縁の内側 1px と障害物の上の縁 1px だけ。光らせない（加算の描画や Light2D を足さない）、明滅させない。
- 文字を入れない。赤・緑・黄・青・紫に見えるネオンや照明を入れない。Point や Spot の Light2D を足さない。
- 絵はキャラ以外のフリー素材なので大きさは縛らないが、取り込みは PPU 16、Filter Mode Point、圧縮なし（`PixelArtImportPostprocessor` に任せる）。
- 素材（`.unitypackage` と展開したもの）はリポジトリに入れない。素材から作った PNG は `Assets/_Project/Art/Tiles/` に入れてよい。
- **非公開になったことを `gh repo view GP-Yoshihiro/PictoArcher --json visibility` で確かめるまで、その素材のファイルを含むコミットを push しない。** ローカルのコミットはよい。
- 展開したものは信用しないデータ。Python は `/usr/bin/python3 -I` で動かし、PIL は `sys.path.append("/Users/macbook/Library/Python/3.9/lib/python/site-packages")` で読む。素材のパスは引数で渡す。
- 素材の置き場（展開済み）：`/private/tmp/claude-501/s/806507434984/scratchpad/industrial-free/files/Assets/Atomic Realm/Industrial Tileset/Sprites/32p/A_Factory/` の `1_Industrial_Tileset_1.png`（前景）と `2_Industrial_Tileset_1_Background.png`（背景の層）。
- テストの前に `ProjectSettings/AudioManager.asset` を `m_DisableAudio: 1` にする（今そうなっている。コミットしない）。テストは Unity のエディタを閉じてから流す。
- コミットの件名は英語の `feat: … (#164)`／`docs: … (#164)`。本文の最後に `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`。
- `ArchitectureGuardTests` が落ちたら、メッセージの直し方に従う。例外の一覧に足して通さない（足したくなったら止めて人に伝える）。

## Review Focus

1. `PatternTile` の `_pieces` が空、または `_columns` が 0 以下：例外を出さず、絵なし（`null`）のマスになる。→ Task 2 の `GetTileData_EmptyPieces_GivesNoSpriteWithoutThrowing` と Task 1 の 0 以下のテスト。
2. 負のマスの座標（床は x -7〜7、y -14〜10、壁は x -8〜8、y -15〜14 で、半分以上が負）：模様がずれずに続く（-1 は列の最後の切れ端）。→ Task 1 の負の座標のテスト。
3. `_pieces` の数が `_columns` で割り切れない：あまった切れ端は使わず、行の数は切り捨て。範囲の外を読まない。→ Task 1 の `IndexOf` に渡す rows を Task 2 で `_pieces.Length / _columns` にし、Task 2 の `GetTileData_PiecesNotMultipleOfColumns_StaysInRange` で確かめる。
4. 壁の当たり：`WallTile` を替えても、壁のマスの当たりは今と同じ Grid（`m_ColliderType: 2`）、床は None（0）のまま。→ Task 2 の当たりの種類のテストと、Task 4 の PlayMode テスト（壁を抜けない既存のテストを含む全部）。
5. Tilemap の保存し直しの忘れ：プレハブに古い絵（`Floor.png`・`Wall.png`）の参照が残ると、エディタで開くまで古い絵が出る。→ Task 4 の Step で `Field_Test.prefab` に古い2枚の guid が残っていないことを grep で確かめる。

---

### Task 0: 前の写真を撮る道具と、前の写真

計画の外のファイルを残さないため、撮る道具はリポジトリにコミットしない（作業用の一時フォルダに置き、撮るときだけ `Assets/_Project/Scripts/Editor/` に写し、撮ったら消す）。

**Files:**
- Create（一時）：`/private/tmp/claude-501/s/806507434984/scratchpad/tools/FieldShot.cs`（`namespace PictoArcher.Editor`、`public static class FieldShot`）

**Interfaces:**
- Produces：`FieldShot.CaptureAll()`（`-executeMethod PictoArcher.Editor.FieldShot.CaptureAll` で呼ぶ）。コマンドラインの `-shotDir <フォルダ>` と `-shotTag <before|after>` を読む。

- [ ] **Step 1: `FieldShot.CaptureAll()` を書く**

新しい空のシーン（`EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)`、保存しない）に次を置き、照明5段階ごとに 270×480 の `RenderTexture` に描いて `<shotDir>/<shotTag>_照明<1..5>.png` に書く。
- `Prefabs/Field/Field_Test.prefab`（位置 (0,0,0)）。障害物は `Data/Obstacles/Layout1_Corners.asset`の位置に `Prefabs/Field/Obstacle.prefab` を置き、`Data/Visuals/Obstacles/{Container,MachineBox,Pillar}` の絵を順に入れる（`ObstacleView.Init` を呼んで当たりの形も合わせる）。
- 見分けを見るもの：プレイヤー（`Player.prefab` の絵）を (0,-8)、灰色の敵を (-3,2)・(3,4)、プレイヤーの白い弾を (0,-5)、予兆の赤い円（`AttackTelegraph.prefab`）を (3,-3)、拾うもの（`Pickup.prefab`）を (-3,-4)。絵は見た目の表の最初のコマを SpriteRenderer に入れるだけで、動かさない。
- 正射影のカメラ（位置 (0,0,-10)、Orthographic Size 15、背景は黒）と、Global の `Light2D` を1つ。色と強さは `Data/Visuals/FieldVisual.asset` の `Lighting`（5色）と同じ（照明4は明滅の暗いほう＝強さ 1−0.35 も1枚足し、`照明4暗` とする）。
- 撮ったら `-quit` で終わる（`EditorApplication.Exit(0)`）。

- [ ] **Step 2: 前の写真を撮る**

```bash
cp /private/tmp/claude-501/s/806507434984/scratchpad/tools/FieldShot.cs Assets/_Project/Scripts/Editor/FieldShot.cs
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath "$PWD" -executeMethod PictoArcher.Editor.FieldShot.CaptureAll -shotDir /private/tmp/claude-501/s/806507434984/scratchpad/shots -shotTag before -logFile /private/tmp/claude-501/s/806507434984/scratchpad/shot-before.log
rm Assets/_Project/Scripts/Editor/FieldShot.cs Assets/_Project/Scripts/Editor/FieldShot.cs.meta
```

`-nographics` は付けない（描けないため）。Expected：`shots/before_照明1.png`〜`before_照明5.png` と `before_照明4暗.png` の6枚。`git status` に `FieldShot` が残っていない。

- [ ] **Step 3: 6枚を目で見て、プレイヤー・敵・弾・赤い円・拾うものが写っていることを確かめる**（縮めてから読む：`sips -Z 700`）。写っていなければ Step 1 を直す。

---

### Task 1: マスの位置から切れ端を選ぶ計算（Core）

**Files:**
- Create: `Assets/_Project/Scripts/Core/Common/TilePattern.cs`
- Test: `Assets/_Project/Tests/EditMode/TilePatternTests.cs`

**Interfaces:**
- Produces：`public static class TilePattern`（`namespace PictoArcher.Core`）の `public static int IndexOf(int x, int y, int columns, int rows)`。切れ端は左下から右へ、下から上へ並ぶ。戻り値は `0 .. columns*rows-1`。`columns <= 0` か `rows <= 0` なら `-1`（絵なし）。

- [ ] **Step 1: 失敗するテストを書く**

```csharp
[TestCase(0, 0, 0)]
[TestCase(1, 0, 1)]
[TestCase(0, 1, 4)]
[TestCase(4, 0, 0)]
[TestCase(3, 7, 31)]
[TestCase(0, 8, 0)]
public void IndexOf_InsideAndWrapping(int x, int y, int expected) => Assert.That(TilePattern.IndexOf(x, y, 4, 8), Is.EqualTo(expected));

[TestCase(-1, 0, 3)]
[TestCase(0, -1, 28)]
[TestCase(-5, -9, 31)]
[TestCase(-8, -15, 4)]
public void IndexOf_NegativeCellsContinueThePattern(int x, int y, int expected) => Assert.That(TilePattern.IndexOf(x, y, 4, 8), Is.EqualTo(expected));

[TestCase(0, 8)]
[TestCase(-2, 8)]
[TestCase(4, 0)]
[TestCase(4, -1)]
public void IndexOf_NoColumnsOrRows_GivesMinusOne(int columns, int rows) => Assert.That(TilePattern.IndexOf(3, 3, columns, rows), Is.EqualTo(-1));
```

- [ ] **Step 2: 失敗を確かめる** — `tools/run-editmode-tests.sh`。Expected：コンパイルエラー（`TilePattern` がない）で終了コードが 0 以外。

- [ ] **Step 3: `TilePattern.IndexOf` を書く** — 余りは `((v % n) + n) % n` で 0 以上にし、`row * columns + column` を返す。

- [ ] **Step 4: 通ることを確かめる** — `tools/run-editmode-tests.sh`。Expected：終了コード 0、`Logs/editmode-results.xml` で `TilePatternTests` が全部 Passed、全体の件数は 1081 + 14。

- [ ] **Step 5: コミット**

```bash
git add Assets/_Project/Scripts/Core/Common/TilePattern.cs* Assets/_Project/Tests/EditMode/TilePatternTests.cs*
git commit -m "feat: add the tile pattern index for repeating field art (#164)"
```

---

### Task 2: 切れ端を並べるタイル `PatternTile`（Game）

**Files:**
- Create: `Assets/_Project/Scripts/Game/Field/PatternTile.cs`
- Test: `Assets/_Project/Tests/EditMode/PatternTileTests.cs`

**Interfaces:**
- Consumes：`TilePattern.IndexOf(int, int, int, int)`（Task 1）。
- Produces：`public sealed class PatternTile : TileBase`（`namespace PictoArcher.Game`）。
  - `[SerializeField] Sprite[] _pieces`、`[SerializeField] int _columns`、`[SerializeField] Tile.ColliderType _colliderType`。読み取り専用のプロパティ `Pieces`（`IReadOnlyList<Sprite>`）、`Columns`、`ColliderType`。
  - `public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)`：`rows = _pieces.Length / _columns`（`_columns <= 0` か `_pieces` が null なら 0）、`IndexOf(position.x, position.y, _columns, rows)` が -1 なら sprite は null、ほかは `_pieces[i]`。色は白、`transform` は `Matrix4x4.identity`、`flags` は `TileFlags.LockColor`、`colliderType` は `_colliderType`。`tilemap` は使わない。
  - `[CreateAssetMenu(menuName = "PictoArcher/Field/Pattern Tile")]` を付ける。

- [ ] **Step 1: 失敗するテストを書く**

`ScriptableObject.CreateInstance<PatternTile>()` に `SerializedObject` で `_pieces`（`Sprite.Create` で作った 8 枚。`name` を `"p0"`〜`"p7"`）、`_columns`、`_colliderType` を入れて `ApplyModifiedPropertiesWithoutUndo()` する小さな作り手をテストの中に書く。`GetTileData` の `tilemap` には `null` を渡す。

```csharp
[Test] public void GetTileData_PicksPieceByCell()            // 8枚・4列、(5, 1) → "p5"、(-1, -1) → "p7"
[Test] public void GetTileData_UsesWhiteAndLocksColor()      // color == Color.white、flags == TileFlags.LockColor
[Test] public void GetTileData_KeepsColliderType()           // _colliderType = Grid → tileData.colliderType == Tile.ColliderType.Grid
[Test] public void GetTileData_EmptyPieces_GivesNoSpriteWithoutThrowing()   // _pieces 空・_columns 4、および _columns 0 → sprite == null、例外なし
[Test] public void GetTileData_PiecesNotMultipleOfColumns_StaysInRange()    // 7枚・4列（rows 1）、(0, 1) → "p0"、(3, 5) → "p3"
```

- [ ] **Step 2: 失敗を確かめる** — `tools/run-editmode-tests.sh`。Expected：コンパイルエラー（`PatternTile` がない）。

- [ ] **Step 3: `PatternTile` を書く**（上の Interfaces どおり）。

- [ ] **Step 4: 通ることを確かめる** — `tools/run-editmode-tests.sh`。Expected：終了コード 0。`PatternTileTests` が全部 Passed、`ArchitectureGuardTests` も Passed（`sealed`、`_camelCase`、public の setter なし）。

- [ ] **Step 5: コミット**

```bash
git add Assets/_Project/Scripts/Game/Field/PatternTile.cs* Assets/_Project/Tests/EditMode/PatternTileTests.cs*
git commit -m "feat: add a pattern tile that picks a piece by cell (#164)"
```

---

### Task 3: 絵を作るスクリプトと、できた絵

**Files:**
- Create: `tools/art/build_field_art.py`
- Create/上書き: `Assets/_Project/Art/Tiles/Field_Floor.png`、`Field_Wall.png`、`Field_Neon.png`、`Obstacle_Container.png`、`Obstacle_MachineBox.png`、`Obstacle_Pillar.png`

**Interfaces:**
- Produces：`python3 tools/art/build_field_art.py <前景の PNG> <背景の層の PNG> [--out Assets/_Project/Art/Tiles]`。書き出す絵の名前と大きさ：
  - `Field_Floor.png` 64×128：背景の層の (128,0,192,128) を灰色に直し、明るさを 0.06〜0.26 に収める（試しの `tools/mock.py` の `grey(..., 0.06, 0.26)` と同じ式）。
  - `Field_Wall.png` 64×128：前景の (128,0,192,128) をそのまま（灰色だけ）。
  - `Field_Neon.png` 1×1：(40, 215, 190, 255)。
  - `Obstacle_Container.png` 32×32 ← 前景 (128,32,160,64)、`Obstacle_MachineBox.png` 32×32 ← (160,64,192,96)、`Obstacle_Pillar.png` 16×32 ← (96,48,112,80)。どれも外周 1px を (150,154,162)、上の縁の1つ内側の 1px の行を青緑 (40,215,190) にし、透明な画素を残さない（アルファを 255 にする）。
- 作った絵の色の確かめ（スクリプトの最後に出す）：6枚の中に、青緑 (40,215,190) と灰色（R・G・B の差が 12 以下）でない画素が何個あるかを出し、0 でなければ終了コード 1。

- [ ] **Step 1: スクリプトを書く** — 先頭の docstring に、素材の入手先（Asset Store の URL、v1.1.0）、ダウンロード後の置き場、展開した `Sprites/32p/A_Factory/` の2枚を渡すことを書く。Python 3.9 で動く書き方（`X | None` を使わない）。

- [ ] **Step 2: 動かす**

```bash
F="/private/tmp/claude-501/s/806507434984/scratchpad/industrial-free/files/Assets/Atomic Realm/Industrial Tileset/Sprites/32p/A_Factory"
/usr/bin/python3 -I tools/art/build_field_art.py "$F/1_Industrial_Tileset_1.png" "$F/2_Industrial_Tileset_1_Background.png"
```

Expected：終了コード 0、「灰と青緑のほかの画素 0」と出る。`sips -g pixelWidth -g pixelHeight` で大きさが上のとおり。

- [ ] **Step 3: 6枚を8倍に広げて目で見る** — 文字・看板・ほかの色がないこと（`tools/x2.py` と同じやり方で広げ、`sips -Z 700` で縮めて読む）。

- [ ] **Step 4: コミット**（PNG の `.meta` は Task 4 で Unity が作るので、ここではスクリプトだけ）

```bash
git add tools/art/build_field_art.py
git commit -m "feat: add the field art builder for the factory tiles (#164)"
```

---

### Task 4: 取り込み・タイルと見た目の表の付け替え・ネオンの線

**Files:**
- Create: `Assets/_Project/Scripts/Editor/FieldTilemapRefresher.cs`
- Modify: `Assets/_Project/Art/Tiles/FloorTile.asset`、`WallTile.asset`（中身を `PatternTile` に。guid と `.meta` はそのまま）
- Modify: `Assets/_Project/Data/Visuals/FieldVisual.asset`（`_floor`・`_wall`）
- Modify: `Assets/_Project/Prefabs/Field/Field_Test.prefab`（Tilemap の保存し直しと、ネオンの線4本）
- Add: Task 3 の PNG の `.meta`
- Delete: `Assets/_Project/Art/Tiles/Floor.png`、`Wall.png`（と `.meta`）— Step 5 でどこからも指されていないと確かめてから

**Interfaces:**
- Consumes：`PatternTile`（Task 2）、Task 3 の PNG。
- Produces：`public static class FieldTilemapRefresher`（`namespace PictoArcher.Editor`）。
  - `[MenuItem("PictoArcher/Field/Rebuild Field Tiles")] public static void Rebuild()`：下の4つを順に呼んで `AssetDatabase.SaveAssets()`。
  - `public static void RebuildFromCommandLine()`：`Rebuild()` のあと `EditorApplication.Exit(0)`（例外なら `Exit(1)`）。
  - `static void SliceSheet(string path)`：`Field_Floor.png`・`Field_Wall.png` を Multiple にし、`ISpriteEditorDataProvider` で、全体の1枚（名前 `<ファイル名>_Whole`、rect は絵の全体）と 16×16 の切れ端（名前 `<ファイル名>_<番号>`、番号は左下から右へ、下から上へ 0 から）を作る。ピボットは中心。同じ名前のものは作り直さず rect だけ合わせる（何度動かしても guid と internalID が変わらない）。
  - `static void AssignTile(string tilePath, string sheetPath, int columns, Tile.ColliderType collider)`：タイルの `.asset` が `PatternTile` でなければ、同じパスのまま中身を `PatternTile` に替える（`.asset` の `m_Script` を `PatternTile` の `MonoScript` に替える。guid を変えないため `DeleteAsset`＋`CreateAsset` はしない）。`_pieces` に切れ端を番号順、`_columns` に 4、`_colliderType` を入れる。床は `None`、壁は `Grid`（今の `m_ColliderType` 0 と 2）。
  - `static void AssignFieldVisual()`：`FieldVisual.asset` の `_floor` を `Field_Floor_Whole`、`_wall` を `Field_Wall_Whole` に。
  - `static void RefreshFieldPrefab()`：`PrefabUtility.LoadPrefabContents` で `Field_Test.prefab` を開き、Tilemap 2つの `RefreshAllTiles()`、ネオンの線を作り直し、`SaveAsPrefabAsset` して `UnloadPrefabContents`。
    - ネオンの線は、ルートの子 `NeonEdges`（なければ作る）の下に4つ。どれも `SpriteRenderer`（`Field_Neon.png`、Draw Mode Simple、素材は既定の Sprite-Lit-Default、並び順 -8。壁 -10 より上、キャラの影 -6 より下）。位置と大きさ（ルートのローカル。1 px = 1/16 = 0.0625）：
      - `Neon_Bottom`：位置 (0, -13.96875)、大きさ (240, 1)
      - `Neon_Top`：位置 (0, 10.96875)、大きさ (240, 1)
      - `Neon_Left`：位置 (-7.46875, -1.5)、大きさ (1, 400)
      - `Neon_Right`：位置 (7.46875, -1.5)、大きさ (1, 400)
    - 名前で探して、あれば位置と大きさだけ合わせる（何度動かしても増えない）。

- [ ] **Step 1: `FieldTilemapRefresher` を書く**（`Scripts/Editor` の asmdef に `Unity.2D.Sprite.Editor` の参照がなければ足す）。

- [ ] **Step 2: 動かす**

```bash
/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath "$PWD" -executeMethod PictoArcher.Editor.FieldTilemapRefresher.RebuildFromCommandLine -logFile /private/tmp/claude-501/s/806507434984/scratchpad/refresh.log
```

Expected：終了コード 0。ログにエラーがない。

- [ ] **Step 3: 2回目を動かして、`git status` の差分が増えないことを確かめる**（何度動かしても同じになる）。

- [ ] **Step 4: 中身を確かめる**
  - `grep -c "Field_Floor_\|Field_Wall_" Assets/_Project/Art/Tiles/Field_Floor.png.meta` などで、切れ端が 32 個＋全体の1枚ずつある。
  - `FloorTile.asset`・`WallTile.asset` の `m_Script` が `PatternTile.cs.meta` の guid、`_columns: 4`、`_pieces` が 32 個。`git diff --stat` で両方の `.meta` の guid が変わっていない。
  - `Field_Test.prefab` に古い `Floor.png`（16c2a2acc57bc475fb91df1e2d1fb1ec）と `Wall.png`（03a00d843826b41aaafe879cdae93a2c）の guid が残っていない（`grep -c` が 0）。

- [ ] **Step 5: 古い `Floor.png`・`Wall.png` を消す** — `grep -rl "16c2a2acc57bc475fb91df1e2d1fb1ec\|03a00d843826b41aaafe879cdae93a2c" Assets` が何も出さないことを確かめてから `git rm`。何か出たら消さずに、出たファイルを人に伝える。

- [ ] **Step 6: 全テストを流す** — `tools/run-editmode-tests.sh` と `tools/run-playmode-tests.sh`。Expected：どちらも終了コード 0（`VisualTableTests`、`NoTextGuardTests`、`ArchitectureGuardTests` を含む）。失敗したら `log-triage` に XML を読ませる。

- [ ] **Step 7: 後の写真を撮る** — Task 0 の Step 2 を `-shotTag after` で動かし、前と後を照明ごとに横に並べた1枚（`shots/前後_照明<n>.png`）を作る。6組を見て、プレイヤー・灰色の敵・白い弾・赤い円・拾うもの・障害物・壁が床と見分けられること、ネオンが緑や青に見えないことを確かめる。照明3でキャラが沈むなら、Task 3 の床の明るさ（0.06〜0.26）を上げて Task 3 の Step 2 から作り直す。

- [ ] **Step 8: ホームの武器の試しを撮る** — エディタを開いて ▶（Root → Home）。computer-use で Game ビューを撮り、床と壁が新しい絵で敷かれ、ネオンがないことを確かめる。撮ったらエディタを閉じる。

- [ ] **Step 9: コミット**（ローカルだけ。push しない）

```bash
git add Assets/_Project/Scripts/Editor/FieldTilemapRefresher.cs* Assets/_Project/Scripts/Editor/PictoArcher.Editor.asmdef Assets/_Project/Art/Tiles Assets/_Project/Data/Visuals/FieldVisual.asset Assets/_Project/Prefabs/Field/Field_Test.prefab
git status --short   # AudioManager.asset と Fonts/Digits.asset が入っていないこと（Digits が変わっていたら git checkout で戻す）
git commit -m "feat: swap the battle field to factory tiles with teal neon edges (#164)"
```

---

### Task 5: 文書と仕様書

**Files:**
- Modify: `docs/assets-list.md`（「## タイル・障害物」）
- Modify: `docs/superpowers/specs/2026-10-31-worldview-sf-final.md`（§1 の15行目、§2 の23・25・26行目、§10 の表に1行）
- Modify: `docs/superpowers/specs/2026-10-31-pictoarcher-design-v3.md`（108行目の「色の意味」、174行目の障害物の絵、211行目の照明）
- Modify: `tools/spec/build_spec_xlsx.py`、`docs/PictoArcher_仕様書.xlsx`

**Interfaces:**
- Consumes：Task 3・4 のファイル名と、設計書 §5.1・§5.2・§5.3 の文。

- [ ] **Step 1: `docs/assets-list.md`** — 「## タイル・障害物」の表の床・壁・障害物の行を、新しい6枚（`Field_Floor.png` 64×128、`Field_Wall.png` 64×128、`Field_Neon.png` 1×1、障害物3枚）に替える。表の列は今の書き方に合わせ、出典は Industrial Tileset - Free（Atomic Realm、Unity Asset Store、https://assetstore.unity.com/packages/2d/environments/industrial-tileset-free-418542 、v1.1.0）、ライセンスは「標準 Unity Asset Store EULA（クレジット不要）」、文字の確認は「A_Factory を6倍に拡大して1枚ずつ見た。パネルの線・通気口・小さな四角だけで文字なし。Dieselpunk と Steampunk は色の理由で使わない」。表の上に段落を1つ足し、次を書く：
  - 作り直し方：`python3 tools/art/build_field_art.py <1_Industrial_Tileset_1.png> <2_Industrial_Tileset_1_Background.png>` のあと、メニュー PictoArcher → Field → Rebuild Field Tiles。素材は Asset Store で My Assets に足し、Package Manager で Download して、`.unitypackage` を展開した `Sprites/32p/A_Factory/` の2枚を渡す。素材そのものはリポジトリに入れない。
  - 例外と理由：標準 EULA の素材から作った絵を入れている。リポジトリが非公開になってから push する（12/24 の山田さんの指示）。
  - ネオンは青緑 (40, 215, 190) の1色だけ（設計書 v3 §5 の色の意味）。

- [ ] **Step 2: 世界観の文書** — 15行目と23行目の「宇宙ステーションの格納庫」を「ネオンの街の地下にある、乗っ取られたロボット工場」に替え（23行目の【提案】格納庫 は【提案】ロボット工場）、23行目のあとに「床は灰色の金属の板、壁は工場の機械。床の縁と障害物の上の縁に青緑のネオンの細い線【提案】」を足す。25行目の「外の惑星の淡い光」を「地上から差し込む街の淡い光」に。26行目を設計書 §5.2 の引用の文に替える。§10 の表に「舞台｜宇宙ステーションの格納庫｜ネオンの街の地下のロボット工場（12/21、W8-16）」を足す。

- [ ] **Step 3: 設計書 v3** — 108行目の「色の意味」の行の最後（【提案】の前）に「フィールドのネオンの線は青緑 (40, 215, 190) の1色だけにし、光らせず明滅させない（W8-16）」を足す。174行目の「フリー素材（コンテナ、柱、機械の箱）」を「フリー素材（工場のタイルから切り出したコンテナ、柱、機械の箱。上の縁に青緑のネオンの線）」に。211行目の「背景の素材はそのまま使う。」のあとに「照明は画面全体の1つだけで、部分的な明かりは出さない。」を足す。

- [ ] **Step 4: `tools/spec/build_spec_xlsx.py`**
  - `VERSION = "1.25"`、`BUILT = "2026-12-26"`。
  - `build_world` の 991・994・996行目を Step 2 の文に合わせる（991・994 は「ネオンの街の地下にある、乗っ取られたロボット工場」、996 は「色合いの変化はプログラマーが照明と色調で出す。照明は画面全体の1つだけで、部分的な明かりは出さない。ネオンは絵に描いた青緑の細い線だけ」）。照明の表の 41〜50 の行に「外の惑星」があればそれも替える。
  - 作業工程の W8-12 の行のあとに `("W8-16", "8週目", "戦いの背景と障害物をサイバーパンク風にする", "プログラマー", "", 8, 8, 1, "進行中", "#164", "Industrial Tileset - Free の工場のタイルと青緑のネオンの線。床と壁はマスの位置で切れ端を選ぶタイルにした")` を足す。
  - `WORK_ORDER_INSERTED` に `"W8-16": "35r"` を足す。
  - 変更の履歴に `(VERSION, BUILT, "戦いの背景と障害物をサイバーパンク風に（W8-16、#164）：世界観の舞台をネオンの街の地下のロボット工場にした。床・壁・障害物を Industrial Tileset - Free の工場のタイルに替え、床の縁と障害物の上の縁に青緑のネオンの線を描いた。照明は画面全体の1つのままで、部分的な明かりは出さない。作業工程に W8-16 を足した", "山田（Claude で作成）")` を足し、前の行の `(VERSION, BUILT, …W8-12…)` は `("1.24", "2026-12-21", …)` に書き替える。

- [ ] **Step 5: `.xlsx` を作り直す**

```bash
cp docs/PictoArcher_仕様書.xlsx /private/tmp/claude-501/s/806507434984/scratchpad/spec-before.xlsx
/usr/bin/python3 tools/spec/build_spec_xlsx.py && cp docs/PictoArcher_仕様書.xlsx /private/tmp/claude-501/s/806507434984/scratchpad/spec-normal.xlsx
/usr/bin/python3 tools/spec/build_spec_xlsx.py --fresh
```

普通に作ったものと `--fresh` のものを、シートごとにセルの値で比べる（作業用の一時フォルダに小さな比べるスクリプトを書く）。違いが黄色のセル（書き込み）だけでなく、狙った欄（世界観・作業工程の W8-16・変更の履歴・版）だけなら `--fresh` のほうを使う。ほかの違いが出たら普通に作ったほうを使い、違いを人に伝える。W8-12 が「済み」のままであることを確かめる。

- [ ] **Step 6: コミット**

```bash
git add docs/assets-list.md docs/superpowers/specs/2026-10-31-worldview-sf-final.md docs/superpowers/specs/2026-10-31-pictoarcher-design-v3.md tools/spec/build_spec_xlsx.py docs/PictoArcher_仕様書.xlsx
git commit -m "docs: move the worldview to a neon underground factory and list the field art (#164)"
```

---

### Task 6: 仕上げ（レビュー・写真を見せる・push の判断）

- [ ] **Step 1:** `task-reviewer` に、設計書・この計画・`git diff origin/develop...HEAD` を渡してレビューを受け、出たものを直す（直したら関係するテストを流し直す）。
- [ ] **Step 2:** 前後の写真6組とホームの写真を山田さんに送る（SendUserFile）。
- [ ] **Step 3:** `gh repo view GP-Yoshihiro/PictoArcher --json visibility` を見る。`PRIVATE` なら、push と下書きの PR（本文に `Closes #164`、触ったファイル、写真、`.github/pull_request_template.md` の項目、最後に `🤖 Generated with [Claude Code](https://claude.com/claude-code)`）の OK を山田さんにもらう。`PUBLIC` のままなら push せず、ローカルのコミットのまま止めて伝える。
