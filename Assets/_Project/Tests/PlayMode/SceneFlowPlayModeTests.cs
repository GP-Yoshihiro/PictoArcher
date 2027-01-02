using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using PictoArcher.Game;
using ControlMode = PictoArcher.Core.ControlMode;

namespace PictoArcher.Tests.PlayMode
{
    public class SceneFlowPlayModeTests
    {
        // 保存は Main が読むので、前のテストの記録や武器を持ち越さないよう、毎回消してから始める
        [SetUp] public void ClearSave() => SaveFileIsolation.Clear();

        const int MaxFrames = 300;

        [UnityTest]
        public IEnumerator Root_ShowsTheTitleFirst_AndThePlayIconPulses()
        {
            SceneManager.LoadScene(SceneTransform.RootSceneName);
            yield return null;
            yield return RootLoader.WaitForActiveScene("Title");
            Assert.AreEqual("Title", SceneManager.GetActiveScene().name, "起動するとタイトルが出る");
            CollectionAssert.AreEquivalent(new[] { "Root", "Title" }, LoadedSceneNames());
            yield return null;
            var view = Object.FindAnyObjectByType<TitleView>();
            float first = view.PlayAlpha;
            float lowest = first;
            // バッチモードではフレームが短いので、時間で待つ
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) { yield return null; lowest = Mathf.Min(lowest, view.PlayAlpha); }
            Assert.Less(lowest, first - 0.1f, "▶ の明るさがゆっくり変わる");
            RootLoader.PressTitle();
            yield return RootLoader.WaitForActiveScene("Home");
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "どこを押してもホームへ");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Root_GoesToHome_ThenStartGoesToBattle()
        {
            yield return LoadRoot();

            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);
            yield return WaitForSceneCount(2);
            Assert.AreEqual(2, SceneManager.sceneCount, "Root と Battle だけが残るはずです");

