using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Game;

namespace PictoArcher.Tests.EditMode
{
    public class AudioRequestsTests
    {
        [Test] public void DrainSounds_ReturnsInOrder_AndEmpties()
        {
            var requests = new AudioRequests();
            requests.Play(SoundId.ShotGun);
            requests.Play(SoundId.EnemyHit);
            var drained = new List<SoundId>();
            requests.DrainSounds(drained);
            CollectionAssert.AreEqual(new[] { SoundId.ShotGun, SoundId.EnemyHit }, drained);

            drained.Clear();
            requests.DrainSounds(drained);
            Assert.IsEmpty(drained, "取り出したら空になる");
        }

        [Test] public void Clicked_PlaysButtonOnlyWhenTrue()
        {
            var requests = new AudioRequests();
            Assert.IsFalse(requests.Clicked(false));
            Assert.IsTrue(requests.Clicked(true));
            var drained = new List<SoundId>();
            requests.DrainSounds(drained);
            CollectionAssert.AreEqual(new[] { SoundId.Button }, drained, "押されたときだけ鳴らす");
        }

        [Test] public void TakeMusic_NothingRequested_ReturnsFalse()
            => Assert.IsFalse(new AudioRequests().TryTakeMusic(out _, out _));

        [Test] public void TakeMusic_LastRequestWins()
        {
            var requests = new AudioRequests();
            requests.PlayHomeMusic();
            requests.PlayBattleMusic(23);
            Assert.IsTrue(requests.TryTakeMusic(out var cue, out int wave));
            Assert.AreEqual(MusicCue.Battle, cue);
            Assert.AreEqual(23, wave);
            Assert.IsFalse(requests.TryTakeMusic(out _, out _), "取り出したら空になる");
        }

        [Test] public void StopMusic_RequestsSilence()
        {
            var requests = new AudioRequests();
            requests.PlayHomeMusic();
            requests.StopMusic();
            Assert.IsTrue(requests.TryTakeMusic(out var cue, out _));
            Assert.AreEqual(MusicCue.Silence, cue);
        }

        [Test] public void Clear_DropsEverything()
        {
            var requests = new AudioRequests();
            requests.Play(SoundId.Button);
            requests.PlayHomeMusic();
            requests.Clear();
            var drained = new List<SoundId>();
            requests.DrainSounds(drained);
            Assert.IsEmpty(drained);
            Assert.IsFalse(requests.TryTakeMusic(out _, out _));
        }
    }
}
