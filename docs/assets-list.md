# 素材一覧

取り込んだ素材をここに書く。取り込む前に、文字が入っていないか確認する。
フリー素材は、表記（クレジット）の要らないもの（CC0、OFL のフォントなど）だけを使う。クレジットは作らないので、CC-BY など表記が要る素材は使わない。ライセンス文が要るもの（OFL など）は、素材の隣に置く。
Unity Asset Store の無料の素材も、表記の要らないものは使ってよい。ただし素材のファイルそのものはリポジトリに入れない（ファイルを配ることを禁じている素材が多い）。各自が Package Manager の My Assets でダウンロードし、スクリプトで組み立てた絵だけを入れる。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Fonts/Fredoka-Variable.ttf`（ライセンス文 `Fredoka-OFL.txt`） | https://github.com/google/fonts/tree/main/ofl/fredoka | SIL Open Font License 1.1 | `Assets/_Project/Fonts/Digits.asset`（TMP の既定フォント。`0123456789+-×/%` だけを登録） | フォントアセットに数字と記号だけが入っていることを `NoTextGuardTests` が確かめる。元のフォントの `★` `⏱` はない |

## タイル・障害物

すべて Atomic Realm「Industrial Tileset - Free」（v1.1.0、Unity Asset Store、無料）の工場のタイル（`Sprites/32p/A_Factory/` の前景 `1_Industrial_Tileset_1.png` と背景の層 `2_Industrial_Tileset_1_Background.png`）から、`tools/art/build_field_art.py` で作った。座標は元のシートの左上を (0, 0) とした画素の範囲。色のルールに合わせ、絵はすべて灰色に直した（元の絵はわずかに青・紫に寄った灰で、紺の画素もあるため）。灰と青緑のほかの画素がないことは、スクリプトが最後に数えて確かめる。障害物の大きさは前の絵と同じにした（当たり判定は絵の大きさで決まるので、遊びの中身は変わらない）。

- 作り直し方：素材を Asset Store で My Assets に足し、Package Manager で Download する。できた `.unitypackage`（`~/Library/Unity/Asset Store-5.x/Atomic Realm/...`）を別のフォルダに展開し、`Sprites/32p/A_Factory/` の2枚を渡して `python3 tools/art/build_field_art.py <1_Industrial_Tileset_1.png> <2_Industrial_Tileset_1_Background.png>` を流す。そのあとエディタのメニュー PictoArcher → Field → Rebuild Field Tiles で、床と壁を 16×16 に切り分け、タイル・見た目の表・`Field_Test.prefab` を付け替える。素材そのもの（`.unitypackage` と展開したファイル）はリポジトリに入れない。
- 例外と理由：下の6枚は、素材の絵を切り出して灰色に直しただけなので、素材のファイルそのものに近い（標準 EULA では、素材のファイルそのものを配ることが禁じられている）。今回だけの例外として、これを `Assets/_Project/Art/` に入れている。床と壁はマスの位置で切れ端を選ぶタイルにするので、Unity が切り分けられる形の絵がリポジトリに要るから。リポジトリが非公開になってから push する（12/24 の山田さんの指示）。
- ネオンの線は青緑 (40, 215, 190) の1色だけ（設計書 v3 §5 の色の意味。意味の5色には入れない）。光らせず、明滅させない。
- Dieselpunk と Steampunk のシートは、茶・橙・黄が多く色のルールに合わないので使わない。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Art/Tiles/Field_Floor.png`（64×128。背景の層の (128, 0)〜(192, 128) を暗い灰に） | https://assetstore.unity.com/packages/2d/environments/industrial-tileset-free-418542 | 標準 Unity Asset Store EULA（クレジット不要） | `Art/Tiles/FloorTile.asset`（16×16 の切れ端 32 枚。`Prefabs/Field/Field_Test.prefab` の床の Tilemap）、`Data/Visuals/FieldVisual.asset` の床の枠（`Field_Floor_Whole`） | A_Factory を6倍に拡大して1枚ずつ見た。パネルの線・通気口・小さな四角だけで文字なし |
| `Assets/_Project/Art/Tiles/Field_Wall.png`（64×128。前景の (128, 0)〜(192, 128) を灰に） | 同上 | 同上 | `Art/Tiles/WallTile.asset`（16×16 の切れ端 32 枚。`Field_Test.prefab` の壁の Tilemap）、`FieldVisual.asset` の壁の枠（`Field_Wall_Whole`） | 同上 |
| `Assets/_Project/Art/Tiles/Field_Neon.png`（1×1。青緑 (40, 215, 190)） | 同上（色だけ） | 同上 | `Field_Test.prefab` の `NeonEdges`（床の縁の4本の線） | 1色だけ |
| `Assets/_Project/Art/Tiles/Obstacle_Container.png`（32×32。前景の (128, 32)〜(160, 64)） | 同上 | 同上 | `Data/Visuals/Obstacles/Container.asset` | 同上。外周 1px を明るい灰、上の縁の1つ内側の行を青緑にした |
| `Assets/_Project/Art/Tiles/Obstacle_MachineBox.png`（32×32。前景の (160, 64)〜(192, 96)） | 同上 | 同上 | `Data/Visuals/Obstacles/MachineBox.asset` | 同上 |
| `Assets/_Project/Art/Tiles/Obstacle_Pillar.png`（16×32。前景の (96, 48)〜(112, 80)） | 同上 | 同上 | `Data/Visuals/Obstacles/Pillar.asset` | 同上 |

