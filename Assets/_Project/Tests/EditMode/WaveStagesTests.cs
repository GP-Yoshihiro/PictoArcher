using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class WaveStagesTests
    {
        static readonly int[] Bands = { 11, 31 };

        [Test] public void Count_GrowsAtEachBand()
        {
            Assert.AreEqual(1, WaveStages.Count(1, Bands, 8));
            Assert.AreEqual(1, WaveStages.Count(10, Bands, 8));
            Assert.AreEqual(2, WaveStages.Count(11, Bands, 8));
            Assert.AreEqual(2, WaveStages.Count(30, Bands, 8));
            Assert.AreEqual(3, WaveStages.Count(31, Bands, 8));
            Assert.AreEqual(3, WaveStages.Count(49, Bands, 8));
        }

        [Test] public void Count_NeverMoreThanEnemies()
        {
            Assert.AreEqual(1, WaveStages.Count(35, Bands, 1), "中ボス・ボスのウェーブは1体なので1段");
            Assert.AreEqual(2, WaveStages.Count(35, Bands, 2));
            Assert.AreEqual(1, WaveStages.Count(35, Bands, 0), "0体でも1段");
        }

        [Test] public void Count_NoBands_AlwaysOne()
        {
            Assert.AreEqual(1, WaveStages.Count(49, new int[0], 8));
        }

        [Test] public void Count_WaveBelowOne_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveStages.Count(0, Bands, 3));
        }

        [Test] public void Count_BandsNotAscending_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => WaveStages.Count(5, new[] { 31, 11 }, 3));
        }

        [Test] public void Split_ExtraGoesToEarlierStages()
        {
            CollectionAssert.AreEqual(new[] { 3, 2 }, WaveStages.Split(5, 2));
            CollectionAssert.AreEqual(new[] { 3, 3, 2 }, WaveStages.Split(8, 3));
            CollectionAssert.AreEqual(new[] { 3 }, WaveStages.Split(3, 1));
            CollectionAssert.AreEqual(new[] { 2, 2 }, WaveStages.Split(4, 2));
        }

        [Test] public void Split_InvalidArguments_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveStages.Split(3, 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveStages.Split(-1, 1));
        }

        [Test] public void Seconds_ShrinkEvenlyFromFirstToLastWave()
        {
            Assert.AreEqual(6f, WaveStages.Seconds(1, 50, 6f, 3f), 1e-4f);
            Assert.AreEqual(6f - 3f * 10f / 49f, WaveStages.Seconds(11, 50, 6f, 3f), 1e-4f);   // 約5.4秒
            Assert.AreEqual(6f - 3f * 25f / 49f, WaveStages.Seconds(26, 50, 6f, 3f), 1e-4f);   // 約4.5秒
            Assert.AreEqual(3f, WaveStages.Seconds(50, 50, 6f, 3f), 1e-4f);
        }

        [Test] public void Seconds_PastTheLastWave_StaysAtTheLastSeconds()
        {
            Assert.AreEqual(3f, WaveStages.Seconds(60, 50, 6f, 3f), 1e-4f);
        }

        [Test] public void Seconds_SingleWave_UsesTheLastSeconds()
        {
            Assert.AreEqual(3f, WaveStages.Seconds(1, 1, 6f, 3f), 1e-4f);
        }

        [Test] public void Seconds_InvalidArguments_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveStages.Seconds(0, 50, 6f, 3f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveStages.Seconds(1, 0, 6f, 3f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveStages.Seconds(1, 50, 0f, 3f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => WaveStages.Seconds(1, 50, 6f, 0f));
        }
    }
}
