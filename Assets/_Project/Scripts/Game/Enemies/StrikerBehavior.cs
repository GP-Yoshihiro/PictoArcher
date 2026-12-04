using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 追う（近づいたら間隔を数える）→ 間隔が来たら止まって、プレイヤーのいる場所に大きな赤い円（場所はこの時点で決まる）→ 円が縮む → 縮み終わったらそこに落雷。
    /// 落雷のダメージと稲妻の絵は、地面の範囲攻撃（EnemyHazardSystem）が受け持つ。プレイヤーが円から出ていれば当たらない。
    /// </summary>
    public sealed class StrikerBehavior : IEnemyBehavior
    {
        readonly StrikerBehaviorDefinition _definition;
        readonly AttackCycle _cycle;
        readonly System.Random _random = new System.Random();
        ChaseMovement _movement;
        Vector2 _spot;

        public StrikerBehavior(StrikerBehaviorDefinition definition)
        {
            _definition = definition;
            _cycle = new AttackCycle(definition.Interval, definition.WindupSeconds);
        }

        public Vector2 Tick(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks)
        {
            if (_cycle.Phase == AttackPhase.Waiting && (context.TargetPosition - context.Position).magnitude > _definition.TriggerRange)
                _cycle.Reset();

            var before = _cycle.Phase;
            bool strike = _cycle.Tick(deltaTime);
            if (before == AttackPhase.Waiting && _cycle.Phase == AttackPhase.Telegraphing)
                _spot = StrikeSpot.Choose(context.TargetPosition, _definition.ScatterRadius, (float)_random.NextDouble(), (float)_random.NextDouble());

            if (strike)
            {
                attacks.PlaceHazard(new HazardRequest(_spot, _definition.StrikeRadius, 0f, _definition.StrikeSeconds, _definition.StrikeSeconds,
                    _definition.StrikeDamage, DamageKind.Lightning, _definition.StrikePrefab, _definition.StrikeVisual, _definition.StrikeColor));
                return Vector2.zero;
            }
            if (_cycle.Phase == AttackPhase.Telegraphing)
            {
                attacks.ShowCircle(_spot, StrikeSpot.TelegraphRadius(_cycle.Progress, _definition.TelegraphStartRadius, _definition.StrikeRadius), 1f);
                return Vector2.zero;
            }
            if (_movement == null) _movement = new ChaseMovement(context.MoveSpeed);
            return _movement.Velocity(context.Position, context.ChasePoint);
        }
    }
}