## 強化のアイコン

Rasterloom「60 Free Game UI Icons - SVG, PNG & Tintable Sprites」（Unity Asset Store、無料）の白い線の絵（256×256、24 マスの格子に太さ 2 の線）を元に、`python3 tools/art/build_skill_icons.py` で 26 枚を組み立てた。スクリプトは、Package Manager でダウンロードした `.unitypackage`（`~/Library/Unity/Asset Store-5.x/Rasterloom/...`）を展開せずに読む。素材のファイルはリポジトリに入れていない（ライセンスで、アイコンのファイルそのものを配ることが禁じられている。組み合わせ・色の塗り替え・ゲームの中で使うことはできる。表記は要らない）。素材のデモのシーンとスクリプト（`IconTint.cs` など）は取り込んでいない。火（Fire）・雷（Lightning）・杖（Wildcard）の3枚は、素材の絵1枚に色と縁取りを付けて大きさを変えたもので、線は描き足していない（素材のファイルそのものではないが、元の絵に近い）。リポジトリは非公開で扱い、ゲームの中の絵としてだけ使う。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Art/UI/Skills/` の26枚（128×128。`SkillId` と同じ名前） | https://assetstore.unity.com/packages/slug/407082 | 標準 Unity Asset Store EULA と Rasterloom のライセンス（表記不要。アイコンのファイルそのものの再配布は不可） | `Data/Skills/` の各 `SkillDefinition` のアイコン（カードと HUD の強化の一覧） | 素材の60枚すべてに文字がないことを目で確認した。使った絵：heart、crossroads（＋）、sword、kick（走る人）、gun、skull、fire、lightning、dye（しずく）、wand。自機・矢印・壁・雪の結晶・渦・輪・ひし形は同じ太さの線で描き足した。色は意味の色だけ（回復＝緑、攻撃＝赤、氷＝青、経験値＝黄、レア＝紫。毒は黄土色、敵は灰色） |

## エフェクト

M484 Games の「Explosion Set 1」「Explosion Set 2」（OpenGameArt、CC0）から、コマの部分だけを切り出した。黒い背景は透明にした。Set 2 のシートの下の方には文字のクレジットが入っているので、シートごとは取り込んでいない（コマの部分だけを切り出し、クレジットの部分は使っていない）。30×30 のコマは透明で囲んで 32×32 にした。色の意味に合わせ、範囲の爆発（攻撃）は赤のまま、敵が消える煙と当てた火花は白〜灰色に塗り替えた。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Art/Effects/Explosion_0`〜`6.png`（32×32。Set 1 の赤い輪の段の 7 コマ） | https://opengameart.org/content/explosion-set-1-m484-games | CC0 | `Data/Visuals/Effects/Explosion.asset`（範囲の爆発） | 赤い輪だけ。文字なしを1コマずつ目で確認した |
| `Assets/_Project/Art/Effects/EnemyDeath_0`〜`7.png`（32×32。Set 2 の 30×30 の火花の玉・赤の段の 8 コマを白〜灰色に） | https://opengameart.org/content/explosion-set-2-m484-games | CC0 | `Data/Visuals/Effects/EnemyDeath.asset`（敵が消える） | 白い玉が散るだけ。文字なしを1コマずつ目で確認した |
| `Assets/_Project/Art/Effects/Hit_0`〜`3.png`（16×16。Set 2 の 16×16 の火花の玉・赤の段の初めの 4 コマを白に） | https://opengameart.org/content/explosion-set-2-m484-games | CC0 | `Data/Visuals/Effects/Hit.asset`（当てた火花） | 白い玉だけ。文字なしを1コマずつ目で確認した |

