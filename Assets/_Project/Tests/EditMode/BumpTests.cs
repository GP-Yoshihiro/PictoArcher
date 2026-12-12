using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class BumpTests
    {
        [Test] public void BeforeStart_IsFlat()
        {
            var bump = new Bump(0.4f);
            Assert.IsFalse(bump.IsActive);
            Assert.AreEqual(0f, bump.Value);
            bump.Tick(1f);
            Assert.AreEqual(0f, bump.Value, "始めるまでは動かない");
        }

        [Test] public void Start_RisesToOneAtTheMiddleAndBackToZero()
        {
            var bump = new Bump(0.4f);
            bump.Start();
            Assert.IsTrue(bump.IsActive);
            Assert.AreEqual(0f, bump.Value, 1e-5f, "始めは 0");
            bump.Tick(0.1f);
            Assert.AreEqual(0.7071f, bump.Value, 1e-3f, "4分の1で半分の山の途中");
            bump.Tick(0.1f);
            Assert.AreEqual(1f, bump.Value, 1e-4f, "真ん中で一番高い");
            bump.Tick(0.3f);
            Assert.IsFalse(bump.IsActive, "時間が過ぎたら終わる");
            Assert.AreEqual(0f, bump.Value);
        }

        [Test] public void StartAgain_RestartsFromZero()
        {
            var bump = new Bump(0.4f);
            bump.Start();
            bump.Tick(0.2f);
            bump.Start();
            Assert.AreEqual(0f, bump.Value, 1e-5f);
            Assert.IsTrue(bump.IsActive);
        }

        [Test] public void ZeroSeconds_NeverMoves()
        {
            var bump = new Bump(0f);
            bump.Start();
            Assert.IsFalse(bump.IsActive);
            Assert.AreEqual(0f, bump.Value);
        }
    }
}
