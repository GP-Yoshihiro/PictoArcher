using NUnit.Framework;
using PictoArcher.Game;

namespace PictoArcher.Tests.EditMode
{
    public sealed class WeaponIdNamesTests
    {
        [TestCase("Gun", WeaponId.Gun)]
        [TestCase("Laser", WeaponId.Laser)]
        [TestCase("Launcher", WeaponId.Launcher)]
        public void TryParse_KnownName_ReturnsTheWeapon(string name, WeaponId expected)
        {
            Assert.IsTrue(WeaponIdNames.TryParse(name, out var id));
            Assert.AreEqual(expected, id);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Foo")]
        [TestCase("laser")]
        [TestCase("1")]
        [TestCase("Gun, Laser")]
        public void TryParse_UnknownName_ReturnsFalse(string name)
        {
            Assert.IsFalse(WeaponIdNames.TryParse(name, out _));
        }
    }
}
