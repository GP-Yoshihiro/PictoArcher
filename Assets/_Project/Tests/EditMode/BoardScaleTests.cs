using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class BoardScaleTests
    {
        [Test]
        public void BeforeFit_IsZero() =>
            Assert.AreEqual(0f, new BoardScale().WorldUnitsPerPixel);

        // 540×960 のウィンドウ：盤面 30 ユニットが 960 ピクセル
        [Test]
        public void Window_Is32PixelsPerUnit()
        {
            var scale = new BoardScale();
            scale.Fit(960f, 30f);
            Assert.AreEqual(1f / 32f, scale.WorldUnitsPerPixel, 1e-6f);
        }

        // 全画面（1920×1080 の画面で盤面は 480×2=960 ピクセル、左右は黒い帯）でも盤面の高さで決まる
        [Test]
        public void Refit_FollowsTheBoardHeight()
        {
            var scale = new BoardScale();
            scale.Fit(960f, 30f);
            scale.Fit(1920f, 30f);
            Assert.AreEqual(1f / 64f, scale.WorldUnitsPerPixel, 1e-6f);
        }

        [Test]
        public void NoBoard_IsZero()
        {
            var scale = new BoardScale();
            scale.Fit(0f, 30f);
            Assert.AreEqual(0f, scale.WorldUnitsPerPixel);
        }
    }
}
