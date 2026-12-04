using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class LightningChainTests
    {
        static readonly List<int> Result = new List<int>();

        [Test] public void Chains_ToTheNearestWithinRangeFromEachLink()
        {
            // 0 は最初に当たった敵。1 → 2 と近くをたどる
            var positions = new List<Vector2> { new(0, 0), new(1, 0), new(2, 0), new(8, 0) };
            int count = LightningChain.Build(positions[0], positions, 0, 3, 1.5f, Result);
            Assert.AreEqual(2, count);
            CollectionAssert.AreEqual(new[] { 1, 2 }, Result);
        }

        [Test] public void StopsAtTheChainCount()
        {
            var positions = new List<Vector2> { new(0, 0), new(1, 0), new(2, 0), new(3, 0) };
            LightningChain.Build(positions[0], positions, 0, 1, 1.5f, Result);
            CollectionAssert.AreEqual(new[] { 1 }, Result);
        }

        [Test] public void NeverPicksTheSameEnemyTwiceOrTheExcludedOne()
        {
            var positions = new List<Vector2> { new(0, 0), new(1, 0) };
            LightningChain.Build(positions[0], positions, 0, 5, 3f, Result);
            CollectionAssert.AreEqual(new[] { 1 }, Result);
        }

        [Test] public void OutOfRange_PicksNothing()
        {
            var positions = new List<Vector2> { new(0, 0), new(10, 0) };
            Assert.AreEqual(0, LightningChain.Build(positions[0], positions, 0, 3, 2f, Result));
            Assert.IsEmpty(Result);
        }

        [Test] public void RangeIsInclusive()
        {
            var positions = new List<Vector2> { new(0, 0), new(2, 0) };
            Assert.AreEqual(1, LightningChain.Build(positions[0], positions, 0, 3, 2f, Result));
        }

        [Test] public void NoExcludedIndex_UsesMinusOne()
        {
            var positions = new List<Vector2> { new(1, 0) };
            Assert.AreEqual(1, LightningChain.Build(Vector2.zero, positions, -1, 3, 2f, Result));
        }
    }
}
