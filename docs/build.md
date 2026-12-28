# ビルドの手順（Mac・Windows）

PC 向けに、縦長のウィンドウで遊べるアプリを作る手順。

## 設定（ProjectSettings に入っているもの）

| 項目 | 値 |
|---|---|
| ウィンドウ | 540×960（基準 270×480 の2倍）。起動はウィンドウ表示（Fullscreen Mode は Windowed）。大きさは変えられる |
| 全画面 | 切り替えてよい（Allow Fullscreen Switch）。Pixel Perfect Camera（`Prefabs/System/MainCamera.prefab`、Crop Frame は Windowbox）が整数倍で拡大し、余りは黒い帯になる。縦長で 9:16 より横に広い画面（iPad の 3:4 など）だけは、高さいっぱいに拡大して左右を背景の絵で埋める |
| スプラッシュ画面 | 出さない（Show Splash Screen はオフ） |
| 最初のシーン | Build の 0 番の `Root.unity`。そのあと Title、Home と進む |
| スクリプトの実行方式 | Mono（PC 向けの既定） |
| アプリ名 | Pictogunman（Product Name。OS がウィンドウやメニューに出す名前で、画面の中ではない） |

ウィンドウの大きさを変えても盤面の 9:16 の比は保たれ、余りは黒い帯になる。ウィンドウを縦長のまま 9:16 より横に広げたとき（540×960 の横だけを広げたときも）は、黒い帯の代わりに、盤面が高さいっぱいに広がって左右に背景の絵が出る（#163）。横長にすると黒い帯に戻る。

## 用意するもの

- Unity 6000.5.10f1 に、Unity Hub の Installs → 歯車 → Add modules から次を足す。
  - Mac 向け：Mac Build Support (Mono)
  - Windows 向け：Windows Build Support (Mono)
- Mac のアプリは Mac で、Windows のアプリは、そのモジュールを入れた Mac か Windows で作れる。

## エディタで作る

1. File → Build Profiles を開く。
2. 左の一覧から macOS か Windows を選び、Switch Platform を押す（初めてのときは時間がかかる）。
3. Scene List が Root、Title、Home、Battle、Result、Pause、Ranking、Settings の順で、全部にチェックが入っていることを確かめる。
4. Build を押し、出力先にリポジトリ直下の `Builds/Mac/` か `Builds/Windows/` を選ぶ。`Builds/` は git に入らない。

## コマンドで作る

エディタを開いたままだと同じプロジェクトでは動かない。エディタを閉じるか、`git worktree add --detach ../PictoArcher-build develop` で作った別のコピーで実行する（初めてのときは読み込みに時間がかかる）。

```bash
UNITY=/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity
P=$(pwd)
"$UNITY" -batchmode -nographics -quit -projectPath "$P" -buildTarget OSXUniversal -buildOSXUniversalPlayer "$P/Builds/Mac/Pictogunman.app" -logFile "$P/Logs/build-mac.log"
"$UNITY" -batchmode -nographics -quit -projectPath "$P" -buildTarget Win64 -buildWindows64Player "$P/Builds/Windows/Pictogunman.exe" -logFile "$P/Logs/build-windows.log"
```

- どちらのコマンドも Mac で実行して確かめた（2026-12-12。Windows 版は Windows Build Support (Mono) を入れてから）。
- 終了コードが 0 で、ログの最後のほうに `Build Finished, Result: Success.` があれば成功。
- ビルドのあと、`Assets/Settings/` の URP の設定や `ProjectSettings/ProjectSettings.asset` に Unity が書き足すことがある。ビルドのためだけの変更なので、コミットしない（`git checkout -- <ファイル>` で戻す）。

## できるもの

- Mac：`Builds/Mac/Pictogunman.app`（Intel と Apple シリコンの両方で動く）。
- Windows：`Builds/Windows/` のフォルダごと（`Pictogunman.exe`、`Pictogunman_Data/`、`UnityPlayer.dll` など）。exe だけでは動かない。
- `Pictogunman_BurstDebugInformation_DoNotShip` は調べもの用。人に渡すものに入れない。

## 渡すときと開くとき

- Mac のアプリには署名がない。ダウンロードしたアプリを開くと止められるので、一度開こうとしてから、システム設定 → プライバシーとセキュリティ の「このまま開く」を押す。自分の Mac で作ったアプリはそのまま開ける。
- Windows では SmartScreen の画面が出ることがある。「詳細情報」→「実行」で開く。
- 保存のファイルは `Application.persistentDataPath` に置かれる（Mac は `~/Library/Application Support/DefaultCompany/Pictogunman/`、Windows は `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Pictogunman\`）。会社名（Company Name）を変えると場所が変わり、前の保存は読まれなくなる。

## 作ったら確かめること

2026-12-12 に Mac 版で、下の項目を操作して確かめた（Title → Home → 武器選び → 戦い → ⏸ → 🏠、全画面の出入り）。Windows 版は、この Mac で作れることまでを確かめた（起動は Windows の PC で確かめる）。

- ウィンドウが縦長 540×960 で開き、Root → Title → Home と進む。
- 画面に文字が出ていない（スプラッシュ画面もない）。
- 横長の画面（ふつうの PC）で全画面にすると、整数倍で拡大され、余りが黒い帯になる。縦長で 9:16 より横に広い画面では、盤面が高さいっぱいに拡大され、左右は背景の絵で埋まる（#163。ビルドでの目視は未確認）。
- 全画面でも、UI（Title・Home・戦いの HUD と ⏸・⏸ の画面・設定・ランキング）は盤面の中に出て、黒い帯には出ない。黒い帯を押しても何も起きない（#142。Mac 版での目視は未確認）。時間制限型の敵の最後の3秒に縁を赤く点滅させる帯（`Prefabs/Enemies/Countdown.prefab`）も、盤面の縁に出る。
- Home で武器を押すと印と上の枠の攻撃の実演が替わり（銃は速い弾、レーザーは一瞬の光線、ランチャーは爆発）、▶ でその武器のまま戦いが始まる。⏸ で止まる。
- Windows 版も、Windows の PC で上と同じように起動して遊べる（2026-12-12 の時点では未確認）。

確かめて気づいたこと：

- Retina の Mac では、540×960 ピクセルのウィンドウは 270×480 ポイントで、画面の上では小さく見える（設定どおり）。全画面にすると 3 倍などの整数倍に広がる。
- 全画面のとき、戦いの盤面は中央に整数倍で出て左右が黒い帯になるが、HUD（★、コイン、HP のバー、⏸）は Canvas が画面全体に広がるので、黒い帯の側の画面の端に出ていた。#142 で直した：各シーンの Canvas の UI を「盤面の枠」（`Board`、1080×1920）に入れ、Root の `BoardFrameSystem` が画面の大きさに合わせて、枠の位置と倍率を盤面（Pixel Perfect Camera と同じ式）にそろえる。重ねシーン（⏸・設定・ランキング）の暗い板も盤面だけを覆う。戦いの途中で作る UI（時間制限型の敵の縁の点滅）は、作った System が `GameContext.BoardFrames` に枠を頼み、Root が同じフレームのうちに合わせる。
