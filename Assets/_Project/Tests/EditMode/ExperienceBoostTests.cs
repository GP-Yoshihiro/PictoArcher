using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class ExperienceBoostTests
    {
        [Test] public void NoBoost_ReturnsTheSameAmount()
        {
            var boost = new ExperienceBoost();
            Assert.AreEqual(3, boost.Apply(3));
        }

        [Test] public void Boost_ScalesTheAmount()
        {
            var boost = new ExperienceBoost { Multiplier = 1.5f };
            Assert.AreEqual(6, boost.Apply(4));
        }

        [Test] public void SmallPickups_KeepTheFractionSoTheBoostIsNotLost()
        {
            var boost = new ExperienceBoost { Multiplier = 1.25f };
            int total = 0;
            for (int i = 0; i < 8; i++) total += boost.Apply(1);
            Assert.AreEqual(10, total);
        }

        [Test] public void ZeroOrNegativeAmount_GivesZero()
        {
            var boost = new ExperienceBoost { Multiplier = 2f };
            Assert.AreEqual(0, boost.Apply(0));
            Assert.AreEqual(0, boost.Apply(-3));
        }

        [Test] public void MultiplierBelowOne_IsRaisedToOne()
        {
            var boost = new ExperienceBoost { Multiplier = 0.2f };
            Assert.AreEqual(1f, boost.Multiplier);
        }
    }
}
