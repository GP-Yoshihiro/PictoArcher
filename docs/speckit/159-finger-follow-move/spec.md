# Feature Specification: 移動を指の動きについてくる操作にする

**Feature Branch**: `feature/t159-finger-follow-move`（Issue #159、35m [W8-11]）
**Created**: 2026-12-20
**Status**: Draft
**Input**: User description: "操作を指の動きについてくる様に修正"（動作テストの指摘 12/20）

## 今の動き（確かめた事実）

- `PlayerMoveInput` が、押した位置（`_dragOrigin`）から今の位置への向きを `MoveVectorResolver.Resolve` に渡す。
  押した位置は押している間ずっと動かない（固定のスティック）。指を大きく動かしても、自キャラは一定の速さでその向きに進むだけ。
- キーボード（WASD・矢印）がドラッグより優先される。
- 操作の案内（`ControlGuideSystem`）は `DragOffset` で手の絵を動かして見せている。

## User Scenarios & Testing *(mandatory)*

### User Story 1 - 指を動かすと自キャラがついてくる (Priority: P1)

プレイヤーは画面のどこかを押したまま指（マウス）を動かす。自キャラは指の動きに遅れずについてくる。
指を止めると、自キャラも止まる（か、決めた操作のとおりに動く）。

**Why this priority**: 指摘そのもの。今の固定スティックは「押した所から離れるほど進む」だけで、指と自キャラの動きが合わない。

**Independent Test**: Battle で押したまま指を円を描くように動かし、自キャラが同じ形を描くか（案A）、指の向きへ遅れなく向きを変えるか（案B）を見る。

**Acceptance Scenarios**:

1. **Given** 戦いの最中, **When** 押したまま指を右へ動かす, **Then** 自キャラが遅れずに右へ動く
2. **Given** 押したまま, **When** 指を止める, **Then** 自キャラは決めた操作のとおりに止まる（案A）か進み続ける（案B）
3. **Given** 押したまま, **When** 指を離す, **Then** 自キャラはすぐ止まる
4. **Given** キーボードを押している, **When** 同時にドラッグする, **Then** キーボードが優先される（今と同じ）

### User Story 2 - 操作の案内が新しい操作に合う (Priority: P2)

初めて遊ぶ人に、手の絵のアニメが新しい操作のしかたを見せる。

**Why this priority**: 案内が古い操作のままだと、文字がないぶん誤解を生む（原則 I）。

**Independent Test**: チュートリアルの間に手の絵の動きを撮り、新しい操作と同じ動きかを見る。

**Acceptance Scenarios**:

1. **Given** 操作の案内が出ている, **When** 手の絵が動く, **Then** 手の動きと自キャラの動きの関係が新しい操作と同じ

### Edge Cases

- 指が盤面の外（HUD の上、画面の端）へ出たとき：自キャラは壁で止まり、指の位置との差がたまり続けない
- 押した瞬間：自キャラが押した所へ飛ばない（瞬間移動しない）
- ⏸ やカードを押したとき：移動の入力にしない
- 一時停止から戻ったとき：押しっぱなしの古い位置で急に動かない
- 全画面（整数倍の拡大、Windowbox）とウィンドウで、同じ指の動きに対する自キャラの動きが同じ

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: 押したまま指を動かすと、自キャラが指の動きについてくる MUST。方式は [NEEDS CLARIFICATION: 案A「指を動かした分だけ自キャラも動く（相対移動）」か、案B「スティックの中心が指を追う（追従スティック）」か]
- **FR-002**: 指を離すと自キャラは止まる MUST
- **FR-003**: キーボードの入力はドラッグより優先する MUST（今と同じ）
- **FR-004**: 感度・追従の半径などの数値は ScriptableObject の調整値にする MUST（原則 III）
- **FR-005**: 画面の大きさ（ウィンドウ・全画面）が変わっても、指の動きと自キャラの動きの比は同じ MUST
- **FR-006**: 自キャラの速さの上限（`PlayerStats` の移動の速さ）を超えない MUST。超えると敵の弾をよけるゲームの調整が崩れる
- **FR-007**: 操作の案内の手の絵のアニメを新しい操作に合わせる MUST

### Key Entities

- **移動の入力の状態**：押しているか、押し始めの位置、前のフレームの指の位置（案A）またはスティックの中心（案B）

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 指を止めてから自キャラの動きが決めたとおりになるまで、1フレーム以内
- **SC-002**: 動作テストで「指についてこない」という指摘が出ない
- **SC-003**: キーボードだけで遊んだときの動きは今と同じ（PlayMode テストが通る）

## Assumptions

- 対象は今の PC 版のマウスのドラッグ（タッチの画面がある PC のタッチも同じ入力で読む）。iPad・iPhone のタッチ操作そのものは #163 と8週間の範囲の外の話
- 計算は Core に置き、EditMode テストを先に書く（原則 IV）

## Issue #159 との照らし合わせ

- 合っている：触るファイル（`PlayerMoveInput`・`MoveVectorResolver`・`PlayerStats`・`ControlGuide`）、テストを先に書くこと
- 足りない：速さの上限（FR-006）と、画面の大きさで比が変わらないこと（FR-005）が終わりの条件にない
- 足りない：案内の手の動き（`DragOffset`）は Core の `Scripts/Core/Common/ControlGuide.cs` が計算している。触るファイルとテスト（`ControlGuideTests`）に足す
- 日程：Issue は「週：W8 〜 W8」だが、8週目は 12/14〜12/20 で今日が最終日。9週目以降の扱いにするか決める
