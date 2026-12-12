using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>本物の Root で、Home の曲 → 戦いの曲 → 撃つ音 → ⏸ から 🏠 で Home の曲に戻るか。曲は Root が持ち、シーンを替えても止まらない。</summary>
    public class AudioPlayModeTests
    {
        const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        const int MaxFrames = 300;

        bool _loaded;

        [SetUp] public void ClearSave() => SaveFileIsolation.ClearWithTutorialDone();

        [UnityTest]
        public IEnumerator Music_FollowsTheScenes_AndShootingPlaysTheShot()
        {
            _loaded = true;
            yield return RootLoader.LoadToHome();

            var root = Object.FindAnyObjectByType<RootScene>();
            var table = (SoundTable)typeof(RootScene).GetField("_sounds", Flags).GetValue(root);
            Assert.IsNotNull(table, "RootScene に SoundTable がつながっている");
            // タイトルを押した音と重ならないよう、ボタンの音の間隔（MinInterval）より長く待つ。バッチモードではフレームが短いので時間で待つ
            float buttonGap = 0f;
            foreach (var entry in table.Sounds) if (entry.Id == SoundId.Button) buttonGap = entry.MinInterval;
            for (float t = 0f; t < buttonGap + 0.1f; t += Time.unscaledDeltaTime) yield return null;
            var audio = (AudioSystem)typeof(RootScene).GetField("_audio", Flags).GetValue(root);
            var played = new List<SoundId>();
            audio.Played += played.Add;
            Assert.AreSame(table.HomeMusic, audio.CurrentMusic, "Home では Home の曲");

            Click<HomeScene>("_startButton");
            yield return null;
            Click<HomeScene>("_gunButton");
            yield return WaitForActiveScene("Battle");
            yield return null;
            yield return null;
            Assert.AreSame(table.BattleMusicFor(1), audio.CurrentMusic, "戦いに入ると戦いの曲");
            CollectionAssert.Contains(played, SoundId.Button, "ボタンの音が鳴る");

            // 敵が近づけば銃が自動で撃つ。バッチモードではフレームが短いので、時間で待つ
            for (float t = 0f; t < 10f && !played.Contains(SoundId.ShotGun); t += Time.unscaledDeltaTime) yield return null;
            CollectionAssert.Contains(played, SoundId.ShotGun, "撃つと銃の音");

            Click<BattleScene>("_pauseButton");
            yield return WaitForSceneLoaded("Pause");
            Assert.AreSame(table.BattleMusicFor(1), audio.CurrentMusic, "⏸ の間も曲は流したまま");
            Click<PauseScene>("_homeButton");
            yield return WaitForActiveScene("Home");
            yield return null;
            yield return null;
            Assert.AreSame(table.HomeMusic, audio.CurrentMusic, "Home に戻ると Home の曲");
            audio.Played -= played.Add;
        }

        static void Click<T>(string field) where T : SceneBase
        {
            var owner = Object.FindAnyObjectByType<T>();
            Assert.IsNotNull(owner, typeof(T).Name + " がありません");
            ((UiButtonRelay)typeof(T).GetField(field, Flags).GetValue(owner)).GetComponent<Button>().onClick.Invoke();
        }

        static IEnumerator WaitForActiveScene(string name)
        {
            for (int i = 0; i < MaxFrames && SceneManager.GetActiveScene().name != name; i++) yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
        }

        static IEnumerator WaitForSceneLoaded(string name)
        {
            for (int i = 0; i < MaxFrames && !SceneManager.GetSceneByName(name).isLoaded; i++) yield return null;
            Assert.IsTrue(SceneManager.GetSceneByName(name).isLoaded, name + " が読み込まれません");
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (!_loaded) yield break;
            _loaded = false;
            SceneManager.LoadScene(SceneTransform.RootSceneName);
            yield return null;
            yield return null;
        }
    }
}
