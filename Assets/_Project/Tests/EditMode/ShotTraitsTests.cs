using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class ShotTraitsTests
    {
        [Test] public void Default_ChangesNothing()
        {
            var traits = new ShotTraits();
            Assert.AreEqual(10, traits.ScaleDamage(10));
            Assert.AreEqual(1f, traits.SizeScale);
            var life = traits.NewLife();
            Assert.AreEqual(ShotFate.Stop, life.OnEnemyHit());
        }

        [Test] public void ScaleDamage_Rounds_AndNeverDropsBelowOne()
        {
            var traits = new ShotTraits { DamageMultiplier = 1.25f };
            Assert.AreEqual(13, traits.ScaleDamage(10));
            traits.DamageMultiplier = 0.01f;
            Assert.AreEqual(1, traits.ScaleDamage(10));
            Assert.AreEqual(0, traits.ScaleDamage(0));
        }

        [Test] public void NewLife_CarriesTheCurrentCounts()
        {
            var traits = new ShotTraits { Pierce = 1, WallBounces = 2, EnemyBounces = 3 };
            var life = traits.NewLife();
            Assert.AreEqual(1, life.PierceLeft);
            Assert.AreEqual(2, life.WallBouncesLeft);
            Assert.AreEqual(3, life.EnemyBouncesLeft);
        }
    }
}
