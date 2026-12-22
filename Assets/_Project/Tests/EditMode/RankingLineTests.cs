using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class RankingLineTests
    {
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(4, 0)]
        [TestCase(10, 0)]
        public void Medal_IsTheRankForTheTopThree_AndZeroBelow(int rank, int medal)
        {
            var line = RankingLine.From(rank, new RankingEntry(10, false, 300f, "Gun"));
            Assert.AreEqual(medal, line.Medal);
            Assert.AreEqual(rank, line.Rank);
            Assert.AreEqual(rank.ToString(), line.RankText);
        }

        [Test]
        public void Cleared_ShowsTheTime()
        {
            var line = RankingLine.From(1, new RankingEntry(WaveLayout.TotalWaves, true, 754.9f, "Laser"));
            Assert.IsTrue(line.IsCleared);
            Assert.AreEqual("12:34", line.ValueText);
            Assert.AreEqual("Laser", line.Weapon);
        }

        [Test]
        public void ClearedAtTheLastWave_IsNotEndless()
        {
            var line = RankingLine.From(1, new RankingEntry(WaveLayout.TotalWaves, true, 754.9f, "Laser"));
            Assert.IsFalse(line.IsEndless);
        }

        [Test]
        public void Endless_ShowsTheWaveWithoutTheTotal_AndTheClearTime()
        {
            var line = RankingLine.From(1, new RankingEntry(63, true, 754.9f, "Laser"));
            Assert.IsTrue(line.IsCleared);
            Assert.IsTrue(line.IsEndless);
            Assert.AreEqual("63", line.WaveText);
            Assert.AreEqual("12:34", line.ValueText);
        }

        [Test]
        public void NotCleared_ShowsTheWaveItReached()
        {
            var line = RankingLine.From(4, new RankingEntry(23, false, 600f, "Launcher"));
            Assert.IsFalse(line.IsCleared);
            Assert.AreEqual("23/50", line.ValueText);
        }

        [Test]
        public void OldRecordWithoutAWeapon_HasAnEmptyWeapon()
        {
            var line = RankingLine.From(1, new RankingEntry(12, false, float.MaxValue, null));
            Assert.AreEqual(string.Empty, line.Weapon);
            Assert.AreEqual("12/50", line.ValueText);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Rank_BelowOne_Throws(int rank)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => RankingLine.From(rank, new RankingEntry(1, false, 1f, "Gun")));
        }

        [Test]
        public void NullEntry_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => RankingLine.From(1, null));
        }
    }
}
