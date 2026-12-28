using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class ControlGuideTests
    {
        static ControlGuide NewGuide() => new ControlGuide(Vector2.zero, 0.5f, 1f);

        [Test] public void StartsVisible_WithUpKeyAndHandAtCenter()
        {
            var g = NewGuide();
            Assert.IsTrue(g.IsVisible);
            Assert.AreEqual(0, g.HighlightedKey);
            Assert.AreEqual(Vector2.zero, g.DragOffset);
            Assert.IsTrue(g.HandPressed);
        }

        [Test] public void KeysGoUpRightDownLeft_ThenWrap()
        {
            var g = NewGuide();
            int[] seen = new int[5];
            for (int i = 0; i < 5; i++)
            {
                seen[i] = g.HighlightedKey;
                g.Tick(1f, Vector2.zero);
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 0 }, seen);
        }

        // 新しい操作（指を動かした分だけ動く）に合わせ、手は「押したまま光ったキーの向きへなぞる → 指を上げて真ん中へ戻る」
        [Test] public void HandPressesAndSlidesTowardTheLitKey()
        {
            var g = NewGuide();
            g.Tick(0.3f, Vector2.zero);   // 押している間（キーの 6 割）の半ば
            Assert.IsTrue(g.HandPressed);
            Assert.AreEqual(0f, g.DragOffset.x, 1e-4f);
            Assert.AreEqual(0.5f, g.DragOffset.y, 1e-4f);

            g.Tick(0.29f, Vector2.zero);   // なぞり終わる直前
            Assert.IsTrue(g.HandPressed);
            Assert.Greater(g.DragOffset.y, 0.95f);
        }

        [Test] public void HandLiftsAndReturnsToCenter()
        {
            var g = NewGuide();
            g.Tick(0.8f, Vector2.zero);   // 指を上げて戻る途中
            Assert.IsFalse(g.HandPressed);
            Assert.AreEqual(0.5f, g.DragOffset.y, 1e-4f);

            g.Tick(0.19f, Vector2.zero);   // キーの終わりで真ん中に戻る
            Assert.IsFalse(g.HandPressed);
            Assert.Less(g.DragOffset.magnitude, 0.05f);
        }

        [Test] public void NextKey_PressesAgainFromCenter()
        {
            var g = NewGuide();
            g.Tick(1.3f, Vector2.zero);   // 右のキーの、押している間の半ば
            Assert.IsTrue(g.HandPressed);
            Assert.AreEqual(0.5f, g.DragOffset.x, 1e-4f);
            Assert.AreEqual(0f, g.DragOffset.y, 1e-4f);
        }

        [Test] public void SmallMove_KeepsGuide()
        {
            var g = NewGuide();
            g.Tick(0.1f, new Vector2(0.3f, 0f));
            Assert.IsTrue(g.IsVisible);
        }

        [Test] public void MovingFarEnough_HidesGuide_ForGood()
        {
            var g = NewGuide();
            g.Tick(0.1f, new Vector2(0.3f, 0.4f));
            Assert.IsFalse(g.IsVisible);
            g.Tick(0.1f, Vector2.zero);
            Assert.IsFalse(g.IsVisible);
        }

        [Test] public void ZeroStep_DoesNotBreak()
        {
            var g = new ControlGuide(Vector2.zero, 0.5f, 0f);
            g.Tick(1f, Vector2.zero);
            Assert.That(g.HighlightedKey, Is.InRange(0, 3));
            Assert.IsFalse(float.IsNaN(g.DragOffset.x));
        }
    }
}
