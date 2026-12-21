# 計画：バトル中の HUD の作り直し（#160、W8-12）

spec：`docs/speckit/160-battle-hud-refresh/spec.md`（PR #166）。決めたこと（12/21）は spec の「決めたこと」のとおり。
ここでは、spec が残した「作るときに決めること」を決め、触るファイルと順番、テストを書く。

## 1. 画面の並び（Canvas/Board 1080×1920、端の余白 40）

上から下へ。数字は Board の上の端・左の端からの px。

| 段 | 左 | 真ん中 | 右 |
|---|---|---|---|
| 1段目（y 40〜96） | コインの絵 56×56 ＋ 枚数（数字） | 段階の点 ◆（多段のウェーブの間だけ） | ⏸（押せる所 128×128、絵 112×112。x 912〜1040、y 40〜168） |
| 2段目（y 112〜168） | ★ の絵 56×56 ＋ n（数字）、その右に経験値バー（x 208〜880、高さ 16、細い縁つき） | | （⏸ の続き） |
| 3段目（y 184〜） | 武器と強化のアイコン 80×80、間 10。左上から右へ並べ、11個で次の段へ折り返す | | |

- 画面の下の HP（絵・バー・`120/150`）は消す。下には何も出さない（ボス戦のときだけ下にボスのバー。次の行）。
- **ボスの HP バー**：今の上の真ん中（y 250 あたり）はアイコンの2段目とぶつかるので、**画面の下の真ん中**（下の端から 80、760×80、💀＋バー）へ移す。消した HP の場所なので、戦う場所の見え方は今と変わらない。
- **段階の点 ◆**：ウェーブの数字を消すので、1段目の真ん中に置く（今と同じく多段のウェーブの間だけ。出た段階は白、まだの段階は薄く）。
- **ウェーブの数字**：上の `23/50` は消す。始まりの真ん中の大きな `23/50`（約1.5秒）は残す。
- HUD の帯の高さ：上 264（アイコン1段のとき）。今は上 176＋下 364。SC-001 を満たす。

## 2. 強化アイコンの分類と色（「背景（色で分類）」と「縁に色」）

`SkillDefinition` に分類（`SkillCategory`）を足し、26枚の定義に入れる。アイコンの下地（色を薄く）と縁（細い線）をこの色にする。
§5 の5色は意味の合う分類（回復＝緑、レア＝紫）だけに使い、ほかは5色の外の色にする【提案】。

| 分類 | 強化 | 色 |
|---|---|---|
| 回復 | Heal、MaxHpUp | 緑（回復） |
| 自機の力 | AttackUp、AttackSpeedUp、MoveSpeedUp、AreaUp、Shrink、ExpGainUp | 灰 |
| 弾の数 | FrontShot、DiagonalShot、SideShot、RearShot、MultiShot | 橙 |
| 弾の性質 | WallBounce、EnemyBounce、Pierce | 桃 |
| 属性 | Fire、Ice、Lightning、Poison | 茶 |
| 追加の攻撃 | Orbiter、DeathBlastVertical、DeathBlastHorizontal、DeathBlastRing、DeathPull | 白 |
| 特別 | Wildcard | 紫（レア。アイコンも紫の杖） |
| （武器） | 先頭の武器の絵 | 濃い灰の下地に白い縁 |

色は `UiIconVisual` に表として持つ（調整値。コードに書かない）。

## 3. 縁（「バトル中の UI に縁」）

- 角の丸い枠の絵を2枚足す（`tools/art/build_hud_frames.py` で描く。白で描いて Image の色で染める。9スライス）：
  - `Art/UI/Hud/HudFrame.png`：細い線だけ（中は透明）
  - `Art/UI/Hud/HudPlate.png`：中まで塗った板
- つける所：強化アイコン（下地＝板、縁＝枠。分類の色）、経験値バー（白い枠、薄く）、ボスのバー（白い枠）。
- #161 のオーラ（ぼかした光）と見分けがつくよう、縁はぼかさない線にする。

## 4. 頭の上の HP（スト6のゲージの考え方）

- 数字（`Number`、TextMeshPro）を消す。
- 枠（暗い縁）・遅れて減る分（白）・今の HP（緑）の3枚にする。
- 減ったとき、白い分は少し待ってから今の HP まで減る。回復したときは白い分もすぐ上がる。
- 待つ秒数（0.4）と減る速さ（1秒に最大 HP の 80%）は HeadHp のプレハブの調整値。
- 計算は Core の `TrailingGauge`（`Scripts/Core/Combat/`）に置き、先に EditMode テストを書く。

```csharp
public sealed class TrailingGauge
{
    public TrailingGauge(float holdSeconds, float drainPerSecond);
    public float Value { get; }   // 今の割合 0〜1
    public float Trail { get; }   // 遅れて減る分の割合（Value 以上）
    public void Set(float ratio); // 下がったら待ち時間をやり直す。上がったら Trail も同じ所へ
    public void Tick(float deltaTime);
}
```

