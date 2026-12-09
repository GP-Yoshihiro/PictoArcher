using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class WaveDamageScalingTests
    {
        [Test] public void BeforeFromWave_KeepsBaseDamage()
        {
            Assert.AreEqual(1f, WaveDamageScaling.Multiplier(1, 26, 0.015f), 1e-5f);
            Assert.AreEqual(1f, WaveDamageScaling.Multiplier(25, 26, 0.015f), 1e-5f);
        }

        [Test] public void FromWave_AddsGrowthEachWave()
        {
            Assert.AreEqual(1.015f, WaveDamageScaling.Multiplier(26, 26, 0.015f), 1e-5f);
            Assert.AreEqual(1.375f, WaveDamageScaling.Multiplier(50, 26, 0.015f), 1e-5f);
        }

        [Test] public void NoGrowth_AlwaysOne()
        {
            Assert.AreEqual(1f, WaveDamageScaling.Multiplier(50, 26, 0f), 1e-5f);
        }

        [Test] public void WaveBelowOne_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveDamageScaling.Multiplier(0, 26, 0.015f));
        }

        [Test] public void FromWaveBelowOne_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveDamageScaling.Multiplier(5, 0, 0.015f));
        }

        [Test] public void NegativeGrowth_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveDamageScaling.Multiplier(30, 26, -0.01f));
        }

        [Test] public void Apply_RoundsHalfAwayFromZero()
        {
            Assert.AreEqual(14, WaveDamageScaling.Apply(10, 1.375f));   // 13.75 → 14
            Assert.AreEqual(13, WaveDamageScaling.Apply(10, 1.25f));    // 12.5 → 13（0 から遠い側）
            Assert.AreEqual(10, WaveDamageScaling.Apply(10, 1f));
        }

        [Test] public void Apply_KeepsZeroAndNegativeAsIs()
        {
            Assert.AreEqual(0, WaveDamageScaling.Apply(0, 1.375f));
            Assert.AreEqual(-3, WaveDamageScaling.Apply(-3, 1.375f));
        }

        [Test] public void Apply_PositiveDamageNeverBelowOne()
        {
            Assert.AreEqual(1, WaveDamageScaling.Apply(1, 0.1f));
        }

        [Test] public void Apply_DoesNotOverflow()
        {
            Assert.AreEqual(int.MaxValue, WaveDamageScaling.Apply(int.MaxValue, 1.375f));
        }
    }
}
