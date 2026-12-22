using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class TrailingGaugeTests
    {
        // 待つ 0.4 秒、減る速さは 1 秒に 0.8
        static TrailingGauge Make() => new TrailingGauge(0.4f, 0.8f);

        [Test] public void StartsFull()
        {
            var g = Make();
            Assert.AreEqual(1f, g.Value);
            Assert.AreEqual(1f, g.Trail);
        }

        [Test] public void Drop_ValueMovesAtOnce_TrailStays()
        {
            var g = Make();
            g.Set(0.6f);
            Assert.AreEqual(0.6f, g.Value, 1e-5f);
            Assert.AreEqual(1f, g.Trail, 1e-5f, "減った分はすぐには消えない");
        }

        [Test] public void Trail_WaitsThenDrains()
        {
            var g = Make();
            g.Set(0.6f);
            g.Tick(0.3f);
            Assert.AreEqual(1f, g.Trail, 1e-5f, "待っている間は減らない");
            g.Tick(0.2f);   // 待ちを 0.1 秒越えた → 0.08 減る
            Assert.AreEqual(0.92f, g.Trail, 1e-4f);
        }

        [Test] public void Trail_StopsAtValue()
        {
            var g = Make();
            g.Set(0.6f);
            g.Tick(5f);
            Assert.AreEqual(0.6f, g.Trail, 1e-5f);
        }

        [Test] public void AnotherDrop_RestartsTheWait()
        {
            var g = Make();
            g.Set(0.8f);
            g.Tick(0.3f);
            g.Set(0.5f);
            g.Tick(0.3f);
            Assert.AreEqual(1f, g.Trail, 1e-5f, "続けて減ったら待ちをやり直す");
        }

        [Test] public void Heal_TrailRisesWithValue()
        {
            var g = Make();
            g.Set(0.4f);
            g.Tick(5f);
            g.Set(0.7f);
            Assert.AreEqual(0.7f, g.Value, 1e-5f);
            Assert.AreEqual(0.7f, g.Trail, 1e-5f, "回復したら白い分もすぐ上がる");
        }

        [Test] public void Heal_DuringWait_KeepsTrailAboveValue()
        {
            var g = Make();
            g.Set(0.5f);
            g.Set(0.7f);
            Assert.AreEqual(1f, g.Trail, 1e-5f, "残っている白い分より低い回復では白い分は変わらない");
        }

        [Test] public void Set_ClampsToZeroAndOne()
        {
            var g = Make();
            g.Set(-1f);
            Assert.AreEqual(0f, g.Value);
            g.Set(3f);
            Assert.AreEqual(1f, g.Value);
            Assert.AreEqual(1f, g.Trail);
        }

        [Test] public void SameValue_DoesNotRestartTheWait()
        {
            var g = Make();
            g.Set(0.6f);
            g.Tick(0.3f);
            g.Set(0.6f);   // 毎フレーム同じ値が来る
            g.Tick(0.2f);
            Assert.AreEqual(0.92f, g.Trail, 1e-4f);
        }
    }
}
