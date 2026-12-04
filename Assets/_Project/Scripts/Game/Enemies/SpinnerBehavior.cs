using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 追う → 近づいたら止まって赤い円が広がる → ハンマーを振り回しながら近づく → 追う、を繰り返す。
    /// 回っている間は赤い円とハンマーの向きの赤い線を出し続ける。円が広がり始めたら、あとは必ず振り回す。
    /// </summary>
    public sealed class SpinnerBehavior : IEnemyBehavior
    {
        readonly SpinnerBehaviorDefinition _definition;
        readonly AttackCycle _cycle;
        readonly HammerSpin _spin;
        ChaseMovement _movement;
        bool _hitThisSpin;

        public SpinnerBehavior(SpinnerBehaviorDefinition definition)
        {
            _definition = definition;
            _cycle = new AttackCycle(definition.Interval, definition.WindupSeconds);
            _spin = new HammerSpin(definition.DegreesPerSecond, definition.SpinSeconds);
        }

        public Vector2 Tick(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks)
        {
            if (_spin.IsSpinning) return Spin(deltaTime, context, attacks);

            var toTarget = context.TargetPosition - context.Position;
            if (_cycle.Phase == AttackPhase.Waiting && toTarget.magnitude > _definition.TriggerRange)
            {
                _cycle.Reset();
                return Chase(context);
            }

            if (_cycle.Tick(deltaTime))
            {
                _spin.Start(Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg);
                _hitThisSpin = false;
                return Spin(0f, context, attacks);
            }
            if (_cycle.Phase == AttackPhase.Telegraphing)
            {
                attacks.ShowCircle(context.Position, _definition.HammerReach, _cycle.Progress);
                return Vector2.zero;
            }
            return Chase(context);   // 間隔を待つ間も近づく
        }

        Vector2 Spin(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks)
        {
            _spin.Tick(deltaTime);
            float reach = _definition.HammerReach;
            if (!_hitThisSpin && HammerSpin.Sweeps(context.Position, context.TargetPosition, reach + _definition.TargetRadius, _spin.PreviousAngle, _spin.Angle))
            {
                _hitThisSpin = true;
                attacks.HitTarget(_definition.HammerDamage, DamageKind.Direct);
            }
            float radians = _spin.Angle * Mathf.Deg2Rad;
            attacks.ShowCircle(context.Position, reach, 1f);
            attacks.ShowLine(0, context.Position, new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)), reach, _definition.LineWidth, 1f);
            return Chase(context) * _definition.SpinMoveFactor;
        }

        Vector2 Chase(in EnemyContext context)
        {
            if (_movement == null) _movement = new ChaseMovement(context.MoveSpeed);
            return _movement.Velocity(context.Position, context.ChasePoint);
        }
    }
}
