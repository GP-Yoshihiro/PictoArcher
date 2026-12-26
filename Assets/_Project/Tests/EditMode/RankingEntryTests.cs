using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class RankingEntryTests
    {
        [Test] public void Ctor_KeepsValidValues()
        {
            var entry = new RankingEntry(23, false, 410.5f, "Laser");
            Assert.AreEqual(23, entry.ReachedWave);
            Assert.IsFalse(entry.Cleared);
            Assert.AreEqual(410.5f, entry.Seconds);
            Assert.AreEqual("Laser", entry.Weapon);
        }

        [TestCase(-4, 0)]
        [TestCase(99, 50)]
        public void Ctor_NotCleared_ClampsWaveToTheLastWave(int wave, int expected) => Assert.AreEqual(expected, new RankingEntry(wave, false, 0f, "Gun").ReachedWave);

        [Test] public void Ctor_Cleared_IsAtLeastTheLastWave() => Assert.AreEqual(WaveLayout.TotalWaves, new RankingEntry(3, true, 600f, "Gun").ReachedWave);

        [Test] public void Ctor_ClearedEndless_KeepsTheWave() => Assert.AreEqual(63, new RankingEntry(63, true, 600f, "Gun").ReachedWave);

        [Test] public void RanksAbove_HigherWaveFirst_EvenIfSlower()
        {
            var far = new RankingEntry(70, true, 900f, "Gun");
            var near = new RankingEntry(60, true, 600f, "Gun");
            Assert.IsTrue(far.RanksAbove(near));
            Assert.IsFalse(near.RanksAbove(far));
        }

        [Test] public void RanksAbove_SameWave_FasterClearFirst()
        {
            var fast = new RankingEntry(63, true, 600f, "Gun");
            var slow = new RankingEntry(63, true, 700f, "Gun");
            Assert.IsTrue(fast.RanksAbove(slow));
            Assert.IsFalse(slow.RanksAbove(fast));
        }

        [Test] public void RanksAbove_SameWave_ClearedBeforeNotCleared()
        {
            var cleared = new RankingEntry(50, true, 900f, "Gun");
            var notCleared = new RankingEntry(50, false, 100f, "Gun");
            Assert.IsTrue(cleared.RanksAbove(notCleared));
            Assert.IsFalse(notCleared.RanksAbove(cleared));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Ctor_BrokenTime_IsZero_AndDropsTheClear(float seconds)
        {
            var entry = new RankingEntry(50, true, seconds, "Gun");
            Assert.AreEqual(0f, entry.Seconds);
            Assert.IsFalse(entry.Cleared);
        }

        [Test] public void Ctor_NullWeapon_IsEmpty() => Assert.AreEqual(string.Empty, new RankingEntry(1, false, 0f, null).Weapon);
    }
}