            // Battle を1フレーム動かす。ここまでにエラーか例外が出ていたら、テストは失敗になる。
            yield return null;
        }

        [UnityTest]
        public IEnumerator HostRequestsResult_ThenHomeAndRetryButtonsWork()
        {
            yield return LoadRoot();

            // ↻ は Battle へ
            var first = OpenHostScene("HostRetry");
            yield return WaitUntilInitialized(first);
            first.Context.RequestScene(SceneId.Result);
            yield return WaitForActiveScene("Result");
            Click<ResultScene>("_retryButton");
            yield return WaitForActiveScene("Battle");
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);

            // 🏠 は Home へ
            var second = OpenHostScene("HostHome");
            yield return WaitUntilInitialized(second);
            second.Context.RequestScene(SceneId.Result);
            yield return WaitForActiveScene("Result");
            // 結果なしで開いた Result は、どちらの板も出さない
            Assert.IsFalse(View<ClearView>().gameObject.activeSelf);
            Assert.IsFalse(View<DefeatView>().gameObject.activeSelf);
            Click<ResultScene>("_homeButton");
            yield return WaitForActiveScene("Home");
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name);
            yield return WaitForSceneCount(2);
            CollectionAssert.AreEquivalent(new[] { "Root", "Home" }, LoadedSceneNames());
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneWhoseDisposeThrows_StillMovesToNextScene()
        {
            yield return LoadRoot();

            var scene = SceneManager.CreateScene("DisposeThrows");
            SceneManager.SetActiveScene(scene);
            new GameObject("DisposeThrowsScene", typeof(DisposeThrowsScene));
            LogAssert.Expect(LogType.Exception, new Regex(DisposeThrowsScene.Message));

            yield return WaitForActiveScene("Home");
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "Dispose の例外のあと、次のシーンの読み込みが始まっていません。");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneOutsideAssetsWithoutSceneBase_OnlyWarns()
        {
            yield return LoadRoot();

            // 保存していない新しいシーン（エディタの「無題」と同じ）。SceneBase がなくてもエラーにしない。
            var scene = SceneManager.CreateScene("Untitled");
            SceneManager.SetActiveScene(scene);
            LogAssert.Expect(LogType.Warning, new Regex("SceneBase"));
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator RootInit_RunsBeforeAdoptedScene()
        {
            // 前のテストの Root を、Main が次のフレームを動かす前に消す。
            yield return LoadRoot();
            Object.Destroy(Object.FindAnyObjectByType<Main>().gameObject);
            yield return null;

            // エディタで Home などから再生したときと同じ形：開いているシーンがあり、そこへ Root が加算で足される。
            var scene = SceneManager.CreateScene("RootInitTest");
            SceneManager.SetActiveScene(scene);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var other = SceneManager.GetSceneAt(i);
                if (other != scene) yield return SceneManager.UnloadSceneAsync(other);
            }
            bool? rootWasReady = null;
            var host = new GameObject("HostScene").AddComponent<HostScene>();
            host.OnInit = () => rootWasReady = Object.FindAnyObjectByType<RootScene>()?.IsInitialized;

            SceneManager.LoadScene(SceneTransform.RootSceneName, LoadSceneMode.Additive);
            yield return WaitUntilInitialized(host);

            Assert.AreEqual(true, rootWasReady, "開いていたシーンの Init より先に RootScene の Init が呼ばれていません。");
            Assert.AreEqual("RootInitTest", SceneManager.GetActiveScene().name, "開いていたシーンがそのまま中身として始まるはずです");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Home_PickingAWeapon_SwitchesTheMarkAndPreview_AndStartEntersBattleWithIt()
        {
            yield return LoadRoot();
            var select = View<WeaponSelectView>();
            var home = Object.FindAnyObjectByType<HomeScene>();
            var preview = Field<WeaponPreviewSystem>(home, "_previewSystem");
            Assert.IsTrue(Field<GameObject>(select, "_gunMark").activeSelf, "まだ選んでいないときは銃に印");
            Assert.IsFalse(Field<GameObject>(select, "_laserMark").activeSelf);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.Greater(preview.ShotsFired, 0, "開いたときから銃の実演が流れる");
            Assert.Greater(preview.ShotCount, 0, "銃は弾が飛ぶ");

            Click<HomeScene>("_laserButton");
            yield return null;
            Assert.IsTrue(Field<GameObject>(select, "_laserMark").activeSelf, "押した武器に印");
            Assert.IsFalse(Field<GameObject>(select, "_gunMark").activeSelf);
            Assert.AreEqual(0, preview.ShotCount, "レーザーの実演に替わり、銃の弾は消える");
            yield return null;
            Assert.Greater(preview.EffectCount, 0, "レーザーは光線を出す");
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "武器を選んでもホームのまま");

            Click<HomeScene>("_startButton");
            yield return WaitForActiveScene("Battle");
            yield return null;
            Assert.AreEqual(WeaponId.Laser, Field<GameContext>(Object.FindAnyObjectByType<BattleScene>(), "_context").Weapon, "▶ で選んだ武器のまま始まる");
        }

        [UnityTest]
        public IEnumerator Home_Trophy_OpensRanking_AndHomeClosesIt()
        {
            yield return LoadRoot();
            Click<HomeScene>("_launcherButton");
            yield return null;
            Click<HomeScene>("_rankingButton");
            yield return WaitForSceneLoaded("Ranking");
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "ランキングは重ねて開く（ホームは残る）");
            var view = View<RankingView>();
            Assert.AreEqual(10, view.RowCount);
            Assert.IsTrue(view.RowAt(0).IsEmpty, "記録がまだないので空の枠");
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "🏆 で Battle へは進まない");

            Click<RankingScene>("_closeButton");
            for (int i = 0; i < MaxFrames && SceneManager.GetSceneByName("Ranking").isLoaded; i++) yield return null;
            Assert.IsFalse(SceneManager.GetSceneByName("Ranking").isLoaded, "🏠 で閉じる");
            yield return null;
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "閉じたあとも Battle へは進まない");
            Assert.IsTrue(Field<GameObject>(View<WeaponSelectView>(), "_launcherMark").activeSelf, "開いて閉じても選んだ武器は変わらない");

            // 閉じたあとはまたホームのボタンが効く
            Click<HomeScene>("_laserButton");
            yield return null;
            Assert.IsTrue(Field<GameObject>(View<WeaponSelectView>(), "_laserMark").activeSelf);
        }

        [UnityTest]
        public IEnumerator Ranking_EndlessRecord_ShowsInfinityAndReachedWave()
        {
            new JsonFileSaveStore(JsonFileSaveStore.DefaultPath()).Save(new PictoArcher.Core.SaveData(63, true, 754f, 0, "Gun", true,
                new[] { new PictoArcher.Core.RankingEntry(63, true, 2140f, "Gun"), new PictoArcher.Core.RankingEntry(50, true, 754f, "Laser") }));
            yield return LoadRoot();
            Click<HomeScene>("_rankingButton");
            yield return WaitForSceneLoaded("Ranking");
            yield return null;
            var view = View<RankingView>();
            var icons = Field<UiIconVisual>(Object.FindAnyObjectByType<RankingScene>(), "_icons");

            var first = view.RowAt(0);
            Assert.AreSame(icons.Endless, Field<Image>(first, "_clearIcon").sprite, "51 から先まで進んだ記録は 🏆 の代わりに ∞");
            Assert.IsTrue(Field<Component>(first, "_waveText").gameObject.activeSelf);
            Assert.AreEqual("63", TextOf(first, "_waveText"));
            Assert.AreEqual("35:40", TextOf(first, "_valueText"), "⏱ は 50 をクリアした時間");

            var second = view.RowAt(1);
            Assert.AreSame(icons.Trophy, Field<Image>(second, "_clearIcon").sprite, "50 で止めたクリアは 🏆 のまま");
            Assert.IsFalse(Field<Component>(second, "_waveText").gameObject.activeSelf);
            Assert.AreEqual("12:34", TextOf(second, "_valueText"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ranking_ShowsSavedRecords_AndEscClosesIt()
        {
            // クリアした記録（レーザー）と、クリアしていない記録（ランチャー）を保存しておく
            new JsonFileSaveStore(JsonFileSaveStore.DefaultPath()).Save(new PictoArcher.Core.SaveData(50, true, 754f, 0, "Gun", true,
                new[] { new PictoArcher.Core.RankingEntry(50, true, 754f, "Laser"), new PictoArcher.Core.RankingEntry(23, false, 300f, "Launcher") }));
            yield return LoadRoot();
            Click<HomeScene>("_rankingButton");
            yield return WaitForSceneLoaded("Ranking");
            yield return null;
            var view = View<RankingView>();
            var icons = Field<UiIconVisual>(Object.FindAnyObjectByType<RankingScene>(), "_icons");

            var first = view.RowAt(0);
            Assert.IsFalse(first.IsEmpty);
            Assert.AreSame(icons.MedalOf(1), Field<Image>(first, "_medal").sprite, "1位は金のメダル");
            Assert.IsTrue(Field<Image>(first, "_clearIcon").gameObject.activeSelf, "クリアした記録は 🏆");
            Assert.IsTrue(Field<Image>(first, "_timerIcon").gameObject.activeSelf, "クリアした記録は ⏱");
            Assert.AreSame(icons.WeaponIconOf(WeaponId.Laser), Field<Image>(first, "_weapon").sprite, "使った武器の絵");

            var second = view.RowAt(1);
            Assert.IsFalse(second.IsEmpty);
            Assert.IsFalse(Field<Image>(second, "_clearIcon").gameObject.activeSelf, "クリアしていない記録に 🏆 は出さない");
            Assert.AreEqual("23/50", Field<TMPro.TMP_Text>(second, "_valueText").text);
            Assert.AreSame(icons.WeaponIconOf(WeaponId.Launcher), Field<Image>(second, "_weapon").sprite);
            Assert.IsTrue(view.RowAt(2).IsEmpty, "3位から下は記録がない");

            // バッチモードでは画面にフォーカスがないので、テストの間だけフォーカスを気にせず入力を受けるようにする
            var settings = InputSystem.settings;
            var oldBackground = settings.backgroundBehavior;
            var oldEditor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                keyboard.MakeCurrent();
                yield return TapEscape(keyboard);
                for (int i = 0; i < MaxFrames && SceneManager.GetSceneByName("Ranking").isLoaded; i++) yield return null;
                Assert.IsFalse(SceneManager.GetSceneByName("Ranking").isLoaded, "Esc で閉じる");
                Assert.AreEqual("Home", SceneManager.GetActiveScene().name);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = oldBackground;
                settings.editorInputBehaviorInPlayMode = oldEditor;
            }
        }

        [UnityTest]
        public IEnumerator Home_Gear_OpensSettings_ChangesVolume_AndSavesOnClose()
        {
            yield return LoadRoot();
            Click<HomeScene>("_settingsButton");
            yield return WaitForSceneLoaded("Settings");
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "設定は重ねて開く（ホームは残る）");
            yield return null;
            var view = View<SettingsView>();
            Assert.AreEqual(PictoArcher.Core.VolumeSettings.Steps, view.MusicRow.LitSteps, "はじめは全部ついている");

            // 曲を2つ下げる。効果音は 0 まで下げて、消音の絵に変わる
            Click<SettingsScene>("_musicDownButton");
            yield return null;
            Click<SettingsScene>("_musicDownButton");
            yield return null;
            for (int i = 0; i < PictoArcher.Core.VolumeSettings.Steps + 2; i++) { Click<SettingsScene>("_effectsDownButton"); yield return null; }
            Assert.AreEqual(8, view.MusicRow.LitSteps);
            Assert.IsFalse(view.MusicRow.ShowsMuted);
            Assert.AreEqual(0, view.EffectsRow.LitSteps);
            Assert.IsTrue(view.EffectsRow.ShowsMuted, "0 にしたら消音の絵");
            Click<SettingsScene>("_effectsUpButton");
            yield return null;
            Assert.AreEqual(1, view.EffectsRow.LitSteps, "＋ で1つ上がる");

            Click<SettingsScene>("_closeButton");
            for (int i = 0; i < MaxFrames && SceneManager.GetSceneByName("Settings").isLoaded; i++) yield return null;
            Assert.IsFalse(SceneManager.GetSceneByName("Settings").isLoaded, "← で閉じる");
            var saved = new JsonFileSaveStore(JsonFileSaveStore.DefaultPath()).Load().Volume;
            Assert.AreEqual(8, saved.MusicStep, "閉じたときに保存する");
            Assert.AreEqual(1, saved.EffectsStep);
            yield return null;
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "⚙ で Battle へは進まない");

            // 閉じたあとはまたホームのボタンが効く
            Click<HomeScene>("_laserButton");
            yield return null;
            Assert.IsTrue(Field<GameObject>(View<WeaponSelectView>(), "_laserMark").activeSelf);
        }

        // ⏸ の ⚙ でコントロールパッドに変えると、戻ってすぐ戦いの画面に出て、ファイルにも残る
        [UnityTest]
        public IEnumerator Pause_Gear_ChangesControlToPad_AndItWorksAfterResume()
        {
            var settings = InputSystem.settings;
            var oldBackground = settings.backgroundBehavior;
            var oldEditor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return LoadRoot();
                yield return StartWith("_gunButton");
                yield return WaitForActiveScene("Battle");
                mouse.MakeCurrent();
                var pad = Field<MovePadView>(View<BattleScene>(), "_movePadView");
                var at = new Vector2(Screen.width * 0.5f, Screen.height * 0.3f);
                yield return Press(mouse, at, true);
                Assert.IsFalse(pad.IsShown, "はじめは指の追従なので、パッドは出ない");
                yield return Press(mouse, at, false);

                Click<BattleScene>("_pauseButton");
                yield return WaitForSceneLoaded("Pause");
                yield return null;
                Click<PauseScene>("_settingsButton");
                yield return WaitForSceneLoaded("Settings");
                yield return null;
                var view = View<SettingsView>();
                Assert.AreEqual(ControlMode.FingerFollow, view.ControlRow.Selected);
                Click<SettingsScene>("_padButton");
                yield return null;
                Assert.AreEqual(ControlMode.Pad, view.ControlRow.Selected, "選んだほうが明るくなる");
                Click<SettingsScene>("_closeButton");
                for (int i = 0; i < MaxFrames && SceneManager.GetSceneByName("Settings").isLoaded; i++) yield return null;
                Assert.AreEqual(ControlMode.Pad, new JsonFileSaveStore(JsonFileSaveStore.DefaultPath()).Load().Control, "閉じたときに保存する");
                yield return null;
                Click<PauseScene>("_resumeButton");
                yield return WaitForSceneCount(2);
                yield return null;

                Assert.IsTrue(pad.IsShown, "触れていなくても、パッドが出ている");
                var center = pad.CenterPixels;
                Assert.AreEqual(Screen.width * 0.5f, center.x, 1f, "左右の真ん中");
                Assert.Less(center.y, Screen.height * 0.3f, "画面の下");
                var player = Field<PlayerSystem>(View<BattleScene>(), "_player");
                float startX = player.Position.x;
                yield return Press(mouse, center + Vector2.right * 5f, true);
                yield return Press(mouse, center + Vector2.right * 5000f, true);
                Assert.Greater(pad.KnobCenter.x, center.x, "つまみが倒した向きへ動く");
                for (int i = 0; i < MaxFrames && player.Position.x <= startX; i++) yield return null;
                Assert.Greater(player.Position.x, startX, "自キャラが倒した向きへ動く");
                Assert.AreEqual(center, pad.CenterPixels, "パッドの場所は変わらない");

                Click<BattleScene>("_pauseButton");
                yield return WaitForSceneLoaded("Pause");
                Assert.IsTrue(pad.IsShown, "⏸ の間も出したまま");
                Assert.AreEqual(center, pad.KnobCenter, "つまみは真ん中へ戻る");
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior = oldBackground;
                settings.editorInputBehaviorInPlayMode = oldEditor;
            }
        }

        // 初めて遊ぶときの操作案内が出ている間に、⏸ の ⚙ でパッドに変えると、案内も手だけに変わる
        [UnityTest]
        public IEnumerator Pause_Gear_ChangesControlToPad_AndTheGuideFollows()
        {
            new JsonFileSaveStore(JsonFileSaveStore.DefaultPath()).Save(new PictoArcher.Core.SaveData(0, false, 0f, 0, "Gun", false));
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            yield return null;
            var guide = Field<ControlGuideView>(View<BattleScene>(), "_controlGuideView");
            var mouseImage = Field<UnityEngine.UI.Image>(guide, "_mouse");
            Assert.IsTrue(guide.gameObject.activeInHierarchy, "案内が出ている");
            Assert.IsTrue(mouseImage.enabled, "指の追従では、キーとマウスの絵を出す");

            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");
            yield return null;
            Click<PauseScene>("_settingsButton");
            yield return WaitForSceneLoaded("Settings");
            yield return null;
            Click<SettingsScene>("_padButton");
            yield return null;
            Click<SettingsScene>("_closeButton");
            for (int i = 0; i < MaxFrames && SceneManager.GetSceneByName("Settings").isLoaded; i++) yield return null;
            yield return null;
            Click<PauseScene>("_resumeButton");
            yield return WaitForSceneCount(2);
            yield return null;

            Assert.IsTrue(guide.gameObject.activeInHierarchy, "案内は出たまま");
            Assert.IsFalse(mouseImage.enabled, "パッドでは、キーとマウスの絵を隠す");
        }

        // 保存したコントロールパッドで始まる。カード選びと倒れたあともパッドは出したままで、つまみは真ん中へ戻る
        [UnityTest]
        public IEnumerator Battle_StartsWithSavedPad_AndKeepsShowingIt_WhenNotPlaying([Values] bool dies)
        {
            new JsonFileSaveStore(JsonFileSaveStore.DefaultPath()).Save(
                new PictoArcher.Core.SaveData(0, false, 0f, 0, "Gun", true, control: ControlMode.Pad));
            var settings = InputSystem.settings;
            var oldBackground = settings.backgroundBehavior;
            var oldEditor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return LoadRoot();
                yield return StartWith("_gunButton");
                yield return WaitForActiveScene("Battle");
                mouse.MakeCurrent();
                var battle = View<BattleScene>();
                var pad = Field<MovePadView>(battle, "_movePadView");
                Assert.IsTrue(pad.IsShown, "保存した操作方法で、はじめから出ている");
                yield return null;
                var center = pad.CenterPixels;
                var side = Vector2.right * (Screen.height / 30f);   // 1 ユニット
                yield return Press(mouse, center + side, true);
                Assert.Greater(pad.KnobCenter.x, center.x);

                var player = Field<PlayerSystem>(battle, "_player");
                var levelUp = Field<LevelUpSystem>(battle, "_levelUp");
                if (dies) player.TakeHit(new PictoArcher.Core.Damage(99999));
                else levelUp.GrantLevelUp();
                yield return null;
                yield return null;
                Assert.AreEqual(dies, player.IsDead);
                Assert.AreEqual(!dies, levelUp.IsChoosing);
                Assert.IsTrue(pad.IsShown, "出したまま");
                Assert.AreEqual(center, pad.KnobCenter, "押したままでも、つまみは真ん中へ戻る");
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior = oldBackground;
                settings.editorInputBehaviorInPlayMode = oldEditor;
            }
        }

        static IEnumerator Press(Mouse mouse, Vector2 position, bool pressed)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left, pressed));
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pause_Gear_OpensSettingsOnTop_AndEscReturnsToPause()
        {
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");
            yield return null;

            Click<PauseScene>("_settingsButton");
            yield return WaitForSceneLoaded("Settings");
            CollectionAssert.AreEquivalent(new[] { "Root", "Battle", "Pause", "Settings" }, LoadedSceneNames(), "⏸ の上に重ねて開く");
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "設定の間も時間は止まったまま");

            var settings = InputSystem.settings;
            var oldBackground = settings.backgroundBehavior;
            var oldEditor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                keyboard.MakeCurrent();
                yield return TapEscape(keyboard);
                for (int i = 0; i < MaxFrames && SceneManager.GetSceneByName("Settings").isLoaded; i++) yield return null;
                yield return null;
                CollectionAssert.AreEquivalent(new[] { "Root", "Battle", "Pause" }, LoadedSceneNames(), "Esc で設定だけ閉じて ⏸ に戻る");
                Assert.AreEqual(0f, Time.timeScale);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = oldBackground;
                settings.editorInputBehaviorInPlayMode = oldEditor;
            }

            // ⏸ のボタンはまた効く
            Click<PauseScene>("_resumeButton");
            yield return WaitForSceneCount(2);
            CollectionAssert.AreEquivalent(new[] { "Root", "Battle" }, LoadedSceneNames());
        }

        [UnityTest]
        public IEnumerator Home_ChoosingLaser_StartsBattleWithLaser_AndMarksItNextTime()
        {
            yield return LoadRoot();
            yield return StartWith("_laserButton");
            yield return WaitForActiveScene("Battle");
            yield return null;
            var battle = Object.FindAnyObjectByType<BattleScene>();
            Assert.AreEqual(WeaponId.Laser, Field<GameContext>(battle, "_context").Weapon, "選んだ武器で始まる");

            // 🏠 でホームへ戻ると、前回のレーザーに印
            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");
            Click<PauseScene>("_homeButton");
            yield return WaitForActiveScene("Home");
            yield return null;
            var select = View<WeaponSelectView>();
            Assert.IsTrue(Field<GameObject>(select, "_laserMark").activeSelf);
            Assert.IsFalse(Field<GameObject>(select, "_gunMark").activeSelf);
            Assert.IsFalse(Field<GameObject>(select, "_launcherMark").activeSelf);
        }

        [UnityTest]
        public IEnumerator Saving_DuringTests_LeavesTheRealSaveAlone()
        {
            string real = System.IO.Path.Combine(Application.persistentDataPath, JsonFileSaveStore.FileName);
            bool existed = System.IO.File.Exists(real);
            var before = System.IO.File.GetLastWriteTimeUtc(real);
            yield return LoadRoot();
            yield return StartWith("_launcherButton");
            yield return WaitForActiveScene("Battle");
            Assert.IsTrue(System.IO.File.Exists(JsonFileSaveStore.DefaultPath()), "武器を選んだら保存する");
            Assert.AreNotEqual(real, JsonFileSaveStore.DefaultPath(), "テストの保存先は本物と別");
            Assert.AreEqual(existed, System.IO.File.Exists(real), "本物の保存を作らない・消さない");
            Assert.AreEqual(before, System.IO.File.GetLastWriteTimeUtc(real), "本物の保存に書かない");
        }

        [UnityTest]
        public IEnumerator Restart_KeepsTheLastWeapon()
        {
            yield return LoadRoot();
            yield return StartWith("_launcherButton");
            yield return WaitForActiveScene("Battle");
            Assert.IsTrue(System.IO.File.Exists(JsonFileSaveStore.DefaultPath()), "武器を選んだら保存する");

            // Root を読み直すと、新しい Main が保存を読み込む（終了して起動し直したのと同じ）
            yield return LoadRoot();
            var select = View<WeaponSelectView>();
            Assert.IsTrue(Field<GameObject>(select, "_launcherMark").activeSelf, "前回の武器に印");
            Assert.IsFalse(Field<GameObject>(select, "_gunMark").activeSelf);
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            yield return null;
            Assert.AreEqual(WeaponId.Gun, Field<GameContext>(Object.FindAnyObjectByType<BattleScene>(), "_context").Weapon);
        }

        [UnityTest]
        public IEnumerator Battle_PauseOpens_StopsTime_ResumeCloses()
        {
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");

            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");
            Assert.AreEqual(3, SceneManager.sceneCount);
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name, "重ねシーンはアクティブなシーンを変えません");
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "Pause の間は時間が止まるはずです");

            Click<PauseScene>("_resumeButton");
            yield return WaitForSceneCount(2);
            yield return null;
            Assert.AreEqual(2, SceneManager.sceneCount);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Battle_PauseThenHome_LeavesOnlyRootAndHome()
        {
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");

            Click<PauseScene>("_homeButton");
            yield return WaitForActiveScene("Home");
            yield return WaitForSceneCount(2);
            CollectionAssert.AreEquivalent(new[] { "Root", "Home" }, LoadedSceneNames());
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Battle_PauseRestart_StartsANewBattleWithTheSameWeapon()
        {
            yield return LoadRoot();
            yield return StartWith("_laserButton");
            yield return WaitForActiveScene("Battle");
            yield return null;
            var first = Object.FindAnyObjectByType<BattleScene>();
            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");

            Click<PauseScene>("_restartButton");
            // 前の Battle が外れ、新しい Battle がアクティブになるまで待つ
            for (int i = 0; i < MaxFrames && (first != null || SceneManager.GetActiveScene().name != "Battle"); i++) yield return null;
            yield return WaitForSceneCount(2);
            CollectionAssert.AreEquivalent(new[] { "Root", "Battle" }, LoadedSceneNames(), "↻ のあとは Root と新しい Battle だけ");
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "やり直したら時間は動く");
            var second = Object.FindAnyObjectByType<BattleScene>();
            Assert.IsNotNull(second);
            Assert.AreEqual(WeaponId.Laser, Field<GameContext>(second, "_context").Weapon, "同じ武器でやり直す");
        }

        [UnityTest]
        public IEnumerator Battle_EscOpensPause_AndEscResumes()
        {
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            yield return null;
            // バッチモードでは画面にフォーカスがないので、テストの間だけフォーカスを気にせず入力を受けるようにする
            var settings = InputSystem.settings;
            var oldBackground = settings.backgroundBehavior;
            var oldEditor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                keyboard.MakeCurrent();
                yield return TapEscape(keyboard);
                yield return WaitForSceneLoaded("Pause");
                yield return null;
                Assert.AreEqual(0f, Time.timeScale, "Esc で Pause が開いて時間が止まる");

                yield return TapEscape(keyboard);
                yield return WaitForSceneCount(2);
                yield return null;
                CollectionAssert.AreEquivalent(new[] { "Root", "Battle" }, LoadedSceneNames(), "もう一度 Esc で閉じて戻る");
                Assert.AreEqual(1f, Time.timeScale);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = oldBackground;
                settings.editorInputBehaviorInPlayMode = oldEditor;
            }
        }

        // Esc を押して次のフレームで離す（押したフレームだけ wasPressedThisFrame が true）
        static IEnumerator TapEscape(Keyboard keyboard)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator Battle_PauseDoubleClick_DoesNotReopenAfterResume()
        {
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");

            // 1回目で Pause を開く。読み込み中（Battle は Tick されない）にもう1回押す。
            Click<BattleScene>("_pauseButton");
            yield return null;
            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");

            Click<PauseScene>("_resumeButton");
            yield return WaitForSceneCount(2);
            for (int i = 0; i < 5; i++) yield return null;
            CollectionAssert.AreEquivalent(new[] { "Root", "Battle" }, LoadedSceneNames(), "閉じたあとに、止まっている間のクリックで Pause が開き直しています");
        }

        [UnityTest]
        public IEnumerator MainDestroyedWhilePaused_RestoresTimeScale()
        {
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");
            yield return null;
            Assert.AreEqual(0f, Time.timeScale);

            Object.Destroy(Object.FindAnyObjectByType<Main>().gameObject);
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "Main が消えたら Time.timeScale を 1 に戻すはずです（再生を止めたとき・次のテスト）");
        }

        [UnityTest]
        public IEnumerator HostOpensPause_StopsHostTicks_AndGetsResult()
        {
            yield return LoadRoot();
            var host = OpenHostScene("HostPause");
            yield return WaitUntilInitialized(host);

            Assert.IsTrue(host.Context.OpenOverlay(OverlayId.Pause));
            Assert.IsFalse(host.Context.OpenOverlay(OverlayId.Pause), "同じフレームの2回目は受け付けないはずです");
            yield return WaitForSceneLoaded("Pause");
            yield return null;
            int ticks = host.TickCount;
            yield return null;
            yield return null;
            Assert.AreEqual(ticks, host.TickCount, "Pause の間は下のシーンを Tick しないはずです");

            Assert.IsTrue(host.Context.CloseOverlay(3));
            yield return null;
            yield return null;
            Assert.AreEqual(OverlayId.Pause, host.LastClosed);
            Assert.AreEqual(3, host.LastResult);
            Assert.Greater(host.TickCount, ticks, "閉じたら下のシーンがまた動くはずです");
        }

        [UnityTest]
        public IEnumerator ClosePause_KeepsClockPaused()
        {
            yield return LoadRoot();
            var host = OpenHostScene("HostClock");
            yield return WaitUntilInitialized(host);

            host.Context.Clock.Paused = true;
            host.Context.OpenOverlay(OverlayId.Pause);
            yield return WaitForSceneLoaded("Pause");
            host.Context.CloseOverlay();
            yield return WaitForSceneCount(2);
            yield return null;
            Assert.AreEqual(0f, Time.timeScale, "閉じても GameClock の一時停止は消さないはずです");
            host.Context.Clock.Paused = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Clear_ShowsClearView_ThenHomeShowsBestTime()
        {
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);

            var host = OpenHostScene("HostClear");
            yield return WaitUntilInitialized(host);
            Assert.IsTrue(host.Context.FinishRun(new RunResult(RunOutcome.Cleared, 50, 1425.4f, 321, WeaponId.Gun, null)));
            yield return WaitForActiveScene("Result");
            Assert.AreEqual("Result", SceneManager.GetActiveScene().name);
            var clear = View<ClearView>();
            Assert.IsTrue(clear.gameObject.activeSelf, "クリアの板が出る");
            Assert.IsFalse(View<DefeatView>().gameObject.activeSelf);
            Assert.AreEqual("23:45", TextOf(clear, "_timeText"));
            Assert.AreEqual("321", TextOf(clear, "_coinText"));
            Assert.IsFalse(Field<GameObject>(clear, "_endlessRow").activeSelf, "50 で止めたクリアに ∞ は出さない");

            Click<ResultScene>("_homeButton");
            yield return WaitForActiveScene("Home");
            var home = View<HomeView>();
            Assert.IsTrue(Field<GameObject>(home, "_recordRow").activeSelf);
            Assert.IsTrue(Field<GameObject>(home, "_bestTimeGroup").activeSelf, "クリア済みなら ⏱ 最短タイム");
            Assert.IsFalse(Field<Component>(home, "_bestWaveText").gameObject.activeSelf);
            Assert.AreEqual("23:45", TextOf(home, "_bestTimeText"));
            Assert.IsFalse(Field<GameObject>(home, "_endlessGroup").activeSelf, "51 から先へ進んでいなければ ∞ は出さない");
            yield return null;
        }

        [UnityTest]
        public IEnumerator EndlessClear_ShowsInfinityAndReachedWave_OnResultAndHome()
        {
            yield return LoadRoot();
            var host = OpenHostScene("HostEndless");
            yield return WaitUntilInitialized(host);
            // 50 を 23:45 でクリアし、そのまま 63 まで進んで 35:40 に倒れた
            Assert.IsTrue(host.Context.FinishRun(new RunResult(RunOutcome.Cleared, 63, 1425.4f, 321, WeaponId.Gun, null, 0, 2140f)));
            yield return WaitForActiveScene("Result");
            var clear = View<ClearView>();
            Assert.IsTrue(clear.gameObject.activeSelf, "エンドレスで倒れても、クリアの板");
            Assert.AreEqual("23:45", TextOf(clear, "_timeText"), "⏱ は 50 をクリアした時間");
            Assert.IsTrue(Field<GameObject>(clear, "_endlessRow").activeSelf, "51 から先へ進んだら ∞ の行を出す");
            Assert.AreEqual("63", TextOf(clear, "_endlessWaveText"));
            var icons = Field<UiIconVisual>(Object.FindAnyObjectByType<ResultScene>(), "_icons");
            Assert.AreSame(icons.Endless, Field<Image>(clear, "_endlessIcon").sprite);

            Click<ResultScene>("_homeButton");
            yield return WaitForActiveScene("Home");
            var home = View<HomeView>();
            Assert.IsTrue(Field<GameObject>(home, "_bestTimeGroup").activeSelf, "⏱ 最短タイムはそのまま");
            Assert.AreEqual("23:45", TextOf(home, "_bestTimeText"));
            Assert.IsTrue(Field<GameObject>(home, "_endlessGroup").activeSelf, "∞ と最高のウェーブ");
            Assert.AreEqual("63", TextOf(home, "_endlessWaveText"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Battle_AfterClearingWave50_PauseHome_FinishesTheRunAsCleared()
        {
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            yield return null;
            // 50 をクリアしたあと（エンドレス）の状態にする
            var run = Field<RunSystem>(Object.FindAnyObjectByType<BattleScene>(), "_runSystem");
            typeof(RunSystem).GetProperty("IsCleared").SetValue(run, true);
            typeof(RunSystem).GetProperty("ClearSeconds").SetValue(run, 1425.4f);

            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");
            Click<PauseScene>("_homeButton");
            yield return WaitForActiveScene("Result");
            Assert.AreEqual("Result", SceneManager.GetActiveScene().name, "クリアしたあとに 🏠 でやめると、そこで終えたことにして結果へ");
            yield return WaitForSceneCount(2);
            Assert.IsTrue(View<ClearView>().gameObject.activeSelf);
            Assert.AreEqual("23:45", TextOf(View<ClearView>(), "_timeText"));
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Died_ShowsDefeatView_ThenRetryGoesToBattle()
        {
            yield return LoadRoot();
            var host = OpenHostScene("HostDied");
            yield return WaitUntilInitialized(host);
            Assert.IsTrue(host.Context.FinishRun(new RunResult(RunOutcome.Died, 23, 0f, 5, WeaponId.Laser, new[] { SkillId.Fire })));
            yield return WaitForActiveScene("Result");
            var defeat = View<DefeatView>();
            Assert.IsTrue(defeat.gameObject.activeSelf, "死亡の板が出る");
            Assert.IsFalse(View<ClearView>().gameObject.activeSelf);
            Assert.AreEqual("23/50", TextOf(defeat, "_waveText"));
            Assert.IsNotNull(Field<Image>(defeat, "_weaponIcon").sprite);

            Click<ResultScene>("_retryButton");
            yield return WaitForActiveScene("Battle");
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);
            yield return WaitForSceneCount(2);
            CollectionAssert.AreEquivalent(new[] { "Root", "Battle" }, LoadedSceneNames());
            yield return null;
        }

        [UnityTest]
        public IEnumerator Battle_PlayerDies_ShowsDefeatViewWithReachedWave()
        {
            SaveFileIsolation.ClearWithTutorialDone();   // 2回目以降のプレイ（ウェーブ1から）
            yield return LoadRoot();
            yield return StartWith("_gunButton");
            yield return WaitForActiveScene("Battle");
            yield return null;
            var battle = Object.FindAnyObjectByType<BattleScene>();
            Field<PlayerSystem>(battle, "_player").TakeHit(new PictoArcher.Core.Damage(99999));

            // 死んでから結果の画面へ移るまで少し待つ（RunDefinition の EndDelaySeconds）
            for (float t = 0f; t < 5f && SceneManager.GetActiveScene().name != "Result"; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual("Result", SceneManager.GetActiveScene().name, "死ぬと結果の画面へ移る");
            yield return null;
            var defeat = View<DefeatView>();
            Assert.IsTrue(defeat.gameObject.activeSelf, "死亡の板が出る");
            Assert.AreEqual("1/50", TextOf(defeat, "_waveText"));
        }

        [UnityTest]
        public IEnumerator Home_FirstTime_HidesRecordRow()
        {
            yield return LoadRoot();
            Assert.IsFalse(Field<GameObject>(View<HomeView>(), "_recordRow").activeSelf, "記録がないときは出さない");
            yield return null;
        }

        static T View<T>() where T : Component
        {
            var view = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            Assert.IsNotNull(view, typeof(T).Name + " がありません");
            return view;
        }

        static T Field<T>(object owner, string field) where T : class =>
            owner.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(owner) as T;

        // PlayMode のテストは TMP を参照しないので、text はリフレクションで読む
        static string TextOf(object owner, string field)
        {
            var text = Field<Component>(owner, field);
            return (string)text.GetType().GetProperty("text").GetValue(text);
        }

        /// <summary>Home で武器のボタンを押して選び、次のフレームで ▶ を押す。</summary>
        static IEnumerator StartWith(string weaponButton)
        {
            Click<HomeScene>(weaponButton);
            yield return null;
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "武器を押してもホームのままのはずです");
            Click<HomeScene>("_startButton");
        }

        /// <summary>
        /// Root を読み込み、タイトルを押して Home が始まるまで待つ。毎回新しい Main になる。テストの一時シーンは Assets の外にあるので、
        /// Main は警告だけを出し、エラーは出さない（Expect していないエラーと例外は、テストを落とす）。
        /// </summary>
        static IEnumerator LoadRoot() => RootLoader.LoadToHome();

        /// <summary>テスト用のシーンを作ってアクティブにする（外からの切り替え。今の中身は外される）。</summary>
        static HostScene OpenHostScene(string name)
        {
            var scene = SceneManager.CreateScene(name);
            SceneManager.SetActiveScene(scene);
            return new GameObject("HostScene").AddComponent<HostScene>();
        }

        static void Click<T>(string field) where T : SceneBase
        {
            var owner = Object.FindAnyObjectByType<T>();
            Assert.IsNotNull(owner, typeof(T).Name + " がありません");
            var relay = (UiButtonRelay)typeof(T)
                .GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(owner);
            relay.GetComponent<Button>().onClick.Invoke();
        }

        static string[] LoadedSceneNames() =>
            Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Where(s => s.isLoaded).Select(s => s.name).ToArray();

        static IEnumerator WaitUntilInitialized(HostScene host)
        {
            for (int i = 0; i < MaxFrames && host.Context == null; i++) yield return null;
            Assert.IsNotNull(host.Context, "HostScene が始まりません");
        }

        static IEnumerator WaitForActiveScene(string name)
        {
            for (int i = 0; i < MaxFrames && SceneManager.GetActiveScene().name != name; i++)
                yield return null;
        }

        static IEnumerator WaitForSceneLoaded(string name)
        {
            for (int i = 0; i < MaxFrames && !SceneManager.GetSceneByName(name).isLoaded; i++)
                yield return null;
            Assert.IsTrue(SceneManager.GetSceneByName(name).isLoaded, name + " が読み込まれません");
        }

        static IEnumerator WaitForSceneCount(int count)
        {
            for (int i = 0; i < MaxFrames && SceneManager.sceneCount != count; i++)
                yield return null;
        }
    }
}