## キャラ

最後のボスは、Redshrike「Mech-48x48」（OpenGameArt、CC0）の `Mech/Walk.png`（48×48 のコマ）から、正面を向いた歩きの初めの2コマを、同じ 32×32 の枠（コマの左上から x 8・y 6）で縮めずに切り出した。色のルールに合わせ、紺・青緑の体を灰色に、金色の光を桃色に塗り替え、怒ったときの色（掛け算）が見えるよう全体を明るくした。元のシート（`MechSheet.png` の紫の背景など）は取り込んでいない。仮の絵（`Art/Placeholder/Characters/FinalBoss_0`・`_1`）は控えとして残す。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Art/Characters/Enemies/Enemy_FinalBoss.png`（64×32。32×32 の2コマ） | https://opengameart.org/content/mech-48x48 | CC0 | `Data/Visuals/Characters/FinalBoss.asset`（最後のボス。待機は1コマ目、移動は2コマ、攻撃と倒れは2コマ目） | 灰色の機械の人型と桃色の光だけ。文字なしを1コマずつ目で確認した |

プレイヤーは、チームの描き下ろしの主人公のドット絵（32×32 の4枚：待機・武器持ち待機・歩き1・歩き2）から作った。`python3 tools/art/build_player_hero.py <待機> <武器持ち待機> <歩き1> <歩き2>` で作り直せる（元の4枚はリポジトリに入れない）。元の絵は左向きなので左右を反転して右向きにそろえ、縁の半透明の点は透明度 128 未満を透明、それ以上を不透明にそろえた。色と大きさは元のまま（縮めない）。1枚 256×32（8コマ）に並べ、並びは 0 待機、1〜2 歩き、3 武器持ち待機（攻撃）、4〜7 倒れ（待機を暗くしながら足元へ潰したもの）。武器3種とも同じ絵を使う。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Art/Characters/Player/Player_Hero.png`（256×32。32×32 の8コマ） | なし（チームの描き下ろし） | チームの描き下ろし（このゲームで使う） | `Data/Visuals/Characters/Player_Gun.asset`・`Player_Laser.asset`・`Player_Launcher.asset`（武器3種のプレイヤー。待機・移動・攻撃・倒れ） | 茶色の髪と青い鎧の人だけ。文字なしを1コマずつ目で確認した |

