using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class BurstSequenceTests
    {
        [Test] public void FirstShot_IsDueImmediately_AfterStart()
        {
            var burst = new BurstSequence(5, 0.25f);
            burst.Start();
            Assert.AreEqual(1, burst.Tick(0f));
        }

        [Test] public void Shots_AreSpacedByGap_AndTotalCountIsFive()
        {
            var burst = new BurstSequence(5, 0.25f);
            burst.Start();
            int total = burst.Tick(0f);
            var times = new System.Collections.Generic.List<float>();
            float now = 0f;
            for (int i = 0; i < 40 && burst.IsActive; i++)
            {
                now += 0.05f;
                int shots = burst.Tick(0.05f);
                for (int s = 0; s < shots; s++) times.Add(now);
                total += shots;
            }
            Assert.AreEqual(5, total);
            Assert.AreEqual(4, times.Count);
            Assert.AreEqual(0.25f, times[0], 0.06f);
            Assert.AreEqual(1.0f, times[3], 0.06f);
            Assert.IsFalse(burst.IsActive);
        }

        [Test] public void LongTick_ReturnsAllDueShotsAtOnce_ButNotMoreThanCount()
        {
            var burst = new BurstSequence(5, 0.25f);
            burst.Start();
            Assert.AreEqual(5, burst.Tick(10f));
            Assert.AreEqual(0, burst.Tick(1f));
        }

        [Test] public void NotStarted_NoShots()
        {
            var burst = new BurstSequence(5, 0.25f);
            Assert.AreEqual(0, burst.Tick(1f));
            Assert.IsFalse(burst.IsActive);
        }

        [Test] public void InvalidValues_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new BurstSequence(0, 0.1f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new BurstSequence(5, -0.1f));
        }
    }
}
