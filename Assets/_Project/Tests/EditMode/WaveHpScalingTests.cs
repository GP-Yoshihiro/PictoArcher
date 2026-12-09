using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class WaveHpScalingTests
    {
        [Test] public void Wave1_KeepsBaseHp()
        {
            Assert.AreEqual(1f, WaveHpScaling.Multiplier(1, 0.04f), 1e-5f);
        }

        [Test] public void EachWave_AddsGrowthOfBase()
        {
            Assert.AreEqual(1.4f, WaveHpScaling.Multiplier(11, 0.04f), 1e-5f);
            Assert.AreEqual(2f, WaveHpScaling.Multiplier(26, 0.04f), 1e-5f);
        }

        [Test] public void NoGrowth_AlwaysOne()
        {
            Assert.AreEqual(1f, WaveHpScaling.Multiplier(49, 0f), 1e-5f);
        }

        [Test] public void WaveBelowOne_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveHpScaling.Multiplier(0, 0.04f));
        }

        [Test] public void NegativeGrowth_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveHpScaling.Multiplier(5, -0.01f));
        }

        [Test] public void Apply_RoundsHalfAwayFromZero()
        {
            Assert.AreEqual(42, WaveHpScaling.Apply(30, 1.4f));
            Assert.AreEqual(16, WaveHpScaling.Apply(15, 1.05f));   // 15.75 → 16
            Assert.AreEqual(13, WaveHpScaling.Apply(10, 1.25f));   // 12.5 → 13（0 から遠い側）
        }

        [Test] public void Apply_NeverBelowOne()
        {
            Assert.AreEqual(1, WaveHpScaling.Apply(1, 0.1f));
        }
    }
}
