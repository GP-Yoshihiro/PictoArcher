# Feature Specification: ウェーブ50のあとのエンドレスモード

**Feature Branch**: `feature/t162-endless-mode`（Issue #162、35p [W8-14]）
**Created**: 2026-12-20
**Status**: Draft
**Input**: User description: "ウェーブ50をクリア後、エンドレスモード"（動作テストの指摘 12/20）

## 今の形（確かめた事実）

- `WaveLayout.TotalWaves = 50`（定数）。50 は最後のボス（`WaveKind.FinalBoss`）で、倒すと `RunSystem.IsCleared` になり Result へ移る。
- 50 に頼っている所：
  - Core：`WaveLayout.GetKind`（50 を超えると例外）、`WaveStages.Seconds`、`SaveData.BestWave`、`RankingEntry.ReachedWave`（クリアなら 50 にそろえる）、`RankingLine`
  - Game：`RunResult`（50 を超えると例外）、`RunSystem`、`HudSystem`（`23/50`）、`DefeatView`、`HomeView`
- ランキングは、クリアしたものが先で、クリア同士は秒の短い順、クリアしていないもの同士は到達ウェーブの多い順（`RankingEntry`）。
- 5ウェーブで1組、5つ目がボス（`WaveGroupPlan`）。照明は10ウェーブごとに5段階（`FieldVisual`）。
- 敵の HP と攻撃は、ウェーブが進むほど上がる（`WaveHpScaling`・`WaveDamageScaling`）。

## User Scenarios & Testing *(mandatory)*

### User Story 1 - 50 をクリアしたあとも続けて遊べる (Priority: P1)

50 の最後のボスを倒すと、クリアが記録される。そのあと、プレイヤーはそのまま 51 以降のウェーブへ進める。
倒れるまで続き、倒れたら Result に出る。

**Why this priority**: 指摘そのもの。

**Independent Test**: デバッグの設定で 49 から始め、50 を倒したあと 51 が始まり、倒れたら Result に出ることを PlayMode テストで見る。

**Acceptance Scenarios**:

1. **Given** 50 の最後のボスを倒した, **When** 倒れる演出が終わる, **Then** クリアが記録され、[NEEDS CLARIFICATION: そのまま 51 へ進むか、続けるか終えるかを選ぶ画面（▶ と 🏠 の絵）を出すか]
2. **Given** エンドレスの最中, **When** 新しいウェーブが始まる, **Then** 敵は 50 より強くなり続ける
3. **Given** エンドレスの最中, **When** 倒れる, **Then** Result に到達ウェーブが出る

### User Story 2 - エンドレスの記録が残る (Priority: P2)

クリアの記録とは別に、エンドレスで何ウェーブまで行ったかが保存とランキングに残る。

**Why this priority**: 記録が残らないと続ける理由がない。

**Independent Test**: 保存の読み書きとランキングの並べ方を EditMode テストで確かめる。

**Acceptance Scenarios**:

1. **Given** 50 をクリアして 63 で倒れた, **When** ランキングを見る, **Then** [NEEDS CLARIFICATION: ランキングの並べ方。①今のまま（クリアは秒で並べ、エンドレスの到達は別の欄）、②クリアしたもの同士は到達ウェーブの多い順、のどちらか]
2. **Given** 古い保存（エンドレスの前の形）, **When** 読み込む, **Then** 壊れずに読め、エンドレスの記録は 0 になる

### Edge Cases

- 51 以降のウェーブの種類（普通・ボス）と敵の組み合わせ：1〜50 の組をくり返すか、新しく作るか
- 照明の段階（5段階）を超えたときの色
- HUD のウェーブの表示：`63/50` のような分母は使えない。エンドレスの間は分母なし（`63`）か、別の絵を添える
- 敵の HP・攻撃の伸びが大きくなりすぎて、数字の表示（ダメージの数字）があふれない
- ウェーブの段階の秒（`WaveStages.Seconds` は最後のウェーブまでで計算している）
- 50 のクリアで Result に行かなくなると、今の PlayMode テスト（Root → Home → Battle → Result）の流れが変わる

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: 50 の最後のボスを倒したら、クリアとクリアの秒を保存する MUST（今と同じ）
- **FR-002**: クリアのあと、51 以降のウェーブへ進める MUST
- **FR-003**: 51 以降の敵は、ウェーブが進むほど強くなる MUST。伸び方は ScriptableObject の調整値にする MUST
- **FR-004**: エンドレスで到達したウェーブを保存し、ランキングに出す MUST
- **FR-005**: 古い保存を読み込めて、値の確かめと直し（`SaveData`）を通る MUST
- **FR-006**: 画面に文字を出さない MUST。エンドレスであることは絵（例：∞ のスプライト）で見せる
- **FR-007**: 50 の上限を前提にしている所（例外を投げる所・50 にそろえる所）をすべて直し、EditMode テストを先に書く MUST（原則 IV）
- **FR-008**: 仕様の変更なので、設計書（§10・ウェーブ・保存・ランキング）と仕様書を同じ PR で直す MUST

### Key Entities

- **1回のプレイの結果**：到達ウェーブ（50 を超えてよい）、クリアしたか、クリアの秒、武器
- **保存の記録**：一番のウェーブ、クリアしたか、エンドレスの一番のウェーブ（新しく足す）
- **ランキングの行**：上と同じ項目と並べ方

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 50 をクリアしたあと 51 が始まる（PlayMode テスト）
- **SC-002**: 古い保存を読み込むテストが通る
- **SC-003**: EditMode・PlayMode のテストが全部通る

## Assumptions

- 51 以降の敵の組み合わせは、1〜50 の組（5ウェーブで1組）をくり返し、強さだけ上げる、と仮に置いた（決めるのは plan のとき）
- 照明は最後の段階（41〜50）のままにする、と仮に置いた

## Issue #162 との照らし合わせ

- 合っている：保存とランキングの決め事、古い保存、テストを先に書くこと、W8-12 と同時に進めないこと
- 足りない：触るファイルに `Scripts/Core/Waves/WaveStages.cs`・`WaveHpScaling.cs`・`WaveDamageScaling.cs`・`WaveGroupPlan.cs`、`Scripts/Core/Waves/FieldLighting.cs`、`Scripts/Game/Run/RunResult.cs`・`IWaveStatus.cs`、`Scripts/Game/UI/DefeatView.cs`・`HomeView.cs`、`Scripts/Core/Save/RankingLine.cs`、PlayMode テストを足す
- 足りない：51 以降の敵の組み合わせ・照明・HUD の分母の扱い（Edge Cases）が決まっていない
- 大きさ：Core・保存・ランキング・UI・PlayMode の流れに広がるので、見積もり（Issue の工数）を見直す。保存とランキング、ウェーブの続き、UI の3つに分けてもよい
- 日程：「週：W8 〜 W8」だが 8週目は今日（12/20）まで
