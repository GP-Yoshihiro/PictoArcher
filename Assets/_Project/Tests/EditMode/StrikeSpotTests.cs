using System;
using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public sealed class StrikeSpotTests
    {
        [Test]
        public void Choose_WithoutScatter_IsExactlyTheTarget()
        {
            var spot = StrikeSpot.Choose(new Vector2(3f, -2f), 0f, 0.7f, 0.9f);
            Assert.AreEqual(new Vector2(3f, -2f), spot);
        }

        [Test]
        public void Choose_StaysInsideTheScatterCircle()
        {
            var target = new Vector2(1f, 1f);
            for (int i = 0; i <= 10; i++)
            {
                for (int j = 0; j <= 10; j++)
                {
                    var spot = StrikeSpot.Choose(target, 2f, i / 10f, j / 10f);
                    Assert.LessOrEqual((spot - target).magnitude, 2f + 1e-4f);
                }
            }
        }

        [Test]
        public void Choose_FullDistanceReachesTheEdgeInTheAngleDirection()
        {
            var spot = StrikeSpot.Choose(Vector2.zero, 2f, 0.25f, 1f);   // 90 度、いちばん外
            Assert.AreEqual(0f, spot.x, 1e-4f);
            Assert.AreEqual(2f, spot.y, 1e-4f);
        }

        [Test]
        public void TelegraphRadius_ShrinksFromStartToEnd()
        {
            Assert.AreEqual(4f, StrikeSpot.TelegraphRadius(0f, 4f, 1.5f), 1e-4f);
            Assert.AreEqual(2.75f, StrikeSpot.TelegraphRadius(0.5f, 4f, 1.5f), 1e-4f);
            Assert.AreEqual(1.5f, StrikeSpot.TelegraphRadius(1f, 4f, 1.5f), 1e-4f);
            Assert.AreEqual(1.5f, StrikeSpot.TelegraphRadius(2f, 4f, 1.5f), 1e-4f);
        }

        [Test]
        public void Choose_RejectsNegativeScatter()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StrikeSpot.Choose(Vector2.zero, -1f, 0f, 0f));
        }
    }
}
