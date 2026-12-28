using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using PictoArcher.Core;
using PictoArcher.Game;

namespace PictoArcher.Tests.PlayMode
{
    // 全画面で黒い帯が出ても、UI は盤面（Pixel Perfect Camera が描く範囲）の中に出る（#142）
    public class BoardFramePlayModeTests
    {
        [SetUp] public void ClearSave() => SaveFileIsolation.Clear();

        const int MaxFrames = 300;

        [UnityTest]
        public IEnumerator HomeAndRankingUi_SitInsideTheBoard()
        {
            yield return RootLoader.LoadToHome();
            yield return null;   // Canvas Scaler が倍率を入れるのを待つ

            var root = Object.FindAnyObjectByType<RootScene>();
            var pixelPerfect = Object.FindAnyObjectByType<PixelPerfectCamera>();
            var expected = BoardViewport.Calculate(Screen.width, Screen.height, pixelPerfect.refResolutionX, pixelPerfect.refResolutionY);
            Assert.AreEqual(expected, root.BoardPixels, "Root の盤面の範囲が Pixel Perfect Camera と同じ式で決まる");

            AssertInsideBoard(FrameOf("Home"), expected);

            var home = Object.FindAnyObjectByType<HomeScene>();
            var relay = (UiButtonRelay)typeof(HomeScene)
                .GetField("_rankingButton", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(home);
            relay.GetComponent<Button>().onClick.Invoke();
            for (int i = 0; i < MaxFrames && !SceneManager.GetSceneByName("Ranking").isLoaded; i++) yield return null;
            Assert.IsTrue(SceneManager.GetSceneByName("Ranking").isLoaded, "ランキングが開かない");
            yield return null;
            yield return null;

            var homeFrame = FrameOf("Home");
            var rankingFrame = FrameOf("Ranking");
            AssertInsideBoard(rankingFrame, expected);
            AssertCorners(DimmerOf(rankingFrame), expected, "Ranking の暗い板");

            // 黒い帯が出る全画面（Retina の Mac の 3456×2234 → 4 倍、左右に帯）。枠と暗い板が盤面だけを覆う
            var letterbox = new BoardFrameSystem(pixelPerfect.refResolutionX, pixelPerfect.refResolutionY, 3456, 2234);
            Assert.Greater(letterbox.Board.xMin, 0f, "この画面では左右に黒い帯が出るはず");
            letterbox.Attach(homeFrame);
            letterbox.Attach(rankingFrame);
            yield return null;   // Canvas Scaler が新しい倍率を入れるのを待つ
            AssertInsideBoard(homeFrame, letterbox.Board);
            AssertInsideBoard(rankingFrame, letterbox.Board);
            AssertCorners(DimmerOf(rankingFrame), letterbox.Board, "全画面の Ranking の暗い板");
            letterbox.Dispose();

            // iPad の 3:4（1536×2048、#163）：盤面は高さいっぱい。枠と暗い板は盤面だけを覆い、左右の背景の上に出ない
            var ipad = new BoardFrameSystem(pixelPerfect.refResolutionX, pixelPerfect.refResolutionY, 1536, 2048);
            Assert.AreEqual(new Rect(192f, 0f, 1152f, 2048f), ipad.Board);
            ipad.Attach(homeFrame);
            ipad.Attach(rankingFrame);
            yield return null;
            AssertInsideBoard(homeFrame, ipad.Board);
            AssertInsideBoard(rankingFrame, ipad.Board);
            AssertCorners(DimmerOf(rankingFrame), ipad.Board, "3:4 の Ranking の暗い板");
            ipad.Dispose();

            // 元の画面の大きさに戻す（Root は画面の大きさが変わったときだけ合わせ直すので）
            var restore = new BoardFrameSystem(pixelPerfect.refResolutionX, pixelPerfect.refResolutionY, Screen.width, Screen.height);
            restore.Attach(homeFrame);
            restore.Attach(rankingFrame);
            restore.Dispose();
        }

        // 画面の大きさはテストから変えられないので、Root の持つ BoardAspectSystem にだけ別の比の画面を渡し、
        // 次の LateTick で Root が今の画面に合わせ直すことを見る（#163）
        [UnityTest]
        public IEnumerator Root_KeepsTheBoardAspectInStepWithTheScreen()
        {
            yield return RootLoader.LoadToHome();
            yield return null;

            var root = Object.FindAnyObjectByType<RootScene>();
            var pixelPerfect = Object.FindAnyObjectByType<PixelPerfectCamera>();
            var sides = Object.FindAnyObjectByType<SideBackdropView>(FindObjectsInactive.Include);
            var aspect = FieldOf<BoardAspectSystem>(root, "_boardAspect");
            bool fills = BoardViewport.FillsHeight(Screen.width, Screen.height, pixelPerfect.refResolutionX, pixelPerfect.refResolutionY);
            AssertFills(fills, pixelPerfect, sides, "始まったとき");

            if (fills) aspect.LateTick(540, 960);
            else aspect.LateTick(1536, 2048);
            AssertFills(!fills, pixelPerfect, sides, "別の比の画面を渡したとき");

            yield return null;   // この間に Root の LateTick が1回進む
            AssertFills(fills, pixelPerfect, sides, "Root の LateTick のあと");
        }

        // 左右の背景をつなぎ忘れても、エラーを出してゲームは始まる（#163）
        [UnityTest]
        public IEnumerator Root_WithoutTheSideBackdrop_LogsAnErrorAndStillStarts()
        {
            yield return RootLoader.LoadToHome();
            var root = Object.FindAnyObjectByType<RootScene>();
            var context = FieldOf<GameContext>(root, "_context");
            root.Dispose();
            typeof(RootScene).GetField("_sideBackdrop", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, null);

            LogAssert.Expect(LogType.Error, new Regex("SideBackdropView"));
            root.Init(context);
            Assert.IsTrue(root.IsInitialized);
            Assert.Greater(root.BoardPixels.width, 0f, "UI の枠は今までどおり盤面に合う");
            yield return null;   // LateTick も止まらない
        }

        static T FieldOf<T>(object owner, string name) where T : class
        {
            var value = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner) as T;
            Assert.IsNotNull(value, name);
            return value;
        }

