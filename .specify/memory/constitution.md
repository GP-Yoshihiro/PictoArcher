# PictoArcher Constitution

この文書は Spec Kit（`/speckit-*`）が仕様を確かめるときに使う、ルールの要約である。
正本は `CLAUDE.md`、`docs/development-rules.md`、`docs/superpowers/specs/2026-11-14-coding-rules-design.md`、
設計書 `docs/superpowers/specs/2026-10-31-pictoarcher-design-v3.md` と世界観 `2026-10-31-worldview-sf-final.md`。
食い違ったら正本が勝ち、この文書を正本に合わせて直す。

## Core Principles

### I. 画面に文字を出さない（変えられない）

- 画面に出してよいのは数字と記号（`★5` `×2` `⏱ 30` `+20%` `23/50` など）とスプライトの絵だけ。
  アルファベット・かな・漢字、`LV` `HP` `BOSS` などの略語・単位は MUST NOT。
- 例外はタイトル画面のゲームの名前（ロゴの絵）だけ。開発ビルドやデバッグ表示も同じ。
- 取り込む素材は、文字（看板、ロゴ、張り紙、画面の表示）が入っていないかを先に確かめる MUST。
- 操作の案内は手・矢印キー・マウスの絵のアニメで見せ、キーの絵に英字を描かない。
- `NoTextGuardTests` が通らない変更は出さない。

理由：言語に頼らずに遊べることが、このゲームの決まりの中心だから。

### II. 色の意味を守る

- 赤＝危険・攻撃、緑＝回復、黄＝コイン・経験値、青＝防御・氷、紫＝レア。
- この5色は UI・拾うもの・エフェクトの意味だけに使う MUST。敵の体の主な色、フィールドの主な色や照明には
  使わない MUST NOT。プレイヤーの弾は白。
- 敵の攻撃は、必ず先に赤い線・赤い円で予告する MUST。
- 例外を作るときは、設計書と `CLAUDE.md` に例外として書き足してから使う。

理由：色だけで意味が伝わるようにするため（原則 I の裏側）。

### III. 実行順と設計の規則（変えられない）

- Unity の標準ライフサイクル（`Update` など）を書くのは `Main` だけ。`Main` → シーン（`SceneBase`）→ System の順に、
  ソースに書いた順で呼ぶ。`Time.` を読むのは `Main` だけ。
- 当たり判定は `CollisionRelay2D`、ボタンは `UiButtonRelay` が受け取るだけで、処理と入力の読み取りは Tick の中。
- 禁止：`Find` 系、`Camera.main`、コルーチン、`Invoke`、`async`、シングルトン、static の書き換えられる値、
  インスペクターで onClick に関数をつなぐこと。
- 継承は骨組み（`SceneBase`、`DefinitionAsset<T>`）だけ、ほかは `sealed`。敵は定義（ScriptableObject）と
  動く部品の組み合わせで作る。
- 層は `Core`（純粋な C#）← `Game` ← `Editor`。Core で使ってよい UnityEngine のものは数学の型だけ。
- 数値（HP、攻撃力、速度、出現数、色の濃さなど）は ScriptableObject の調整値にし、コードに直接書かない。
  ScriptableObject は実行中に書き換えない。
- `ArchitectureGuardTests` に例外を足して通さない（足すなら人に伝え、PR に理由を書く）。

理由：1人で8週間の範囲を回すために、どこに何があるかと呼ばれる順を一つに決めている。

### IV. テストを先に書く

- `Core` のルールは、先に EditMode テストを書き、失敗を確かめてから実装する MUST。
- シーンや `Main` を触ったら PlayMode テスト（Root → Home → Battle → Result、Pause の開け閉め）を流す。
- EditMode と PlayMode のテストが全部通ってから PR を出す。

理由：見た目では分からない壊れ方（順序、保存、ウェーブの進み）を早く見つけるため。

### V. 1タスク＝1 Issue＝1ブランチ、同じファイルを同時に触らない

- 作業の前に、開いている Issue・PR・ブランチ・ワークツリーを見て、同じ作業や同じファイルを触る作業がないか確かめる MUST。
- Issue に書いてあること以外をしない。書いていないファイルを直したくなったら、直さずに人に伝える。
- `Root.unity`・`Home.unity`・`Battle.unity`・`Result.unity`・`Pause.unity` は同時に2つの作業で編集しない。
- ブランチは `develop` から `<プレフィックス>/t<Issue番号>-<短い英語>` で切る。Spec Kit の `001-…` のブランチは使わない。

理由：Claude と Codex のセッションを同時に動かすので、重なりを先に防ぐ。

## 画面・絵・世界観の決まり

- 画面は縦長 9:16。描画の基準は 270×480（Pixel Perfect Camera、Orthographic Size 15）、1ユニット＝16px。
  UI は uGUI の Canvas（Scale With Screen Size、基準 1080×1920）に、画面の端を基準に余白をとって置く。
- iPad・iPhone への対応そのもの（タッチ操作、ビルド、比率）は8週間の範囲外（設計書 v3）。範囲に入れるなら仕様の変更。
- ドット絵はキャラクター（プレイヤー、敵、中ボス、ボス）だけで、32×32（Point）。UI の絵はドット絵にしない（Bilinear）。
- 世界観は SF（ロボット系）、主人公はパワースーツの兵士（`2026-10-31-worldview-sf-final.md`）。
- 1回のプレイは 50 ウェーブ（`WaveLayout.TotalWaves`）。
- カメラは追いかけない。元の位置は (0, 0, -10)。
- コードの名前は世界観に依存させず、役割で付ける。

## 開発の流れ

- 仕様を変えるときは、決めたことを Issue に残し、設計書（`.md`）と `tools/spec/build_spec_xlsx.py` を同じ PR で直して
  `.xlsx` を作り直す（開発ルール §10）。仕様書の作業工程に行を足す。
- Spec Kit の仕様（`spec.md`）は `docs/speckit/<Issue番号>-<短い英語>/` に置く。Issue の本文と食い違ったら、
  人に見せて、どちらに合わせるか決めてから直す。`/speckit-specify` は何も言わないと `specs/` に作るので、
  `SPECIFY_FEATURE_DIRECTORY=docs/speckit/<Issue番号>-<短い英語>` を伝えてから呼ぶ。Spec Kit の `001-…` の
  ブランチは作らない（git の拡張は入れていない）。
- push と PR の作成は人の OK をもらってから。`develop`・`main` へは直接入れない。人が差分を読み、
  `task-reviewer` か CodeRabbit のレビューを通してからマージする。

## Governance

- この文書は正本の要約で、正本より優先しない。正本が変わったら同じ PR でこの文書も直す。
- 版の上げ方：原則の削除・意味の変更は MAJOR、原則や節の追加は MINOR、言い回しの直しは PATCH。
- `/speckit-specify`・`/speckit-plan`・`/speckit-analyze` は、仕様がこの文書の原則とぶつかる点を必ず挙げる。
  ぶつかる仕様は、例外として正本に書き足すか、仕様の方を直すかを人が決める。

**Version**: 1.0.0 | **Ratified**: 2026-12-20 | **Last Amended**: 2026-12-20
