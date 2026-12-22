# Implementation Plan: 移動を指の動きについてくる操作にする（#159）

**Spec**: `docs/speckit/159-finger-follow-move/spec.md`（PR #166 のブランチ。マージ前）
**Branch**: `feature/t159-finger-follow-move`（develop から）

## やり方の要点

- 指の「前のフレームからの移動量」（画面のピクセル）を、盤面のユニットに直して「このフレームで動きたい距離」にする。
- 動きたい距離 ÷（速さの上限 × 経過時間）を、長さ 1 までに切って移動の向きと強さにする。上限より速い分は捨てる（ためない）。
- 押した最初のフレームは移動量 0（瞬間移動しない）。離したら 0。キーボードが押されていればキーボードを使う（今と同じ）。
- 画面の大きさによらない比にするため、「画面1ピクセル＝盤面の何ユニットか」を使う（全画面の黒い帯を除いた盤面の高さから計算する）。

## 手順（テストを先に書く）

1. **Core：`MoveVectorResolver`**（`Scripts/Core/Movement/`）
   - `Resolve(keyboard, dragging, fingerDeltaPixels, worldUnitsPerPixel, sensitivity, maxSpeed, deltaTime)` に作り直す。
   - 先に `MoveVectorResolverTests` を書き直して失敗を見る：
     - キーボードがあればキーボード（長さ 1 まで）
     - 上限より遅い指の動き d → 返す値 × 上限 × 経過時間 ＝ 感度 × d × worldUnitsPerPixel
     - 上限より速い指の動き → 長さ 1（それ以上にならない）
     - 押していない／移動量 0／経過時間 0 → 0
2. **Game：`PlayerMoveInput`**（`Scripts/Game/Player/`）
   - 押し始めのフレームで前の位置を今の位置にそろえる（移動量 0）。毎フレーム前の位置を更新する。押し始めは `wasPressedThisFrame` で見る。
   - `IMoveInput.ReadMove(float deltaTime, float maxSpeed)` に変え、`PlayerSystem` から上限（`MoveSpeed × 強化の倍率`）と経過時間を渡す。
   - 盤面のピクセルとユニットの比はコンストラクターで受け取る（下の「決めてほしいこと」）。
3. **Game：`PlayerStats` とアセット**
   - `_dragRadiusPixels` を `_dragSensitivity`（初期値 1＝指と自キャラが盤面の上で同じだけ動く）に替える。`PlayerStats.asset` と `DataFormatTests` を直す。
4. **Core：`ControlGuide`**（手の絵のアニメ）
   - 今は「手が出て戻る」（固定スティックの動き）。新しい操作に合わせ、「押したまま向きへなぞる → 指を上げて戻る」にする。`HandPressed`（押している間 true）を足す。
   - 先に `ControlGuideTests` を直して失敗を見る。`ControlGuideView` は指を上げている間、手を薄く出す。
5. **テストの偽物の入力**：`PlayerPlayModeTests`、`EnemyAttackDamagePlayModeTests` の `FakeInput` を新しい形に合わせる（中身は変えない）。
6. **確かめ**：`tools/run-editmode-tests.sh` と `tools/run-playmode-tests.sh`（Unity のエディタを閉じて）。そのあと Battle をウィンドウ（540×960）と全画面で動かし、円を描いて追いつくか・指を止めてすぐ止まるかを見る。

## 決めてほしいこと（触るファイルが Issue の外に出る）

「画面1ピクセル＝盤面の何ユニットか」は、今は `RootScene` の中（`BoardFrameSystem` と Pixel Perfect Camera）にしかない。

- **案1（推奨）**：`RootScene` がこの比を計算して `GameContext` に置き（読み取り専用のプロパティ。画面の大きさが変わったら更新）、`BattleScene` が `new PlayerMoveInput(context)` で渡す。Issue の外の `GameContext.cs`・`RootScene.cs`・`BattleScene.cs`（1行）を触る。シーンの `.unity` は触らない。
- **案2**：画面の高さで割るだけにする。触るファイルは Issue の中で済むが、全画面で黒い帯があると比が最大で約1割ずれ、FR-005 を満たさない。

## 残る小さなずれ（直さない）

- 一時停止やカード選択の間は入力を読まない。指を離して押し直したときは、押したフレームを `wasPressedThisFrame` で見て動かさない（テスト `PressAgainWhileNotRead_DoesNotJump`）。
- 残るのは、押したまま一時停止やカード選択に入り、その間に指を動かし、押したまま戻ったとき。戻った最初の1フレームだけ前の位置との差で動く。上限で切るので、動きは最大で「上限 × 1フレーム」（約 0.1 ユニット）。完全に消すには `BattleScene.OnOverlayClosed` から入力を戻す必要がある。
