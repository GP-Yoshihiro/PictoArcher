using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// チュートリアル（ウェーブ0、設計書 §7）の段階の進み方。
    /// 1体目を出す → 倒したらレベルを1つ上げる → カードを選び終えて少し待ったら2体目を出す → 倒したら終わり。
    /// 敵を出す・レベルを上げるのは、イベントを受ける Game の側。
    /// </summary>
    public sealed class TutorialFlow
    {
        readonly float _secondEnemyDelaySeconds;
        float _waited;

        public TutorialFlow(float secondEnemyDelaySeconds)
        {
            if (secondEnemyDelaySeconds < 0f) throw new ArgumentOutOfRangeException(nameof(secondEnemyDelaySeconds), "Delay must not be negative.");
            _secondEnemyDelaySeconds = secondEnemyDelaySeconds;
        }

        public TutorialStep Step { get; private set; } = TutorialStep.NotStarted;

        public event Action FirstEnemyRequested;
        public event Action LevelUpRequested;
        public event Action SecondEnemyRequested;
        public event Action Completed;

        public void Begin()
        {
            if (Step != TutorialStep.NotStarted) return;
            Step = TutorialStep.FirstEnemy;
            FirstEnemyRequested?.Invoke();
        }

        /// <summary>敵を倒した。戦っている段階のときだけ数える。</summary>
        public void NotifyEnemyKilled()
        {
            if (Step == TutorialStep.FirstEnemy)
            {
                Step = TutorialStep.ChoosingCard;
                LevelUpRequested?.Invoke();
                return;
            }
            if (Step != TutorialStep.SecondEnemy) return;
            Step = TutorialStep.Done;
            Completed?.Invoke();
        }

        /// <param name="cardPending">カードを選んでいるか、これから出るカードがある間 true。</param>
        public void Tick(float deltaTime, bool cardPending)
        {
            if (Step == TutorialStep.ChoosingCard)
            {
                if (cardPending) return;
                Step = TutorialStep.WaitingForSecond;
                _waited = 0f;
            }
            if (Step != TutorialStep.WaitingForSecond) return;
            _waited += deltaTime;
            if (_waited < _secondEnemyDelaySeconds) return;
            Step = TutorialStep.SecondEnemy;
            SecondEnemyRequested?.Invoke();
        }
    }
}
