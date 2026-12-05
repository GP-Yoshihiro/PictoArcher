using System;
using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class CrossfadeTests
    {
        [Test] public void BeforeStart_IncomingIsFull()
        {
            var fade = new Crossfade();
            Assert.AreEqual(1f, fade.IncomingVolume);
            Assert.AreEqual(0f, fade.OutgoingVolume);
            Assert.IsFalse(fade.IsFading);
        }

        [Test] public void Start_SwapsVolumesOverTheSeconds()
        {
            var fade = new Crossfade();
            fade.Start(2f);
            Assert.AreEqual(0f, fade.IncomingVolume, "入りはじめは無音");
            Assert.AreEqual(1f, fade.OutgoingVolume, "出ていく曲はまだ元の大きさ");
            Assert.IsTrue(fade.IsFading);
            fade.Tick(1f);
            Assert.AreEqual(0.5f, fade.IncomingVolume, 1e-5f, "半分で半分");
            Assert.AreEqual(0.5f, fade.OutgoingVolume, 1e-5f);
            fade.Tick(5f);
            Assert.AreEqual(1f, fade.IncomingVolume, "入れ替わり終わる");
            Assert.AreEqual(0f, fade.OutgoingVolume);
            Assert.IsFalse(fade.IsFading);
        }

        [Test] public void ZeroSeconds_SwapsAtOnce()
        {
            var fade = new Crossfade();
            fade.Start(0f);
            Assert.AreEqual(1f, fade.IncomingVolume);
            Assert.IsFalse(fade.IsFading);
        }

        [Test] public void Start_DuringFade_BeginsAgain()
        {
            var fade = new Crossfade();
            fade.Start(2f);
            fade.Tick(1.5f);
            fade.Start(2f);
            Assert.AreEqual(0f, fade.IncomingVolume);
        }

        [Test] public void NegativeSeconds_Throws()
            => Assert.Throws<ArgumentOutOfRangeException>(() => new Crossfade().Start(-1f));
    }
}
