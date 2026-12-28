# 計画：自キャラを見つけやすくする（影と縁取り）（#161、W8-13）

spec：`docs/speckit/161-character-aura/spec.md`（PR #166）。決めたこと（12/21）は Issue #161 と spec の「決めたこと」のとおり。
ここでは、spec が残した「作るときに決めること」を決め、触るファイルと順番、テストを書く。

## 1. 作り方（spec の Assumptions で残した「シェーダーか、絵を重ねるか」）

**絵を2枚重ねる**【提案】。シェーダー（`SpriteHitFlash`）は直さない。

| 部品 | 形 | 置き場所 | 描く順（Order in Layer） |
|---|---|---|---|
| 影 | 横長の楕円。縁をぼかした黒（灰）の絵 | キャラの根（足元）の子 | -6 |
| 縁取り（オーラ） | まわりへ薄くなる丸いぼかしの絵。色は調整値で付ける（プレイヤーは青、敵は赤） | キャラの絵（`Sprite`）の子。絵の真ん中に置く | -5 |

今の描く順：床 -20、壁 -10、障害物 0、予兆の線と円 1〜2、拾うもの 5、キャラ 10、弾 15。
影と縁取りは床・壁より上、障害物と予兆より下にする。そのため、**予兆の赤はいつも敵の縁取りより上に描かれ、埋もれない**（FR-003）。キャラの体はいつも、ほかのキャラの縁取りより上になる。

シェーダーで形に沿って縁取る方法を採らない理由：
- キャラの絵は1枚の絵を切り分けたコマなので、まわりのピクセルを読むと隣のコマがにじむ。それを防ぐにはコマごとの範囲をシェーダーへ渡す仕組みが要る。
- 絵の四角の外には描けない。キャラが 32×32 いっぱいの所では縁取りが切れる。
- プレイヤーの無敵の点滅は絵ごと消す（`PlayerView.SetVisible`）。シェーダーで出すと縁取りも点滅で消える。spec の「被弾しても縁取りと影は残る」に合わせるには、`PlayerSystem.cs`（#167 が触っている）を直すことになる。
- 別の絵にすれば、敵の被弾の白い光り（`SpriteHitFlash`）・炎や氷の色・強化版の灰色とぶつからない（FR-005）。

ぼかした丸なので、縁取りはキャラの形に沿ったぴったりの線ではなく、体のまわりにぼんやり光が出る見た目になる。#160 の UI の縁（細い線）とはぼかしで見分けられる（FR-002）。

## 2. 照明の5段階でも見えるように

影と縁取りは照明を受けないマテリアル（URP の `Sprite-Unlit-Default`）で描く。照明が暗くなっても、縁取りの明るさは変わらない（spec のシナリオ 1-3、SC-002）。

## 3. 調整値（FR-004）

新しい ScriptableObject `CharacterAuraSettings`（`Scripts/Game/Data/`）を1つの型で作り、アセットを2つ置く（`Data/Visuals/PlayerAura.asset`、`EnemyAura.asset`）。

| 項目 | 意味 | プレイヤーの初めの値 | 敵の初めの値 |
|---|---|---|---|
| `_auraColor` | 縁取りの色と濃さ（α） | 青 (0.35, 0.65, 1, α) | 赤 (0.9, 0.2, 0.2, α) |
| `_auraSize` | 縁取りの直径（ユニット。キャラの倍率 1 のとき） | 案で決める | 案で決める |
| `_shadowColor` | 影の色と濃さ | 黒 (0, 0, 0, 0.35) | 同じ |
| `_shadowSize` | 影の幅と高さ（ユニット。倍率 1 のとき） | (1.4, 0.5) | 同じ |
| `_shadowOffset` | 足元からのずれ（ユニット） | (0, 0) | 同じ |

- 縁取りの濃さは**予兆の線の濃さ（α 160/255 ≒ 0.63）の半分以下**（12/21 決定）。プレイヤーも敵も α 0.31 以下にする。これを EditMode テストで確かめる。
- 影の色は灰か黒（R=G=B）にし、§5 の5色を使わない。これもテストで確かめる。
- Issue の「触る予定のファイル」には `PlayerVisual`／`EnemyLookSettings` に足すと書いてある。プレイヤーと敵で同じ項目なので、型を1つにまとめた。`PlayerVisual` を持っているのは `BattleScene`（#167 が触っている）だけなので、そこを通さずにプレハブから直接つなぐ。

