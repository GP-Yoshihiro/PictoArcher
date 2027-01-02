using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>コントロールパッドの計算（#177）。長さは盤面のユニット。</summary>
    public class MovePadTests
    {
        const float Radius = 2f;
        const float DeadZone = 0.5f;
        static readonly Vector2 Start = new Vector2(5f, 7f);

        MovePad _pad;

        [SetUp] public void SetUp() => _pad = new MovePad();

        static void AreClose(Vector2 expected, Vector2 actual) => Assert.Less(Vector2.Distance(expected, actual), 1e-4f, $"{expected} / {actual}");

        [Test]
        public void NotTouched_IsHidden_AndStill()
        {
            Assert.IsFalse(_pad.IsHeld);
            Assert.AreEqual(Vector2.zero, _pad.Direction);
        }

        [Test]
        public void Press_AppearsWhereTouched_AndStaysStill()
        {
            _pad.Press(Start);
            Assert.IsTrue(_pad.IsHeld);
            AreClose(Start, _pad.Center);
            AreClose(Vector2.zero, _pad.Knob);
            Assert.AreEqual(Vector2.zero, _pad.Direction);
        }

        [Test]
        public void InsideDeadZone_IsStill()
        {
            _pad.Press(Start);
            _pad.Drag(Start + new Vector2(0.4f, 0f), Radius, DeadZone);
            Assert.AreEqual(Vector2.zero, _pad.Direction);
            AreClose(new Vector2(0.4f, 0f), _pad.Knob);
        }

        // 倒した大きさに関係なく、速さは一定
        [TestCase(0.6f, 0f)]
        [TestCase(0f, -1.9f)]
        [TestCase(-1f, 1f)]
        [TestCase(9f, 9f)]
        public void Tilted_MovesThatWayAtFullSpeed(float x, float y)
        {
            _pad.Press(Start);
            _pad.Drag(Start + new Vector2(x, y), Radius, DeadZone);
            AreClose(new Vector2(x, y).normalized, _pad.Direction);
        }

        // 指が円の外へ出たら円がついてくるので、指を少し戻すだけで逆を向ける
        [Test]
        public void FingerOutsideTheCircle_DragsTheCircle_SoReversingIsQuick()
        {
            _pad.Press(Start);
            _pad.Drag(Start + new Vector2(6f, 0f), Radius, DeadZone);
            AreClose(Start + new Vector2(4f, 0f), _pad.Center);
            AreClose(new Vector2(Radius, 0f), _pad.Knob);
            _pad.Drag(Start + new Vector2(3f, 0f), Radius, DeadZone);
            AreClose(Vector2.left, _pad.Direction);
        }

        [Test]
        public void Release_HidesAndStops()
        {
            _pad.Press(Start);
            _pad.Drag(Start + Vector2.right, Radius, DeadZone);
            _pad.Release();
            Assert.IsFalse(_pad.IsHeld);
            Assert.AreEqual(Vector2.zero, _pad.Direction);
        }
    }
}
