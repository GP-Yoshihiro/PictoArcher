using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class ProceduralMotionTests
    {
        const float NoTelegraph = -1f;

        static ProceduralMotionSettings Bob(float height, float frequency, MotionTrigger trigger)
            => new ProceduralMotionSettings(height, frequency, trigger, 0f, MotionTrigger.Always, 0f, 0f, 0f, MotionTrigger.Always);

        static ProceduralMotionSettings Spin(float degreesPerSecond, MotionTrigger trigger)
            => new ProceduralMotionSettings(0f, 0f, MotionTrigger.Always, degreesPerSecond, trigger, 0f, 0f, 0f, MotionTrigger.Always);

        static ProceduralMotionSettings Blink(float start, float end, float strength, MotionTrigger trigger)
            => new ProceduralMotionSettings(0f, 0f, MotionTrigger.Always, 0f, MotionTrigger.Always, start, end, strength, trigger);

        // ---- 揺れ ----

        [Test] public void Bob_StartsAtZero_AndReachesFullHeightAfterAQuarterPeriod()
        {
            var motion = new ProceduralMotion(Bob(0.2f, 1f, MotionTrigger.Always), 0f);
            Assert.AreEqual(0f, motion.Offset.y, 1e-4f);
            motion.Tick(0.25f, NoTelegraph);
            Assert.AreEqual(0.2f, motion.Offset.y, 1e-4f, "1/4 周期でいちばん上");
            Assert.AreEqual(0f, motion.Offset.x, "横には動かない");
            motion.Tick(0.5f, NoTelegraph);
            Assert.AreEqual(-0.2f, motion.Offset.y, 1e-4f, "3/4 周期でいちばん下");
        }

        [Test] public void Bob_StartPhase_ShiftsTheWave()
        {
            var motion = new ProceduralMotion(Bob(0.2f, 1f, MotionTrigger.Always), 0.25f);
            Assert.AreEqual(0.2f, motion.Offset.y, 1e-4f, "位相 1/4 から始めると、出たときにいちばん上");
        }

        [Test] public void Bob_WhileTelegraphing_IsStillWithoutTelegraph()
        {
            var motion = new ProceduralMotion(Bob(0.2f, 1f, MotionTrigger.WhileTelegraphing), 0f);
            motion.Tick(0.25f, NoTelegraph);
            Assert.AreEqual(0f, motion.Offset.y);
            motion.Tick(0.25f, 0.3f);
            Assert.AreNotEqual(0f, motion.Offset.y, "予兆の間は揺れる");
            motion.Tick(0.1f, NoTelegraph);
            Assert.AreEqual(0f, motion.Offset.y, "予兆が終わると元の位置");
        }

        // ---- 回転 ----

        [Test] public void Spin_WhileStriking_TurnsOnlyAtFullProgress()
        {
            var motion = new ProceduralMotion(Spin(360f, MotionTrigger.WhileStriking), 0f);
            motion.Tick(0.25f, NoTelegraph);
            Assert.AreEqual(0f, motion.Angle, "予兆がないときは回らない");
            motion.Tick(0.25f, 0.9f);
            Assert.AreEqual(0f, motion.Angle, "ためている間は回らない");
            motion.Tick(0.25f, 1f);
            Assert.AreEqual(90f, motion.Angle, 1e-3f, "攻撃の間は回る");
            motion.Tick(0.1f, NoTelegraph);
            Assert.AreEqual(0f, motion.Angle, "攻撃が終わるとまっすぐに戻る");
        }

        [Test] public void Spin_WrapsWithin360()
        {
            var motion = new ProceduralMotion(Spin(360f, MotionTrigger.Always), 0f);
            motion.Tick(1.25f, NoTelegraph);
            Assert.AreEqual(90f, motion.Angle, 1e-3f);
            var reverse = new ProceduralMotion(Spin(-360f, MotionTrigger.Always), 0f);
            reverse.Tick(0.25f, NoTelegraph);
            Assert.AreEqual(270f, reverse.Angle, 1e-3f, "逆回りも 0〜360 に収める");
        }

        // ---- 点滅 ----

        [Test] public void Blink_WithoutTelegraph_DoesNotShine()
        {
            var motion = new ProceduralMotion(Blink(4f, 12f, 0.7f, MotionTrigger.WhileTelegraphing), 0f);
            motion.Tick(0.1f, NoTelegraph);
            Assert.AreEqual(0f, motion.BlinkAmount);
        }

        [Test] public void Blink_StartsOn_AndTurnsOffAfterHalfAPeriod()
        {
            var motion = new ProceduralMotion(Blink(4f, 12f, 0.7f, MotionTrigger.WhileTelegraphing), 0f);
            motion.Tick(0.01f, 0f);
            Assert.AreEqual(0.7f, motion.BlinkAmount, 1e-4f, "点滅はオンから始まる");
            motion.Tick(0.12f, 0f);   // 4 回／秒なら半周期は 0.125 秒
            Assert.AreEqual(0f, motion.BlinkAmount, "半周期でオフ");
            motion.Tick(0.13f, 0f);
            Assert.AreEqual(0.7f, motion.BlinkAmount, 1e-4f, "1周期でまたオン");
        }

        [Test] public void Blink_GetsFaster_AsTelegraphProgresses()
        {
            // 最後の速さ 12 回／秒なら半周期は約 0.042 秒。0.05 秒でもうオフになる
            var late = new ProceduralMotion(Blink(4f, 12f, 0.7f, MotionTrigger.WhileTelegraphing), 0f);
            late.Tick(0.05f, 1f);
            Assert.AreEqual(0f, late.BlinkAmount, "終わり近くは速い");
            var early = new ProceduralMotion(Blink(4f, 12f, 0.7f, MotionTrigger.WhileTelegraphing), 0f);
            early.Tick(0.05f, 0f);
            Assert.AreEqual(0.7f, early.BlinkAmount, 1e-4f, "始めはゆっくり");
        }

        [Test] public void Blink_StopsAndRestartsOn_WhenTelegraphEnds()
        {
            var motion = new ProceduralMotion(Blink(4f, 4f, 0.5f, MotionTrigger.WhileTelegraphing), 0f);
            motion.Tick(0.2f, 0.5f);
            motion.Tick(0.1f, NoTelegraph);
            Assert.AreEqual(0f, motion.BlinkAmount);
            motion.Tick(0.01f, 0f);
            Assert.AreEqual(0.5f, motion.BlinkAmount, 1e-4f, "次の予兆ではまたオンから始まる");
        }

        // ---- 値が 0 ----

        [Test] public void ZeroValues_MoveNothing()
        {
            var motion = new ProceduralMotion(new ProceduralMotionSettings(0f, 0f, MotionTrigger.Always, 0f, MotionTrigger.Always, 0f, 0f, 0f, MotionTrigger.Always), 0f);
            motion.Tick(0.3f, 1f);
            Assert.AreEqual(0f, motion.Offset.y);
            Assert.AreEqual(0f, motion.Angle);
            Assert.AreEqual(0f, motion.BlinkAmount);
        }

        [Test] public void Reset_ReturnsEverythingToRest()
        {
            var motion = new ProceduralMotion(new ProceduralMotionSettings(0.2f, 1f, MotionTrigger.Always, 360f, MotionTrigger.Always, 4f, 4f, 1f, MotionTrigger.Always), 0f);
            motion.Tick(0.2f, NoTelegraph);
            motion.Reset();
            Assert.AreEqual(0f, motion.Offset.y);
            Assert.AreEqual(0f, motion.Angle);
            Assert.AreEqual(0f, motion.BlinkAmount);
        }

        [Test] public void Settings_RejectStrengthOutsideZeroToOne()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Blink(4f, 4f, 1.5f, MotionTrigger.Always));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Blink(-1f, 4f, 0.5f, MotionTrigger.Always));
        }
    }
}
