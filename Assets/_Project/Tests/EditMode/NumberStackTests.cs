using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class NumberStackTests
    {
        const float Window = 0.1f;
        const float Radius = 1f;
        static readonly Vector2 Step = new Vector2(0.5f, 0.3f);
        const float Duration = 0.6f;
        const float NoRise = 0f;   // 並べ方だけを見るテストは、数字を浮かせない

        static NumberStack Make(int size = 8, int maxStack = 6, float riseDistance = NoRise)
            => new NumberStack(size, Window, Radius, Step, maxStack, Duration, riseDistance);

        static void AreEqual(Vector2 expected, Vector2 actual, string message = "")
        {
            Assert.AreEqual(expected.x, actual.x, 0.0001f, message + " x");
            Assert.AreEqual(expected.y, actual.y, 0.0001f, message + " y");
        }

        [Test]
        public void Place_Alone_HasNoOffset()
        {
            AreEqual(Vector2.zero, Make().Place(0, new Vector2(3f, 4f)));
        }

        [Test]
        public void Place_AtTheSameTimeAndPlace_SpreadsRightThenLeftAndStacksUp()
        {
            var stack = Make();
            var at = new Vector2(3f, 4f);
            AreEqual(Vector2.zero, stack.Place(0, at));
            AreEqual(new Vector2(0.5f, 0.3f), stack.Place(1, at));
            AreEqual(new Vector2(-0.5f, 0.6f), stack.Place(2, at));
            AreEqual(new Vector2(1f, 0.9f), stack.Place(3, at));
            AreEqual(new Vector2(-1f, 1.2f), stack.Place(4, at));
        }

        [Test]
        public void Place_WithinTheWindow_CountsAsTheSameTime()
        {
            var stack = Make();
            stack.Place(0, Vector2.zero);
            stack.Tick(Window * 0.5f);
            AreEqual(new Vector2(0.5f, 0.3f), stack.Place(1, Vector2.zero));
        }

        [Test]
        public void Place_AfterTheWindow_HasNoOffset()
        {
            var stack = Make();
            stack.Place(0, Vector2.zero);
            stack.Tick(Window + 0.01f);
            AreEqual(Vector2.zero, stack.Place(1, Vector2.zero));
        }

        [Test]
        public void Place_FarAway_HasNoOffset()
        {
            var stack = Make();
            stack.Place(0, Vector2.zero);
            AreEqual(Vector2.zero, stack.Place(1, new Vector2(Radius + 0.1f, 0f)));
        }

        [Test]
        public void Place_Nearby_CountsAsTheSamePlace()
        {
            var stack = Make();
            stack.Place(0, Vector2.zero);
            AreEqual(new Vector2(0.5f, 0.3f), stack.Place(1, new Vector2(Radius * 0.5f, 0f)));
        }

        [Test]
        public void Place_OneStepDownLeft_IsNotPushedOntoTheFirstNumber()
        {
            var stack = Make();
            var first = Vector2.zero;
            var second = first - Step;   // 近いが、ずらさなくても斜めに1段離れている
            var firstShown = first + stack.Place(0, first);
            var secondShown = second + stack.Place(1, second);
            AreEqual(second, secondShown, "ずらさずに出す");
            Assert.Greater((secondShown - firstShown).magnitude, 0.1f, "1つ目と同じ所に出さない");
        }

        [Test]
        public void Place_NearbyWhereTheFirstLevelIsTaken_GoesToTheNextFreeLevel()
        {
            var stack = Make();
            stack.Place(0, Vector2.zero);
            stack.Place(1, Vector2.zero);   // 1段目 (0.5, 0.3) に出る
            var near = new Vector2(0.5f, 0.3f) - Step + new Vector2(0.05f, 0f);   // そのままだと1つ目に重なり、1段目だと2つ目に重なる
            var shown = near + stack.Place(2, near);
            AreEqual(near + new Vector2(-0.5f, 0.6f), shown, "空いている2段目に出す");
        }

        [Test]
        public void Place_ALittleLaterJustAbove_KeepsApartFromTheRisingNumber()
        {
            const float rise = 1f;
            const float later = 0.06f;
            var stack = Make(riseDistance: rise);
            var first = Vector2.zero;
            var second = new Vector2(0f, 0.45f);   // 出た瞬間は1段より上だが、先の数字が浮いて追いつく
            var firstShown = first + stack.Place(0, first);
            var a = new FloatingNumber(Duration, rise, 1f);
            a.Begin();
            stack.Tick(later);
            a.Tick(later);
            var secondShown = second + stack.Place(1, second);
            var b = new FloatingNumber(Duration, rise, 1f);
            b.Begin();

            const float dt = 0.01f;
            do
            {
                var gap = (firstShown + new Vector2(0f, a.Rise)) - (secondShown + new Vector2(0f, b.Rise));
                bool apart = Mathf.Abs(gap.x) >= Step.x - 0.0001f || Mathf.Abs(gap.y) >= Step.y - 0.0001f;
                Assert.IsTrue(apart, "表示している間、1つ目と1段より近づかない（差 " + gap + "）");
                b.Tick(dt);
            }
            while (a.Tick(dt));
        }

        [Test]
        public void Release_FreesItsPlace_ForTheNextNumber()
        {
            var stack = Make();
            stack.Place(0, Vector2.zero);
            stack.Place(1, Vector2.zero);
            stack.Release(0);
            AreEqual(Vector2.zero, stack.Place(2, Vector2.zero));
        }

        [Test]
        public void Place_OnASlotStillInUse_ForgetsItsOldPlace()
        {
            var stack = Make();
            stack.Place(0, Vector2.zero);
            AreEqual(Vector2.zero, stack.Place(0, Vector2.zero), "使い回した数字は自分の古い位置とぶつからない");
        }

        [Test]
        public void Place_MoreThanTheLimit_WrapsBackToTheBottom()
        {
            var stack = Make(size: 8, maxStack: 3);
            for (int i = 0; i < 3; i++) stack.Place(i, Vector2.zero);
            AreEqual(Vector2.zero, stack.Place(3, Vector2.zero), "段が全部ふさがっていたら、一番下の段に戻る");
            AreEqual(new Vector2(Step.x, Step.y), stack.Place(4, Vector2.zero), "その次は1段目");
        }

        [Test]
        public void Place_ExactlyAtTheWindow_IsStillSpread()
        {
            var stack = Make();
            stack.Place(0, Vector2.zero);
            stack.Tick(Window);
            AreEqual(new Vector2(Step.x, Step.y), stack.Place(1, Vector2.zero));
        }

        [Test]
        public void Constructor_RejectsSizeOrMaxStackBelowOne()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new NumberStack(0, Window, Radius, Step, 6, Duration, NoRise));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new NumberStack(8, Window, Radius, Step, 0, Duration, NoRise));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new NumberStack(8, Window, Radius, Step, 6, 0f, NoRise));
        }
    }
}
