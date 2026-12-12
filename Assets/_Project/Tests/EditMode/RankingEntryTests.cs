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
        public void Ctor_ClampsWave(int wave, int expected) => Assert.AreEqual(expected, new RankingEntry(wave, false, 0f, "Gun").ReachedWave);

        [Test] public void Ctor_Cleared_IsTheLastWave() => Assert.AreEqual(WaveLayout.TotalWaves, new RankingEntry(3, true, 600f, "Gun").ReachedWave);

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
