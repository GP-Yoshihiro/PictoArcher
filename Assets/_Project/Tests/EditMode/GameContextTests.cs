using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;

namespace PictoArcher.Tests.EditMode
{
    public class GameContextTests
    {
        sealed class MemoryStore : ISaveStore
        {
            public SaveData Saved;
            public int SaveCount;
            public SaveData Load() => Saved ?? SaveData.Empty();
            public void Save(SaveData data) { Saved = data; SaveCount++; }
        }

        static (SceneFlow<SceneId, OverlayId> flow, GameContext context) Running(SaveData saved = null, ISaveStore store = null)
        {
            var flow = new SceneFlow<SceneId, OverlayId>();
            var context = new GameContext(flow, new GameClock(), saved ?? SaveData.Empty(), store);
            flow.EnterRunning();
            return (flow, context);
        }

        [Test] public void Weapon_StartsAsGun_AndChangesWhenSelected()
        {
            var (_, context) = Running();
            Assert.AreEqual(WeaponId.Gun, context.Weapon);
            context.SelectWeapon(WeaponId.Launcher);
            Assert.AreEqual(WeaponId.Launcher, context.Weapon);
        }

        [Test] public void RequestScene_ForwardsToFlow()
        {
            var (flow, context) = Running();
            Assert.IsTrue(context.RequestScene(SceneId.Home));
            Assert.IsTrue(flow.TryBegin(out var request));
            Assert.AreEqual(SceneRequestKind.Change, request.Kind);
            Assert.AreEqual(SceneId.Home, request.Scene);
        }

        [Test] public void OpenOverlay_ForwardsToFlow()
        {
            var (flow, context) = Running();
            Assert.IsTrue(context.OpenOverlay(OverlayId.Pause));
            Assert.IsTrue(flow.TryBegin(out var request));
            Assert.AreEqual(SceneRequestKind.OpenOverlay, request.Kind);
            Assert.AreEqual(OverlayId.Pause, request.Overlay);
        }

        [Test] public void CloseOverlay_ForwardsResult()
        {
            var (flow, context) = Running();
            context.OpenOverlay(OverlayId.Pause);
            flow.TryBegin(out _);
            flow.EnterRunning();
            Assert.IsTrue(context.CloseOverlay(3));
            Assert.IsTrue(flow.TryBegin(out var request));
            Assert.AreEqual(SceneRequestKind.CloseOverlay, request.Kind);
            Assert.AreEqual(OverlayId.Pause, request.Overlay);
            Assert.AreEqual(3, request.Result);
        }

        [Test] public void CloseOverlay_WithoutOverlay_ReturnsFalse() =>
            Assert.IsFalse(Running().context.CloseOverlay());

        [Test] public void FinishRun_RequestsResult_AndRecords()
        {
            var (flow, context) = Running();
            var result = new RunResult(RunOutcome.Cleared, 50, 1500f, 12, WeaponId.Gun, null);
            Assert.IsTrue(context.FinishRun(result));
            Assert.IsTrue(flow.TryBegin(out var request));
            Assert.AreEqual(SceneRequestKind.Change, request.Kind);
            Assert.AreEqual(SceneId.Result, request.Scene);
            Assert.AreSame(result, context.LastRun);
            Assert.IsTrue(context.Records.HasCleared);
            Assert.AreEqual(1500f, context.Records.BestClearSeconds);
        }

        [Test] public void FinishRun_SecondInSameFrame_IsRejectedAndNotRecorded()
        {
            var (_, context) = Running();
            Assert.IsTrue(context.FinishRun(new RunResult(RunOutcome.Died, 23, 0f, 0, WeaponId.Gun, null)));
            Assert.IsFalse(context.FinishRun(new RunResult(RunOutcome.Died, 40, 0f, 0, WeaponId.Gun, null)));
            Assert.AreEqual(23, context.LastRun.ReachedWave);
            Assert.AreEqual(23, context.Records.BestWave);
        }

