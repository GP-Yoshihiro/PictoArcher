using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ボスの組のギミック：組の雑魚 A の攻撃のすぐあとに B の攻撃を出す。
    /// 借りられる敵は、その敵の動く部品を新しく作ってボスの位置と速さで動かす（予兆も元の敵と同じ）。
    /// 借りられない敵（体当たり・時間制限）は、その敵をボスのまわりに呼ぶ（呼ぶ予兆の間ボスは止まる）。
    /// </summary>
    public sealed class BorrowedAttackGimmick
    {
        const int StepCount = 2;   // A と B

        readonly BossGimmickDefinition _definition;
        readonly LentAttackPort _port;
        readonly LentAttackClock _clock;
        EnemyPair _pair;
        int _step;
        IEnemyBehavior _lent;   // 今借りている部品。呼ぶ回は null
        float _summonElapsed;
        bool _stepStarted;

        public BorrowedAttackGimmick(BossGimmickDefinition definition)
        {
            _definition = definition;
            _port = new LentAttackPort(definition);
            _clock = new LentAttackClock(definition.TailSeconds, definition.MaxSecondsPerAttack);
        }

        /// <summary>ギミックを始める。pair が空なら、次の Tick ですぐ終わる。</summary>
        public void Begin(EnemyPair pair)
        {
            _pair = pair;
            _step = pair.IsEmpty ? StepCount : 0;
            _stepStarted = false;
        }

        /// <summary>1 Tick 進める。velocity はボスの速度。A と B を出し終えたら true を返す。</summary>
        public bool Tick(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks, out Vector2 velocity)
        {
            velocity = Vector2.zero;
            if (_step >= StepCount) return true;
            if (!_stepStarted) StartStep(context, attacks);

            bool stepDone;
            if (_lent != null)
            {
                _port.BeginTick(attacks, context.Position);
                velocity = _lent.Tick(deltaTime, context, _port);
                bool quiet = _clock.Tick(deltaTime, _port.WasActive);
                if (_port.IsFinished) velocity = Vector2.zero;
                stepDone = _port.IsFinished || quiet;
            }
            else
            {
                _summonElapsed += deltaTime;
                stepDone = _summonElapsed >= _definition.SummonWindupSeconds;
            }

            if (!stepDone) return false;
            _step++;
            _stepStarted = false;
            _lent = null;
            return _step >= StepCount;
        }

        void StartStep(in EnemyContext context, IEnemyAttackPort attacks)
        {
            _stepStarted = true;
            var enemy = _pair.At(_step);
            var behavior = enemy.Behavior;
            if (behavior != null && behavior.LendsAttack)
            {
                _lent = behavior.Create();
                _port.Restart();
                _clock.Restart();
                return;
            }
            _lent = null;
            _summonElapsed = 0f;
            Summon(enemy, context, attacks);
        }

        // ボスを囲むように等間隔で出す。始めの向きは相手への向きの横にして、相手との間をふさがない
        void Summon(EnemyDefinition enemy, in EnemyContext context, IEnemyAttackPort attacks)
        {
            int count = _definition.SummonCount;
            var toTarget = context.TargetPosition - context.Position;
            var start = new Vector2(-toTarget.y, toTarget.x);
            for (int i = 0; i < count; i++)
            {
                var position = RingPattern.Point(context.Position, start, i, count, _definition.SummonDistance, _definition.SummonArea);
                attacks.Summon(enemy, position, _definition.SummonWindupSeconds);
            }
        }
    }
}
