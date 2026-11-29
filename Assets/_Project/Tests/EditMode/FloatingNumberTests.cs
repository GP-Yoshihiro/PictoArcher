using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class FloatingNumberTests
    {
        static FloatingNumber New() => new FloatingNumber(1f, 2f, 0.5f);

        [Test] public void BeforeBegin_IsNotActive()
        {
            var n = New();
            Assert.IsFalse(n.IsActive);
            Assert.IsFalse(n.Tick(0.1f));
        }

        [Test] public void AtStart_IsOpaqueAndNotRisen()
        {
            var n = New();
            n.Begin();
            Assert.IsTrue(n.IsActive);
            Assert.AreEqual(0f, n.Rise, 1e-5f);
            Assert.AreEqual(1f, n.Alpha, 1e-5f);
        }

        [Test] public void Rises_ByTheDistanceAtTheEnd_AndSlowsDown()
        {
            var n = New();
            n.Begin();
            n.Tick(0.5f);
            float half = n.Rise;
            Assert.Greater(half, 1f, "半分の時間で半分より多く動く（だんだん止まる）");
            n.Tick(0.49f);
            Assert.AreEqual(2f, n.Rise, 0.05f);
        }

        [Test] public void Alpha_StaysOpaqueUntilFadeStart_ThenFadesToZero()
        {
            var n = New();
            n.Begin();
            n.Tick(0.5f);
            Assert.AreEqual(1f, n.Alpha, 1e-4f);
            n.Tick(0.25f);
            Assert.AreEqual(0.5f, n.Alpha, 1e-4f);
        }

        [Test] public void Ends_AfterTheDuration()
        {
            var n = New();
            n.Begin();
            Assert.IsTrue(n.Tick(0.9f));
            Assert.IsFalse(n.Tick(0.2f));
            Assert.IsFalse(n.IsActive);
            Assert.AreEqual(0f, n.Alpha, 1e-5f);
            Assert.AreEqual(2f, n.Rise, 1e-5f);
        }

        [Test] public void Begin_RestartsFromTheStart()
        {
            var n = New();
            n.Begin();
            n.Tick(2f);
            n.Begin();
            Assert.IsTrue(n.IsActive);
            Assert.AreEqual(0f, n.Rise, 1e-5f);
            Assert.AreEqual(1f, n.Alpha, 1e-5f);
        }

        [Test] public void NonPositiveDuration_Throws() =>
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new FloatingNumber(0f, 1f, 0.5f));
    }
}
