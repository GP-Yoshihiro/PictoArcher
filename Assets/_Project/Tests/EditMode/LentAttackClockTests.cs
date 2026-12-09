using System;
using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class LentAttackClockTests
    {
        [Test] public void EndsAfterTheTelegraphIsGoneForTheTail()
        {
            var clock = new LentAttackClock(0.5f, 10f);
            Assert.IsFalse(clock.Tick(1f, false), "予告の前は終わらない");
            Assert.IsFalse(clock.Tick(0.5f, true));
            Assert.IsFalse(clock.Tick(0.3f, false));
            Assert.IsTrue(clock.Tick(0.2f, false), "予告が消えて 0.5 秒で終わる");
        }

        [Test] public void TelegraphAgainResetsTheTail()
        {
            var clock = new LentAttackClock(0.5f, 10f);
            clock.Tick(0.1f, true);
            clock.Tick(0.4f, false);
            Assert.IsFalse(clock.Tick(0.1f, true), "連射の間の予告で数え直す");
            Assert.IsFalse(clock.Tick(0.4f, false));
            Assert.IsTrue(clock.Tick(0.1f, false));
        }

        [Test] public void EndsAtTheLimitEvenWithoutATelegraph()
        {
            var clock = new LentAttackClock(0.5f, 3f);
            Assert.IsFalse(clock.Tick(2.9f, false));
            Assert.IsTrue(clock.Tick(0.1f, false));
        }

        [Test] public void EndsAtTheLimitWhileTheTelegraphStays()
        {
            var clock = new LentAttackClock(0.5f, 3f);
            Assert.IsFalse(clock.Tick(2f, true));
            Assert.IsTrue(clock.Tick(1f, true));
        }

        [Test] public void Restart_StartsOver()
        {
            var clock = new LentAttackClock(0.5f, 3f);
            clock.Tick(0.1f, true);
            clock.Tick(2.5f, false);
            clock.Restart();
            Assert.IsFalse(clock.Tick(0.6f, false), "やり直したら予告を待ち直す");
            Assert.IsFalse(clock.Tick(2.3f, false));
            Assert.IsTrue(clock.Tick(0.1f, false));
        }

        [Test] public void InvalidSeconds_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LentAttackClock(-1f, 3f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LentAttackClock(0.5f, 0f));
        }
    }
}
