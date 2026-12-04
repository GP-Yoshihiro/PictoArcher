using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class PullMotionTests
    {
        [Test] public void MovesTowardTheCenterAtSpeed()
        {
            var velocity = PullMotion.Velocity(new Vector2(4, 0), Vector2.zero, 3f, 0.5f, 0.02f);
            Assert.AreEqual(-3f, velocity.x, 1e-4f);
            Assert.AreEqual(0f, velocity.y, 1e-4f);
        }

        [Test] public void DoesNotOvershootTheStopDistance()
        {
            // 残り 0.1、dt 0.1 → 速さ 1 以下で止まる
            var velocity = PullMotion.Velocity(new Vector2(0.6f, 0), Vector2.zero, 10f, 0.5f, 0.1f);
            Assert.AreEqual(-1f, velocity.x, 1e-3f);
        }

        [Test] public void StopsInsideTheStopDistance() =>
            Assert.AreEqual(Vector2.zero, PullMotion.Velocity(new Vector2(0.3f, 0), Vector2.zero, 5f, 0.5f, 0.02f));

        [Test] public void ZeroDeltaTime_GivesFullSpeed() =>
            Assert.AreEqual(5f, PullMotion.Velocity(new Vector2(3, 0), Vector2.zero, 5f, 0.5f, 0f).magnitude, 1e-4f);
    }
}
