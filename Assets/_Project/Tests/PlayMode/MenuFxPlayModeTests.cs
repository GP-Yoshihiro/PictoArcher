using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using PictoArcher.Game;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>Title と Home の背景と動き（#143）。影が歩く、黒から明るくなって並んだものが出る、押したボタンが縮んで戻る。</summary>
    public class MenuFxPlayModeTests
    {
        [SetUp] public void ClearSave() => SaveFileIsolation.Clear();

        [UnityTest]
        public IEnumerator Title_FadesIn_AndTheFiguresWalk()
        {
            SceneManager.LoadScene(SceneTransform.RootSceneName);
            yield return null;
            yield return RootLoader.WaitForActiveScene("Title");
            yield return null;
            var backdrop = Object.FindAnyObjectByType<MenuBackdropView>();
            var motion = Object.FindAnyObjectByType<MenuMotionView>();
            Assert.IsNotNull(backdrop, "Title に背景がありません");
            Assert.IsNotNull(motion, "Title に動きがありません");
            var starts = Positions(backdrop);

            // バッチモードではフレームが短いので、時間で待つ
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) yield return null;

            Assert.AreEqual(0f, motion.CoverAlpha, "黒い板が消える");
            Assert.IsTrue(motion.IsIntroFinished, "ロゴと名前と ▶ が出きる");
            for (int i = 0; i < starts.Length; i++)
                Assert.AreNotEqual(starts[i].x, backdrop.FigurePosition(i).x, $"{i} 番目の影が歩く");
        }

        [UnityTest]
        public IEnumerator Home_FadesIn_AndThePressedStartButtonShrinksAndComesBack()
        {
            yield return RootLoader.LoadToHome();
            yield return null;
            var motion = Object.FindAnyObjectByType<MenuMotionView>();
            var backdrop = Object.FindAnyObjectByType<MenuBackdropView>();
            Assert.IsNotNull(backdrop, "Home に背景がありません");
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(0f, motion.CoverAlpha, "黒い板が消える");
            Assert.IsTrue(motion.IsIntroFinished, "ボタンと記録が出きる");

            var home = Object.FindAnyObjectByType<HomeScene>();
            var start = (UiButtonRelay)typeof(HomeScene)
                .GetField("_startButton", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(home);
            start.GetComponent<Button>().onClick.Invoke();
            yield return null;   // Home の Tick が押されたのを取り出す
            yield return null;   // 縮みはじめる
            Assert.Less(start.transform.localScale.x, 1f, "押した ▶ が縮む");

            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(1f, start.transform.localScale.x, 1e-4f, "元の大きさに戻る");
            Assert.AreEqual(1f, motion.PressedScale, 1e-4f);
        }

        static Vector2[] Positions(MenuBackdropView backdrop)
        {
            var list = new Vector2[backdrop.FigureCount];
            for (int i = 0; i < list.Length; i++) list[i] = backdrop.FigurePosition(i);
            return list;
        }
    }
}
