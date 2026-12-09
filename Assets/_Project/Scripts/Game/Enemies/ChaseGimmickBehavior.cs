using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>追いかける → 組のギミック → 追いかける…を繰り返す。組がないウェーブでは追いかけるだけ。</summary>
    public sealed class ChaseGimmickBehavior : IEnemyBehavior
    {
        readonly ChaseGimmickBehaviorDefinition _definition;
        ChaseMovement _movement;
        BorrowedAttackGimmick _gimmick;
        bool _inGimmick;
        float _chaseElapsed;

        public ChaseGimmickBehavior(ChaseGimmickBehaviorDefinition definition) => _definition = definition;

        public Vector2 Tick(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks)
        {
            if (_inGimmick)
            {
                if (!_gimmick.Tick(deltaTime, context, attacks, out var velocity)) return velocity;
                _inGimmick = false;
                _chaseElapsed = 0f;
            }

            if (!context.Pair.IsEmpty && _definition.Gimmick != null)
            {
                _chaseElapsed += deltaTime;
                if (_chaseElapsed >= _definition.ChaseSeconds)
                {
                    if (_gimmick == null) _gimmick = new BorrowedAttackGimmick(_definition.Gimmick);
                    _gimmick.Begin(context.Pair);
                    _inGimmick = true;
                    return Vector2.zero;
                }
            }

            if (_movement == null) _movement = new ChaseMovement(context.MoveSpeed);
            return _movement.Velocity(context.Position, context.ChasePoint);
        }
    }
}