        [Test] public void LastRun_IsNullBeforeAnyRun() => Assert.IsNull(Running().context.LastRun);

        [Test] public void Ctor_StartsFromTheSave()
        {
            var (_, context) = Running(new SaveData(31, false, 0f, 120, "Laser"));
            Assert.AreEqual(31, context.Records.BestWave);
            Assert.AreEqual(120, context.Coins);
            Assert.AreEqual(WeaponId.Laser, context.Weapon);
        }

        [TestCase("")]
        [TestCase("Sword")]
        [TestCase("laser")]
        [TestCase("99")]
        public void Ctor_UnknownWeaponName_FallsBackToGun(string name)
            => Assert.AreEqual(WeaponId.Gun, Running(new SaveData(0, false, 0f, 0, name)).context.Weapon);

        [Test] public void SelectWeapon_SavesOnlyWhenItChanges()
        {
            var store = new MemoryStore();
            var (_, context) = Running(store: store);
            context.SelectWeapon(WeaponId.Gun);
            Assert.AreEqual(0, store.SaveCount, "同じ武器なら保存しない");
            context.SelectWeapon(WeaponId.Launcher);
            Assert.AreEqual(1, store.SaveCount);
            Assert.AreEqual("Launcher", store.Saved.Weapon);
        }

        [Test] public void FinishRun_AddsCoins_AndSavesTheRecord()
        {
            var store = new MemoryStore();
            var (_, context) = Running(new SaveData(10, false, 0f, 30, "Gun"), store);
            Assert.IsTrue(context.FinishRun(new RunResult(RunOutcome.Died, 23, 0f, 12, WeaponId.Gun, null)));
            Assert.AreEqual(42, context.Coins);
            Assert.AreEqual(1, store.SaveCount);
            Assert.AreEqual(23, store.Saved.BestWave);
            Assert.AreEqual(42, store.Saved.Coins);
        }

        [Test] public void FinishRun_Rejected_DoesNotSave()
        {
            var store = new MemoryStore();
            var (_, context) = Running(store: store);
            context.FinishRun(new RunResult(RunOutcome.Died, 3, 0f, 5, WeaponId.Gun, null));
            context.FinishRun(new RunResult(RunOutcome.Died, 9, 0f, 5, WeaponId.Gun, null));
            Assert.AreEqual(1, store.SaveCount);
            Assert.AreEqual(5, context.Coins);
        }

        [Test] public void FinishRun_CoinsStopAtIntMax()
        {
            var (_, context) = Running(new SaveData(0, false, 0f, int.MaxValue - 1, "Gun"));
            context.FinishRun(new RunResult(RunOutcome.Died, 1, 0f, 10, WeaponId.Gun, null));
            Assert.AreEqual(int.MaxValue, context.Coins);
        }

        [Test] public void RestartFromTheSameStore_KeepsWeaponAndRecord()
        {
            var store = new MemoryStore();
            var (_, first) = Running(store: store);
            first.SelectWeapon(WeaponId.Laser);
            first.FinishRun(new RunResult(RunOutcome.Died, 17, 0f, 8, WeaponId.Laser, null));

            var (_, second) = Running(store.Load(), store);
            Assert.AreEqual(WeaponId.Laser, second.Weapon);
            Assert.AreEqual(17, second.Records.BestWave);
            Assert.AreEqual(8, second.Coins);
        }

        [Test] public void CompleteTutorial_MarksItDone_AndSavesOnce()
        {
            var store = new MemoryStore();
            var (_, context) = Running(store: store);
            Assert.IsFalse(context.TutorialDone);
            context.CompleteTutorial();
            context.CompleteTutorial();
            Assert.IsTrue(context.TutorialDone);
            Assert.AreEqual(1, store.SaveCount);
            Assert.IsTrue(store.Saved.TutorialDone);
        }

