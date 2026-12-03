using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 出た時から残り秒数を数えながらプレイヤーを追う。頭の上に ⏱ と秒数、最後の数秒は画面の縁が赤く点滅（これが予兆）。
    /// 0 になったらプレイヤーに即死か大ダメージを与え、自分は消える。それまでに倒せば何も起こらない（倒れたら表示ごと消える）。
    /// </summary>
    public sealed class CountdownBehavior : IEnemyBehavior
    {
        readonly CountdownBehaviorDefinition _definition;
        readonly CountdownClock _clock;
        ChaseMovement _movement;

        public CountdownBehavior(CountdownBehaviorDefinition definition)
        {
            _definition = definition;
            _clock = new CountdownClock(definition.TimeLimitSeconds, definition.WarningSeconds);
        }

        public Vector2 Tick(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks)
        {
            if (_clock.Tick(deltaTime))
            {
                attacks.HitTarget(_definition.InstantKill ? int.MaxValue : _definition.BigDamage, DamageKind.Timeout);
                attacks.Vanish();
                return Vector2.zero;
            }
            attacks.ShowCountdown(_definition.ViewPrefab, _clock.DisplaySeconds, _clock.FlashAlpha(_definition.FlashBlinksPerSecond, _definition.FlashMaxAlpha));
            if (_movement == null) _movement = new ChaseMovement(context.MoveSpeed);
            return _movement.Velocity(context.Position, context.ChasePoint);
        }
    }
}
