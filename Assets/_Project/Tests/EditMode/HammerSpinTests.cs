using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class HammerSpinTests
    {
        [Test] public void Spin_AdvancesAngle_AndStopsAfterSeconds()
        {
            var spin = new HammerSpin(360f, 1f);
            spin.Start(90f);
            Assert.IsTrue(spin.IsSpinning);
            spin.Tick(0.25f);
            Assert.AreEqual(180f, spin.Angle, 1e-3f);
            Assert.AreEqual(90f, spin.PreviousAngle, 1e-3f);
            spin.Tick(2f);   // 残り 0.75 秒ぶんだけ進む
            Assert.AreEqual(450f, spin.Angle, 1e-3f);
            Assert.IsFalse(spin.IsSpinning);
        }

        [Test] public void NotSpinning_TickDoesNothing()
        {
            var spin = new HammerSpin(360f, 1f);
            spin.Tick(0.5f);
            Assert.AreEqual(0f, spin.Angle, 1e-4f);
        }

        [Test] public void Sweeps_HitsTargetInsideArc_AndWithinReach()
        {
            Assert.IsTrue(HammerSpin.Sweeps(Vector2.zero, new Vector2(2f, 0f), 3f, -10f, 10f));
        }

        [Test] public void Sweeps_MissesTargetBeyondReach()
        {
            Assert.IsFalse(HammerSpin.Sweeps(Vector2.zero, new Vector2(4f, 0f), 3f, -10f, 10f));
        }

        [Test] public void Sweeps_MissesTargetOutsideArc()
        {
            Assert.IsFalse(HammerSpin.Sweeps(Vector2.zero, new Vector2(0f, 2f), 3f, -10f, 10f));
        }

        [Test] public void Sweeps_HandlesWrapAround()
        {
            Assert.IsTrue(HammerSpin.Sweeps(Vector2.zero, new Vector2(2f, 0f), 3f, 350f, 370f));
            Assert.IsTrue(HammerSpin.Sweeps(Vector2.zero, new Vector2(2f, 0f), 3f, 370f, 350f));
        }

        [Test] public void Sweeps_FullTurn_HitsAnyDirection()
        {
            Assert.IsTrue(HammerSpin.Sweeps(Vector2.zero, new Vector2(-2f, 0.5f), 3f, 0f, 360f));
        }

        [Test] public void Sweeps_TargetOnTheOrigin_Hits()
        {
            Assert.IsTrue(HammerSpin.Sweeps(Vector2.zero, Vector2.zero, 3f, 0f, 1f));
        }

        [Test] public void InvalidValues_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new HammerSpin(360f, 0f));
        }
    }
}