### 濃さの案（FR-006）：3つ撮って選んでもらう

| 案 | 縁取りの α | 縁取りの直径 |
|---|---|---|
| 弱 | 0.18 | 2.2 |
| 中 | 0.24 | 2.6 |
| 強 | 0.30 | 3.0 |

プレイヤーと敵は同じ α・直径で比べる。プレイヤーだけ強くしたい、などの組み合わせも選べる。

## 4. 部品とつなぎ方（コーディング規則どおり）

- `CharacterAuraView`（`Scripts/Game/Common/`、MonoBehaviour、sealed）：キャラのプレハブの根に付く。`[SerializeField]` で影と縁取りの `SpriteRenderer` と `CharacterAuraSettings` を持つ。自分では動かない。
  - `Init(float characterScale)`：色・大きさ・位置を入れて表示する。縁取りは `Sprite` の子なので、キャラの倍率（中ボス・ボスは 2）と揺れについていく。影は根の子なので、倍率は引数で掛ける。
  - `SetVisible(bool)`：出す・消す。
- `PlayerView`：`[SerializeField] CharacterAuraView _aura` を足す。`Init` の中で `_aura.Init(1f)` を呼ぶ。`PlayerSystem` は直さない。点滅は体の絵だけなので、影と縁取りは残る。縮小の強化（根の倍率）にもそのままついていく。
- `EnemyView`：`[SerializeField] CharacterAuraView _aura` と、`ShowAura(float scale)`／`HideAura()` を足す。
- `EnemyUnit`：作るときに `view.ShowAura(definition.Visual.Scale)` を呼ぶ。`Die()` で `_view.HideAura()` を呼ぶ。やられの演出の間は影も縁取りも出さない。強化版（根の倍率 1.2）にはそのままついていく。
- プレハブ：`Player.prefab`、`Chaser.prefab`、`ChaserLarge.prefab`（中ボス・ボスもこの2つのどちらかを使う）に、子 `Shadow`・`Sprite/Aura` と `CharacterAuraView` を足し、`PlayerView`／`EnemyView` からつなぐ。`Battle.unity` はプレハブを置いているだけなので、シーンは変わらない。

### 端の場合（spec の Edge Cases）

| 場合 | 扱い |
|---|---|
| 中ボス・ボス | 縁取りは `Sprite` の倍率（2）で自然に大きくなる。影は `Init` に倍率を渡す |
| 敵が重なる | 縁取りは体より下に描くので、体は濁らない。縁取りどうしは重なると濃くなるが、α を低くしているので、10体以上の写真で確かめる。濃すぎたら、重なった所は濃いほうだけを出すマテリアルに替える（そのときは人に見せてから） |
| 出現の予兆 | 敵がまだいないので、影も縁取りも出ない（今のまま） |
| 敵が倒れたとき | 影と縁取りを消す |
| プレイヤーが倒れたとき | `PlayerSystem` を直さないので、やられの絵の間も残る（結果の画面へすぐ移るので目立たない）。消したいなら #167 のあとに別で直す |
| メニューの背景のロボット | 別の絵（`MenuBackdrop`）なので付かない |
| Pixel Perfect（270×480） | ぼかしは絵に描き込む（16 PPU、Point）。ドット絵の体はにじまない |

## 5. 絵

`tools/art/build_character_aura.py`（今ある `tools/art/*.py` と同じ作り）で描き、`Art/Effects/` に置く。

- `CharacterAura.png`：48×48、白。真ん中から外へ滑らかに透明になる（色はレンダラーの色で付ける）
- `CharacterShadow.png`：32×12、白。縁をぼかした楕円

`Art/Effects/` は取り込みで Point・圧縮なしになる（`PixelArtImportPostprocessor`）。`docs/assets-list.md` に2枚を足す。

## 6. テスト（先に書いて、落ちるのを見てから作る）

Core の規則は増えない（計算は色と大きさを入れるだけ）。そのため Core のテストはなく、EditMode のデータの確かめと PlayMode で見る。

