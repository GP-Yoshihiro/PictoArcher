using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 近づく → 突進の予告（向きを決めて止まり、赤い線を満たす）→ 突進 → 近づく → 雑魚を呼ぶ（予兆の間は止まる）→ はじめに戻る。
    /// 範囲攻撃の登場回からは、雑魚を呼んだあとに「近づく → 範囲攻撃の予告（相手のいる場所に赤い円が広がる。止まって「ため」の動き）→ 爆発」を足す。
    /// 間隔を縮める登場回からは、近づく秒数だけを縮める。
    /// ウェーブに組の雑魚 A・B があれば、自分の攻撃と組のギミック（A の攻撃のすぐあとに B の攻撃）を交互に出し、呼ぶ雑魚も A・B を交互にする。
    /// 突進の向きと範囲攻撃の場所は予告の始めに決め、そのあと相手が動いても変えない（よけられるように）。
    /// </summary>
    public sealed class ChargeSummonBehavior : IEnemyBehavior
    {
        // 秒数を足していくと誤差で少し足りなくなるので、この分は終わったとみなす
        const float TimeEpsilon = 1e-4f;

        enum Phase { Approach, ChargeWindup, Charge, Summon, AreaWindup, Gimmick }

        // 攻撃の順番。範囲攻撃の登場回より前は、突進と雑魚呼びの2つだけを回す
        const int ChargeAttack = 0;
        const int SummonAttack = 1;
        const int AreaAttack = 2;

        readonly ChargeSummonBehaviorDefinition _definition;
        ChaseMovement _movement;
        Phase _phase = Phase.Approach;
        int _nextAttack;
        int _tier;
        float _elapsed;
        Vector2 _chargeDirection;
        Vector2 _areaCenter;
        BorrowedAttackGimmick _gimmick;
        bool _gimmickNext;   // 次に近づき終えたらギミックを出す

        public ChargeSummonBehavior(ChargeSummonBehaviorDefinition definition) => _definition = definition;

        public Vector2 Tick(float deltaTime, in EnemyContext context, IEnemyAttackPort attacks)
        {
            _tier = context.Tier;
            if (_elapsed >= DurationOf(_phase) - TimeEpsilon) Advance(context, attacks);
            _elapsed += deltaTime;
            switch (_phase)
            {
                case Phase.Approach:
                    if (_movement == null) _movement = new ChaseMovement(context.MoveSpeed);
                    return _movement.Velocity(context.Position, context.ChasePoint);
                case Phase.ChargeWindup:
                    float progress = Mathf.Clamp01(_elapsed / _definition.ChargeWindupSeconds);
                    attacks.ShowLine(0, context.Position, _chargeDirection, _definition.ChargeDistance, _definition.ChargeLineWidth, progress);
                    return Vector2.zero;
                case Phase.Charge:
                    return _chargeDirection * _definition.ChargeSpeed;
                case Phase.AreaWindup:
                    attacks.ShowCircle(_areaCenter, _definition.AreaRadius, Progress(_definition.AreaWindupSeconds));
                    return Vector2.zero;
                case Phase.Gimmick:
                    if (_gimmick.Tick(deltaTime, context, attacks, out var velocity)) EndGimmick();
                    return velocity;
                default:
                    return Vector2.zero;
            }
        }

        float DurationOf(Phase phase)
        {
            switch (phase)
            {
                case Phase.Approach: return ApproachSeconds();
                case Phase.ChargeWindup: return _definition.ChargeWindupSeconds;
                case Phase.Charge: return _definition.ChargeDistance / _definition.ChargeSpeed;
                case Phase.AreaWindup: return _definition.AreaWindupSeconds;
                case Phase.Gimmick: return float.MaxValue;   // 終わりはギミックが決める
                default: return _definition.SummonWindupSeconds;
            }
        }

        void Advance(in EnemyContext context, IEnemyAttackPort attacks)
        {
            _elapsed = 0f;
            switch (_phase)
            {
                case Phase.Approach:
                    if (TryBeginGimmick(context)) break;
                    int attack = _nextAttack % AttackCount();
                    _nextAttack = attack + 1;
                    if (attack == ChargeAttack) BeginChargeWindup(context);
                    else if (attack == SummonAttack) BeginSummon(context, attacks);
                    else BeginAreaWindup(context);
                    break;
                case Phase.ChargeWindup:
                    _phase = Phase.Charge;
                    break;
                case Phase.AreaWindup:
                    Blast(attacks);
                    _phase = Phase.Approach;
                    break;
                default:
                    _phase = Phase.Approach;
                    break;
            }
        }

        // 組があれば、自分の攻撃とギミックを交互に出す。組がない（または定義にギミックがない）ときは自分の攻撃だけ
        bool TryBeginGimmick(in EnemyContext context)
        {
            if (context.Pair.IsEmpty || _definition.Gimmick == null) return false;
            bool gimmick = _gimmickNext;
            _gimmickNext = !_gimmickNext;
            if (!gimmick) return false;
            if (_gimmick == null) _gimmick = new BorrowedAttackGimmick(_definition.Gimmick);
            _gimmick.Begin(context.Pair);
            _phase = Phase.Gimmick;
            return true;
        }

        void EndGimmick()
        {
            _phase = Phase.Approach;
            _elapsed = 0f;
        }

        // 予告の進み（0 から 1）。予告の秒数が 0 なら、はじめから満ちている
        float Progress(float windupSeconds) => windupSeconds > 0f ? Mathf.Clamp01(_elapsed / windupSeconds) : 1f;

        int AttackCount() => _tier >= _definition.AreaFromTier ? AreaAttack + 1 : SummonAttack + 1;

        // 攻撃と攻撃の間に近づく秒数。間隔を縮める登場回から、1段ごとに縮める
        float ApproachSeconds()
        {
            int steps = TierScaling.TiersSince(_tier, _definition.FasterFromTier);
            return TierScaling.Shorten(_definition.ApproachSeconds, _definition.IntervalShrinkPerTier, steps, _definition.MinIntervalShare);
        }

        void BeginChargeWindup(in EnemyContext context)
        {
            _phase = Phase.ChargeWindup;
            var toTarget = context.TargetPosition - context.Position;
            _chargeDirection = toTarget.sqrMagnitude > 0f ? toTarget.normalized : Vector2.down;
        }

        // 場所は予告を始めたときの相手の位置。赤い円が広がりきるまでボスは止まり、予兆の間の「ため」の動きを使い回す
        void BeginAreaWindup(in EnemyContext context)
        {
            _phase = Phase.AreaWindup;
            _areaCenter = context.TargetPosition;
        }

        // 予告は出し終えたので、地面の範囲攻撃はすぐに有効にする（ダメージは出た瞬間の1回だけ）
        void Blast(IEnemyAttackPort attacks)
        {
            float seconds = _definition.AreaSeconds;
            attacks.PlaceHazard(new HazardRequest(_areaCenter, _definition.AreaRadius, 0f, seconds, Mathf.Max(seconds, 0.01f),
                _definition.AreaDamage, DamageKind.Explosion, _definition.AreaPrefab, _definition.AreaVisual, _definition.AreaColor));
        }

        // ボスを囲むように等間隔で出す。始めの向きは相手への向きの横にして、相手との間をふさがない。組があれば A・B を交互に呼ぶ
        void BeginSummon(in EnemyContext context, IEnemyAttackPort attacks)
        {
            _phase = Phase.Summon;
            int count = _definition.SummonCount;
            var pair = context.Pair;
            if ((pair.IsEmpty && _definition.SummonEnemy == null) || count <= 0) return;
            var toTarget = context.TargetPosition - context.Position;
            var start = new Vector2(-toTarget.y, toTarget.x);
            for (int i = 0; i < count; i++)
            {
                var position = RingPattern.Point(context.Position, start, i, count, _definition.SummonDistance, _definition.SummonArea);
                attacks.Summon(pair.IsEmpty ? _definition.SummonEnemy : pair.At(i), position, _definition.SummonWindupSeconds);
            }
        }
    }
}
