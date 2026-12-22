using System.Collections;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>
    /// 指（マウス）の動きについてくる移動（#159）。仮想のマウスを足して PlayerMoveInput を直接読む。
    /// 540×960 のウィンドウと同じ比（盤面 30 ユニットが 960 ピクセル＝1 ユニット 32 ピクセル）。
    /// </summary>
    public class PlayerMoveInputPlayModeTests
    {
        const float Sensitivity = 1f;
        const float MaxSpeed = 6f;
        const float Dt = 0.5f;   // 1フレームで最大 3 ユニット

        Mouse _mouse;
        PlayerMoveInput _input;
        InputSettings.BackgroundBehavior _savedBackground;
        InputSettings.EditorInputBehaviorInPlayMode _savedEditorBehavior;

        [SetUp]
        public void SetUp()
        {
            // バッチモードではゲームの画面にフォーカスがなく、フレームをまたぐとマウスが止められる。
            // テストの間だけ、フォーカスと関係なく入力を受ける。TearDown で元の値に戻す
            var settings = InputSystem.settings;
            _savedBackground = settings.backgroundBehavior;
            _savedEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            _mouse = InputSystem.AddDevice<Mouse>();
            _mouse.MakeCurrent();
            var scale = new BoardScale();
            scale.Fit(960f, 30f);
            _input = new PlayerMoveInput(scale);
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.RemoveDevice(_mouse);
            var settings = InputSystem.settings;
            settings.backgroundBehavior = _savedBackground;
            settings.editorInputBehaviorInPlayMode = _savedEditorBehavior;
        }

        void Queue(Vector2 position, bool pressed) =>
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = position }.WithButton(MouseButton.Left, pressed));

        Vector2 Frame(Vector2 position, bool pressed)
        {
            Queue(position, pressed);
            InputSystem.Update();
            return _input.ReadMove(Sensitivity, MaxSpeed, Dt);
        }

        [Test]
        public void PressFrame_DoesNotJump() =>
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(500, 500), true));

        [Test]
        public void SlowDrag_MovesSameDistanceAsFinger()
        {
            Frame(new Vector2(100, 100), true);
            var move = Frame(new Vector2(132, 100), true);   // 指が盤面の 1 ユニット分動いた
            Assert.AreEqual(1f, move.x * MaxSpeed * Dt, 1e-3f);
            Assert.AreEqual(0f, move.y, 1e-4f);
        }

        [Test]
        public void FastDrag_IsCapped_AndStopsWhenFingerStops()
        {
            Frame(new Vector2(100, 100), true);
            Assert.AreEqual(1f, Frame(new Vector2(900, 100), true).magnitude, 1e-4f);   // 上限まで
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(900, 100), true));          // 指を止めたら遅れた分は捨てて止まる
        }

        // カード選択や一時停止の間は ReadMove が呼ばれない。その間に指を離して別の所を押し直しても、跳ばない。
        // 「押したフレーム」は前のフレームとの比べなので、[Test] ではなくフレームを進めて確かめる
        [UnityTest]
        public IEnumerator PressAgainWhileNotRead_DoesNotJump()
        {
            Queue(new Vector2(100, 100), true);
            yield return null;
            _input.ReadMove(Sensitivity, MaxSpeed, Dt);

            Queue(new Vector2(100, 100), false);   // 読まれないフレームで離す
            yield return null;

            Queue(new Vector2(700, 300), true);    // 別の所を押し直したフレームで読む
            yield return null;
            Assert.AreEqual(Vector2.zero, _input.ReadMove(Sensitivity, MaxSpeed, Dt));
        }

        [Test]
        public void Release_Stops_AndPressingElsewhereDoesNotJump()
        {
            Frame(new Vector2(100, 100), true);
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(100, 100), false));
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(700, 300), true));
        }
    }
}
