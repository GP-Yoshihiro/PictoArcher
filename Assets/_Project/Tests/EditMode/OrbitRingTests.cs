using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class OrbitRingTests
    {
        [Test] public void OneCraft_StartsAtTheBaseAngle()
        {
            var offset = OrbitRing.Offset(0, 1, 0f, 2f);
            Assert.AreEqual(2f, offset.x, 1e-4f);
            Assert.AreEqual(0f, offset.y, 1e-4f);
        }

        [Test] public void TwoCraft_AreOnOppositeSides()
        {
            var a = OrbitRing.Offset(0, 2, 30f, 1f);
            var b = OrbitRing.Offset(1, 2, 30f, 1f);
            Assert.AreEqual(0f, (a + b).magnitude, 1e-4f);
        }

        [Test] public void ThreeCraft_AreSpreadEvenly()
        {
            var a = OrbitRing.Offset(0, 3, 0f, 1f);
            var b = OrbitRing.Offset(1, 3, 0f, 1f);
            Assert.AreEqual(Mathf.Cos(120f * Mathf.Deg2Rad), b.x, 1e-4f);
            Assert.AreEqual(1f, a.magnitude, 1e-4f);
        }

        [Test] public void Advance_WrapsAround360() =>
            Assert.AreEqual(20f, OrbitRing.Advance(350f, 60f, 0.5f), 1e-3f);

        [Test] public void ZeroCount_GivesZeroOffset() =>
            Assert.AreEqual(Vector2.zero, OrbitRing.Offset(0, 0, 0f, 2f));
    }
}
