using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 追う（近づいたら間隔を数える）→ 間隔が来たら止まって足元に薄い赤い円（場所は予兆が始まった時点で決まる）→ 床に炎を残す → また追う。
    /// 炎の燃えている間のダメージと消えるまでは、地面の範囲攻撃（EnemyHazardSystem）が受け持つ。
    /// </summary>
    public sealed class BurnerBehavior : IEnemyBehavior
    {
        readonly BurnerBehaviorDefinition _definition;
        readonly AttackCycle _cycle;
        ChaseMovement _movement;
        Vector2 _spot;

        public BurnerBehavior(BurnerBehaviorDefinition definition)
        {
            _definition = definition;
            _cycle = new AttackCycle(definition.Interval, definition.WindupSeconds);
        }

        public Vector2 Tick(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks)
        {
            if (_cycle.Phase == AttackPhase.Waiting && (context.TargetPosition - context.Position).magnitude > _definition.TriggerRange)
                _cycle.Reset();

            var before = _cycle.Phase;
            bool ignite = _cycle.Tick(deltaTime);
            if (before == AttackPhase.Waiting && _cycle.Phase == AttackPhase.Telegraphing) _spot = context.Position;   // ここで止まり、炎の場所を固定する

            if (ignite)
            {
                attacks.PlaceHazard(new HazardRequest(_spot, _definition.FlameRadius, 0f, _definition.BurnSeconds, _definition.DamageInterval,
                    _definition.FlameDamage, DamageKind.Burn, _definition.FlamePrefab, _definition.FlameVisual, _definition.FlameColor));
                return Vector2.zero;
            }
            if (_cycle.Phase == AttackPhase.Telegraphing)
            {
                attacks.ShowCircle(_spot, _definition.FlameRadius, _cycle.Progress);
                return Vector2.zero;
            }
            if (_movement == null) _movement = new ChaseMovement(context.MoveSpeed);
            return _movement.Velocity(context.Position, context.ChasePoint);
        }
    }
}