        static void AssertFills(bool fills, PixelPerfectCamera camera, SideBackdropView sides, string when)
        {
            Assert.AreEqual(fills ? PixelPerfectCamera.CropFrame.StretchFill : PixelPerfectCamera.CropFrame.Windowbox, camera.cropFrame, when + "の盤面の広げ方");
            Assert.AreEqual(fills, sides.gameObject.activeSelf, when + "の左右の背景");
        }

        static RectTransform DimmerOf(BoardFrameView frame)
        {
            foreach (var rect in frame.Board.GetComponentsInChildren<RectTransform>(true))
                if (rect.name == "Dimmer") return rect;
            Assert.Fail(frame.gameObject.scene.name + " に暗い板（Dimmer）がありません");
            return null;
        }

        static BoardFrameView FrameOf(string sceneName)
        {
            foreach (var go in SceneManager.GetSceneByName(sceneName).GetRootGameObjects())
                if (go.TryGetComponent(out BoardFrameView frame)) return frame;
            Assert.Fail(sceneName + " の Canvas に BoardFrameView がありません");
            return null;
        }

        // Overlay の Canvas では、ワールドの角＝画面のピクセル
        static void AssertInsideBoard(BoardFrameView frame, Rect expected)
            => AssertCorners(frame.Board, expected, frame.gameObject.scene.name + " の枠");

        static void AssertCorners(RectTransform rect, Rect expected, string where)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Assert.AreEqual(expected.xMin, corners[0].x, 0.5f, where + "の左");
            Assert.AreEqual(expected.yMin, corners[0].y, 0.5f, where + "の下");
            Assert.AreEqual(expected.xMax, corners[2].x, 0.5f, where + "の右");
            Assert.AreEqual(expected.yMax, corners[2].y, 0.5f, where + "の上");
        }
    }
}