        [Test] public void TutorialDone_IsReadFromTheSave_AndKeptByOtherSaves()
        {
            var store = new MemoryStore();
            var (_, context) = Running(new SaveData(0, false, 0f, 0, "Gun", true), store);
            Assert.IsTrue(context.TutorialDone);
            context.SelectWeapon(WeaponId.Laser);
            Assert.IsTrue(store.Saved.TutorialDone);
        }
        [Test] public void FinishRun_AddsToTheRanking_AndKeepsTheRank()
        {
            var store = new MemoryStore();
            var (flow, context) = Running(store: store);
            Assert.AreEqual(-1, context.LastRank);
            context.FinishRun(new RunResult(RunOutcome.Died, 9, 200f, 0, WeaponId.Laser, null, 30));
            Assert.AreEqual(1, context.LastRank);
            Assert.AreEqual(1, context.Ranking.Count);
            Assert.AreEqual("Laser", context.Ranking[0].Weapon);
            Assert.AreEqual(1, store.Saved.Ranking.Count);
        }

        [Test] public void FinishRun_InTheTutorial_CountsInTheStatsButNotInTheRanking()
        {
            var (_, context) = Running();
            context.FinishRun(new RunResult(RunOutcome.Died, 0, 30f, 0, WeaponId.Gun, null));
            Assert.AreEqual(-1, context.LastRank);
            Assert.AreEqual(0, context.Ranking.Count);
            Assert.AreEqual(1, context.Stats.Plays);
        }

        [Test] public void FinishRun_LowerThanTheTop_GetsItsRank()
        {
            var ranking = new[] { new RankingEntry(20, false, 100f, "Gun") };
            var (_, context) = Running(new SaveData(20, false, 0f, 0, "Gun", true, ranking));
            context.FinishRun(new RunResult(RunOutcome.Died, 5, 50f, 0, WeaponId.Gun, null));
            Assert.AreEqual(2, context.LastRank);
        }

        [Test] public void RecordFinalClear_SavesTheClearAndItsTime_BeforeTheRunEnds()
        {
            var store = new MemoryStore();
            var (_, context) = Running(new SaveData(37, false, 0f, 5, "Gun"), store);
            context.RecordFinalClear(1425.4f);
            Assert.AreEqual(1, store.SaveCount);
            Assert.IsTrue(store.Saved.HasCleared);
            Assert.AreEqual(1425.4f, store.Saved.BestClearSeconds);
            Assert.AreEqual(WaveLayout.TotalWaves, store.Saved.BestWave);
            // 順位・統計・コインはプレイが終わるとき（FinishRun）だけ
            Assert.AreEqual(0, context.Ranking.Count);
            Assert.AreEqual(0, context.Stats.Plays);
            Assert.AreEqual(5, context.Coins);
            Assert.IsNull(context.LastRun);
        }

        [Test] public void RecordFinalClear_ThenTheAppStops_KeepsTheClearOnTheNextStart()
        {
            var store = new MemoryStore();
            var (_, first) = Running(store: store);
            first.RecordFinalClear(1425.4f);
            // エンドレスの途中で落ちた（FinishRun は呼ばれない）

            var (_, second) = Running(store.Load(), store);
            Assert.IsTrue(second.Records.HasCleared);
            Assert.AreEqual(1425.4f, second.Records.BestClearSeconds);
            Assert.AreEqual(WaveLayout.TotalWaves, second.Records.BestWave);
        }

        [Test] public void RecordFinalClear_ThenFinishRun_CountsTheRunOnce()
        {
            var store = new MemoryStore();
            var (_, context) = Running(store: store);
            context.RecordFinalClear(1425.4f);
            Assert.IsTrue(context.FinishRun(new RunResult(RunOutcome.Cleared, 63, 1425.4f, 321, WeaponId.Gun, null, 400, 2140f)));
            Assert.AreEqual(1, context.Ranking.Count);
            Assert.AreEqual(63, context.Ranking[0].ReachedWave);
            Assert.AreEqual(1, context.Stats.Plays);
            Assert.AreEqual(1, context.Stats.Clears);
            Assert.AreEqual(321, context.Coins);
            Assert.AreEqual(63, store.Saved.BestWave);
            Assert.AreEqual(1425.4f, store.Saved.BestClearSeconds);
        }

