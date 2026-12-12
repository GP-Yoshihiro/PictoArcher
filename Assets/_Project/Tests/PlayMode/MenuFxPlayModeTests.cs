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

            var start = Click<HomeScene>("_startButton");
            yield return null;   // Home の Tick が押されたのを取り出す
            Assert.Less(start.transform.localScale.x, DeepestScale, "押したその場で ▶ が縮む");

            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(1f, start.transform.localScale.x, 1e-4f, "元の大きさに戻る");
            Assert.AreEqual(1f, motion.PressedScale, 1e-4f);
        }

        [UnityTest]
        public IEnumerator Home_Trophy_StaysPressedWhileTheRankingIsOpen_AndComesBackAfter()
        {
            yield return RootLoader.LoadToHome();
            yield return null;
            var trophy = Click<HomeScene>("_rankingButton");
            yield return null;   // Home の Tick が押されたのを取り出し、ランキングを頼む
            Assert.Less(trophy.transform.localScale.x, DeepestScale, "押したその場で 🏆 が縮む（このあと Home の Tick は止まる）");
            for (int i = 0; i < MaxFrames && !SceneManager.GetSceneByName("Ranking").isLoaded; i++) yield return null;
            Assert.IsTrue(SceneManager.GetSceneByName("Ranking").isLoaded);
            Assert.Less(trophy.transform.localScale.x, DeepestScale, "開いている間は縮んだまま");

            Click<RankingScene>("_closeButton");
            for (int i = 0; i < MaxFrames && SceneManager.GetSceneByName("Ranking").isLoaded; i++) yield return null;
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(1f, trophy.transform.localScale.x, 1e-4f, "閉じたあと、縮んだところから元の大きさに戻る");
        }

        [UnityTest]
        public IEnumerator Home_PickedWeapon_ShowsThePressBeforeLeavingForBattle()
        {
            yield return RootLoader.LoadToHome();
            yield return null;
            Click<HomeScene>("_startButton");
            yield return null;
            var gun = Click<HomeScene>("_gunButton");
            yield return null;   // 押されたのを取り出し、縮める。Battle はまだ頼まない
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name, "縮んだ武器のボタンを描くまでは Home のまま");
            Assert.Less(gun.transform.localScale.x, DeepestScale, "押した武器のボタンが縮む");
            for (int i = 0; i < MaxFrames && SceneManager.GetActiveScene().name != "Battle"; i++) yield return null;
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name, "次のフレームで Battle へ進む");
        }

        const int MaxFrames = 300;
        const float DeepestScale = 0.9f;   // 設定の一番縮んだ大きさ（1 - 0.12）より少し大きい値

        static UiButtonRelay Click<T>(string field) where T : SceneBase
        {
            var owner = Object.FindAnyObjectByType<T>();
            Assert.IsNotNull(owner, typeof(T).Name + " がありません");
            var relay = (UiButtonRelay)typeof(T).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
            relay.GetComponent<Button>().onClick.Invoke();
            return relay;
        }

        static Vector2[] Positions(MenuBackdropView backdrop)
        {
            var list = new Vector2[backdrop.FigureCount];
            for (int i = 0; i < list.Length; i++) list[i] = backdrop.FigurePosition(i);
            return list;
        }
    }
}
