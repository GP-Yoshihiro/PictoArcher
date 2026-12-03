using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public sealed class DamageTests
    {
        [Test] public void Timeout_IgnoresInvulnerability()
        {
            Assert.IsTrue(new Damage(1, DamageKind.Timeout).IgnoresInvulnerability, "時間制限型の時間切れは、無敵時間の最中でも当たる");
        }

        [TestCase(DamageKind.Direct)]
        [TestCase(DamageKind.Explosion)]
        [TestCase(DamageKind.Lightning)]
        [TestCase(DamageKind.Burn)]
        [TestCase(DamageKind.Poison)]
        public void OtherKinds_RespectInvulnerability(DamageKind kind)
        {
            Assert.IsFalse(new Damage(1, kind).IgnoresInvulnerability);
        }
    }
}
