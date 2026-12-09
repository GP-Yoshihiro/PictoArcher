using System;
using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class WaveGroupPlanTests
    {
        [Test] public void GroupAndSlot_FiveWavesPerGroup()
        {
            Assert.AreEqual(0, WaveGroupPlan.Group(1));
            Assert.AreEqual(0, WaveGroupPlan.Group(5));
            Assert.AreEqual(1, WaveGroupPlan.Group(6));
            Assert.AreEqual(9, WaveGroupPlan.Group(50));
            Assert.AreEqual(0, WaveGroupPlan.Slot(1));
            Assert.AreEqual(4, WaveGroupPlan.Slot(5));
            Assert.AreEqual(0, WaveGroupPlan.Slot(46));
            Assert.AreEqual(4, WaveGroupPlan.Slot(50));
        }

        [Test] public void IsBossWave_EveryFifthWave()
        {
            Assert.IsFalse(WaveGroupPlan.IsBossWave(4));
            Assert.IsTrue(WaveGroupPlan.IsBossWave(5));
            Assert.IsTrue(WaveGroupPlan.IsBossWave(10));
            Assert.IsTrue(WaveGroupPlan.IsBossWave(50));
        }

        [TestCase(1, 1, 3, 0)]
        [TestCase(2, 1, 0, 3)]
        [TestCase(3, 1, 3, 1)]
        [TestCase(4, 1, 1, 3)]
        [TestCase(5, 1, 1, 1)]
        [TestCase(13, 2, 6, 2)]
        [TestCase(44, 3, 3, 9)]
        [TestCase(50, 3, 3, 3)]
        public void Counts_FollowTheGroupRatio(int wave, int scale, int a, int b)
        {
            WaveGroupPlan.Counts(wave, scale, out int actualA, out int actualB);
            Assert.AreEqual(a, actualA, "A");
            Assert.AreEqual(b, actualB, "B");
        }

        [Test] public void Order_SpreadsTheFewerKindEvenly()
        {
            Assert.AreEqual("AAABAAAB", Text(WaveGroupPlan.Order(6, 2)));
            Assert.AreEqual("ABBBABBB", Text(WaveGroupPlan.Order(2, 6)));
            Assert.AreEqual("ABAB", Text(WaveGroupPlan.Order(2, 2)));
            Assert.AreEqual("AAA", Text(WaveGroupPlan.Order(3, 0)));
            Assert.AreEqual("BBB", Text(WaveGroupPlan.Order(0, 3)));
            Assert.AreEqual("", Text(WaveGroupPlan.Order(0, 0)));
        }

        [Test] public void Order_EachStageGetsBothKinds()
        {
            // ウェーブ 38（A9・B3、3段）は前から4体ずつに分かれ、どの段にも B が1体入る
            var order = WaveGroupPlan.Order(9, 3);
            var sizes = WaveStages.Split(order.Length, 3);
            int start = 0;
            foreach (int size in sizes)
            {
                int b = 0;
                for (int i = start; i < start + size; i++) if (order[i]) b++;
                Assert.AreEqual(1, b);
                start += size;
            }
        }

        [Test] public void InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveGroupPlan.Group(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveGroupPlan.Counts(1, 0, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => WaveGroupPlan.Order(-1, 1));
        }

        static string Text(bool[] order)
        {
            var chars = new char[order.Length];
            for (int i = 0; i < order.Length; i++) chars[i] = order[i] ? 'B' : 'A';
            return new string(chars);
        }
    }
}
