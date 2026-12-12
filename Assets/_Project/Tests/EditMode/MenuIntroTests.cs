using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class MenuIntroTests
    {
        // 黒い板は 0.4 秒で消える。0.1 秒待ってから、0.5 秒かけて上がる。2つ目からは 0.1 秒ずつ遅れる
        static MenuIntro Make() => new MenuIntro(0.4f, 0.1f, 0.5f, 0.1f);

        [Test] public void AtTheStart_CoverIsFullAndNothingHasRisen()
        {
            var intro = Make();
            Assert.AreEqual(1f, intro.CoverAlpha);
            Assert.AreEqual(0f, intro.Rise(0));
            Assert.IsFalse(intro.IsFinished(2));
        }

        [Test] public void Cover_FadesStraightToZero()
        {
            var intro = Make();
            intro.Tick(0.2f);
            Assert.AreEqual(0.5f, intro.CoverAlpha, 1e-5f);
            intro.Tick(0.3f);
            Assert.AreEqual(0f, intro.CoverAlpha);
        }

        [Test] public void Rise_EasesOutAndWaitsForItsTurn()
        {
            var intro = Make();
            intro.Tick(0.1f);
            Assert.AreEqual(0f, intro.Rise(0), 1e-5f, "待ち時間の間は上がらない");
            intro.Tick(0.25f);
            Assert.AreEqual(0.875f, intro.Rise(0), 1e-4f, "半分の時間で 1-(1/2)^3。はじめが速く、終わりがゆっくり");
            Assert.AreEqual(1f - 0.7f * 0.7f * 0.7f, intro.Rise(1), 1e-4f, "2つ目は 0.1 秒遅れる");
            intro.Tick(1f);
            Assert.AreEqual(1f, intro.Rise(0));
            Assert.AreEqual(1f, intro.Rise(1));
        }

        [Test] public void IsFinished_WhenCoverIsGoneAndTheLastOneHasRisen()
        {
            var intro = Make();
            intro.Tick(0.65f);
            Assert.IsTrue(intro.IsFinished(1), "1つなら 0.1+0.5 秒で終わる");
            Assert.IsFalse(intro.IsFinished(3), "3つ目は 0.3+0.5 秒まで終わらない");
            intro.Tick(0.2f);
            Assert.IsTrue(intro.IsFinished(3));
            Assert.IsTrue(new MenuIntro(0f, 0f, 0f, 0f).IsFinished(0), "時間が全部 0 ならすぐ終わり");
        }

        [Test] public void ZeroRiseSeconds_JumpsWhenItsTurnComes()
        {
            var intro = new MenuIntro(0.4f, 0.1f, 0f, 0.1f);
            intro.Tick(0.15f);
            Assert.AreEqual(1f, intro.Rise(0));
            Assert.AreEqual(0f, intro.Rise(1));
        }

        [Test] public void VeryLongTimes_StillFinish()
        {
            // 設定で選べる長い秒数（1時間を超える）でも、時間がたてば幕が消えて終わる
            var intro = new MenuIntro(3601f, 3600f, 2f, 1f);
            intro.Tick(3600.5f);
            Assert.Greater(intro.CoverAlpha, 0f, "まだ消えきっていない");
            intro.Tick(5f);
            Assert.AreEqual(0f, intro.CoverAlpha, "3601 秒たてば消える");
            Assert.IsTrue(intro.IsFinished(3), "3600+1×2+2 秒で3つとも出きる");
        }
    }
}
