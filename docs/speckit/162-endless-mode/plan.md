# Implementation Plan: ウェーブ50のあとのエンドレスモード（#162）

**Spec**: `docs/speckit/162-endless-mode/spec.md`（PR #166 のブランチ。マージ前）
**Branch**: `feature/t162-endless-mode`（develop の eefa057 から）

## やり方の要点

- 50 の最後のボスを倒したら、その瞬間の秒を「クリアの秒」として覚え、止まらずに休みを挟んで 51 へ進む（Result へは行かない）。プレイが終わるのは死んだときだけ。そのときの結果は「クリアした・到達ウェーブ 63・クリアの秒（50 の時点）」になる。
- 51 からは 26〜50 の組をくり返す（51→26 … 75→50、76→26 …）。75・100… は 50 の定義（最後のボス）をもう一度出す。敵の HP と攻撃の倍率は、今の線形の式（`WaveHpScaling`・`WaveDamageScaling`・後半の伸び）をウェーブ番号のまま使うので、51 以降も下がらずに伸び続ける。
- 50 の上限で切っている所（`WaveSequence`・`RunResult` の例外、`SaveData`・`RankingEntry` の 50 にそろえる所、表示の `n/50`）を外す。50 は「クリアの線」として残す（`WaveLayout.TotalWaves` の名前と値は変えない）。
- ランキングは到達ウェーブの多い順 → 同じならクリアが先 → 秒の短い順（クリアは 50 のクリアの秒、クリアしていないならプレイの秒）。
- エンドレスは ∞ の絵（仮の UI アイコン。`tools/art/build_ui_icons.py` で文字なしで描く）で見せる。数字は TMP の数字だけ。

## 手順（テストを先に書く）

1. **Core：`WaveLayout`**（`Scripts/Core/Waves/`）
   - `SourceWave(int wave)` を足す：1〜50 はそのまま、51 以降は 26〜50 をくり返した元のウェーブ番号。0 以下は例外。
   - `GetKind(wave)` は 50 を超えたら `SourceWave` の種類を返す（75・100… は FinalBoss。今 GetKind を使っているのはテストだけ）。`IsEndless(wave)`（wave > 50）を足す。
   - 先に `WaveLayoutTests` に足して失敗を見る：51→26、55→30、75→50、76→26、100→50、101→26、0 は例外、51 以降の種類。
2. **Core：`WaveSequence`**
   - 50 をクリアしたら `Cleared`（新しいイベント。1回だけ）を出し、Completed にせず CurrentWave を 51 にして Resting へ（今の休み→Fighting の流れのまま）。startWave の上限を外す（0 以上）。`Completed` と `WavePhase.Completed` はどこも使わなくなるので消す（`Stop` は残す）。
   - 先に `WaveSequenceTests` を直して失敗を見る：50 のクリアで `Cleared` が1回出て Resting、休みのあと `WaveStarted(51)`、51 のクリアでは `Cleared` が出ない、startWave 60 で始められる。
3. **Core：保存とランキング**（`Scripts/Core/Save/`、`Scripts/Core/Waves/BestRecord.cs`）
   - `SaveData`：`BestWave` は 0 以上（上限なし）。クリア済みなら `max(BestWave, 50)`。`RankingEntry` の `ReachedWave` も同じ。保存の版（v3）とファイルの形は変えない（下の「決めてほしいこと」2）。
   - `RankingEntry.RanksAbove`：到達ウェーブの多い順 → クリアが先 → 秒の短い順。
   - `RankingLine`：`IsEndless`（クリア済みで到達ウェーブ > 50）と `WaveText`（"63"）を足す。クリアしていない行は今の "23/50" のまま。
   - 先に `SaveDataTests`・`RankingEntryTests`・`RankingTableTests`・`RankingLineTests`・`BestRecordTests` を直して失敗を見る：63 を保存→読み直しで 63（SC-005）、9999 もそのまま、負は 0、クリア済みで 30 なら 50、古い v1〜v3 の保存がそのまま読める（SC-002）、並びの新しい順序。
