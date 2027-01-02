using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class SaveDataTests
    {
        [Test] public void Empty_HasNoRecordNoCoins_AndNoWeapon()
        {
            var data = SaveData.Empty();
            Assert.AreEqual(0, data.BestWave);
            Assert.IsFalse(data.HasCleared);
            Assert.AreEqual(0f, data.BestClearSeconds);
            Assert.AreEqual(0, data.Coins);
            Assert.AreEqual(string.Empty, data.Weapon);
        }

        [Test] public void Ctor_KeepsValidValues()
        {
            var data = new SaveData(50, true, 812.5f, 340, "Laser");
            Assert.AreEqual(50, data.BestWave);
            Assert.IsTrue(data.HasCleared);
            Assert.AreEqual(812.5f, data.BestClearSeconds);
            Assert.AreEqual(340, data.Coins);
            Assert.AreEqual("Laser", data.Weapon);
        }

        [Test] public void Control_DefaultsToFingerFollow_AndUnknownNumberFallsBack()
        {
            Assert.AreEqual(ControlMode.FingerFollow, SaveData.Empty().Control);
            Assert.AreEqual(ControlMode.Pad, new SaveData(0, false, 0f, 0, "Gun", control: ControlMode.Pad).Control);
            Assert.AreEqual(ControlMode.FingerFollow, new SaveData(0, false, 0f, 0, "Gun", control: (ControlMode)7).Control);
        }

        [TestCase(-3, 0)]
        [TestCase(51, 50)]
        [TestCase(9999, 50)]
        public void Ctor_NotCleared_ClampsWaveToTheLastWave(int saved, int expected)
            => Assert.AreEqual(expected, new SaveData(saved, false, 0f, 0, "Gun").BestWave);

        [Test] public void Ctor_ClearedEndlessWave_IsKept()
            => Assert.AreEqual(63, new SaveData(63, true, 600f, 0, "Gun").BestWave);

        [Test] public void EndlessWave_RoundTripsThroughTheRecord()
        {
            var record = new BestRecord();
            record.Submit(50, true, 640f);
            record.Submit(63, true, 640f);
            var back = SaveData.From(record, 0, "Gun").ToRecord();
            Assert.AreEqual(63, back.BestWave);
            Assert.IsTrue(back.HasCleared);
            Assert.AreEqual(640f, back.BestClearSeconds);
        }

        [Test] public void EndlessRanking_RoundTrips()
        {
            var ranking = new[] { new RankingEntry(63, true, 640f, "Gun") };
            var data = new SaveData(63, true, 640f, 0, "Gun", false, ranking);
            Assert.AreEqual(63, data.ToRanking()[0].ReachedWave);
            Assert.AreEqual("63", RankingLine.From(1, data.Ranking[0]).WaveText);
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Ctor_BrokenClearTime_DropsTheClear(float seconds)
        {
            var data = new SaveData(50, true, seconds, 0, "Gun");
            Assert.IsFalse(data.HasCleared);
            Assert.AreEqual(0f, data.BestClearSeconds);
        }

        [Test] public void Ctor_Cleared_MeansTheLastWaveWasReached()
            => Assert.AreEqual(50, new SaveData(7, true, 600f, 0, "Gun").BestWave);

        [Test] public void Ctor_NotCleared_ZeroesTheTime()
            => Assert.AreEqual(0f, new SaveData(12, false, 300f, 0, "Gun").BestClearSeconds);

        [Test] public void Ctor_NegativeCoins_BecomeZero()
            => Assert.AreEqual(0, new SaveData(0, false, 0f, -20, "Gun").Coins);

        [Test] public void Ctor_NullWeapon_BecomesEmpty()
            => Assert.AreEqual(string.Empty, new SaveData(0, false, 0f, 0, null).Weapon);

        [Test] public void ToRecord_And_From_RoundTrip()
        {
            var record = new BestRecord();
            record.Submit(50, true, 640f);
            var data = SaveData.From(record, 75, "Launcher");
            var back = data.ToRecord();
            Assert.AreEqual(50, back.BestWave);
            Assert.IsTrue(back.HasCleared);
            Assert.AreEqual(640f, back.BestClearSeconds);
            Assert.AreEqual(75, data.Coins);
            Assert.AreEqual("Launcher", data.Weapon);
        }

        [Test] public void From_NullRecord_Throws()
            => Assert.Throws<System.ArgumentNullException>(() => SaveData.From(null, 0, "Gun"));

        [Test] public void TutorialDone_IsFalseByDefault_AndKeptWhenGiven()
        {
            Assert.IsFalse(SaveData.Empty().TutorialDone);
            Assert.IsFalse(new SaveData(3, false, 0f, 0, "Gun").TutorialDone);
            Assert.IsTrue(new SaveData(0, false, 0f, 0, "Gun", true).TutorialDone);
            Assert.IsTrue(SaveData.From(new BestRecord(), 0, "Gun", true).TutorialDone);
        }
        [Test] public void Empty_HasNoRankingZeroStats_AndFullVolume()
        {
            var data = SaveData.Empty();
            Assert.AreEqual(0, data.Ranking.Count);
            Assert.AreEqual(0, data.Stats.Plays);
            Assert.AreEqual(VolumeSettings.Full(), data.Volume);
        }

        [Test] public void Ctor_KeepsRankingStatsAndVolume()
        {
            var ranking = new[] { new RankingEntry(12, false, 300f, "Gun"), new RankingEntry(50, true, 900f, "Laser") };
            var data = new SaveData(50, true, 900f, 0, "Gun", true, ranking, new PlayStats(4, 1, 250, 2000f), new VolumeSettings(3, 8));
            Assert.AreEqual(2, data.Ranking.Count);
            Assert.IsTrue(data.Ranking[0].Cleared, "並べ直して入れる");
            Assert.AreEqual(4, data.Stats.Plays);
            Assert.AreEqual(250, data.Stats.Kills);
            Assert.AreEqual(3, data.Volume.MusicStep);
            Assert.AreEqual(8, data.Volume.EffectsStep);
        }

        [Test] public void Ctor_CopiesTheRanking()
        {
            var ranking = new[] { new RankingEntry(12, false, 300f, "Gun") };
            var data = new SaveData(12, false, 0f, 0, "Gun", false, ranking);
            ranking[0] = new RankingEntry(1, false, 0f, "Gun");
            Assert.AreEqual(12, data.Ranking[0].ReachedWave);
        }

        [Test] public void From_TakesTheTable()
        {
            var table = new RankingTable();
            table.Add(new RankingEntry(7, false, 100f, "Gun"));
            var data = SaveData.From(new BestRecord(7, false, 0f), 0, "Gun", false, table, PlayStats.Zero().Add(false, 3, 100f), new VolumeSettings(1, 2));
            Assert.AreEqual(1, data.Ranking.Count);
            Assert.AreEqual(1, data.Stats.Plays);
            Assert.AreEqual(1, data.Volume.MusicStep);
        }

        [Test] public void ToRanking_IsANewTable()
        {
            var data = new SaveData(7, false, 0f, 0, "Gun", false, new[] { new RankingEntry(7, false, 100f, "Gun") });
            var table = data.ToRanking();
            table.Add(new RankingEntry(9, false, 1f, "Gun"));
            Assert.AreEqual(1, data.Ranking.Count);
            Assert.AreEqual(2, table.Count);
        }
    }
}
