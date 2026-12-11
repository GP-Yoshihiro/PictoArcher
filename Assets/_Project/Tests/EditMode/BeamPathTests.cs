using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public sealed class BeamPathTests
    {
        static readonly Vector2[] InLine = { new Vector2(8f, 0f), new Vector2(3f, 0f), new Vector2(5f, 0.3f) };

        static float Resolve(IReadOnlyList<Vector2> points, int pierce, List<int> hits)
            => BeamPath.Resolve(Vector2.zero, Vector2.right, 10f, 0.5f, points, pierce, hits);

        [Test]
        public void Resolve_WithoutPierce_HitsOnlyTheNearest_AndStopsThere()
        {
            var hits = new List<int>();
            float reach = Resolve(InLine, 0, hits);
            CollectionAssert.AreEqual(new[] { 1 }, hits, "いちばん近い敵だけ");
            Assert.AreEqual(3f, reach, 1e-4f, "光線はその敵まで");
        }

        [Test]
        public void Resolve_WithPierce_PassesThatManyEnemies_AndStopsAtTheNext()
        {
            var hits = new List<int>();
            float reach = Resolve(InLine, 1, hits);
            CollectionAssert.AreEqual(new[] { 1, 2 }, hits, "近い順に 貫通の数＋1 体");
            Assert.AreEqual(5f, reach, 1e-4f, "2体目で止まる");
        }

        [Test]
        public void Resolve_PierceAsManyAsEnemiesMinusOne_StopsAtTheLastEnemy()
        {
            var hits = new List<int>();
            float reach = Resolve(InLine, 2, hits);
            CollectionAssert.AreEqual(new[] { 1, 2, 0 }, hits);
            Assert.AreEqual(8f, reach, 1e-4f, "最後の敵が光線を止める");
        }

        [Test]
        public void Resolve_WithMorePierceThanEnemies_HitsAll_AndReachesTheFullLength()
        {
            var hits = new List<int>();
            float reach = Resolve(InLine, 99, hits);
            CollectionAssert.AreEqual(new[] { 1, 2, 0 }, hits);
            Assert.AreEqual(10f, reach, 1e-4f);
        }

        [Test]
        public void Resolve_IgnoresEnemiesOffTheBeam()
        {
            var hits = new List<int>();
            float reach = Resolve(new[] { new Vector2(2f, 3f), new Vector2(6f, 0f), new Vector2(12f, 0f) }, 0, hits);
            CollectionAssert.AreEqual(new[] { 1 }, hits, "線から外れた敵と、長さの先の敵には当たらない");
            Assert.AreEqual(6f, reach, 1e-4f);
        }

        [Test]
        public void Resolve_WithNoEnemyOnTheBeam_ReachesTheFullLength()
        {
            var hits = new List<int>();
            float reach = Resolve(new[] { new Vector2(-2f, 0f), new Vector2(4f, 2f) }, 0, hits);
            CollectionAssert.IsEmpty(hits);
            Assert.AreEqual(10f, reach, 1e-4f);
        }

        [Test]
        public void Resolve_NegativePierce_CountsAsNoPierce()
        {
            var hits = new List<int>();
            Resolve(InLine, -3, hits);
            CollectionAssert.AreEqual(new[] { 1 }, hits);
        }

        [Test]
        public void Resolve_SameDistance_PrefersTheEarlierOne()
        {
            var hits = new List<int>();
            Resolve(new[] { new Vector2(4f, 0.2f), new Vector2(4f, -0.2f) }, 0, hits);
            CollectionAssert.AreEqual(new[] { 0 }, hits, "同じ距離なら一覧の先のもの");
        }

        [Test]
        public void Resolve_ClearsTheHitListFirst()
        {
            var hits = new List<int> { 7, 8 };
            Resolve(InLine, 0, hits);
            CollectionAssert.AreEqual(new[] { 1 }, hits);
        }

        [Test]
        public void Resolve_UsesTheDirectionOnly_NotItsLength()
        {
            var hits = new List<int>();
            float reach = BeamPath.Resolve(new Vector2(1f, 1f), new Vector2(0f, 5f), 10f, 0.5f,
                new[] { new Vector2(1f, 7f), new Vector2(1f, 4f) }, 0, hits);
            CollectionAssert.AreEqual(new[] { 1 }, hits);
            Assert.AreEqual(3f, reach, 1e-4f);
        }

        [Test]
        public void Resolve_EnemyJustBehindTheOrigin_IsHit_AndTheBeamStopsAtTheOrigin()
        {
            var hits = new List<int>();
            float reach = Resolve(new[] { new Vector2(-0.3f, 0f), new Vector2(3f, 0f) }, 0, hits);
            CollectionAssert.AreEqual(new[] { 0 }, hits, "起点の後ろでも半径の内なら当たり、いちばん近い");
            Assert.AreEqual(0f, reach, 1e-4f, "距離は 0 に丸める");
        }

        [Test]
        public void Resolve_EnemyJustPastTheEnd_IsHit_AndTheBeamKeepsItsLength()
        {
            var hits = new List<int>();
            float reach = Resolve(new[] { new Vector2(10.3f, 0f) }, 0, hits);
            CollectionAssert.AreEqual(new[] { 0 }, hits, "先端の先でも半径の内なら当たる");
            Assert.AreEqual(10f, reach, 1e-4f, "距離は長さに丸める");
        }

        [Test]
        public void Resolve_WithNoDirection_HitsNothing_AndReachesNowhere()
        {
            var hits = new List<int> { 3 };
            float reach = BeamPath.Resolve(Vector2.zero, Vector2.zero, 10f, 0.5f, InLine, 99, hits);
            CollectionAssert.IsEmpty(hits);
            Assert.AreEqual(0f, reach, 1e-4f);
        }
    }
}
