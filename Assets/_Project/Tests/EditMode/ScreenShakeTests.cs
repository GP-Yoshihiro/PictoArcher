using System;
using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class ScreenShakeTests
    {
        const float Step = 1f / 30f;

        static ScreenShake NewShake() => new ScreenShake { StepSeconds = Step };

        [Test] public void NoRequest_DoesNotShake()
        {
            var shake = NewShake();
            shake.Tick(0.1f);
            Assert.IsFalse(shake.IsShaking);
            Assert.AreEqual(Vector2.zero, shake.Offset);
        }

        [Test] public void Request_ShakesAtFullAmplitude_ThenDecays()
        {
            var shake = NewShake();
            shake.Request(0.5f, 0.4f);
            Assert.IsTrue(shake.IsShaking);
            Assert.AreEqual(0.5f, shake.Offset.magnitude, 1e-4f, "はじめは振れ幅いっぱい");
            shake.Tick(0.2f);
            Assert.AreEqual(0.25f, shake.Offset.magnitude, 1e-4f, "半分の時間で半分");
        }

        [Test] public void Offset_IsExactlyZero_AfterTheDuration()
        {
            var shake = NewShake();
            shake.Request(0.5f, 0.4f);
            for (int i = 0; i < 30; i++) shake.Tick(1f / 60f);
            Assert.IsFalse(shake.IsShaking);
            Assert.AreEqual(Vector2.zero, shake.Offset, "終わればちょうど元の位置");
        }

        [Test] public void Direction_ChangesEveryStep()
        {
            var shake = NewShake();
            shake.Request(1f, 10f);
            var first = shake.Offset.normalized;
            shake.Tick(Step * 0.5f);
            Assert.AreEqual(first, shake.Offset.normalized, "間隔の途中では同じ向き");
            shake.Tick(Step * 0.6f);
            Assert.AreNotEqual(first, shake.Offset.normalized, "間隔がたてば向きが変わる");
        }

        [Test] public void WeakerRequest_DoesNotReplaceAStrongerShake()
        {
            var shake = NewShake();
            shake.Request(0.4f, 0.4f);
            shake.Request(0.1f, 2f);
            Assert.AreEqual(0.4f, shake.Offset.magnitude, 1e-4f);
            shake.Tick(0.4f);
            Assert.IsFalse(shake.IsShaking, "弱い依頼の長さに延びない");
        }

        [Test] public void StrongerRequest_ReplacesTheCurrentShake()
        {
            var shake = NewShake();
            shake.Request(0.1f, 0.1f);
            shake.Request(0.4f, 0.4f);
            Assert.AreEqual(0.4f, shake.Offset.magnitude, 1e-4f);
            shake.Tick(0.2f);
            Assert.AreEqual(0.2f, shake.Offset.magnitude, 1e-4f);
        }

        [Test] public void Request_ReplacesAFadedShake()
        {
            var shake = NewShake();
            shake.Request(0.4f, 0.4f);
            shake.Tick(0.3f);   // 残りの振れ幅は 0.1
            shake.Request(0.2f, 0.2f);
            Assert.AreEqual(0.2f, shake.Offset.magnitude, 1e-4f, "弱まった揺れより強い依頼は通る");
        }

        [Test] public void Clear_StopsAtOnce()
        {
            var shake = NewShake();
            shake.Request(0.4f, 0.4f);
            shake.Clear();
            Assert.IsFalse(shake.IsShaking);
            Assert.AreEqual(Vector2.zero, shake.Offset);
        }

        [Test] public void ZeroRequest_DoesNothing()
        {
            var shake = NewShake();
            shake.Request(0f, 1f);
            shake.Request(1f, 0f);
            Assert.IsFalse(shake.IsShaking);
        }

        [Test] public void BadValues_Throw()
        {
            var shake = NewShake();
            Assert.Throws<ArgumentOutOfRangeException>(() => shake.Request(-0.1f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => shake.Request(0.1f, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => shake.StepSeconds = 0f);
        }
    }
}
