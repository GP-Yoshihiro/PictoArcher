using System.Collections;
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

            AssertInsideBoard(FrameOf("Ranking"), expected);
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
        {
            var corners = new Vector3[4];
            frame.Board.GetWorldCorners(corners);
            string where = frame.gameObject.scene.name + " の枠";
            Assert.AreEqual(expected.xMin, corners[0].x, 0.5f, where + "の左");
            Assert.AreEqual(expected.yMin, corners[0].y, 0.5f, where + "の下");
            Assert.AreEqual(expected.xMax, corners[2].x, 0.5f, where + "の右");
            Assert.AreEqual(expected.yMax, corners[2].y, 0.5f, where + "の上");
        }
    }
}
