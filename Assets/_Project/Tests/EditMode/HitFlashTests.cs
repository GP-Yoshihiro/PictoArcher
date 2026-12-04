using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class HitFlashTests
    {
        [Test] public void BeforeAnyHit_DoesNotShine()
        {
            var flash = new HitFlash(0.1f);
            Assert.AreEqual(0f, flash.Amount);
            Assert.IsFalse(flash.IsShining);
        }

        [Test] public void RightAfterAHit_ShinesFully()
        {
            var flash = new HitFlash(0.1f);
            flash.Trigger();
            Assert.AreEqual(1f, flash.Amount);
            Assert.IsTrue(flash.IsShining);
        }

        [Test] public void Fades_InAStraightLine()
        {
            var flash = new HitFlash(0.1f);
            flash.Trigger();
            flash.Tick(0.05f);
            Assert.AreEqual(0.5f, flash.Amount, 1e-4f);
        }

        [Test] public void AfterTheTime_IsBackToNormal()
        {
            var flash = new HitFlash(0.1f);
            flash.Trigger();
            flash.Tick(0.06f);
            flash.Tick(0.06f);
            Assert.AreEqual(0f, flash.Amount);
            Assert.IsFalse(flash.IsShining);
        }

        [Test] public void HitAgainWhileShining_StartsOverFromFull()
        {
            var flash = new HitFlash(0.1f);
            flash.Trigger();
            flash.Tick(0.08f);
            flash.Trigger();
            Assert.AreEqual(1f, flash.Amount);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void ZeroOrNegativeSeconds_NeverShines(float seconds)
        {
            var flash = new HitFlash(seconds);
            flash.Trigger();
            Assert.AreEqual(0f, flash.Amount);
            flash.Tick(0.1f);
            Assert.AreEqual(0f, flash.Amount);
        }
    }
}
