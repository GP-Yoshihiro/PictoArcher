using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PictoArcher.Core;
using PictoArcher.Game;

namespace PictoArcher.Tests.EditMode
{
    public class SceneSetupTests
    {
        const string SceneFolder = "Assets/_Project/Scenes/";

        static string[] ContentScenes => Enum.GetNames(typeof(SceneId));
        static string[] OverlayScenes => Enum.GetNames(typeof(OverlayId));

        [Test]
        public void BuildSettings_ListRootThenSceneIdsThenOverlayIds()
        {
            var scenes = EditorBuildSettings.scenes;
            var expected = new[] { SceneTransform.RootSceneName }.Concat(ContentScenes).Concat(OverlayScenes).ToArray();
            CollectionAssert.AreEqual(expected, scenes.Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray());
            Assert.IsTrue(scenes.All(s => s.enabled));
        }

        [Test]
        public void Root_HasMainRootSceneCameraAndEventSystem() => WithScene(SceneTransform.RootSceneName, scene =>
        {
            var roots = scene.GetRootGameObjects();
            Assert.AreEqual(1, roots.Count(go => go.GetComponent<Main>() != null), "Main");
            Assert.AreEqual(1, roots.Count(go => go.GetComponent<RootScene>() != null), "RootScene");
            Assert.AreEqual(1, roots.Sum(go => go.GetComponentsInChildren<Camera>(true).Length), "Camera");
            Assert.AreEqual(1, roots.Sum(go => go.GetComponentsInChildren<EventSystem>(true).Length), "EventSystem");
        });

        [TestCase("Root", typeof(RootScene))]
        [TestCase("Title", typeof(TitleScene))]
        [TestCase("Home", typeof(HomeScene))]
        [TestCase("Battle", typeof(BattleScene))]
        [TestCase("Result", typeof(ResultScene))]
        [TestCase("Pause", typeof(PauseScene))]
        [TestCase("Ranking", typeof(RankingScene))]
        [TestCase("Settings", typeof(SettingsScene))]
        public void Scene_HasOneRootSceneBaseOfType(string name, Type type) => WithScene(name, scene =>
        {
            var roots = scene.GetRootGameObjects()
                .Select(go => go.GetComponent<SceneBase>())
                .Where(s => s != null)
                .ToArray();
            Assert.AreEqual(1, roots.Length);
            Assert.AreEqual(type, roots[0].GetType());
        });

        // Root 以外のシーンには、カメラ・AudioListener・EventSystem・Main を置かない（重ねると2つになる）。
        [Test]
        public void ContentAndOverlayScenes_HaveNoCameraListenerEventSystemOrMain()
        {
            foreach (var name in ContentScenes.Concat(OverlayScenes))
            {
                WithScene(name, scene =>
                {
                    var roots = scene.GetRootGameObjects();
                    Assert.AreEqual(0, roots.Sum(go => go.GetComponentsInChildren<Camera>(true).Length), name + " の Camera");
                    Assert.AreEqual(0, roots.Sum(go => go.GetComponentsInChildren<AudioListener>(true).Length), name + " の AudioListener");
                    Assert.AreEqual(0, roots.Sum(go => go.GetComponentsInChildren<EventSystem>(true).Length), name + " の EventSystem");
                    Assert.AreEqual(0, roots.Sum(go => go.GetComponentsInChildren<Main>(true).Length), name + " の Main");
                });
            }
        }

