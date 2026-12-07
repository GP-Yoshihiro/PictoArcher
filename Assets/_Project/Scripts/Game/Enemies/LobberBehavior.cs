using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 射程まで近づく（歩く間も待ちは進む）→ 止まる → 待つ（出てすぐは FirstDelaySeconds）→ 着く場所に赤い円（予兆が始まった時点で場所が決まる）→ 弾を投げる、を繰り返す。
    /// 投げたあとの飛行と爆発は、地面の範囲攻撃（EnemyHazardSystem）が受け持つ。予兆のあとに必ず投げる。
    /// </summary>
    public sealed class LobberBehavior : IEnemyBehavior
    {
        readonly LobberBehaviorDefinition _definition;
        readonly AttackCycle _cycle;
        ChaseMovement _movement;
        Vector2 _landing;

        public LobberBehavior(LobberBehaviorDefinition definition)
        {
            _definition = definition;
            _cycle = new AttackCycle(definition.Interval, definition.WindupSeconds, definition.FirstDelaySeconds);
        }

        public Vector2 Tick(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks)
        {
            if (_cycle.Phase == AttackPhase.Waiting)
            {
                if ((context.TargetPosition - context.Position).magnitude > _definition.AttackRange)
                {
                    _cycle.Tick(deltaTime, false);   // 歩いている間も次の予兆までの待ちを進め、射程に入ったらすぐ予兆を出す
                    if (_movement == null) _movement = new ChaseMovement(context.MoveSpeed);
                    return _movement.Velocity(context.Position, context.ChasePoint);
                }
                _landing = LobShot.Landing(context.Position, context.TargetPosition, _definition.MaxLobRange);   // 予兆が始まる瞬間まで狙い直し、始まったら固定する
            }

            if (_cycle.Tick(deltaTime)) Lob(context.Position, attacks);
            else if (_cycle.Phase == AttackPhase.Telegraphing) attacks.ShowCircle(_landing, _definition.BlastRadius, _cycle.Progress);
            return Vector2.zero;
        }

        void Lob(Vector2 origin, IEnemyAttackPort attacks)
        {
            float flight = LobShot.FlightSeconds((_landing - origin).magnitude, _definition.Shell.Speed, _definition.MinFlightSeconds);
            float blast = _definition.BlastSeconds;
            attacks.PlaceHazard(new HazardRequest(_landing, _definition.BlastRadius, flight, blast, Mathf.Max(blast, 0.01f),
                _definition.BlastDamage, DamageKind.Explosion, _definition.BlastPrefab, _definition.BlastVisual, _definition.BlastColor,
                _definition.Shell, origin));
        }
    }
}
