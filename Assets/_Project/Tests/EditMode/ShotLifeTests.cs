using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class ShotLifeTests
    {
        [Test] public void Plain_StopsOnFirstEnemy_AndOnWall()
        {
            var life = new ShotLife(0, 0, 0);
            Assert.AreEqual(ShotFate.Stop, life.OnEnemyHit());
            Assert.IsFalse(life.OnWallHit());
        }

        [Test] public void Pierce_PassesThatManyEnemiesThenStops()
        {
            var life = new ShotLife(2, 0, 0);
            Assert.AreEqual(ShotFate.Pass, life.OnEnemyHit());
            Assert.AreEqual(ShotFate.Pass, life.OnEnemyHit());
            Assert.AreEqual(ShotFate.Stop, life.OnEnemyHit());
        }

        [Test] public void EnemyBounce_BouncesThatManyTimesThenStops()
        {
            var life = new ShotLife(0, 0, 2);
            Assert.AreEqual(ShotFate.Bounce, life.OnEnemyHit());
            Assert.AreEqual(ShotFate.Bounce, life.OnEnemyHit());
            Assert.AreEqual(ShotFate.Stop, life.OnEnemyHit());
            Assert.AreEqual(0, life.EnemyBouncesLeft);
        }

        [Test] public void Pierce_IsUsedBeforeEnemyBounce()
        {
            var life = new ShotLife(1, 0, 1);
            Assert.AreEqual(ShotFate.Pass, life.OnEnemyHit());
            Assert.AreEqual(ShotFate.Bounce, life.OnEnemyHit());
            Assert.AreEqual(ShotFate.Stop, life.OnEnemyHit());
        }

        [Test] public void WallBounce_CountsDown()
        {
            var life = new ShotLife(0, 2, 0);
            Assert.IsTrue(life.OnWallHit());
            Assert.IsTrue(life.OnWallHit());
            Assert.IsFalse(life.OnWallHit());
        }

        [Test] public void NegativeCounts_AreTreatedAsZero()
        {
            var life = new ShotLife(-1, -1, -1);
            Assert.AreEqual(0, life.PierceLeft);
            Assert.IsFalse(life.OnWallHit());
        }

        [Test] public void Reflect_FlipsTheComponentAlongTheNormal()
        {
            var reflected = ShotLife.Reflect(new Vector2(3f, -4f), Vector2.up);
            Assert.AreEqual(3f, reflected.x, 1e-5f);
            Assert.AreEqual(4f, reflected.y, 1e-5f);
        }

        [Test] public void Reflect_WorksWhenTheNormalPointsTheSameWayAsTheMotion()
        {
            var reflected = ShotLife.Reflect(new Vector2(3f, -4f), Vector2.down);
            Assert.AreEqual(3f, reflected.x, 1e-5f);
            Assert.AreEqual(4f, reflected.y, 1e-5f);
        }

        [Test] public void Reflect_KeepsTheSpeed()
        {
            var reflected = ShotLife.Reflect(new Vector2(6f, -8f), new Vector2(1f, 1f));
            Assert.AreEqual(10f, reflected.magnitude, 1e-4f);
        }

        [Test] public void IsWithin_IncludesTheBoundary()
        {
            Assert.IsTrue(ShotLife.IsWithin(Vector2.zero, new Vector2(3f, 4f), 5f));
            Assert.IsFalse(ShotLife.IsWithin(Vector2.zero, new Vector2(3f, 4f), 4.9f));
        }
    }
}