4. **Core：倍率の確かめ（SC-004）**
   - コードは直さない見込み。`WaveHpScalingTests`・`WaveDamageScalingTests` に「51〜100 の各ウェーブの倍率が前のウェーブ以上」を足す（今の調整値で計算）。
5. **Game：進行**（`Scripts/Game/Run/`、`Scripts/Game/Data/`）
   - `RunDefinition.WaveFor(wave)` は `WaveLayout.SourceWave(wave)` で定義を引く。倍率と段階の数はウェーブ番号のまま（`WaveStages.Seconds` と照明は直さない。照明は最後の段階のまま）。
   - `RunSystem`：`Cleared` を受けたら `IsCleared = true`、`ClearSeconds = ElapsedSeconds` を覚え、`RunCleared` の効果音と `Cleared` のイベント（BattleScene が受ける。手順7）を出す。終わる（`IsOver`）のは死んだときだけ。`IWaveStatus.TotalWaves` は残す（50 の線）。
   - `RunResult`：到達ウェーブの上限を外す。`ClearSeconds`（クリアなら 50 の秒、そうでなければプレイの秒）と `PlaySeconds`（統計に足す合計）に分ける。`GameContext.FinishRun` の `Stats.Add` は `PlaySeconds` を使う。
   - `DebugRunSettings`：始めるウェーブの範囲を 1〜100 にする（51 以降を試せるように）。
6. **Game：表示**（`Scripts/Game/UI/`、`Data/Visuals/UiIconVisual.asset`、`Art/Placeholder/UI/Endless.png`）
   - ∞ のアイコンを `build_ui_icons.py` に足して描き、`UiIconVisual` に `Endless` を足す。
   - HUD の始まりの大きな表示：50 までは今の "23/50"、51 からは分母なしの "63"（Battle.unity とプレハブは触らない）。
   - Result（`ClearView`）：🏆・⏱・コインの下に「∞ 63」の行を足す（51 以降まで進んだときだけ出す）。`Result.unity` を直す。
   - Home（`HomeView`）：クリア済みで最高が 51 以上なら ⏱ の最短タイムの横に「∞ 63」。`Home.unity` を直す。
   - ランキング（`RankingRowView`）：エンドレスの行は 🏆 の代わりに ∞ と到達ウェーブ、そのあとに ⏱ の時間。`Ranking.unity` を直す。
   - `DefeatView` は今のまま（クリアしていない死は 50 以下なので "n/50"）。
7. **Game：シーン**（`BattleScene`、`PauseScene`）
   - `PauseScene`：🏠 と ↻ は今の `RequestScene` をやめ、`CloseOverlay(数字)`（🏠＝1、↻＝2）で下の `BattleScene` に返す。
   - `BattleScene.OnOverlayClosed`：50 をクリアしていなければ今と同じ（🏠 は Home、↻ は Battle へ。何も記録しない）。クリアしていれば、そこで終えたことにして死んだときと同じ結果（クリア・到達ウェーブ・クリアの秒・コイン）を `FinishRun` で記録して Result へ行く（🏠 も ↻ も Result。↻ のあとは Result の ↻ でやり直せる）。
   - プレイが死んで終わるときは今の `IsOver` → `FinishRun` の流れのまま。結果はクリアなら PendingCoins も足す（今と同じ）。
8. **テスト**
   - EditMode：`NoTextGuardTests`・`ArchitectureGuardTests` を含め全部。`DefeatViewTests`・`DigitTextTests` の 50 の前提を見直す。
   - PlayMode：`WaveFlowPlayModeTests`（50 を全滅させても Result へ行かず 51 が始まる＝SC-001、51 の敵が 26 の定義、エンドレスで死ぬと Result が ClearView ＋ ∞ の行）。`SceneFlowPlayModeTests`（クリアの流れを「50 をクリア→死ぬ→Result」に、ランキングと Home の "63"）。
   - 音を消したワークツリーで `tools/run-editmode-tests.sh` と `tools/run-playmode-tests.sh`。Result・Home・ランキングの前と後のスクリーンショット。
