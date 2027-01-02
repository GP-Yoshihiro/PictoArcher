using System.IO;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace PictoArcher.Tests.EditMode
{
    public class JsonFileSaveStoreTests
    {
        string _folder;
        string _path;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "PictoArcherSaveTests_" + System.Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_folder, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test] public void Load_WithoutFile_IsEmpty()
        {
            var data = new JsonFileSaveStore(_path).Load();
            Assert.AreEqual(0, data.BestWave);
            Assert.AreEqual(string.Empty, data.Weapon);
            Assert.IsFalse(File.Exists(_path), "読むだけではファイルを作らない");
        }

        [Test] public void Save_ThenLoad_InANewStore_RoundTrips()
        {
            new JsonFileSaveStore(_path).Save(new SaveData(50, true, 777.25f, 1234, "Launcher"));
            var data = new JsonFileSaveStore(_path).Load();
            Assert.AreEqual(50, data.BestWave);
            Assert.IsTrue(data.HasCleared);
            Assert.AreEqual(777.25f, data.BestClearSeconds);
            Assert.AreEqual(1234, data.Coins);
            Assert.AreEqual("Launcher", data.Weapon);
        }

        [Test] public void Save_Twice_OverwritesAndLeavesNoTempFile()
        {
            var store = new JsonFileSaveStore(_path);
            store.Save(new SaveData(3, false, 0f, 1, "Gun"));
            store.Save(new SaveData(8, false, 0f, 2, "Laser"));
            var data = store.Load();
            Assert.AreEqual(8, data.BestWave);
            Assert.AreEqual("Laser", data.Weapon);
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test] public void Save_WritesTheVersion()
        {
            new JsonFileSaveStore(_path).Save(SaveData.Empty());
            var file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(_path));
            Assert.AreEqual(SaveFile.CurrentVersion, file.Version);
        }

        [TestCase("{ this is not json")]
        [TestCase("")]
        public void Load_BrokenFile_IsEmpty_AndKeepsACopy(string broken)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, broken);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("壊れていた"));
            var data = new JsonFileSaveStore(_path).Load();
            Assert.AreEqual(0, data.BestWave);
            Assert.AreEqual(broken, File.ReadAllText(_path + ".broken"));
        }

        [Test] public void Load_OutOfRangeValues_AreFixed()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, "{\"_version\":1,\"_bestWave\":999,\"_hasCleared\":true,\"_bestClearSeconds\":-5,\"_coins\":-3,\"_weapon\":\"Laser\"}");
            var data = new JsonFileSaveStore(_path).Load();
            Assert.AreEqual(WaveLayout.TotalWaves, data.BestWave);
            Assert.IsFalse(data.HasCleared);
            Assert.AreEqual(0, data.Coins);
            Assert.AreEqual("Laser", data.Weapon);
        }

        [Test] public void Ctor_EmptyPath_Throws()
            => Assert.Throws<System.ArgumentException>(() => new JsonFileSaveStore(""));

        [Test] public void TutorialDone_RoundTrips()
        {
            new JsonFileSaveStore(_path).Save(new SaveData(0, false, 0f, 0, "Gun", true));
            Assert.IsTrue(new JsonFileSaveStore(_path).Load().TutorialDone);
        }

        [Test] public void Load_Version1_WithProgress_CountsTheTutorialAsDone()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, "{\"_version\":1,\"_bestWave\":4,\"_hasCleared\":false,\"_bestClearSeconds\":0,\"_coins\":0,\"_weapon\":\"Gun\"}");
            Assert.IsTrue(new JsonFileSaveStore(_path).Load().TutorialDone);
        }

        [Test] public void Load_Version1_WithoutProgress_StillShowsTheTutorial()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, "{\"_version\":1,\"_bestWave\":0,\"_hasCleared\":false,\"_bestClearSeconds\":0,\"_coins\":5,\"_weapon\":\"Gun\"}");
            Assert.IsFalse(new JsonFileSaveStore(_path).Load().TutorialDone);
        }
        [Test] public void RankingStatsAndVolume_RoundTrip()
        {
            var ranking = new[] { new RankingEntry(50, true, 812f, "Laser"), new RankingEntry(30, false, 500f, "Gun") };
            new JsonFileSaveStore(_path).Save(new SaveData(50, true, 812f, 0, "Gun", true, ranking, new PlayStats(6, 1, 900, 4000f), new VolumeSettings(2, 9)));
            var data = new JsonFileSaveStore(_path).Load();
            Assert.AreEqual(2, data.Ranking.Count);
            Assert.AreEqual(812f, data.Ranking[0].Seconds);
            Assert.AreEqual("Laser", data.Ranking[0].Weapon);
            Assert.AreEqual(30, data.Ranking[1].ReachedWave);
            Assert.AreEqual(6, data.Stats.Plays);
            Assert.AreEqual(1, data.Stats.Clears);
            Assert.AreEqual(900, data.Stats.Kills);
            Assert.AreEqual(4000f, data.Stats.PlaySeconds);
            Assert.AreEqual(2, data.Volume.MusicStep);
            Assert.AreEqual(9, data.Volume.EffectsStep);
        }

        [Test] public void Load_Version2_BuildsTheRankingFromTheBest_AndStartsTheRest()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, "{\"_version\":2,\"_bestWave\":50,\"_hasCleared\":true,\"_bestClearSeconds\":700,\"_coins\":9,\"_weapon\":\"Laser\",\"_tutorialDone\":true}");
            var data = new JsonFileSaveStore(_path).Load();
            Assert.AreEqual(1, data.Ranking.Count);
            Assert.IsTrue(data.Ranking[0].Cleared);
            Assert.AreEqual(700f, data.Ranking[0].Seconds);
            Assert.AreEqual(string.Empty, data.Ranking[0].Weapon, "そのときの武器はわからない");
            Assert.AreEqual(0, data.Stats.Plays);
            Assert.AreEqual(VolumeSettings.Full(), data.Volume);
        }

        [Test] public void Load_Version2_NotCleared_RanksBelowANewRunOnTheSameWave()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, "{\"_version\":2,\"_bestWave\":12,\"_hasCleared\":false,\"_bestClearSeconds\":0,\"_coins\":0,\"_weapon\":\"Gun\",\"_tutorialDone\":true}");
            var ranking = new JsonFileSaveStore(_path).Load().ToRanking();
            Assert.AreEqual(12, ranking[0].ReachedWave);
            Assert.AreEqual(1, ranking.Add(new RankingEntry(12, false, 400f, "Gun")), "時間のわからない古い記録より、同じウェーブの新しい記録が上");
        }

        [Test] public void Load_Version2_WithoutProgress_HasNoRanking()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, "{\"_version\":2,\"_bestWave\":0,\"_hasCleared\":false,\"_bestClearSeconds\":0,\"_coins\":0,\"_weapon\":\"Gun\",\"_tutorialDone\":false}");
            Assert.AreEqual(0, new JsonFileSaveStore(_path).Load().Ranking.Count);
        }

        [Test] public void Load_BrokenVolume_IsClamped()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_path, "{\"_version\":3,\"_musicStep\":-4,\"_effectsStep\":99}");
            var data = new JsonFileSaveStore(_path).Load();
            Assert.AreEqual(0, data.Volume.MusicStep);
            Assert.AreEqual(VolumeSettings.Steps, data.Volume.EffectsStep);
        }

        [Test] public void Control_RoundTrips()
        {
            new JsonFileSaveStore(_path).Save(new SaveData(0, false, 0f, 0, "Gun", control: ControlMode.Pad));
            Assert.AreEqual(ControlMode.Pad, new JsonFileSaveStore(_path).Load().Control);
        }

        [Test] public void Load_Version3_KeepsRankingAndVolume_AndStartsWithFingerFollow()
        {
            var ranking = new[] { new RankingEntry(30, false, 500f, "Gun") };
            new JsonFileSaveStore(_path).Save(new SaveData(30, false, 0f, 7, "Laser", true, ranking, new PlayStats(6, 0, 900, 4000f), new VolumeSettings(2, 9), ControlMode.Pad));
            // 版3 のファイルには _control がない
            string json = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(_path), "\"_control\":\\s*1", "\"_old\":1")
                .Replace("\"_version\": " + SaveFile.CurrentVersion, "\"_version\": 3").Replace("\"_version\":" + SaveFile.CurrentVersion, "\"_version\":3");
            StringAssert.DoesNotContain("_control", json);
            Assert.AreEqual(3, JsonUtility.FromJson<SaveFile>(json).Version);
            File.WriteAllText(_path, json);
            var data = new JsonFileSaveStore(_path).Load();
            Assert.AreEqual(ControlMode.FingerFollow, data.Control);
            Assert.AreEqual(30, data.Ranking[0].ReachedWave);
            Assert.AreEqual(6, data.Stats.Plays);
            Assert.AreEqual(2, data.Volume.MusicStep);
            Assert.AreEqual(7, data.Coins);
            Assert.AreEqual("Laser", data.Weapon);
        }

        [Test] public void DefaultPath_WithoutEditorFolder_IsThePersistentPath()
            => WithEditorFolder(null, () => Assert.AreEqual(Path.Combine(Application.persistentDataPath, "save.json"), JsonFileSaveStore.DefaultPath()));

        [Test] public void DefaultPath_WithEditorFolder_IsInThatFolder()
            => WithEditorFolder(_folder, () => Assert.AreEqual(_path, JsonFileSaveStore.DefaultPath()));

        static void WithEditorFolder(string folder, System.Action check)
        {
            var before = System.Environment.GetEnvironmentVariable(JsonFileSaveStore.EditorFolderVariable);
            System.Environment.SetEnvironmentVariable(JsonFileSaveStore.EditorFolderVariable, folder);
            try
            {
                check();
            }
            finally
            {
                System.Environment.SetEnvironmentVariable(JsonFileSaveStore.EditorFolderVariable, before);
            }
        }
    }
}
