using System.Collections;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>頭上の HP バーが、描かれている体の絵にぴったり付いてくること（#176）。戦いの画面で左右に素早く切り替えて確かめる。</summary>
    public class HeadHpPlayModeTests
    {
        const float SecondsPerTurn = 0.1f;   // バッチモードではフレームが短いので、時間で切り替える
        const int Turns = 12;

        InputSettings.BackgroundBehavior _savedBackground;
        InputSettings.EditorInputBehaviorInPlayMode _savedEditorBehavior;
        Keyboard _keyboard;

        [SetUp]
        public void SetUp()
        {
            SaveFileIsolation.ClearWithTutorialDone();
            // バッチモードでは画面にフォーカスがないので、テストの間だけフォーカスを気にせず入力を受ける。TearDown で元に戻す
            var settings = InputSystem.settings;
            _savedBackground = settings.backgroundBehavior;
            _savedEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _keyboard.MakeCurrent();
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.RemoveDevice(_keyboard);
            var settings = InputSystem.settings;
            settings.backgroundBehavior = _savedBackground;
            settings.editorInputBehaviorInPlayMode = _savedEditorBehavior;
        }

        [UnityTest]
        public IEnumerator HeadHp_StaysOnTheDrawnBody_WhileTurningQuickly()
        {
            yield return RootLoader.LoadToHome();
            PressStart();
            yield return RootLoader.WaitForActiveScene("Battle");
            yield return null;
            var body = Object.FindAnyObjectByType<PlayerView>().transform;
            var bar = Object.FindAnyObjectByType<HeadHpView>().transform;
            Vector3 offset = bar.position - body.position;   // まだ動いていないときの位置の差

            float widest = 0f;
            float left = body.position.x, right = body.position.x;
            for (int turn = 0; turn < Turns; turn++)
            {
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(turn % 2 == 0 ? Key.A : Key.D));
                for (float t = 0f; t < SecondsPerTurn; t += Time.deltaTime)
                {
                    yield return null;
                    widest = Mathf.Max(widest, (bar.position - body.position - offset).magnitude);
                    left = Mathf.Min(left, body.position.x);
                    right = Mathf.Max(right, body.position.x);
                }
            }

            Assert.Greater(right - left, 0.05f, "左右に動いている");
            Assert.Less(widest, 0.001f, "バーと体の絵の位置の差は変わらない（ユニット）");
        }

        static void PressStart()
        {
            var start = (UiButtonRelay)typeof(HomeScene)
                .GetField("_startButton", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(Object.FindAnyObjectByType<HomeScene>());
            start.GetComponent<Button>().onClick.Invoke();
        }
    }
}
