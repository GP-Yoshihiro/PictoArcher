using System;
using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Game;

namespace PictoArcher.Tests.EditMode
{
    public class RunResultTests
    {
        [Test] public void Skills_AreDistinctInOrder()
        {
            var r = new RunResult(RunOutcome.Died, 23, 0f, 10, WeaponId.Laser, new[] { SkillId.Fire, SkillId.AttackUp, SkillId.Fire });
            CollectionAssert.AreEqual(new[] { SkillId.Fire, SkillId.AttackUp }, r.Skills);
        }

        [Test] public void Skills_AreCopied()
        {
            var list = new List<SkillId> { SkillId.Ice };
            var r = new RunResult(RunOutcome.Died, 1, 0f, 0, WeaponId.Gun, list);
            list.Add(SkillId.Fire);
            Assert.AreEqual(1, r.Skills.Count);
        }

        [Test] public void NullSkills_AreEmpty() => Assert.AreEqual(0, new RunResult(RunOutcome.Cleared, 50, 1f, 0, WeaponId.Gun, null).Skills.Count);
        [Test] public void NegativeReachedWave_Throws() => Assert.Throws<ArgumentOutOfRangeException>(() => new RunResult(RunOutcome.Died, -1, 0f, 0, WeaponId.Gun, null));
        [Test] public void EndlessReachedWave_IsKept() => Assert.AreEqual(63, new RunResult(RunOutcome.Cleared, 63, 1f, 0, WeaponId.Gun, null).ReachedWave);
        [Test] public void InfiniteTime_Throws() => Assert.Throws<ArgumentOutOfRangeException>(() => new RunResult(RunOutcome.Cleared, 50, float.PositiveInfinity, 0, WeaponId.Gun, null));
        [Test] public void NegativeTime_Throws() => Assert.Throws<ArgumentOutOfRangeException>(() => new RunResult(RunOutcome.Died, 3, -1f, 0, WeaponId.Gun, null));
        [Test] public void IsCleared_FollowsOutcome() => Assert.IsTrue(new RunResult(RunOutcome.Cleared, 50, 1f, 0, WeaponId.Gun, null).IsCleared);
        [Test] public void Kills_DefaultToZero() => Assert.AreEqual(0, new RunResult(RunOutcome.Died, 3, 1f, 0, WeaponId.Gun, null).Kills);
        [Test] public void Kills_AreKept() => Assert.AreEqual(42, new RunResult(RunOutcome.Died, 3, 1f, 0, WeaponId.Gun, null, 42).Kills);
        [Test] public void NegativeKills_Throw() => Assert.Throws<ArgumentOutOfRangeException>(() => new RunResult(RunOutcome.Died, 3, 1f, 0, WeaponId.Gun, null, -1));
    }
}