        [Test] public void RecordFinalClear_SlowerThanTheBest_KeepsTheBest()
        {
            var store = new MemoryStore();
            var (_, context) = Running(new SaveData(50, true, 900f, 0, "Gun"), store);
            context.RecordFinalClear(1425.4f);
            Assert.AreEqual(900f, store.Saved.BestClearSeconds);
        }

        [Test] public void FinishRun_AddsToTheStats()
        {
            var store = new MemoryStore();
            var (_, context) = Running(new SaveData(0, false, 0f, 0, "Gun", true, null, new PlayStats(2, 0, 10, 100f)), store);
            context.FinishRun(new RunResult(RunOutcome.Cleared, 50, 900f, 0, WeaponId.Gun, null, 400));
            Assert.AreEqual(3, context.Stats.Plays);
            Assert.AreEqual(1, context.Stats.Clears);
            Assert.AreEqual(410, context.Stats.Kills);
            Assert.AreEqual(1000f, context.Stats.PlaySeconds);
            Assert.AreEqual(3, store.Saved.Stats.Plays);
        }

        [Test] public void Volume_IsReadFromTheSave()
        {
            var (_, context) = Running(new SaveData(0, false, 0f, 0, "Gun", false, null, null, new VolumeSettings(4, 6)));
            Assert.AreEqual(4, context.Volume.MusicStep);
            Assert.AreEqual(6, context.Volume.EffectsStep);
        }

        [Test] public void ChangeVolume_DoesNotSave_UntilSaveSettings()
        {
            var store = new MemoryStore();
            var (_, context) = Running(store: store);
            context.ChangeVolume(new VolumeSettings(3, 5));
            Assert.AreEqual(3, context.Volume.MusicStep);
            Assert.AreEqual(0, store.SaveCount, "動かしている間は保存しない");
            context.SaveSettings();
            Assert.AreEqual(1, store.SaveCount);
            Assert.AreEqual(3, store.Saved.Volume.MusicStep);
            context.SaveSettings();
            Assert.AreEqual(1, store.SaveCount, "変わっていなければ保存しない");
        }

        [Test] public void Control_StartsWithFingerFollow_AndIsReadFromTheSave()
        {
            Assert.AreEqual(ControlMode.FingerFollow, Running().Item2.Control);
            var (_, context) = Running(new SaveData(0, false, 0f, 0, "Gun", control: ControlMode.Pad));
            Assert.AreEqual(ControlMode.Pad, context.Control);
        }

        [Test] public void ChangeControl_IsSavedOnce_AndOtherSavesKeepIt()
        {
            var store = new MemoryStore();
            var (_, context) = Running(store: store);
            context.ChangeControl(ControlMode.Pad);
            Assert.AreEqual(0, store.SaveCount, "設定を閉じるまで保存しない");
            context.SaveSettings();
            context.SaveSettings();
            Assert.AreEqual(1, store.SaveCount, "変わっていなければ保存しない");
            Assert.AreEqual(ControlMode.Pad, store.Saved.Control);
            context.SelectWeapon(WeaponId.Laser);
            Assert.AreEqual(ControlMode.Pad, store.Saved.Control, "ほかの保存で消えない");
        }

        [Test] public void OtherSaves_KeepTheRankingStatsAndVolume()
        {
            var store = new MemoryStore();
            var ranking = new[] { new RankingEntry(20, false, 100f, "Gun") };
            var (_, context) = Running(new SaveData(20, false, 0f, 0, "Gun", true, ranking, new PlayStats(1, 0, 5, 60f), new VolumeSettings(2, 2)), store);
            context.SelectWeapon(WeaponId.Laser);
            Assert.AreEqual(1, store.Saved.Ranking.Count);
            Assert.AreEqual(1, store.Saved.Stats.Plays);
            Assert.AreEqual(2, store.Saved.Volume.MusicStep);
        }
    }
}
