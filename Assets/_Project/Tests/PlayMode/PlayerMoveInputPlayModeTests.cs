using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>
    /// 指（マウス）の動きについてくる移動（#159）と、コントロールパッド（#177）。仮想のマウスを足して PlayerMoveInput を直接読む。
    /// 540×960 のウィンドウと同じ比（盤面 30 ユニットが 960 ピクセル＝1 ユニット 32 ピクセル）。
    /// </summary>
    public class PlayerMoveInputPlayModeTests
    {
        const float Sensitivity = 1f;
        const float MaxSpeed = 6f;
        const float Dt = 0.5f;   // 1フレームで最大 3 ユニット

        sealed class FakePadArea : IMovePadArea
        {
            public Vector2 CenterPixels => new Vector2(200f, 300f);
        }

        Mouse _mouse;
        BoardScale _scale;
        PlayerStats _stats;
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
            _scale = new BoardScale();
            _scale.Fit(960f, 30f);
            _stats = ScriptableObject.CreateInstance<PlayerStats>();
            _input = new PlayerMoveInput(_scale, _stats, ControlMode.FingerFollow, new FakePadArea());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_stats);
            InputSystem.RemoveDevice(_mouse);
            var settings = InputSystem.settings;
            settings.backgroundBehavior = _savedBackground;
            settings.editorInputBehaviorInPlayMode = _savedEditorBehavior;
        }

        void Queue(Vector2 position, bool pressed) =>
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = position }.WithButton(MouseButton.Left, pressed));

        Vector2 Frame(Vector2 position, bool pressed, float sensitivity = Sensitivity)
        {
            Queue(position, pressed);
            InputSystem.Update();
            return _input.ReadMove(sensitivity, MaxSpeed, Dt);
        }

        // 感度 2 なら、指の動きの2倍動く（32 ピクセル＝1 ユニット → 2 ユニット＝1フレームの上限 3 の 2/3）
        [Test]
        public void Sensitivity_MultipliesTheFingerMovement()
        {
            Frame(new Vector2(200f, 300f), true, 2f);
            Assert.AreEqual(2f / 3f, Frame(new Vector2(232f, 300f), true, 2f).x, 1e-3f);
            Assert.AreEqual(0f, Frame(new Vector2(232f, 300f), true, 2f).x, 1e-3f);
        }

        // 画面の高さが2倍なら、同じ盤面の距離は2倍のピクセル（64 ピクセル＝1 ユニット）
        [Test]
        public void TallerScreen_MovesTheSameBoardDistance()
        {
            _scale.Fit(1920f, 30f);
            Frame(new Vector2(400f, 600f), true);
            Assert.AreEqual(1f / 3f, Frame(new Vector2(464f, 600f), true).x, 1e-3f);
        }

        // 押したまま画面の大きさが変わっても、指が動いていなければ動かない
        [Test]
        public void ScreenResizedWhileHeld_DoesNotJump()
        {
            Frame(new Vector2(400f, 600f), true);
            _scale.Fit(1920f, 30f);
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(400f, 600f), true));
        }

        /// <summary>ゲームごと終わるときは、シーンの片付けより先に絵が消えることがある。そのときも例外を出さない。</summary>
        [Test]
        public void PadSystem_Dispose_IsSafe_WhenViewIsAlreadyDestroyed()
        {
            var icons = ScriptableObject.CreateInstance<UiIconVisual>();
            var root = new GameObject("MovePad", typeof(RectTransform));
            root.SetActive(false);   // 絵をつなぐ前に動き出さないように
            var view = root.AddComponent<MovePadView>();
            foreach (var field in new[] { "_base", "_knob" })
            {
                var image = new GameObject(field, typeof(RectTransform)).AddComponent<Image>();
                image.transform.SetParent(root.transform, false);
                typeof(MovePadView).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, image);
            }
            var system = new MovePadSystem(view, icons, _input);

            Object.DestroyImmediate(root);

            Assert.DoesNotThrow(() => system.Dispose());
            Object.DestroyImmediate(icons);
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
        public void FastDrag_IsCapped_AndCatchesUpWhileHeld()
        {
            Frame(new Vector2(100, 100), true);
            // 指が 5 ユニット分動いた。1フレームで動けるのは 3 ユニット
            Assert.AreEqual(1f, Frame(new Vector2(260, 100), true).x, 1e-4f);
            Assert.AreEqual(2f, Frame(new Vector2(260, 100), true).x * MaxSpeed * Dt, 1e-3f, "止めた指に、残りの 2 ユニットで追いつく");
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(260, 100), true), "追いついたら止まる");
        }

        [Test]
        public void FastDrag_ThenReverse_TurnsAtOnce()
        {
            Frame(new Vector2(100, 100), true);
            Frame(new Vector2(420, 100), true);   // 10 ユニット分。7 ユニット遅れている
            Assert.AreEqual(-1f, Frame(new Vector2(388, 100), true).x * MaxSpeed * Dt, 1e-3f, "遅れた分は捨てて、逆へ 1 ユニット");
        }

        [Test]
        public void FastDrag_ThenRelease_StopsAtOnce()
        {
            Frame(new Vector2(100, 100), true);
            Frame(new Vector2(420, 100), true);
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(420, 100), false));
        }

        [Test]
        public void Restart_WhileHeld_DropsTheRest_AndFollowsAgain()
        {
            Frame(new Vector2(100, 100), true);
            Frame(new Vector2(420, 100), true);
            _input.Restart(ControlMode.FingerFollow);   // カード選びや ⏸ で止まったとき
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(800, 100), true), "止まっている間の指の動きは使わない");
            Assert.AreEqual(1f, Frame(new Vector2(832, 100), true).x * MaxSpeed * Dt, 1e-3f);
        }

        // パッドの中心は (200, 300)、半径 2 ユニット＝64 ピクセル、つかめる範囲 3 ユニット＝96 ピクセル
        [Test]
        public void Pad_IsAlwaysShown_AndMovesTowardTheTouchedSide_AtFullSpeed()
        {
            Assert.IsFalse(_input.IsPadShown);
            _input.Restart(ControlMode.Pad);
            Assert.IsTrue(_input.IsPadShown, "触れていなくても出す");
            Assert.AreEqual(64f, _input.PadRadiusPixels, 1e-3f);

            Assert.AreEqual(Vector2.right, Frame(new Vector2(232, 300), true), "触れた所の向きへすぐ動く");
            Assert.AreEqual(32f, _input.PadKnobPixels.x, 1e-2f);
            Assert.AreEqual(Vector2.right, Frame(new Vector2(232, 300), true), "倒している間は動き続ける");
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(205, 300), true), "真ん中の近くでは動かない");
            Assert.AreEqual(0f, Vector2.Distance(Vector2.up, Frame(new Vector2(200, 900), true)), 1e-3f, "円の外へ出ても動く");
            Assert.AreEqual(64f, _input.PadKnobPixels.y, 1e-2f);

            Assert.AreEqual(Vector2.zero, Frame(new Vector2(200, 900), false));
            Assert.IsTrue(_input.IsPadShown, "離しても出したまま");
            Assert.AreEqual(Vector2.zero, _input.PadKnobPixels, "つまみは真ん中へ戻る");
        }

        [Test]
        public void Pad_IgnoresTouchesFarAway()
        {
            _input.Restart(ControlMode.Pad);
            Assert.AreEqual(Vector2.zero, Frame(new Vector2(200, 400), true));
            Assert.AreEqual(Vector2.zero, _input.PadKnobPixels);
        }

        // 読まれない間に離して遠くを押し直したら、前につかんでいたことは忘れる
        [UnityTest]
        public IEnumerator Pad_PressedElsewhereWhileNotRead_IsLetGo()
        {
            _input.Restart(ControlMode.Pad);
            Queue(new Vector2(232, 300), true);
            yield return null;
            Assert.AreEqual(Vector2.right, _input.ReadMove(Sensitivity, MaxSpeed, Dt));
            Queue(new Vector2(232, 300), false);
            yield return null;
            Queue(new Vector2(200, 900), true);
            yield return null;
            Assert.AreEqual(Vector2.zero, _input.ReadMove(Sensitivity, MaxSpeed, Dt));
        }

        [Test]
        public void WithoutAPadArea_FollowsTheFinger()
        {
            _input = new PlayerMoveInput(_scale, _stats, ControlMode.Pad, null);
            Assert.IsFalse(_input.IsPadShown);
            Frame(new Vector2(600, 800), true);
            Vector2 move = Frame(new Vector2(632, 800), true);
            Assert.Greater(move.x, 0f, "パッドの場所がなければ、どこを押しても指の動きについていく");
            Assert.AreEqual(0f, move.y, 0.001f);
        }

        [Test]
        public void FingerFollow_NeverShowsThePad()
        {
            Frame(new Vector2(200, 300), true);
            Frame(new Vector2(300, 300), true);
            Assert.IsFalse(_input.IsPadShown);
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
