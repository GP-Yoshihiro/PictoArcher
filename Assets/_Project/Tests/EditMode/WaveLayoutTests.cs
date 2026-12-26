using System;
using System.Linq;
using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class WaveLayoutTests
    {
        [Test] public void Layout_MatchesSpec()
        {
            Assert.AreEqual(50, WaveLayout.TotalWaves);
            Assert.AreEqual(WaveKind.Tutorial, WaveLayout.GetKind(0));
            foreach (var w in new[] { 5, 15, 25, 35, 45 }) Assert.AreEqual(WaveKind.MiniBoss, WaveLayout.GetKind(w), $"wave {w}");
            foreach (var w in new[] { 10, 20, 30, 40 }) Assert.AreEqual(WaveKind.Boss, WaveLayout.GetKind(w), $"wave {w}");
            foreach (var w in new[] { 11, 21, 31, 41 }) Assert.AreEqual(WaveKind.Combat, WaveLayout.GetKind(w), $"wave {w}");
            Assert.AreEqual(WaveKind.FinalBoss, WaveLayout.GetKind(50));
            Assert.AreEqual(40, Enumerable.Range(1, 50).Count(w => WaveLayout.GetKind(w) == WaveKind.Combat));
        }

        [Test] public void WaveKind_HasNoAngel() =>
            CollectionAssert.DoesNotContain(Enum.GetNames(typeof(WaveKind)), "Angel");

        [Test] public void Negative_Throws() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveLayout.GetKind(-1));

        [TestCase(1, 1)]
        [TestCase(26, 26)]
        [TestCase(50, 50)]
        [TestCase(51, 26)]
        [TestCase(55, 30)]
        [TestCase(75, 50)]
        [TestCase(76, 26)]
        [TestCase(100, 50)]
        [TestCase(101, 26)]
        public void SourceWave_RepeatsTheSecondHalfAfterTheLastWave(int wave, int expected) =>
            Assert.AreEqual(expected, WaveLayout.SourceWave(wave));

        [Test] public void SourceWave_ZeroOrNegative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveLayout.SourceWave(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveLayout.SourceWave(-1));
        }

        [TestCase(51, WaveKind.Combat)]
        [TestCase(55, WaveKind.Boss)]       // 55 は 30
        [TestCase(60, WaveKind.MiniBoss)]   // 60 は 35
        [TestCase(75, WaveKind.FinalBoss)]
        [TestCase(100, WaveKind.FinalBoss)]
        public void GetKind_AfterTheLastWave_FollowsTheSourceWave(int wave, WaveKind expected) =>
            Assert.AreEqual(expected, WaveLayout.GetKind(wave));

        [TestCase(0, false)]
        [TestCase(50, false)]
        [TestCase(51, true)]
        [TestCase(999, true)]
        public void IsEndless_OnlyAfterTheLastWave(int wave, bool expected) =>
            Assert.AreEqual(expected, WaveLayout.IsEndless(wave));
    }
}