前のプレイヤーの絵（drakzlin「Space soldier (sprite sheet 32x32)」、OpenGameArt、CC0 から作った武器ごとの16コマ）は控えとして残す。今は見た目の表から外していて、画面には出ない。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Art/Characters/Player/Player_Gun.png`（512×32。32×32 の16コマ） | https://opengameart.org/content/space-soldier-sprite-sheet-32x32 | CC0 | 使っていない（控え。前は `Data/Visuals/Characters/Player_Gun.asset`） | 白いスーツの人と灰色の銃だけ。文字なしを1コマずつ目で確認した |
| `Assets/_Project/Art/Characters/Player/Player_Laser.png`（512×32。16コマ。銃身を描き足し） | https://opengameart.org/content/space-soldier-sprite-sheet-32x32 | CC0 | 使っていない（控え。前は `Player_Laser.asset`） | 同上。描き足した銃身にも文字なし |
| `Assets/_Project/Art/Characters/Player/Player_Launcher.png`（512×32。16コマ。筒を描き足し） | https://opengameart.org/content/space-soldier-sprite-sheet-32x32 | CC0 | 使っていない（控え。前は `Player_Launcher.asset`） | 同上。描き足した筒にも文字なし |

<details><summary>前の絵の作り方</summary>

プレイヤーは、drakzlin「Space soldier (sprite sheet 32x32)」（OpenGameArt、CC0）の `trooper_stripes_all.zip` の `Trooper/` にある横並びのコマ（32×32）から、待機（`spr_trooper_idle_strip4` の3・4コマ目）、走り（`spr_trooper_run_strip12` の7〜12コマ目）、撃つ（`spr_trooper_attack_strip8` の5〜8コマ目）、倒れ（`spr_trooper_killed_strip4` の4コマ）を、縮めずに1枚 512×32（16コマ）に並べた。並びは 0〜1 待機、2〜7 走り、8〜11 撃つ、12〜15 倒れ。色のルールに合わせ、オレンジのスーツを白・灰に、赤い靴を茶色に、紫の銃を灰色に、青いバイザーを青みの少ない灰色に塗り替えた（肌の桃色はそのまま）。武器3種を見分けるため、レーザーは銃の先に細い銃身を、ランチャーは太い筒を描き足した（銃は元の絵のまま）。被弾のコマは見た目の表に枠がないので入れていない。仮の絵（`Art/Placeholder/Characters/Player_*`）は控えとして残す。

</details>

仮の絵（図形）のままだった敵5体（ボスA、地面燃焼型、落雷型、ハンマー回転型、時間制限型）は、0x72「16x16+ Robot Tileset」（itch.io、CC0、表記不要）の `0x72_16x16RobotTileset.v1.png` にある横向きのロボット（16×32 のコマ。待機4コマ・歩き8コマ）から作った。`python3 tools/art/build_enemy_robots.py <落としたシートのパス>` で作り直せる（元のシートはリポジトリに入れない）。シートの左上の見出しの字（IDLE・WALK）の所は使っていない。16×32 のコマを縮めずに 32×32 の枠の真ん中・下寄せに置き、待機4・歩き8（ハンマー回転型は元が4コマ）のあとに、攻撃2コマ（差し色を明るくしたもの）と倒れ4コマ（暗くしながら潰したもの）を足した。色のルールに合わせ、体の灰はそのままにし、差し色（橙・黄・青・緑・紫の目やランプ）を白・桃・茶に塗り替えた。灰色の体が灰色の床に沈まないよう、外側に1pxの濃い縁を付けた。仮の絵（`Art/Placeholder/Characters/BossA_*`・`Enemy_Model4_*`〜`Enemy_Model7_*`）は控えとして残す。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Art/Characters/Enemies/Enemy_RobotBossA.png`（576×32。32×32 の18コマ。シートの7段目） | https://0x72.itch.io/16x16-robot-tileset | CC0 | `Data/Visuals/Characters/BossA.asset`（ボスA。2倍で出す） | 灰色の背の高いロボと桃色の目だけ。文字なしを1コマずつ目で確認した |
| `Assets/_Project/Art/Characters/Enemies/Enemy_RobotBurner.png`（576×32。18コマ。1段目） | https://0x72.itch.io/16x16-robot-tileset | CC0 | `Data/Visuals/Characters/Enemy_Model4.asset`（地面燃焼型） | 横にタンクを背負った灰色のロボと茶色のランプだけ。文字なし |
| `Assets/_Project/Art/Characters/Enemies/Enemy_RobotStriker.png`（576×32。18コマ。9段目） | https://0x72.itch.io/16x16-robot-tileset | CC0 | `Data/Visuals/Characters/Enemy_Model5.asset`（落雷型） | 頭にアンテナの灰色のロボと白い目だけ。文字なし |
| `Assets/_Project/Art/Characters/Enemies/Enemy_RobotSpinner.png`（448×32。14コマ。4段目） | https://0x72.itch.io/16x16-robot-tileset | CC0 | `Data/Visuals/Characters/Enemy_Model6.asset`（ハンマー回転型） | 丸い胴と多脚の灰色のロボと桃色の目だけ。文字なし |
| `Assets/_Project/Art/Characters/Enemies/Enemy_RobotCountdown.png`（576×32。18コマ。6段目） | https://0x72.itch.io/16x16-robot-tileset | CC0 | `Data/Visuals/Characters/Enemy_Model7.asset`（時間制限型） | 小さい灰色のロボと白い大きな目だけ。文字なし |

