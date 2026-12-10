using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PictoArcher.Game;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>Root を読み込み、最初に出るタイトルを押して Home が始まるまで待つ。毎回新しい Main になる。</summary>
    public static class RootLoader
    {
        const int MaxFrames = 300;

        public static IEnumerator LoadToHome()
        {
            SceneManager.LoadScene(SceneTransform.RootSceneName);
            yield return null;   // 前のテストの Home が残っていても、読み込み直しを待つ
            yield return WaitForActiveScene("Title");
            Assert.AreEqual("Title", SceneManager.GetActiveScene().name, "起動するとタイトルが出るはずです");
            yield return null;   // TitleScene の Init を待つ
            PressTitle();
            yield return WaitForActiveScene("Home");
            Assert.AreEqual("Home", SceneManager.GetActiveScene().name);
        }

        /// <summary>タイトルの画面いっぱいのボタンを押す。</summary>
        public static void PressTitle()
        {
            var title = Object.FindAnyObjectByType<TitleScene>();
            Assert.IsNotNull(title, "TitleScene がありません");
            var relay = (UiButtonRelay)typeof(TitleScene)
                .GetField("_startButton", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(title);
            relay.GetComponent<Button>().onClick.Invoke();
        }

        public static IEnumerator WaitForActiveScene(string name)
        {
            for (int i = 0; i < MaxFrames && SceneManager.GetActiveScene().name != name; i++) yield return null;
        }
    }
}
