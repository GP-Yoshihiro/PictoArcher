using System;
using PictoArcher.Core;

namespace PictoArcher.Game
{
    /// <summary>
    /// チュートリアル（ウェーブ0）を進める。RunSystem がウェーブ0を始めたら Begin を呼ぶ。
    /// 1体目を出し、倒したら必ずレベルを1つ上げてカードを選ばせ、選び終えたら2体目（弾を撃つ敵）を出す。
    /// 2体目を倒したら Cleared を出す（RunSystem はウェーブの全滅と同じに扱い、ウェーブ1へ進む）。
    /// </summary>
    public sealed class TutorialSystem : ITickable, IDisposable
    {
        readonly TutorialDefinition _definition;
        readonly EnemySystem _enemies;
        readonly LevelUpSystem _levelUp;
        readonly TutorialFlow _flow;

        public event Action Cleared;

        public TutorialSystem(TutorialDefinition definition, EnemySystem enemies, LevelUpSystem levelUp)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (definition.FirstEnemy == null || definition.SecondEnemy == null)
                throw new ArgumentException("TutorialDefinition に1体目と2体目の敵をつなぐ", nameof(definition));
            _definition = definition;
            _enemies = enemies;
            _levelUp = levelUp;
            _flow = new TutorialFlow(definition.SecondEnemyDelaySeconds);
            _flow.FirstEnemyRequested += HandleFirstEnemyRequested;
            _flow.LevelUpRequested += HandleLevelUpRequested;
            _flow.SecondEnemyRequested += HandleSecondEnemyRequested;
            _flow.Completed += HandleCompleted;
            _enemies.Died += HandleDied;
        }

        public void Begin() => _flow.Begin();

        public void Tick(float deltaTime) => _flow.Tick(deltaTime, _levelUp.HasPendingCard);

        public void Dispose()
        {
            _enemies.Died -= HandleDied;
            _flow.Completed -= HandleCompleted;
            _flow.SecondEnemyRequested -= HandleSecondEnemyRequested;
            _flow.LevelUpRequested -= HandleLevelUpRequested;
            _flow.FirstEnemyRequested -= HandleFirstEnemyRequested;
        }

        void HandleFirstEnemyRequested() => _enemies.Spawn(_definition.FirstEnemy, _definition.FirstPosition, _definition.TelegraphSeconds);

        void HandleLevelUpRequested() => _levelUp.GrantLevelUp();

        void HandleSecondEnemyRequested() => _enemies.Spawn(_definition.SecondEnemy, _definition.SecondPosition, _definition.TelegraphSeconds);

        void HandleCompleted() => Cleared?.Invoke();

        void HandleDied(EnemyDeath death) => _flow.NotifyEnemyKilled();
    }
}
