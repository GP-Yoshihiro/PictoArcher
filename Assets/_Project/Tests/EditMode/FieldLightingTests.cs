using System;
using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class FieldLightingTests
    {
        const float FlickerSeconds = 4f;
        const float FadeSeconds = 1.5f;

        // 段階4（31〜40）だけが明滅する
        static FieldLighting NewLighting() => new FieldLighting(10, new[] { 0f, 0f, 0f, 0.35f, 0f }, FlickerSeconds, FadeSeconds);

        // ---- 段階 ----

        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(10, 0)]
        [TestCase(11, 1)]
        [TestCase(20, 1)]
        [TestCase(21, 2)]
        [TestCase(30, 2)]
        [TestCase(31, 3)]
        [TestCase(40, 3)]
        [TestCase(41, 4)]
        [TestCase(50, 4)]
        [TestCase(99, 4)]
        public void StageOf_ChangesEveryTenWaves(int wave, int stage)
            => Assert.AreEqual(stage, FieldLighting.StageOf(wave, 10, 5));

        [Test] public void ShowImmediately_SetsStageWithoutFade()
        {
            var lighting = NewLighting();
            lighting.ShowImmediately(25);
            Assert.AreEqual(2, lighting.FromStage);
            Assert.AreEqual(2, lighting.ToStage);
            Assert.AreEqual(1f, lighting.Blend);
        }

        // ---- 移り変わり ----

        [TestCase(11, 1)]
        [TestCase(21, 2)]
        [TestCase(31, 3)]
        [TestCase(41, 4)]
        public void ChangeTo_FadesIntoTheNextStage(int wave, int stage)
        {
            var lighting = NewLighting();
            lighting.ShowImmediately(wave - 1);
            lighting.ChangeTo(wave);
            Assert.AreEqual(stage - 1, lighting.FromStage);
            Assert.AreEqual(stage, lighting.ToStage);
            Assert.AreEqual(0f, lighting.Blend, "変わりはじめ");
            lighting.Tick(FadeSeconds / 2f);
            Assert.AreEqual(0.5f, lighting.Blend, 1e-4f, "半分で半分");
            lighting.Tick(FadeSeconds);
            Assert.AreEqual(1f, lighting.Blend, "移り変わりの秒で変わり終わる");
        }

        [Test] public void ChangeTo_WithinTheSameStage_DoesNothing()
        {
            var lighting = NewLighting();
            lighting.ShowImmediately(11);
            lighting.ChangeTo(12);
            Assert.AreEqual(1, lighting.FromStage);
            Assert.AreEqual(1, lighting.ToStage);
            Assert.AreEqual(1f, lighting.Blend);
        }

        [Test] public void ChangeTo_DuringFade_StartsFromTheCurrentTarget()
        {
            var lighting = NewLighting();
            lighting.ShowImmediately(1);
            lighting.ChangeTo(11);
            lighting.Tick(FadeSeconds / 3f);
            lighting.ChangeTo(21);
            Assert.AreEqual(1, lighting.FromStage);
            Assert.AreEqual(2, lighting.ToStage);
            Assert.AreEqual(0f, lighting.Blend);
        }

        [Test] public void ZeroFadeSeconds_ChangesAtOnce()
        {
            var lighting = new FieldLighting(10, new[] { 0f, 0f }, FlickerSeconds, 0f);
            lighting.ShowImmediately(1);
            lighting.ChangeTo(11);
            Assert.AreEqual(1f, lighting.Blend);
        }

        // ---- 明滅 ----

        [Test] public void Brightness_StaysFull_OnStageWithoutFlicker()
        {
            var lighting = NewLighting();
            lighting.ShowImmediately(15);
            for (int i = 0; i < 10; i++)
            {
                lighting.Tick(0.37f);
                Assert.AreEqual(1f, lighting.Brightness, 1e-5f);
            }
        }

        [Test] public void Brightness_SlowlyDipsAndReturns_OnFlickerStage()
        {
            var lighting = NewLighting();
            lighting.ShowImmediately(35);
            Assert.AreEqual(1f, lighting.Brightness, 1e-5f, "明るい側から始まる");
            lighting.Tick(FlickerSeconds / 4f);
            Assert.AreEqual(1f - 0.35f / 2f, lighting.Brightness, 1e-4f, "1/4 周期で半分まで暗い");
            lighting.Tick(FlickerSeconds / 4f);
            Assert.AreEqual(0.65f, lighting.Brightness, 1e-4f, "半周期でいちばん暗い");
            lighting.Tick(FlickerSeconds / 2f);
            Assert.AreEqual(1f, lighting.Brightness, 1e-4f, "1周期で元の明るさ");
        }

        [Test] public void FlickerDepth_BlendsWithTheFade()
        {
            var lighting = NewLighting();
            lighting.ShowImmediately(30);
            lighting.Tick(FlickerSeconds / 2f);   // 明滅の時間をいちばん暗い所まで進めておく
            lighting.ChangeTo(31);
            lighting.Tick(0f);
            Assert.AreEqual(1f, lighting.Brightness, 1e-4f, "変わりはじめは明滅しない");
            lighting.Tick(FadeSeconds / 2f);
            Assert.AreEqual(0.5f, lighting.Blend, 1e-4f);
            Assert.AreEqual(1f - 0.175f * Dip(FlickerSeconds / 2f + FadeSeconds / 2f), lighting.Brightness, 1e-4f, "途中は深さも半分");
        }

        [Test] public void FlickerDepth_FadesOut_WhenLeavingTheFlickerStage()
        {
            var lighting = NewLighting();
            lighting.ShowImmediately(40);
            lighting.Tick(FlickerSeconds / 2f);   // いちばん暗い所
            lighting.ChangeTo(41);
            Assert.AreEqual(0.65f, lighting.Brightness, 1e-4f, "出はじめはまだ明滅の深さのまま");
            lighting.Tick(FadeSeconds / 2f);
            Assert.AreEqual(1f - 0.175f * Dip(FlickerSeconds / 2f + FadeSeconds / 2f), lighting.Brightness, 1e-4f, "途中は深さも半分");
            lighting.Tick(FadeSeconds);
            Assert.AreEqual(1f, lighting.Brightness, 1e-4f, "変わり終わると明滅しない");
        }

        // 明滅の時間 t での暗さの割合（0〜1）
        static float Dip(float t) => 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * t / FlickerSeconds);

        // ---- 値の確かめ ----

        [Test] public void Constructor_RejectsBadValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FieldLighting(0, new[] { 0f }, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FieldLighting(10, new float[0], 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FieldLighting(10, new[] { 1.2f }, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FieldLighting(10, new[] { -0.1f }, 1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FieldLighting(10, new[] { 0.5f }, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FieldLighting(10, new[] { 0f }, 1f, -1f));
        }
    }
}
