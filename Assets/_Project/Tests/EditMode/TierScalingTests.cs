using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class TierScalingTests
    {
        [Test] public void TierZero_KeepsBaseValue()
        {
            Assert.AreEqual(300, TierScaling.Scale(300, 0.5f, 0));
            Assert.AreEqual(2f, TierScaling.Scale(2f, 0.5f, 0), 1e-5f);
        }

        [Test] public void EachTier_AddsGrowthOfBase()
        {
            Assert.AreEqual(450, TierScaling.Scale(300, 0.5f, 1));
            Assert.AreEqual(600, TierScaling.Scale(300, 0.5f, 2));
            Assert.AreEqual(3f, TierScaling.Scale(2f, 0.25f, 2), 1e-5f);
        }

        [Test] public void IntResult_IsRounded()
        {
            Assert.AreEqual(13, TierScaling.Scale(10, 0.25f, 1));   // 12.5 → 13（0 から遠い側）
        }

        [Test] public void NegativeTier_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => TierScaling.Scale(10, 0.5f, -1));
        }

        [Test] public void Count_AddsWholeExtraPerTier()
        {
            Assert.AreEqual(2, TierScaling.AddPerTier(2, 1, 0));
            Assert.AreEqual(4, TierScaling.AddPerTier(2, 1, 2));
        }

        [Test] public void TiersSince_CountsTheStartTierAsOne()
        {
            Assert.AreEqual(0, TierScaling.TiersSince(0, 2));
            Assert.AreEqual(0, TierScaling.TiersSince(1, 2));
            Assert.AreEqual(1, TierScaling.TiersSince(2, 2));   // ウェーブ30（3回目の登場）から
            Assert.AreEqual(2, TierScaling.TiersSince(3, 2));
            Assert.AreEqual(1, TierScaling.TiersSince(0, 0));
        }

        [Test] public void TiersSince_NegativeTier_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => TierScaling.TiersSince(-1, 2));
        }

        [Test] public void Shorten_RemovesShareOfBasePerStep()
        {
            Assert.AreEqual(2f, TierScaling.Shorten(2f, 0.2f, 0, 0.5f), 1e-5f);
            Assert.AreEqual(1.6f, TierScaling.Shorten(2f, 0.2f, 1, 0.5f), 1e-5f);
            Assert.AreEqual(1.2f, TierScaling.Shorten(2f, 0.2f, 2, 0.5f), 1e-5f);
        }

        [Test] public void Shorten_NeverGoesBelowTheMinimumShare()
        {
            Assert.AreEqual(1f, TierScaling.Shorten(2f, 0.2f, 5, 0.5f), 1e-5f);
            Assert.AreEqual(0f, TierScaling.Shorten(2f, 1f, 3, 0f), 1e-5f);
        }

        [Test] public void Shorten_NegativeSteps_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => TierScaling.Shorten(2f, 0.2f, -1, 0.5f));
        }
    }
}
