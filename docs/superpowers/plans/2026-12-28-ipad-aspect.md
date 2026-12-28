# iPad の画面比率にする（W8-15、#163）実装計画

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 3:4 の縦の画面で、盤面を 9:16 のまま高さいっぱいに広げ、左右の余りを背景の絵で埋める。9:16 と横長の画面の見た目は変えない。

**Architecture:** 盤面の範囲は今までどおり Core の `BoardViewport` が1か所で決める。縦長で 9:16 より幅の広い画面だけ「高さいっぱい」の式に分ける。カメラは同じ条件で Pixel Perfect Camera の Crop Frame を Stretch Fill に替える。UI は `BoardFrameSystem` が盤面に合わせるので、各シーンは直さない。左右の絵は Root に置いた1つのプレハブが受け持つ。

**Tech Stack:** Unity 6000.5.10f1、URP 2D（Pixel Perfect Camera）、uGUI、NUnit、Pillow（絵を描くスクリプト）

**Spec:** Issue #163、`docs/superpowers/specs/2026-10-31-pictoarcher-design-v3.md` §3・§11

## 決めること

| 決めること | 選んだ案 | 理由 | ほかの案 |
|---|---|---|---|
| どの画面で広げるか | 縦長（幅 ≦ 高さ）で、9:16 より幅の広い画面だけ | PC の全画面（横長）の見た目を変えない、という決まりを守れる | 横長でも左右に絵を出す |
| 広げ方 | 高さいっぱい。整数倍でない倍率も許す | 整数倍だけだと 1536×2048 は 4倍（1080×1920）で、上下に帯が残る | 整数倍のまま上下左右を絵で埋める |
| カメラ | プレハブは Windowbox のまま、実行中だけ Stretch Fill に替える | 9:16 と横長の描き方を1つも変えない | プレハブごと Stretch Fill にする（PC の全画面の大きさが変わる） |
| 左右の絵の置き場所 | Root の Overlay の Canvas（どのシーンの UI より手前、押しても受けない） | 全画面で同じ絵が出て、シーンごとに置かなくてよい。画面の揺れの影響を受けない。タイトルとホームの背景を歩く影は盤面の外まで出るので、手前の絵で隠す | 各シーンに置く／いちばん後ろに置き、歩く影をマスクで切る（横長の見た目も変わる） |
| 絵 | `tools/art/build_side_backdrop.py` で描く（灰と控えめな青緑だけ） | ダウンロードなし。色の意味の5色を使わない | `MenuBackdrop.png` を使う（戦いの床の横では工場に見えない） |
| 差し替え | `SideBackdrop.prefab` の `_picture` 1つ。右は左右を反転 | 絵を1枚替えれば両側が変わる | 左右で別の絵 |

## Global Constraints

- 遊べる広さ、出現位置、障害物の配置、調整値は変えない。Player Settings（540×960）も変えない。
- `MainCamera.prefab` は直さない。元の位置 (0, 0, -10) と揺れの戻しを壊さない。
- 画面に文字を出さない。赤・緑・黄・青・紫を背景で目立たせない。
- `ArchitectureGuardTests` に例外を足さない。

## Review Focus

- `BoardViewport` の式が Pixel Perfect Camera の Stretch Fill の範囲と1ピクセルもずれないこと。
- 画面の大きさを変えたとき（3:4 ⇄ 9:16 ⇄ 横長）に、カメラ・UI・左右の絵がそろって切り替わること。

## Task 1：盤面の計算（Core）

**Files:** `Scripts/Core/Common/BoardViewport.cs`、`Tests/EditMode/BoardViewportTests.cs`

- [x] 失敗するテスト：1536×2048 → (192, 0, 1152, 2048)、720×960 → (90, 0, 540, 960)、割り切れない 1488×2266。`FillsHeight` は 3:4 で true、9:16・横長・細長で false。3:4 の盤面の外が左右だけであること
- [x] `FillsHeight(screenWidth, screenHeight, refWidth, refHeight)` を足し、`Calculate` から使う
- [x] 今までの期待値（540×960、1512×982、3456×2234 など）がそのまま通る

## Task 2：左右の絵

**Files:** `tools/art/build_side_backdrop.py`、`Art/UI/SideBackdrop.png`

- [x] 432×1920 の絵を描く。盤面に接する側を右端とし、足りない画面では外側が切れる

## Task 3：カメラと左右の絵をつなぐ（Game）

**Files:** `Scripts/Game/UI/SideBackdropView.cs`、`Scripts/Game/UI/BoardAspectSystem.cs`、`Scripts/Game/Scenes/RootScene.cs`、`Prefabs/UI/SideBackdrop.prefab`、`Scenes/Root.unity`、`Tests/EditMode/BoardAspectSystemTests.cs`、`Tests/EditMode/SceneSetupTests.cs`、`Tests/PlayMode/BoardFramePlayModeTests.cs`

- [x] `SideBackdropView`：`Init()`、`Show(Rect board, int screenHeight)`、`Hide()`
- [x] `BoardAspectSystem`：画面の大きさが変わったときだけ、Crop Frame と左右の絵を合わせる。`Dispose` で Crop Frame を戻す
- [x] `RootScene` の `Init`／`LateTick`／`Dispose` から呼ぶ

## Task 4：写真で確かめる

- [x] 直す前と後に、540×960・720×960・1536×2048・1512×982（後は割り切れない 1488×2266 も）で全画面を撮る（一時的な PlayMode テスト。コミットしない。写真は `Logs/`）
- [x] 9:16 は直す前と画素で比べる。3:4 は黒い帯の割合を数える（10% 以下）

## Task 5：文書

- [x] 設計書、`CLAUDE.md`、`AGENTS.md`、`README.md`、`docs/build.md` の比率と範囲の記述
- [x] `tools/spec/build_spec_xlsx.py` に W8-15 の行と版 1.28 の履歴を足し、`.xlsx` を作り直す
