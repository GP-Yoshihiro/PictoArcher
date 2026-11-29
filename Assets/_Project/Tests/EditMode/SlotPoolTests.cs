using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class SlotPoolTests
    {
        [Test] public void Rent_GivesDifferentSlotsWhileFree()
        {
            var pool = new SlotPool(3);
            int a = pool.Rent();
            int b = pool.Rent();
            int c = pool.Rent();
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, new[] { a, b, c });
            Assert.AreEqual(3, pool.InUseCount);
        }

        [Test] public void Return_MakesTheSlotAvailableAgain()
        {
            var pool = new SlotPool(2);
            int a = pool.Rent();
            pool.Rent();
            pool.Return(a);
            Assert.IsFalse(pool.IsInUse(a));
            Assert.AreEqual(1, pool.InUseCount);
            Assert.AreEqual(a, pool.Rent());
        }

        [Test] public void WhenFull_RentTakesTheOldest()
        {
            var pool = new SlotPool(2);
            int first = pool.Rent();
            int second = pool.Rent();
            Assert.AreEqual(first, pool.Rent(), "いちばん古いものを取り上げる");
            Assert.AreEqual(second, pool.Rent(), "取り上げたものは新しくなったので、次は2番目に古いもの");
            Assert.AreEqual(2, pool.InUseCount);
        }

        [Test] public void ReturnTwice_DoesNotCountTwice()
        {
            var pool = new SlotPool(2);
            int a = pool.Rent();
            pool.Return(a);
            pool.Return(a);
            Assert.AreEqual(0, pool.InUseCount);
        }

        [Test] public void NonPositiveCapacity_Throws() =>
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new SlotPool(0));
    }
}
