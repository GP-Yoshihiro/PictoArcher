using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class StatusTrackerTests
    {
        // dt ずつ seconds 進めて、継続ダメージの合計を返す
        static (int burn, int poison) Run(StatusTracker tracker, float seconds, float dt = 0.1f)
        {
            int burn = 0, poison = 0;
            int steps = (int)System.Math.Round(seconds / dt);
            for (int i = 0; i < steps; i++)
            {
                var tick = tracker.Tick(dt);
                burn += tick.Burn;
                poison += tick.Poison;
            }
            return (burn, poison);
        }

        [Test] public void Idle_DealsNothingAndFullSpeed()
        {
            var tracker = new StatusTracker();
            Assert.AreEqual((0, 0), Run(tracker, 5f));
            Assert.AreEqual(1f, tracker.SpeedMultiplier);
            Assert.IsFalse(tracker.IsBurning);
        }

        [Test] public void Burn_DealsPowerPerSecondForItsDuration()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Burn, 3f, 4f, 0.5f));
            Assert.IsTrue(tracker.IsBurning);
            Assert.AreEqual(12, Run(tracker, 6f).burn);
            Assert.IsFalse(tracker.IsBurning);
        }

        [Test] public void Burn_FirstTickComesAfterOneInterval()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Burn, 3f, 4f, 0.5f));
            Assert.AreEqual(0, Run(tracker, 0.3f).burn);
            Assert.AreEqual(2, Run(tracker, 0.3f).burn);
        }

        [Test] public void Burn_KeepsFractionalDamageAcrossTicks()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Burn, 2f, 1f, 0.5f));   // 1 回 0.5 → 2 回で 1
            Assert.AreEqual(2, Run(tracker, 2f).burn);
        }

        [Test] public void Burn_ReapplyRefreshesDurationAndDoesNotStack()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Burn, 2f, 4f, 0.5f));
            Run(tracker, 1.5f);
            tracker.Apply(new StatusEffect(StatusKind.Burn, 2f, 4f, 0.5f));
            Assert.AreEqual(8, Run(tracker, 5f).burn);
        }

        [Test] public void Burn_ReapplyKeepsTheStrongerPower()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Burn, 2f, 8f, 0.5f));
            tracker.Apply(new StatusEffect(StatusKind.Burn, 2f, 2f, 0.5f));
            Assert.AreEqual(16, Run(tracker, 3f).burn);
        }

        [Test] public void Poison_StacksAddUp()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Poison, 2f, 2f, 0.5f));
            tracker.Apply(new StatusEffect(StatusKind.Poison, 2f, 2f, 0.5f));
            tracker.Apply(new StatusEffect(StatusKind.Poison, 2f, 2f, 0.5f));
            Assert.AreEqual(3, tracker.PoisonStacks);
            Assert.AreEqual(12, Run(tracker, 3f).poison);   // 6/秒 × 2 秒
            Assert.AreEqual(0, tracker.PoisonStacks);
        }

        [Test] public void Poison_EachStackExpiresOnItsOwn()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Poison, 1f, 2f, 0.5f));
            Run(tracker, 0.5f);
            tracker.Apply(new StatusEffect(StatusKind.Poison, 1f, 2f, 0.5f));
            Run(tracker, 0.6f);
            Assert.AreEqual(1, tracker.PoisonStacks);
        }

        [Test] public void Freeze_SlowsAndTakesTheStrongerSlow()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Freeze, 2f, 0.3f));
            tracker.Apply(new StatusEffect(StatusKind.Freeze, 1f, 0.5f));
            Assert.AreEqual(0.5f, tracker.SpeedMultiplier, 1e-5f);
            Assert.IsTrue(tracker.IsFrozen);
        }

        [Test] public void Freeze_EndsAfterItsDuration()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Freeze, 1f, 0.5f));
            Run(tracker, 1.2f);
            Assert.AreEqual(1f, tracker.SpeedMultiplier);
            Assert.IsFalse(tracker.IsFrozen);
        }

        [Test] public void Clear_RemovesEverything()
        {
            var tracker = new StatusTracker();
            tracker.Apply(new StatusEffect(StatusKind.Burn, 3f, 4f, 0.5f));
            tracker.Apply(new StatusEffect(StatusKind.Poison, 3f, 4f, 0.5f));
            tracker.Apply(new StatusEffect(StatusKind.Freeze, 3f, 0.5f));
            tracker.Clear();
            Assert.AreEqual((0, 0), Run(tracker, 2f));
            Assert.AreEqual(1f, tracker.SpeedMultiplier);
            Assert.AreEqual(0, tracker.PoisonStacks);
        }

        [Test] public void StatusEffect_NonPositiveIntervalThrows() =>
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new StatusEffect(StatusKind.Burn, 1f, 1f, 0f));
    }
}