EditMode `CharacterAuraSettingsTests`：
- `PlayerAura`・`EnemyAura` があり、縁取りの α が予兆の線（`TelegraphLine.png` の α）の半分以下
- 影の色が灰か黒（R=G=B）
- プレイヤーの縁取りは青、敵の縁取りは赤（色相で見る）
- `Player`・`Chaser`・`ChaserLarge` のプレハブに `CharacterAuraView` があってつながっている。影と縁取りの描く順が、予兆（`AttackTelegraph`）より下で、床より上。マテリアルが照明を受けない

PlayMode `CharacterAuraPlayModeTests`：
- プレイヤーを出すと影と縁取りが出る。無敵の点滅で体の絵が消えている間も、影と縁取りは出たまま
- 敵を出すと影と縁取りが出る。中ボスでは影が倍率 2 になる。倒れると消える
- 敵が被弾して白く光っている間も、縁取りは出たまま

最後に全部のテスト（EditMode・PlayMode、`ArchitectureGuardTests`・`NoTextGuardTests` を含む）を通す。

## 7. 仕様の書き足し（同じ PR）

- §5「色の意味」の行（設計書・`CLAUDE.md`・`AGENTS.md`・`build_spec_xlsx.py`）に書き足す：
  「例外：キャラの足元の影（灰・黒）と縁取り。プレイヤーの縁取りの青は、自キャラを見つけるための例外。敵の縁取りの赤は体の色ではなく効果として扱い、"危険" の意味で使う。縁取りの濃さは予兆の赤い線・円の半分以下にする」
- 設計書の見た目の節（§8・§11 あたり）に、影と縁取りの作りと調整値（`CharacterAuraSettings`）を1行ずつ足す
- `build_spec_xlsx.py`：作業工程に W8-13 の行（作業順 35o、#161）、作業順の表に `"W8-13": "35o"`、版の履歴に1行。W8-12 の「状態」は直さない（別に直す）
- `.xlsx` を作り直す

## 8. 触るファイル

- 新しく作る：`tools/art/build_character_aura.py`、`Assets/_Project/Art/Effects/CharacterAura.png`・`CharacterShadow.png`、`Assets/_Project/Scripts/Game/Data/CharacterAuraSettings.cs`、`Assets/_Project/Scripts/Game/Common/CharacterAuraView.cs`、`Assets/_Project/Data/Visuals/PlayerAura.asset`・`EnemyAura.asset`、`Assets/_Project/Tests/EditMode/CharacterAuraSettingsTests.cs`、`Assets/_Project/Tests/PlayMode/CharacterAuraPlayModeTests.cs`
- 直す：`Assets/_Project/Scripts/Game/Player/PlayerView.cs`、`Assets/_Project/Scripts/Game/Enemies/EnemyView.cs`、`EnemyUnit.cs`、`Assets/_Project/Prefabs/Player/Player.prefab`、`Assets/_Project/Prefabs/Enemies/Chaser.prefab`・`ChaserLarge.prefab`、`docs/assets-list.md`、`docs/superpowers/specs/2026-10-31-pictoarcher-design-v3.md`、`CLAUDE.md`、`AGENTS.md`、`tools/spec/build_spec_xlsx.py`、`docs/PictoArcher_仕様書.xlsx`
- 触らない：`Battle.unity`、`PlayerSystem.cs`・`BattleScene.cs`（#167）、HUD（W8-12）、`SpriteHitFlash.shader`・`.mat`（Issue の予定にはあるが、1. の理由で使わない）

## 9. 順番

1. 絵を描くスクリプトと絵2枚
2. EditMode のテストを書いて落ちるのを見る → `CharacterAuraSettings`・`CharacterAuraView`・View の変更・プレハブ・アセット → 通す
3. PlayMode のテスト → 通す
4. 3つの案（弱・中・強）を撮る（ウェーブ 40 以降の敵が多い場面、ボス戦、照明の5段階）→ **人に選んでもらう** → アセットの値を決める
5. 仕様の書き足しと `.xlsx`
6. 全部のテスト、直す前と後の写真、task-reviewer のレビュー

写真は、コミットしない撮影用の PlayMode テストを、グラフィックありのバッチモードで流して撮る（カメラの絵を PNG に書き出す）。撮れなければ、エディタの Game ビュー（540×960）で撮る。
