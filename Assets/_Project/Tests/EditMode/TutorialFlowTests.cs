using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class TutorialFlowTests
    {
        TutorialFlow _flow;
        List<string> _events;

        [SetUp]
        public void SetUp()
        {
            _flow = new TutorialFlow(0.5f);
            _events = new List<string>();
            _flow.FirstEnemyRequested += () => _events.Add("first");
            _flow.LevelUpRequested += () => _events.Add("levelUp");
            _flow.SecondEnemyRequested += () => _events.Add("second");
            _flow.Completed += () => _events.Add("done");
        }

        [Test] public void BeforeBegin_NothingHappens()
        {
            _flow.NotifyEnemyKilled();
            _flow.Tick(1f, false);
            Assert.AreEqual(TutorialStep.NotStarted, _flow.Step);
            CollectionAssert.IsEmpty(_events);
        }

        [Test] public void Begin_AsksForTheFirstEnemy_Once()
        {
            _flow.Begin();
            _flow.Begin();
            Assert.AreEqual(TutorialStep.FirstEnemy, _flow.Step);
            CollectionAssert.AreEqual(new[] { "first" }, _events);
        }

        [Test] public void KillingTheFirstEnemy_AsksForALevelUp()
        {
            _flow.Begin();
            _flow.NotifyEnemyKilled();
            Assert.AreEqual(TutorialStep.ChoosingCard, _flow.Step);
            CollectionAssert.AreEqual(new[] { "first", "levelUp" }, _events);
        }

        [Test] public void WhileTheCardIsPending_TheSecondEnemyWaits()
        {
            _flow.Begin();
            _flow.NotifyEnemyKilled();
            _flow.Tick(10f, true);
            _flow.NotifyEnemyKilled();   // カードを選んでいる間に届いた倒しは数えない
            Assert.AreEqual(TutorialStep.ChoosingCard, _flow.Step);
            CollectionAssert.DoesNotContain(_events, "second");
        }

        [Test] public void AfterTheCard_TheSecondEnemyComesAfterTheDelay()
        {
            _flow.Begin();
            _flow.NotifyEnemyKilled();
            _flow.Tick(0.1f, true);
            _flow.Tick(0.3f, false);
            Assert.AreEqual(TutorialStep.WaitingForSecond, _flow.Step);
            CollectionAssert.DoesNotContain(_events, "second");
            _flow.Tick(0.3f, false);
            Assert.AreEqual(TutorialStep.SecondEnemy, _flow.Step);
            CollectionAssert.AreEqual(new[] { "first", "levelUp", "second" }, _events);
        }

        [Test] public void ZeroDelay_TheSecondEnemyComesOnTheFrameTheCardCloses()
        {
            var flow = new TutorialFlow(0f);
            int seconds = 0;
            flow.SecondEnemyRequested += () => seconds++;
            flow.Begin();
            flow.NotifyEnemyKilled();
            flow.Tick(0f, false);
            Assert.AreEqual(1, seconds);
            Assert.AreEqual(TutorialStep.SecondEnemy, flow.Step);
        }

        [Test] public void KillingTheSecondEnemy_Completes_Once()
        {
            _flow.Begin();
            _flow.NotifyEnemyKilled();
            _flow.Tick(0f, false);
            _flow.Tick(1f, false);
            _flow.NotifyEnemyKilled();
            _flow.NotifyEnemyKilled();
            Assert.AreEqual(TutorialStep.Done, _flow.Step);
            CollectionAssert.AreEqual(new[] { "first", "levelUp", "second", "done" }, _events);
        }

        [Test] public void KillsWhileWaitingForTheSecondEnemy_AreIgnored()
        {
            _flow.Begin();
            _flow.NotifyEnemyKilled();
            _flow.Tick(0f, false);
            _flow.NotifyEnemyKilled();
            Assert.AreEqual(TutorialStep.WaitingForSecond, _flow.Step);
            CollectionAssert.DoesNotContain(_events, "done");
        }

        [Test] public void AfterDone_NothingMoreHappens()
        {
            _flow.Begin();
            _flow.NotifyEnemyKilled();
            _flow.Tick(0f, false);
            _flow.Tick(1f, false);
            _flow.NotifyEnemyKilled();
            _events.Clear();
            _flow.Begin();
            _flow.NotifyEnemyKilled();
            _flow.Tick(10f, false);
            _flow.Tick(10f, true);
            Assert.AreEqual(TutorialStep.Done, _flow.Step);
            CollectionAssert.IsEmpty(_events, "終わったあとは敵もレベルアップも出さない");
        }

        [Test] public void NegativeDelay_Throws()
            => Assert.Throws<System.ArgumentOutOfRangeException>(() => new TutorialFlow(-1f));
    }
}