9. **文書**（最後。develop を取り込んでから）
   - 設計書 v3（ウェーブ・保存・ランキング・§10）と世界観、`tools/spec/build_spec_xlsx.py` に W8-14 の行と変更を足し、`.xlsx` を作り直す（W8-12 の状態は触らない。黄色のセルは前の `.xlsx` から引き継がれる）。#161 と同じファイルなので、#161 が先にマージされたら取り込んでから直す。

## 決めたこと（12/22、山田さん）

1. ⏸ → 🏠（と ↻）でエンドレスの途中でやめたとき：**そこで終えたことにする**。50 のクリア後にやめたら、死んだときと同じく記録して（ランキング・コインも）Result へ行く（手順7）。50 より前にやめたときは今と同じく何も記録しない。
2. 保存の形：**上限を外すだけ**（案A）。欄を足さず、`BestWave`・ランキングの `ReachedWave` の 50 の上限を外す。保存の版は v3 のまま。Spec の「Key Entities」の「エンドレスの一番のウェーブ（新しく足す）」は `BestWave` が兼ねると書き直す。
3. 51 以降の強さ：**今の伸びのまま**。新しい調整値は足さず、今の `RunDefinition` の調整値（HP の伸び、後半の HP の伸び、攻撃の伸び）がそのまま 51 以降も効く。FR-003 の「伸び方は調整値」はこの調整値で満たす。
4. 見せ方：**この見せ方で進める**。始まりの大きな表示は 51 から分母なしの数字だけ、∞ は Result・Home・ランキングに出す。`Battle.unity` は触らない。

## Spec に入れる直し

Spec（`docs/speckit/162-endless-mode/spec.md`）は PR #166（下書き）のブランチにあり、まだ develop にない。#166 がマージされたら develop を取り込み、この PR で次を直す（それまでは、この plan の「決めたこと」が正）。

- 「決めたこと」に上の 1〜4 を足す（⏸ → 🏠 は plan で「そこで終えたことにする」と決めた）。
- 「Key Entities」の保存の記録：「エンドレスの一番のウェーブ（新しく足す）」→「一番のウェーブ（50 を超えてよい。エンドレスの最高を兼ねる）」。
- 「Assumptions」の 51 以降の組み合わせと照明の「仮に置いた」→ 決めたこととして書く。

## 重なり

- `BattleScene.cs`・`GameContext.cs` は PR #167（#159、レビュー待ち）も触る。#167 の変更はコンストラクターの引数とプロパティ1つだけで、こちらは別の所なので、#167 が先にマージされたら develop を取り込んでから PR を出す。
- 設計書・`build_spec_xlsx.py`・`.xlsx` は #161 とぶつかるので最後に直す。
- `PauseScene.cs` も触る（🏠・↻ を下のシーンに返す）。シーンは `Result.unity`・`Home.unity`・`Ranking.unity` を触る。ほかのセッションが同時に触っていないか、直す前にもう一度確かめる。

## 残る小さなずれ

- Issue の触るファイルの `WaveStages.cs` は直さない（50 を超えても最後の秒のまま）。`FieldLighting.cs` も直さない（最後の段階のまま）。`WaveGroupPlan.cs` はエディタの生成ツールだけが使い、どのウェーブ番号でも動くので直さない。
- 大きなダメージの数字があふれないか（Edge Cases）は、`WaveDamageScaling.Apply` が int の上限で止めるのを確かめるだけにする。ダメージの数字の表示の幅は PlayMode で 100 まで進めて見る。
- `WavePhase.Completed` を消すので、ほかに使っている所がないことをビルドとテストで確かめる。
