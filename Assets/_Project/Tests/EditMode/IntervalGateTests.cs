using System;
using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class IntervalGateTests
    {
        [Test] public void FirstTry_Passes()
            => Assert.IsTrue(new IntervalGate(0.12f).TryPass());

        [Test] public void WithinTheInterval_DoesNotPass()
        {
            var gate = new IntervalGate(0.12f);
            gate.TryPass();
            gate.Tick(0.1f);
            Assert.IsFalse(gate.TryPass());
        }

        [Test] public void AfterTheInterval_PassesAgain()
        {
            var gate = new IntervalGate(0.12f);
            gate.TryPass();
            gate.Tick(0.06f);
            Assert.IsFalse(gate.TryPass(), "通らなかった試しで間隔は延びない");
            gate.Tick(0.06f);
            Assert.IsTrue(gate.TryPass());
        }

        [Test] public void ZeroInterval_AlwaysPasses()
        {
            var gate = new IntervalGate(0f);
            Assert.IsTrue(gate.TryPass());
            Assert.IsTrue(gate.TryPass());
        }

        [Test] public void NegativeInterval_Throws()
            => Assert.Throws<ArgumentOutOfRangeException>(() => new IntervalGate(-1f));
    }
}
