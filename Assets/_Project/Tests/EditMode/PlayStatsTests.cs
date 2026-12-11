using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class PlayStatsTests
    {
        [Test] public void Zero_IsAllZero()
        {
            var stats = PlayStats.Zero();
            Assert.AreEqual(0, stats.Plays);
            Assert.AreEqual(0, stats.Clears);
            Assert.AreEqual(0, stats.Kills);
            Assert.AreEqual(0f, stats.PlaySeconds);
        }

        [Test] public void Add_CountsAPlay()
        {
            var stats = PlayStats.Zero().Add(false, 40, 120f).Add(true, 300, 900f);
            Assert.AreEqual(2, stats.Plays);
            Assert.AreEqual(1, stats.Clears);
            Assert.AreEqual(340, stats.Kills);
            Assert.AreEqual(1020f, stats.PlaySeconds);
        }

        [Test] public void Add_DoesNotChangeTheOriginal()
        {
            var stats = PlayStats.Zero();
            stats.Add(true, 1, 1f);
            Assert.AreEqual(0, stats.Plays);
        }

        [Test] public void Add_BadValues_CountAsZero()
        {
            var stats = PlayStats.Zero().Add(false, -5, float.NaN);
            Assert.AreEqual(1, stats.Plays);
            Assert.AreEqual(0, stats.Kills);
            Assert.AreEqual(0f, stats.PlaySeconds);
        }

        [Test] public void Add_StopsAtTheLargestValue()
        {
            var stats = new PlayStats(int.MaxValue, int.MaxValue, int.MaxValue, 0f).Add(true, 10, 1f);
            Assert.AreEqual(int.MaxValue, stats.Plays);
            Assert.AreEqual(int.MaxValue, stats.Clears);
            Assert.AreEqual(int.MaxValue, stats.Kills);
        }

        [Test] public void Add_TimeStopsAtTheLargestValue()
        {
            var stats = new PlayStats(1, 0, 0, float.MaxValue).Add(false, 0, float.MaxValue);
            Assert.AreEqual(float.MaxValue, stats.PlaySeconds);
        }

        [Test] public void Ctor_FixesBrokenValues()
        {
            var stats = new PlayStats(-1, 9, -3, float.PositiveInfinity);
            Assert.AreEqual(0, stats.Plays);
            Assert.AreEqual(0, stats.Clears, "クリアの回数は遊んだ回数を超えない");
            Assert.AreEqual(0, stats.Kills);
            Assert.AreEqual(0f, stats.PlaySeconds);
        }
    }
}
