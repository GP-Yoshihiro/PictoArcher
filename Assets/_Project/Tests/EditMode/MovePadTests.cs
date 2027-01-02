using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>固定のコントロールパッドの計算（#177）。位置は円の中心からで、長さは盤面のユニット。</summary>
    public class MovePadTests
    {
        const float Radius = 2f;
        const float GrabRadius = 3f;
        const float DeadZone = 0.5f;

        MovePad _pad;

        [SetUp] public void SetUp() => _pad = new MovePad();

        static void AreClose(Vector2 expected, Vector2 actual) => Assert.Less(Vector2.Distance(expected, actual), 1e-4f, $"{expected} / {actual}");

        void Touch(float x, float y) => _pad.Touch(new Vector2(x, y), Radius, GrabRadius, DeadZone);

        [Test]
        public void NotTouched_IsStill()
        {
            Assert.IsFalse(_pad.IsHeld);
            Assert.AreEqual(Vector2.zero, _pad.Knob);
            Assert.AreEqual(Vector2.zero, _pad.Direction);
        }

        [Test]
        public void InsideDeadZone_IsStill()
        {
            Touch(0.4f, 0f);
            Assert.IsTrue(_pad.IsHeld);
            Assert.AreEqual(Vector2.zero, _pad.Direction);
            AreClose(new Vector2(0.4f, 0f), _pad.Knob);
        }

        // 触れた所の向きへすぐ動く。倒した大きさに関係なく、速さは一定
        [TestCase(0.6f, 0f)]
        [TestCase(0f, -1.9f)]
        [TestCase(-1f, 1f)]
        [TestCase(2f, 2f)]
        public void Touched_MovesThatWayAtFullSpeed(float x, float y)
        {
            Touch(x, y);
            AreClose(new Vector2(x, y).normalized, _pad.Direction);
        }

        // 離れた所に触れても動かない。そのままパッドへ指を滑らせれば動く
        [Test]
        public void TouchedFarAway_IsStill_UntilTheFingerReachesThePad()
        {
            Touch(0f, 3.1f);
            Assert.IsFalse(_pad.IsHeld);
            Assert.AreEqual(Vector2.zero, _pad.Knob);
            Assert.AreEqual(Vector2.zero, _pad.Direction);
            Touch(0f, 2.9f);
            Assert.IsTrue(_pad.IsHeld);
            AreClose(Vector2.up, _pad.Direction);
        }

        // 一度つかんだら、どこまで指が離れても動き続ける。つまみは円の中に収まり、円は動かない
        [Test]
        public void Held_KeepsMoving_WhenTheFingerLeavesThePad()
        {
            Touch(1f, 0f);
            Touch(9f, 0f);
            AreClose(new Vector2(Radius, 0f), _pad.Knob);
            AreClose(Vector2.right, _pad.Direction);
            Touch(1f, 0f);
            AreClose(new Vector2(1f, 0f), _pad.Knob);
            Touch(-1f, 0f);
            AreClose(Vector2.left, _pad.Direction);
        }

        [Test]
        public void Release_Stops_AndCentersTheKnob()
        {
            Touch(1f, 0f);
            _pad.Release();
            Assert.IsFalse(_pad.IsHeld);
            Assert.AreEqual(Vector2.zero, _pad.Knob);
            Assert.AreEqual(Vector2.zero, _pad.Direction);
            Touch(9f, 0f);
            Assert.IsFalse(_pad.IsHeld, "離したあとは、もう一度パッドに触れるまで動かない");
        }
    }
}
