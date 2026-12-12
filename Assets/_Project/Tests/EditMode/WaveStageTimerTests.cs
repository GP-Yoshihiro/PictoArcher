using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class WaveStageTimerTests
    {
        [Test] public void StartsAtFirstStage()
        {
            var timer = new WaveStageTimer(2, 6f);
            Assert.AreEqual(0, timer.CurrentStage);
            Assert.IsTrue(timer.HasNext);
        }

        [Test] public void EmptyField_AdvancesAtOnce()
        {
            var timer = new WaveStageTimer(2, 6f);
            Assert.IsTrue(timer.Tick(0.1f, true));
            Assert.AreEqual(1, timer.CurrentStage);
        }

        [Test] public void Time_AdvancesEvenIfEnemiesRemain()
        {
            var timer = new WaveStageTimer(3, 6f);
            Assert.IsFalse(timer.Tick(5.5f, false));
            Assert.IsTrue(timer.Tick(0.5f, false));
            Assert.AreEqual(1, timer.CurrentStage);
        }

        [Test] public void Advancing_ResetsTime()
        {
            var timer = new WaveStageTimer(3, 6f);
            Assert.IsTrue(timer.Tick(6f, false));
            Assert.IsFalse(timer.Tick(5f, false), "次の段階の時間は0から数える");
            Assert.IsTrue(timer.Tick(1f, false));
            Assert.AreEqual(2, timer.CurrentStage);
        }

        [Test] public void LastStage_NeverAdvances()
        {
            var timer = new WaveStageTimer(2, 6f);
            timer.Tick(0f, true);
            Assert.IsFalse(timer.HasNext);
            Assert.IsFalse(timer.Tick(100f, true));
            Assert.AreEqual(1, timer.CurrentStage);
        }

        [Test] public void Stop_EndsTheRemainingStages()
        {
            var timer = new WaveStageTimer(3, 6f);
            timer.Stop();
            Assert.IsFalse(timer.HasNext, "ボスが倒れたら、残りの段階は出さない");
            Assert.IsFalse(timer.Tick(100f, true));
            Assert.AreEqual(0, timer.CurrentStage);
            Assert.AreEqual(2, timer.ReachedStage, "止めたら、HUD の段階の点は最後まで埋める");
        }

        [Test] public void ReachedStage_FollowsTheCurrentStage_UntilStopped()
        {
            var timer = new WaveStageTimer(3, 6f);
            Assert.AreEqual(3, timer.StageCount);
            Assert.AreEqual(0, timer.ReachedStage);
            timer.Tick(0f, true);
            Assert.AreEqual(1, timer.ReachedStage);
        }

        [Test] public void InvalidArguments_Throw()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new WaveStageTimer(0, 6f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new WaveStageTimer(2, 0f));
        }
    }
}
