using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 射程まで近づく（歩く間も待ちは進む）→ 止まる → 待つ（出てすぐは FirstDelaySeconds）→ 太い赤い線（向きは予兆が始まった時点で決まる）→ 同じ向きに続けて撃つ、を繰り返す。
    /// 予兆と連射の間は動かない。予兆のあとに必ず撃つ。
    /// </summary>
    public sealed class BurstShooterBehavior : IEnemyBehavior
    {
        readonly BurstShooterBehaviorDefinition _definition;
        readonly AttackCycle _cycle;
        readonly BurstSequence _burst;
        ChaseMovement _movement;
        Vector2 _aim = Vector2.right;

        public BurstShooterBehavior(BurstShooterBehaviorDefinition definition)
        {
            _definition = definition;
            _cycle = new AttackCycle(definition.Interval, definition.WindupSeconds, definition.FirstDelaySeconds);
            _burst = new BurstSequence(definition.BurstCount, definition.ShotGapSeconds);
        }

        public Vector2 Tick(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks)
        {
            if (_burst.IsActive)
            {
                Fire(_burst.Tick(deltaTime), attacks);
                return Vector2.zero;
            }

            var toTarget = context.TargetPosition - context.Position;
            if (_cycle.Phase == AttackPhase.Waiting)
            {
                if (toTarget.magnitude > _definition.AttackRange)
                {
                    _cycle.Tick(deltaTime, false);   // 歩いている間も次の予兆までの待ちを進め、射程に入ったらすぐ予兆を出す
                    if (_movement == null) _movement = new ChaseMovement(context.MoveSpeed);
                    return _movement.Velocity(context.Position, context.ChasePoint);
                }
                if (toTarget.sqrMagnitude > 1e-8f) _aim = toTarget.normalized;   // 予兆が始まる瞬間まで狙い直し、始まったら固定する
            }

            if (_cycle.Tick(deltaTime))
            {
                _burst.Start();
                Fire(_burst.Tick(0f), attacks);
            }
            else if (_cycle.Phase == AttackPhase.Telegraphing)
            {
                attacks.ShowLine(0, context.Position, _aim, _definition.LineLength, _definition.LineWidth, _cycle.Progress);
            }
            return Vector2.zero;
        }

        void Fire(int shots, IEnemyAttackPort attacks)
        {
            for (int i = 0; i < shots; i++) attacks.Shoot(_definition.Projectile, _aim);
        }
    }
}