## 5. ⏸

押せる所を 128×128、絵を 112×112 にする（今は両方 160×160）。右上の余白 40 は今のまま。

## 6. 触るファイル

Issue に書いてあるもの：

- `Scripts/Game/UI/HudView.cs`：`_wave` と `SetWave` を消す。ボスのバーの場所はシーンの値。
- `Scripts/Game/UI/HudStatusView.cs`：HP の3つ（`_hpIcon` `_hpFill` `_hp`）と `SetHp` を消す。`SetSkill` に分類の色を渡す。
- `Scripts/Game/UI/HudSkillSlotView.cs`：下地と縁の Image を足し、色を受け取る。
- `Scripts/Game/UI/HudSystem.cs`：`SetWave`・`SetHp` の行を消し、分類の色を渡す。頭上の HP に `deltaTime` を渡す。
- `Scripts/Game/UI/HeadHpView.cs`：数字を消し、`TrailingGauge` で2本のバーを出す。
- `Scripts/Game/Data/SkillDefinition.cs`（`_category` を足す）と `Data/Skills/` の26枚
- `Scripts/Game/Data/UiIconVisual.cs` と `Data/Visuals/UiIconVisual.asset`（分類の色の表、武器の枠の色）
- `Prefabs/UI/HudStatus.prefab`、`HudSkillSlot.prefab`、`HeadHp.prefab`、`Scenes/Battle.unity`（Hud の中と ⏸）
- `Art/UI/Hud/`（新しい枠の絵2枚）
- 設計書 §10、`tools/spec/build_spec_xlsx.py`（画面表示シートの HUD の表と画面の見本、作業工程に W8-12 の行、改訂履歴）、`docs/PictoArcher_仕様書.xlsx`

Issue に書いていないが要るもの（この計画を OK にしてもらえれば触る）：

- `Scripts/Game/Data/SkillCategory.cs`（新しい enum）
- `Scripts/Core/Combat/TrailingGauge.cs` と `Tests/EditMode/TrailingGaugeTests.cs`（新しい）
- `tools/art/build_hud_frames.py`（新しい。枠の絵を描く）
- `Tests/PlayMode/HudStatusPlayModeTests.cs`、`Tests/PlayMode/WaveFlowPlayModeTests.cs`：消した HP とウェーブの数字を確かめている所を、新しい並びの確認に直す
- `BattleScene.cs` は触らない予定（`HudSystem` の引数を変えない）

触らないもの：キャラの見た目（W8-13）、フィールドの絵（W8-16）、`Root.unity` ほかのシーン。

## 7. 順番

1. `TrailingGauge` のテストを書いて失敗を見てから作る（EditMode）。
2. `SkillCategory` と `SkillDefinition._category`、26枚の分類、`UiIconVisual` の色の表。全部の強化に分類が入っていることを EditMode テストで確かめる。
3. 枠の絵2枚をスクリプトで描いて取り込む（Bilinear、9スライスの境目を .meta に）。
4. View とプレハブ（HudSkillSlot → HudStatus → HeadHp）を直す。
5. `Battle.unity` の Hud（ウェーブの数字を消す、◆ とボスのバーを動かす、⏸ を小さくする）を直す。
6. HudSystem を直し、PlayMode テストを新しい並びに合わせる。
7. 設計書 §10 と仕様書のスクリプトを直し、.xlsx を作り直す。
8. EditMode・PlayMode を全部流す → `task-reviewer` → コミット。
9. 前と後の画面の写真を撮る（エディタを開いて Game ビュー 540×960 で撮る。撮れなければ山田さんに頼む）。

## 8. テスト

- EditMode：`TrailingGaugeTests`（下がる・待つ・減る・回復で上がる・0〜1 に収まる）、強化の分類が全部入っていて色の表の数と合う。
- PlayMode（`HudStatusPlayModeTests`）：HP の部品がない、コインが ★ の行より上、★ が経験値バーの左、経験値バーの高さ 16 以下、アイコンがバーより下、下地の色が分類の色、文字は数字と記号だけ（今のテストのまま）。
- PlayMode（`WaveFlowPlayModeTests`）：上にウェーブの数字がなく、始まりの大きな `1/50` は出る。頭上の HP に TextMeshPro がない。⏸ が 128×128。ボスのバーは隠れている。
- `NoTextGuardTests`・`ArchitectureGuardTests` を含む全部が通ること。

## 9. 気をつけること

- 仕様書のスクリプトの作業工程に W8-11〜16 の行はまだない。ここでは W8-12 の行だけ足す。ほかのタスクの PR も同じ所に行を足すので、あとでぶつかったら並べ直す。
- 強化の分類の色（表 2）は【提案】。見て合わなければ `UiIconVisual` の値だけで直せる。
