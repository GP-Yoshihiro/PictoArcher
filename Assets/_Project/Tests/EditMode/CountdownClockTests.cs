using System;
using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public sealed class CountdownClockTests
    {
        [Test]
        public void DisplaySeconds_RoundsUp_AndStaysAboveZeroUntilExpired()
        {
            var clock = new CountdownClock(10f, 3f);
            Assert.AreEqual(10, clock.DisplaySeconds);
            clock.Tick(0.1f);
            Assert.AreEqual(10, clock.DisplaySeconds);
            clock.Tick(8.8f);   // 残り 1.1
            Assert.AreEqual(2, clock.DisplaySeconds);
            clock.Tick(0.2f);   // 残り 0.9
            Assert.AreEqual(1, clock.DisplaySeconds);
            Assert.IsFalse(clock.IsExpired);
        }

        [Test]
        public void Tick_ReturnsTrueOnlyOnceAtExpiry()
        {
            var clock = new CountdownClock(2f, 1f);
            Assert.IsFalse(clock.Tick(1.9f));
            Assert.IsTrue(clock.Tick(0.2f));
            Assert.IsTrue(clock.IsExpired);
            Assert.AreEqual(0, clock.DisplaySeconds);
            Assert.IsFalse(clock.Tick(1f));
        }

        [Test]
        public void IsWarning_IsTrueOnlyInTheLastWarningSeconds()
        {
            var clock = new CountdownClock(10f, 3f);
            clock.Tick(6.9f);   // 残り 3.1
            Assert.IsFalse(clock.IsWarning);
            clock.Tick(0.1f);   // 残り 3.0
            Assert.IsTrue(clock.IsWarning);
            clock.Tick(3f);     // 時間切れ
            Assert.IsFalse(clock.IsWarning);
        }

        [Test]
        public void FlashAlpha_IsZeroOutsideWarning()
        {
            var clock = new CountdownClock(10f, 3f);
            clock.Tick(5f);
            Assert.AreEqual(0f, clock.FlashAlpha(2f, 0.6f));
        }

        [Test]
        public void FlashAlpha_StartsAtZeroAndPeaksHalfwayThroughEachBlink()
        {
            var clock = new CountdownClock(10f, 3f);
            clock.Tick(7f);     // 警告の始まり
            Assert.AreEqual(0f, clock.FlashAlpha(2f, 0.6f), 1e-4f);
            clock.Tick(0.25f);  // 2回/秒の半周期（0.25 秒）で最大
            Assert.AreEqual(0.6f, clock.FlashAlpha(2f, 0.6f), 1e-4f);
            clock.Tick(0.25f);  // 1回分が終わって 0 に戻る
            Assert.AreEqual(0f, clock.FlashAlpha(2f, 0.6f), 1e-4f);
        }

        [Test]
        public void FlashAlpha_NeverExceedsMax()
        {
            var clock = new CountdownClock(5f, 3f);
            for (int i = 0; i < 500; i++)
            {
                clock.Tick(0.01f);
                float alpha = clock.FlashAlpha(3f, 0.5f);
                Assert.That(alpha, Is.InRange(0f, 0.5f + 1e-4f));
            }
        }

        [Test]
        public void LimitShorterThanWarning_FlashesFromTheStart()
        {
            var clock = new CountdownClock(2f, 3f);
            Assert.IsTrue(clock.IsWarning);
            clock.Tick(0.25f);
            Assert.AreEqual(0.6f, clock.FlashAlpha(2f, 0.6f), 1e-4f);
        }

        [Test]
        public void Constructor_RejectsBadValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CountdownClock(0f, 3f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CountdownClock(5f, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CountdownClock(5f, 3f).Tick(-0.1f));
        }
    }
}
