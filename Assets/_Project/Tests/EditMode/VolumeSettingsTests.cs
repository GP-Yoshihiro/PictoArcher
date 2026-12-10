using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class VolumeSettingsTests
    {
        [Test] public void Full_IsTheTopStep()
        {
            var volume = VolumeSettings.Full();
            Assert.AreEqual(VolumeSettings.Steps, volume.MusicStep);
            Assert.AreEqual(VolumeSettings.Steps, volume.EffectsStep);
            Assert.AreEqual(1f, volume.Music);
            Assert.AreEqual(1f, volume.Effects);
        }

        [Test] public void Volume_IsTheStepOverTheSteps()
        {
            var volume = new VolumeSettings(3, 7);
            Assert.AreEqual(0.3f, volume.Music, 1e-5f);
            Assert.AreEqual(0.7f, volume.Effects, 1e-5f);
        }

        [TestCase(-2, 0)]
        [TestCase(15, VolumeSettings.Steps)]
        public void Ctor_ClampsTheStep(int step, int expected)
        {
            var volume = new VolumeSettings(step, step);
            Assert.AreEqual(expected, volume.MusicStep);
            Assert.AreEqual(expected, volume.EffectsStep);
        }

        [Test] public void WithMusic_ChangesOnlyTheMusic()
        {
            var volume = new VolumeSettings(5, 5).WithMusic(6);
            Assert.AreEqual(6, volume.MusicStep);
            Assert.AreEqual(5, volume.EffectsStep);
        }

        [Test] public void WithEffects_ClampsAtTheEnds()
        {
            Assert.AreEqual(0, new VolumeSettings(5, 0).WithEffects(-1).EffectsStep);
            Assert.AreEqual(VolumeSettings.Steps, new VolumeSettings(5, VolumeSettings.Steps).WithEffects(VolumeSettings.Steps + 1).EffectsStep);
        }

        [Test] public void Equals_SameSteps() => Assert.IsTrue(new VolumeSettings(2, 3).Equals(new VolumeSettings(2, 3)));
    }
}