        // 文字ゼロのルール：ボタンは絵だけで、文字の部品を持たない。
        [TestCase("Title", typeof(TitleScene), "_startButton")]
        [TestCase("Home", typeof(HomeScene), "_startButton")]
        [TestCase("Home", typeof(HomeScene), "_gunButton")]
        [TestCase("Home", typeof(HomeScene), "_laserButton")]
        [TestCase("Home", typeof(HomeScene), "_launcherButton")]
        [TestCase("Home", typeof(HomeScene), "_rankingButton")]
        [TestCase("Home", typeof(HomeScene), "_settingsButton")]
        [TestCase("Battle", typeof(BattleScene), "_pauseButton")]
        [TestCase("Result", typeof(ResultScene), "_homeButton")]
        [TestCase("Result", typeof(ResultScene), "_retryButton")]
        [TestCase("Pause", typeof(PauseScene), "_resumeButton")]
        [TestCase("Pause", typeof(PauseScene), "_homeButton")]
        [TestCase("Pause", typeof(PauseScene), "_settingsButton")]
        [TestCase("Ranking", typeof(RankingScene), "_closeButton")]
        [TestCase("Settings", typeof(SettingsScene), "_musicDownButton")]
        [TestCase("Settings", typeof(SettingsScene), "_musicUpButton")]
        [TestCase("Settings", typeof(SettingsScene), "_effectsDownButton")]
        [TestCase("Settings", typeof(SettingsScene), "_effectsUpButton")]
        [TestCase("Settings", typeof(SettingsScene), "_followButton")]
        [TestCase("Settings", typeof(SettingsScene), "_padButton")]
        [TestCase("Settings", typeof(SettingsScene), "_closeButton")]
        public void Button_IsWiredAndHasNoText(string sceneName, Type sceneType, string field) => WithScene(sceneName, scene =>
        {
            var owner = scene.GetRootGameObjects()
                .Select(go => go.GetComponent(sceneType))
                .First(c => c != null);
            var button = new SerializedObject(owner).FindProperty(field).objectReferenceValue as UiButtonRelay;
            Assert.IsNotNull(button, sceneName + " の " + field + " がつながっていません");
            Assert.IsNotNull(button.GetComponent<Button>());
            Assert.IsEmpty(button.GetComponentsInChildren<Text>(true));
            Assert.IsEmpty(button.GetComponentsInChildren<TMP_Text>(true));
        });

        [TestCase("Title", typeof(TitleScene), "_view")]
        [TestCase("Title", typeof(TitleScene), "_icons")]
        [TestCase("Home", typeof(HomeScene), "_view")]
        [TestCase("Home", typeof(HomeScene), "_icons")]
        [TestCase("Home", typeof(HomeScene), "_weaponSelect")]
        [TestCase("Home", typeof(HomeScene), "_weapons")]
        [TestCase("Home", typeof(HomeScene), "_playerVisual")]
        [TestCase("Home", typeof(HomeScene), "_preview")]
        [TestCase("Home", typeof(HomeScene), "_previewSettings")]
        [TestCase("Result", typeof(ResultScene), "_clearView")]
        [TestCase("Result", typeof(ResultScene), "_defeatView")]
        [TestCase("Result", typeof(ResultScene), "_icons")]
        [TestCase("Result", typeof(ResultScene), "_retryIcon")]
        [TestCase("Result", typeof(ResultScene), "_homeIcon")]
        [TestCase("Root", typeof(RootScene), "_camera")]
        [TestCase("Root", typeof(RootScene), "_sideBackdrop")]
        [TestCase("Battle", typeof(BattleScene), "_hitFeelSettings")]
        [TestCase("Battle", typeof(BattleScene), "_pauseIcon")]
        [TestCase("Battle", typeof(BattleScene), "_movePadView")]
        [TestCase("Ranking", typeof(RankingScene), "_view")]
        [TestCase("Ranking", typeof(RankingScene), "_icons")]
        [TestCase("Settings", typeof(SettingsScene), "_view")]
        [TestCase("Settings", typeof(SettingsScene), "_icons")]
        [TestCase("Pause", typeof(PauseScene), "_settingsIcon")]
        public void SceneField_IsWired(string sceneName, Type sceneType, string field) => WithScene(sceneName, scene =>
        {
            var owner = scene.GetRootGameObjects()
                .Select(go => go.GetComponent(sceneType))
                .First(c => c != null);
            Assert.IsNotNull(new SerializedObject(owner).FindProperty(field).objectReferenceValue, sceneName + " の " + field + " がつながっていません");
        });

