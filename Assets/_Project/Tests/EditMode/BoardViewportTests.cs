using System;
using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class BoardViewportTests
    {
        const int RefWidth = 270;
        const int RefHeight = 480;

        static void AssertRect(Rect expected, Rect actual)
        {
            Assert.AreEqual(expected.x, actual.x, "x");
            Assert.AreEqual(expected.y, actual.y, "y");
            Assert.AreEqual(expected.width, actual.width, "幅");
            Assert.AreEqual(expected.height, actual.height, "高さ");
        }

        [Test] public void Window_IsTheWholeScreen()
        {
            AssertRect(new Rect(0, 0, 540, 960), BoardViewport.Calculate(540, 960, RefWidth, RefHeight));
        }

        [Test] public void Landscape_FullScreen_IsCenteredWithIntegerZoom()
        {
            // Mac の全画面（1512×982）：縦は 982/480=2、横は 1512/270=5 → 2 倍。540×960 を真ん中に
            AssertRect(new Rect(486, 11, 540, 960), BoardViewport.Calculate(1512, 982, RefWidth, RefHeight));
            // Retina の全画面（3456×2234）：2234/480=4 → 4 倍
            AssertRect(new Rect(1188, 157, 1080, 1920), BoardViewport.Calculate(3456, 2234, RefWidth, RefHeight));
            // 1920×1080：1080/480=2 → 2 倍
            AssertRect(new Rect(690, 60, 540, 960), BoardViewport.Calculate(1920, 1080, RefWidth, RefHeight));
        }

        [Test] public void TallScreen_ZoomFollowsTheWidth()
        {
            // 横 600/270=2、縦 2000/480=4 → 2 倍。上下に帯
            AssertRect(new Rect(30, 520, 540, 960), BoardViewport.Calculate(600, 2000, RefWidth, RefHeight));
        }

        [Test] public void ScreenSmallerThanTheReference_UsesZoomOne()
        {
            AssertRect(new Rect(-35, -40, 270, 480), BoardViewport.Calculate(200, 400, RefWidth, RefHeight));
        }

        [Test] public void OddRemainder_RoundsTheOffsetDown()
        {
            // 余り 541-270=271 → 135（Pixel Perfect Camera と同じく整数の割り算）
            AssertRect(new Rect(135, 0, 270, 480), BoardViewport.Calculate(541, 480, RefWidth, RefHeight));
        }

        [Test] public void NonPositiveReference_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardViewport.Calculate(540, 960, 0, RefHeight));
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardViewport.Calculate(540, 960, RefWidth, -1));
        }
    }
}