## 仮の絵（自作）

本番の絵が届くまで見た目の表に入れておく絵。外から取り込んでいないので入手先とライセンスはない（この PJ で描いた）。本番の絵に差し替えたら行を消す。アイコンの絵が届かないときは、仮の絵のまま出す。届いたら同じファイル名で上書きする（`.meta` と取り込み設定はそのまま）。強化（控え）と武器のアイコンは `python3 tools/art/build_ui_icons.py` で作り直せる。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Art/Placeholder/UI/` の `Play` `Pause` `Retry` `Home` `Settings` `Locked` `Volume`（ボタン） | なし（自作） | なし（自作） | `Data/Visuals/UiIconVisual.asset` のボタンの枠 | 図形だけ。文字なしを目で確認した |
| `Assets/_Project/Art/Placeholder/UI/` の `Health` `Coin` `Experience` `Level` `Timer` `Boss` `Warning` `BarFill`（HUD） | なし（自作） | なし（自作） | `UiIconVisual.asset` の HUD の枠、HUD のバー | 図形だけ。文字なしを目で確認した |
| `Assets/_Project/Art/UI/Hud/` の `HudPlate` `HudFrame`（HUD の強化アイコンの下地と縁） | なし（自作。`tools/art/build_hud_frames.py` で描いた） | なし（自作） | `UiIconVisual.asset` の HUD の下地と縁（分類の色をコードで乗せる） | 白い角丸の板と枠だけ。文字なしを目で確認した |
| `Assets/_Project/Art/Placeholder/UI/` の `WeaponGun` `WeaponLaser` `WeaponLauncher` `CardFrame` `Trophy` `Endless`（武器・カード・結果。`Endless` は ∞ の印） | なし（自作。武器3種と `Endless` は `tools/art/build_ui_icons.py` で描いた） | なし（自作） | `UiIconVisual.asset` の武器・カード・結果の枠 | 図形だけ。武器は形で見分ける（拳銃／光線銃と光の線／太い筒と弾頭）。`Endless` は ∞ の線（白に黒い縁）だけ。文字なしを目で確認した |
| `Assets/_Project/Art/Placeholder/UI/Skills/` の26枚（強化のアイコン。`SkillId` と同じ名前） | なし（自作。`tools/art/build_ui_icons.py` で描いた） | なし（自作） | 今は使っていない（W8-09 で `Art/UI/Skills/` に替えた）。素材がダウンロードできないときの控え | 仕様書「強化」シートの「アイコンの絵」の列のとおり。6 は自機＋向きの矢印、11 は爆発＋│／─／◯。色は意味の色だけ（回復＝緑、攻撃＝赤、氷＝青、経験値＝黄、レア＝紫。毒は黄土色）。文字なしを目で確認した |
| `Assets/_Project/Art/Placeholder/UI/` の `GuideArrowKey` `GuideMouse` `GuideHand`（操作案内） | なし（自作） | なし（自作） | `UiIconVisual.asset` の操作案内の枠、`Prefabs/UI/ControlGuide.prefab` | 矢印キーは矢印だけで英字を描いていない。マウスと手は形だけ。文字なしを目で確認した |
| `Assets/_Project/Art/UI/Title/TitleLogo.png`（タイトルのロゴ。512×512） | なし（自作。`tools/art/build_title_art.py` で描いた） | なし（自作） | `Title.unity` のロゴの Image | 銃を構えたピクトグラムの人（白）、灰色の銃、赤い狙いの印、足元の影。文字なしを目で確認した。届いた絵があれば同じファイル名で上書きする |
| `Assets/_Project/Art/UI/Title/TitleWordmark.png`（タイトルの文字。1024×512） | なし（自作。`tools/art/build_title_art.py` で描いた。字は Fredoka の Bold） | なし（自作。字は SIL Open Font License 1.1） | `Title.unity` の Wordmark の Image | ゲームの名前「PICTO / GUNMAN」（白、暗い縁取り、灰色の影）。文字を使ってよいのはこの絵だけ（設計書 v3 §5 の例外） |
| `Assets/_Project/Art/UI/Menu/MenuBackdrop.png`（タイトルとホームの背景の地。540×960） | なし（自作。`tools/art/build_menu_backdrop.py` で描いた） | なし（自作） | `Prefabs/UI/MenuBackdrop.prefab` の地の Image（全面。`Title.unity` と `Home.unity`） | 上がやや明るい暗い灰青の地に、周りのぼかし、奥と手前の2本の床の線（端は消える）。意味の5色は使っていない。文字なしを目で確認した |
| `Assets/_Project/Art/UI/Menu/MenuWalker_0`〜`MenuWalker_3.png`（歩くピクトグラムの人、4コマ。128×256） | なし（自作。`tools/art/build_menu_backdrop.py` で描いた） | なし（自作） | `Data/Visuals/MenuBackdropSettings.asset` の歩くコマ（背景の人の影） | 白い人の形だけ（色はゲームの中で灰色にする）。文字なしを目で確認した |
| `Assets/_Project/Art/UI/Menu/MenuRobot_Chaser.png`・`MenuRobot_Shooter.png`・`MenuRobot_Bomber.png`（ロボットの影。128×128） | なし（自作。`tools/art/build_menu_backdrop.py` で、ゲームの敵の絵 `Art/Characters/Enemies/Enemy_Chaser.png`・`Enemy_Shooter.png`・`Enemy_Bomber.png` の1コマ目の形を白い影にした） | なし（自作。元の敵の絵3枚も外部の素材ではなく、チームのキャラ担当が描いたドット絵（#45 で取り込んだ）） | `MenuBackdrop.prefab` のロボットの影 | 形だけの白い影（色はゲームの中で灰色にする）。文字なしを目で確認した |
| `Assets/_Project/Art/UI/Menu/MenuDust.png`（漂う粒。32×32） | なし（自作。`tools/art/build_menu_backdrop.py` で描いた） | なし（自作） | `MenuBackdrop.prefab` の粒 | 白いぼけた点だけ。文字なし |
| `Assets/_Project/Art/UI/SideBackdrop.png`（iPad の比率の画面で、盤面の左右の余りに出す背景。432×1920） | なし（自作。`tools/art/build_side_backdrop.py` で描いた） | なし（自作） | `Prefabs/UI/SideBackdrop.prefab` の `Side Backdrop View` の `Picture`（`Root.unity`。左右とも同じ1枚で、右は左右を反転。差し替えはこの1枠） | 地下の工場の壁の機械と配管の暗い絵。盤面に接する側（右端）に細い暗い青緑の線。意味の5色は使っていない。文字なしを目で確認した |
| `Assets/_Project/Art/Placeholder/UI/MedalGold.png`・`MedalSilver.png`・`MedalBronze.png`（ランキングの 🥇🥈🥉。128×128） | なし（自作。`tools/art/build_medal_icons.py` で描いた） | なし（自作） | `UiIconVisual` の `_medalGold`・`_medalSilver`・`_medalBronze`（ランキングの1〜3位） | 灰色のリボンと、くすんだ金・銀・銅の面に順位の数字（ゲームと同じ数字のフォント）。数字のほかに文字なしを目で確認した。金は黄とまぎれないよう彩度を落とした。届いた絵があれば同じファイル名で上書きする |
| `Assets/_Project/Art/Placeholder/UI/Music.png`・`MusicMute.png`・`VolumeMute.png`・`Minus.png`・`Plus.png`・`Back.png`（設定の ♪、消音の ♪ と 🔊、−、＋、←。128×128） | なし（自作。`tools/art/build_settings_icons.py` で描いた） | なし（自作） | `UiIconVisual` の `_music`・`_musicMute`・`_volumeMute`・`_minus`・`_plus`・`_back`（設定の画面） | 白い図形だけ。消音は × を添える。文字なしを目で確認した。届いた絵があれば同じファイル名で上書きする |
| `Assets/_Project/Art/Placeholder/UI/ControlFollow.png`・`ControlPad.png`（操作方法の手と左右の矢印、円とつまみ。128×128）、`PadBase.png`・`PadKnob.png`（戦いの画面に出るコントロールパッドの円とつまみ。256×256） | なし（自作。`tools/art/build_settings_icons.py` で描いた） | なし（自作） | `UiIconVisual` の `_controlFollow`・`_controlPad`（設定の画面）、`_padBase`・`_padKnob`（`Prefabs/UI/MovePad.prefab`） | 白い図形だけ。パッドは半透明の白。文字なしを目で確認した。届いた絵があれば同じファイル名で上書きする |
| `Assets/_Project/Art/Placeholder/Effects/PullRing_0`〜`PullRing_5`（吸い寄せの渦、48×48・6コマ） | なし（自作。Pillow で描いた） | なし（自作） | `Data/Visuals/Effects/PullRing.asset`（強化「敵の死亡時に吸い寄せ」とカードの実演） | 縮む輪と回る腕だけ。白と濃い灰で、5色と文字なしを目で確認した |
| `Assets/_Project/Art/Effects/CharacterAura.png`（体のまわりの縁取り。白い丸いぼかし、48×48）・`CharacterShadow.png`（足元の影。白い楕円のぼかし、32×12） | なし（自作。`tools/art/build_character_aura.py` で描いた） | なし（自作） | `Prefabs/Player/Player.prefab`・`Prefabs/Enemies/Chaser.prefab`・`ChaserLarge.prefab` の `CharacterAuraView`（色は `Data/Visuals/PlayerAura`・`EnemyAura` で塗る） | 白いぼかしだけ。文字なしを目で確認した |

## 音

効果音と曲はすべて OpenGameArt の CC0（表記不要）。どの出来事にどの音を鳴らすかは `Data/Visuals/SoundTable.asset` の枠で決める（差し替えは枠を替えるだけ）。

| ファイル | 入手先URL | ライセンス | 使用箇所 | 文字の確認 |
|---|---|---|---|---|
| `Assets/_Project/Audio/SE/laserSmall_000.ogg`（Kenney「Sci-fi Sounds」） | https://opengameart.org/content/sci-fi-sounds | CC0 | 銃を撃つ（ShotGun） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/laserRetro_002.ogg`（Kenney「Sci-fi Sounds」） | https://opengameart.org/content/sci-fi-sounds | CC0 | レーザーを撃つ（ShotLaser） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/laserLarge_000.ogg`（Kenney「Sci-fi Sounds」） | https://opengameart.org/content/sci-fi-sounds | CC0 | ランチャーを撃つ（ShotLauncher） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/impactMetal_000.ogg`（Kenney「Sci-fi Sounds」） | https://opengameart.org/content/sci-fi-sounds | CC0 | 敵に当たる（EnemyHit） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/explosionCrunch_000.ogg`（Kenney「Sci-fi Sounds」） | https://opengameart.org/content/sci-fi-sounds | CC0 | 範囲の爆発が当たる（Explosion） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/explosionCrunch_002.ogg`（Kenney「Sci-fi Sounds」） | https://opengameart.org/content/sci-fi-sounds | CC0 | 敵を倒す（EnemyKilled） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/lowFrequency_explosion_000.ogg`（Kenney「Sci-fi Sounds」） | https://opengameart.org/content/sci-fi-sounds | CC0 | 中ボス・ボスを倒す（BossKilled） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/forceField_000.ogg`（Kenney「Sci-fi Sounds」） | https://opengameart.org/content/sci-fi-sounds | CC0 | プレイヤーの被弾（PlayerDamaged） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/lowFrequency_explosion_001.ogg`（Kenney「Sci-fi Sounds」） | https://opengameart.org/content/sci-fi-sounds | CC0 | プレイヤーの死亡（PlayerDied） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/pepSound1.mp3`（Kenney「Digital Sound Effects」） | https://opengameart.org/content/63-digital-sound-effects-lasers-phasers-space-etc | CC0 | 経験値を拾う（PickupExperience） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/retro_coin_01.ogg`（rubberduck「50 CC0 retro / synth SFX」） | https://opengameart.org/content/50-cc0-retro-synth-sfx | CC0 | コインを拾う（PickupCoin） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/power_up_01.ogg`（rubberduck「50 CC0 retro / synth SFX」） | https://opengameart.org/content/50-cc0-retro-synth-sfx | CC0 | レベルアップ（LevelUp） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/confirmation_001.ogg`（Kenney「Interface Sounds」） | https://opengameart.org/content/interface-sounds | CC0 | カードを取る（CardChosen） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/zapThreeToneUp.mp3`（Kenney「Digital Sound Effects」） | https://opengameart.org/content/63-digital-sound-effects-lasers-phasers-space-etc | CC0 | ウェーブを全滅させる（WaveCleared） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/select_001.ogg`（Kenney「Interface Sounds」） | https://opengameart.org/content/interface-sounds | CC0 | ボタン（Button） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/power_up_05.ogg`（rubberduck「50 CC0 retro / synth SFX」） | https://opengameart.org/content/50-cc0-retro-synth-sfx | CC0 | クリアのジングル（RunCleared） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/SE/lowDown.mp3`（Kenney「Digital Sound Effects」） | https://opengameart.org/content/63-digital-sound-effects-lasers-phasers-space-etc | CC0 | 負けのジングル（RunFailed） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/BGM/singularity_calm.mp3`（vitalezzz） | https://opengameart.org/content/singularity-0 | CC0 | Home の曲 | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/BGM/brute_force_loop.mp3`（vitalezzz） | https://opengameart.org/content/brute-force | CC0 | 戦いの曲（ウェーブ 0〜20） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/BGM/claimed_by_the_void_loop.mp3`（vitalezzz） | https://opengameart.org/content/claimed-by-the-void | CC0 | 戦いの曲（ウェーブ 21〜40） | 音なので画面に文字は出ない |
| `Assets/_Project/Audio/BGM/virtual_rush_loop.mp3`（vitalezzz） | https://opengameart.org/content/virtual-rush | CC0 | 戦いの曲（ウェーブ 41〜50） | 音なので画面に文字は出ない |