        // シーンの文字は、数字と記号だけのフォントで出す
        [TestCase("Home")]
        [TestCase("Result")]
        [TestCase("Ranking")]
        public void SceneTexts_UseDigitFontOnly(string sceneName) => WithScene(sceneName, scene =>
        {
            var texts = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<TMP_Text>(true)).ToArray();
            Assert.IsNotEmpty(texts, sceneName + " に数字の文字がありません");
            foreach (var text in texts)
                Assert.AreEqual("Assets/_Project/Fonts/Digits.asset", AssetDatabase.GetAssetPath(text.font), text.name + " のフォント");
        });

        // View の部品がすべてつながっている（null のままだと開いたときに例外になる）
        [TestCase("Title", typeof(TitleView))]
        [TestCase("Home", typeof(HomeView))]
        [TestCase("Result", typeof(ClearView))]
        [TestCase("Result", typeof(DefeatView))]
        [TestCase("Ranking", typeof(RankingView))]
        [TestCase("Ranking", typeof(RankingRowView))]
        [TestCase("Settings", typeof(SettingsView))]
        [TestCase("Settings", typeof(VolumeRowView))]
        [TestCase("Settings", typeof(ControlRowView))]
        [TestCase("Battle", typeof(MovePadView))]
        public void ViewFields_AreWired(string sceneName, Type viewType) => WithScene(sceneName, scene =>
        {
            // 同じ View が何個もあるもの（ランキングの行）は、すべてを確かめる
            var views = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren(viewType, true)).ToArray();
            Assert.IsNotEmpty(views, sceneName + " に " + viewType.Name + " がありません");
            foreach (var view in views)
            {
                var it = new SerializedObject(view).GetIterator();
                for (bool enter = true; it.NextVisible(enter); enter = false)
                {
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.name != "m_Script")
                        Assert.IsNotNull(it.objectReferenceValue, sceneName + " の " + view.name + "." + it.name + " がつながっていません");
                }
            }
        });

        // ランキングは 10 行
        [Test]
        public void Ranking_HasTenRows() => WithScene("Ranking", scene =>
        {
            var view = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<RankingView>(true)).Single();
            Assert.AreEqual(10, view.RowCount);
        });

        // 音量の行は2つ（曲と効果音）で、どちらも VolumeSettings.Steps 個の目盛り
        [Test]
        public void Settings_HasTwoRowsWithAllSteps() => WithScene("Settings", scene =>
        {
            var rows = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<VolumeRowView>(true)).ToArray();
            Assert.AreEqual(2, rows.Length);
            foreach (var row in rows) Assert.AreEqual(VolumeSettings.Steps, row.StepCount, row.name + " の目盛りの数");
        });

        // パッドの絵が、後ろのものへの操作を塞がないようにする
        [Test]
        public void MovePad_DoesNotBlockButtons() => WithScene("Battle", scene =>
        {
            var pad = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<MovePadView>(true)).Single();
            foreach (var graphic in pad.GetComponentsInChildren<Graphic>(true)) Assert.IsFalse(graphic.raycastTarget, graphic.name);
        });

        // パッドは画面の下の真ん中に固定する。下のボスの HP バーとは重ねない（長さは Canvas の基準 1080×1920）
        [Test]
        public void MovePad_IsFixedAtTheBottomCenter_AboveTheBossBar() => WithScene("Battle", scene =>
        {
            var pad = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<MovePadView>(true)).Single();
            var board = (RectTransform)pad.transform.parent;
            var bossBar = (RectTransform)board.Find("Hud/BossBar");
            Assert.IsNotNull(bossBar);
            Vector2 center = (Vector2)board.InverseTransformPoint(pad.CenterPixels) - board.rect.min;
            Assert.AreEqual(board.rect.width / 2f, center.x, 0.5f, "左右の真ん中");
            Assert.Less(center.y, board.rect.height * 0.25f, "画面の下");
            var stats = AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/_Project/Data/Player/PlayerStats.asset");
            const float BoardUnits = 30f;
            float radius = stats.PadRadius * board.rect.height / BoardUnits;
            float bossTop = board.InverseTransformPoint(bossBar.TransformPoint(bossBar.rect.max)).y - board.rect.yMin;
            Assert.Greater(center.y - radius, bossTop, "ボスの HP バーと重ならない");
            Assert.GreaterOrEqual(stats.PadGrabRadius, stats.PadRadius, "円の中ならどこに触れてもつかめる");
        });

        // 設定は ⏸ の上にも開くので、⏸ より前に描く
        [Test]
        public void SettingsCanvas_IsInFrontOfPause()
        {
            int pause = 0, settings = 0;
            WithScene("Pause", scene => pause = RootCanvas(scene).sortingOrder);
            WithScene("Settings", scene => settings = RootCanvas(scene).sortingOrder);
            Assert.Greater(settings, pause);
        }

        static Canvas RootCanvas(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Canvas>(true)).First(c => c.isRootCanvas);

        // 重ねシーンは下のシーンより前に描き、全面の板で下のボタンを押せないようにする。
        [TestCaseSource(nameof(OverlayScenes))]
        public void OverlayCanvas_IsInFrontAndBlocksBelow(string name) => WithScene(name, scene =>
        {
            var canvas = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Canvas>(true)).First(c => c.isRootCanvas);
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
            Assert.GreaterOrEqual(canvas.sortingOrder, 100);
            var blocker = canvas.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.GetComponent<Button>() == null && i.raycastTarget
                && i.rectTransform.anchorMin == Vector2.zero && i.rectTransform.anchorMax == Vector2.one);
            Assert.IsNotNull(blocker, "全面の板（anchor 0〜1、Raycast Target）がありません");
        });

        static string[] UiScenes => ContentScenes.Concat(OverlayScenes).ToArray();

        // UI は全部「盤面の枠」に入れる。全画面で黒い帯が出ても、Root が枠を盤面に合わせる（#142）
        [TestCaseSource(nameof(UiScenes))]
        public void Canvas_PutsAllUiInsideTheBoardFrame(string name) => WithScene(name, scene =>
        {
            var canvas = RootCanvas(scene);
            var frame = canvas.GetComponent<BoardFrameView>();
            Assert.IsNotNull(frame, name + " の Canvas に BoardFrameView がありません");
            var scaler = canvas.GetComponent<CanvasScaler>();
            Assert.AreEqual(CanvasScaler.ScaleMode.ConstantPixelSize, scaler.uiScaleMode, "倍率は BoardFrameView が決めるので Constant Pixel Size");
            Assert.AreSame(scaler, new SerializedObject(frame).FindProperty("_scaler").objectReferenceValue, "_scaler はこの Canvas の Canvas Scaler");
            Assert.IsNotNull(frame.Board, "_board がつながっていません");
            Assert.AreEqual(1, canvas.transform.childCount, "Canvas の子は枠（Board）だけにし、UI はその下に置く");
            Assert.AreSame(frame.Board, canvas.transform.GetChild(0));
            Assert.AreEqual(Vector2.zero, frame.Board.anchorMin);
            Assert.AreEqual(Vector2.zero, frame.Board.anchorMax);
            Assert.AreEqual(Vector2.zero, frame.Board.pivot);
            Assert.AreEqual(scaler.referenceResolution, frame.Board.sizeDelta, "枠の大きさは基準の 1080×1920");
        });

        static void WithScene(string name, Action<Scene> check)
        {
            string path = SceneFolder + name + ".unity";
            Assert.IsTrue(File.Exists(path), path + " がありません");
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                check(scene);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
