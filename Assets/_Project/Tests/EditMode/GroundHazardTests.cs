using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class GroundHazardTests
    {
        [Test] public void Telegraph_ProgressRisesToOne_ThenBecomesActive()
        {
            var hazard = new GroundHazard(1f, 1f, 0.5f);
            Assert.AreEqual(GroundHazardPhase.Telegraph, hazard.Phase);
            hazard.Tick(0.5f);
            Assert.AreEqual(0.5f, hazard.TelegraphProgress, 1e-4f);
            Assert.AreEqual(GroundHazardPhase.Telegraph, hazard.Phase);
            hazard.Tick(0.5f);
            Assert.AreEqual(GroundHazardPhase.Active, hazard.Phase);
        }

        [Test] public void NoDamageWhileTelegraphing()
        {
            var hazard = new GroundHazard(1f, 1f, 0.5f);
            Assert.AreEqual(0, hazard.Tick(0.9f));
        }

        [Test] public void NoTelegraph_StartsActive_AndHitsOnFirstTick()
        {
            var hazard = new GroundHazard(0f, 3f, 0.5f);
            Assert.AreEqual(GroundHazardPhase.Active, hazard.Phase);
            Assert.AreEqual(1, hazard.Tick(0.1f));
        }

        [Test] public void Burning_HitsEveryInterval_AndEndsAfterActiveSeconds()
        {
            var hazard = new GroundHazard(0f, 3f, 0.5f);
            int hits = 0;
            for (int i = 0; i < 24; i++) hits += hazard.Tick(0.125f);   // 2 進数で正確な刻み
            Assert.AreEqual(6, hits);
            Assert.AreEqual(GroundHazardPhase.Finished, hazard.Phase);
        }

        [Test] public void Blast_HitsExactlyOnce_WhenActiveIsShorterThanInterval()
        {
            var hazard = new GroundHazard(1f, 0.25f, 0.25f);
            int hits = hazard.Tick(1f);
            for (int i = 0; i < 10; i++) hits += hazard.Tick(0.1f);
            Assert.AreEqual(1, hits);
            Assert.AreEqual(GroundHazardPhase.Finished, hazard.Phase);
        }

        [Test] public void LeftoverTelegraphTime_CarriesIntoActive()
        {
            var hazard = new GroundHazard(1f, 2f, 0.5f);
            Assert.AreEqual(2, hazard.Tick(1.6f));   // 0.6 秒ぶん進んでいるので 0 と 0.5 の2回
        }

        [Test] public void AfterFinished_NothingHappens()
        {
            var hazard = new GroundHazard(0f, 0.5f, 0.5f);
            hazard.Tick(1f);
            Assert.AreEqual(0, hazard.Tick(1f));
        }

        [Test] public void InvalidValues_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GroundHazard(-1f, 1f, 0.5f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GroundHazard(0f, -1f, 0.5f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GroundHazard(0f, 1f, 0f));
        }
    }
}
