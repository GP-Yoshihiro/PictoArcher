# Feature Specification: iPad の画面比率にする

**Feature Branch**: `feature/t163-ipad-aspect`（Issue #163、35q [W8-15]）
**Created**: 2026-12-20
**Status**: Draft
**Input**: User description: "iPadの画面比率にする（現状のものを拡大するイメージ）"（動作テストの指摘 12/20）

## 今の形（確かめた事実）

- 画面は縦長 9:16。Pixel Perfect Camera の基準は 270×480（`Prefabs/System/MainCamera.prefab`、Crop Frame は Windowbox）。
- ウィンドウは 540×960（Player Settings）。全画面では整数倍に拡大し、余りは黒い帯。
- UI の Canvas Scaler は基準 1080×1920。幅と高さの合わせ方はシーンで違う：Battle・Pause・Result は 0.5、Title・Home・Settings・Ranking は 0（幅に合わせる）。3:4 では、0 のシーンは UI が今と同じ幅で縦に余り、0.5 のシーンは UI が少し大きくなる。
- 盤面の範囲は `BoardFrameSystem` が `BoardViewport.Calculate`（Core）で出している。3:4 で盤面をどう出すかはここが主役で、#160 の「UI が盤面の中に収まる」（#142）の土台でもある。
- 設計書と CLAUDE.md：「のちに iPad・iPhone へ対応させるので 9:16 で作り、UI は画面の端を基準に置く（対応そのものは8週間の範囲外）」。
- #25（35 [W8-03] Windows と Mac のビルド）がまだ開いていて、同じ Player Settings を触る。

## User Scenarios & Testing *(mandatory)*

### User Story 1 - iPad の比率（3:4）の画面で遊べる (Priority: P1)

iPad の比率（縦 4：横 3）の画面で、黒い帯ばかりにならずに遊べる。今の盤面がそのまま大きく見える。

**Why this priority**: 指摘そのもの。

**Independent Test**: エディタの Game ビューを 3:4（例 1536×2048）にして Battle を撮り、盤面と UI の収まりを見る。

**Acceptance Scenarios**:

1. **Given** 3:4 の画面, **When** Battle を開く, **Then** 9:16 の盤面が高さいっぱいに拡大され、左右の余りは背景の絵で埋まっている（12/21 決定。遊べる広さと調整は同じ）
2. **Given** 3:4 の画面, **When** HUD を見る, **Then** UI が画面の端から余白をとって置かれ、盤面の外にはみ出さない
3. **Given** 9:16 の画面（今の PC 版）, **When** 遊ぶ, **Then** 今と同じに見える

### Edge Cases

- 整数倍の拡大（Pixel Perfect）では 3:4 の画面にぴったり合わないことがある：余りの帯の色、または背景の絵
- Home・Result・Pause・タイトルの画面も 3:4 で崩れない
- 操作（ドラッグ）の半径が画面の大きさで変わらない（#159 と関係する）
- 選ばなかった案（盤面を広げる）では、敵の出現位置・障害物の配置・ウェーブの調整が変わる

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: 3:4（1536×2048）の画面で、黒い帯が画面の広さの 10% を超えない MUST（左右の余りは背景の絵で埋める）。今の設定（整数倍の拡大と Windowbox）だと、3:4 では盤面は 4倍の 1080×1920 で、左右に 228 ずつ黒い帯が出る
- **FR-002**: 9:16 の画面（今の PC 版のウィンドウと全画面）の見た目は今と同じ MUST
- **FR-003**: すべての画面（Title・Home・Settings・Ranking・Battle・Result・Pause）の UI が 3:4 で収まる MUST
- **FR-007**: 盤面の範囲は `BoardFrameSystem`・`BoardViewport` で出す MUST。UI は盤面の端に合わせる（左右の背景の上には UI を置かない）
- **FR-004**: 画面に文字を出さない MUST。左右に足す背景の絵も文字なしを確かめてから取り込む MUST（原則 I）
- **FR-005**: 「iPad 対応は8週間の範囲外」と書いてある設計書・CLAUDE.md・仕様書を、範囲を変える仕様の変更として同じ PR で直す MUST
- **FR-006**: #25 のビルドの設定（Player Settings のウィンドウの大きさ）とぶつけない MUST

### Key Entities

- **画面の比率の設定**：基準の解像度、拡大のしかた、余りの扱い（帯の色・背景の絵）

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 3:4 と 9:16 の両方で全画面を撮り、盤面と UI が収まっている
- **SC-002**: 9:16 の撮った画面が今と同じ
- **SC-003**: EditMode・PlayMode のテストが全部通る

## Assumptions

- この Issue は PC 版の画面を 3:4 に合わせるところまでで、iPad 向けのビルド（iOS の書き出し、タッチ、ストアの設定）は含まない
- 「iPad の比率」は 3:4（iPad の多くの機種）として書いた。11 インチ・13 インチの iPad Pro は約 0.7 で、3:4 との差は小さい

## Issue #163 との照らし合わせ

- 合っている：案A・案B を決めること、設計書・CLAUDE.md・仕様書の範囲の書き換え、#25 が先、文字なしの確認
- 足りない：「iPad 向けのビルドは含まない」と範囲を Issue に書いていない（Assumptions）。範囲がはっきりしないと、iOS の書き出しまで入ると受け取られる
- 足りない：Title・Home・Settings・Ranking・Result・Pause の画面の確認が終わりの条件にない（FR-003）。触るファイルに `Title.unity`・`Home.unity`・`Settings.unity`・`Ranking.unity`・`Result.unity`・`Pause.unity` と各画面の UI のプレハブ、`BoardFrameSystem.cs`・`Core/Common/BoardViewport.cs`（と `BoardViewportTests`）を足す
- 12/21 に盤面は広げないと決めたので、障害物の配置（`Data/Obstacles/`）・出現位置・調整値は触らない
- 先に要るもの：#25 は今も開いている。#160 も同じ `Battle.unity` を触るので、#160 のあとに進める（先に要るものに W8-12 を足す）
- 日程：「週：W8 〜 W8」だが 8週目は今日（12/20）まで

## 決めたこと（12/21）

- 盤面は 9:16 のまま高さいっぱいに拡大し、左右に背景の絵を足す。遊べる広さと調整は変えない
- UI は盤面の端に合わせる
