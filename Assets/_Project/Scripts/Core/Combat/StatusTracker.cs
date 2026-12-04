using System;
using System.Collections.Generic;

namespace PictoArcher.Core
{
    /// <summary>
    /// 敵1体にかかっている状態異常（炎・氷・毒）の計算（設計書 §9 の 8）。受ける側が持ち、Tick で進める。
    /// 炎：威力は強いほう、続く秒数は新しいほうに更新（重ならない）。TickInterval ごとに「威力 × 間隔」のダメージ（端数は持ち越す）。
    /// 氷：遅くする割合は強いほう、続く秒数は長いほう。SpeedMultiplier が速さにかける倍率。
    /// 毒：かかるたびに別の重ねとして足す。それぞれが自分の秒数で消え、ダメージは重ねの威力の合計。
    /// 効果が切れる Tick は、その Tick の分まで与える（最大で Tick 1回ぶんの誤差）。
    /// </summary>
    public sealed class StatusTracker
    {
        const float Epsilon = 1e-4f;

        struct PoisonStack
        {
            public float Power;
            public float Remaining;
        }

        readonly List<PoisonStack> _poison = new List<PoisonStack>();
        float _burnPower;
        float _burnRemaining;
        float _burnInterval = 1f;
        float _burnTimer;
        float _burnCarry;
        float _poisonInterval = 1f;
        float _poisonTimer;
        float _poisonCarry;
        float _freezeSlow;
        float _freezeRemaining;

        public bool IsBurning => _burnRemaining > 0f;
        public bool IsFrozen => _freezeRemaining > 0f;
        public bool IsPoisoned => _poison.Count > 0;
        public int PoisonStacks => _poison.Count;

        /// <summary>氷で遅くなっている分の、速さにかける倍率（1 なら遅くなっていない）。</summary>
        public float SpeedMultiplier => IsFrozen ? 1f - _freezeSlow : 1f;

        public void Apply(StatusEffect effect)
        {
            switch (effect.Kind)
            {
                case StatusKind.Burn:
                    _burnPower = IsBurning ? Math.Max(_burnPower, effect.Power) : effect.Power;
                    _burnRemaining = effect.Duration;
                    _burnInterval = effect.TickInterval;
                    break;
                case StatusKind.Freeze:
                    _freezeSlow = IsFrozen ? Math.Max(_freezeSlow, effect.Power) : effect.Power;
                    _freezeRemaining = Math.Max(_freezeRemaining, effect.Duration);
                    break;
                case StatusKind.Poison:
                    _poison.Add(new PoisonStack { Power = effect.Power, Remaining = effect.Duration });
                    _poisonInterval = effect.TickInterval;
                    break;
            }
        }

        /// <summary>deltaTime 進めて、その間に与える継続ダメージを返す。</summary>
        public StatusTick Tick(float deltaTime)
        {
            int burn = TickBurn(deltaTime);
            int poison = TickPoison(deltaTime);
            if (_freezeRemaining > 0f) _freezeRemaining = Math.Max(_freezeRemaining - deltaTime, 0f);
            return new StatusTick(burn, poison);
        }

        public void Clear()
        {
            _burnRemaining = 0f;
            _burnTimer = 0f;
            _burnCarry = 0f;
            _poison.Clear();
            _poisonTimer = 0f;
            _poisonCarry = 0f;
            _freezeRemaining = 0f;
        }

        int TickBurn(float deltaTime)
        {
            if (_burnRemaining <= 0f) return 0;
            int damage = Accumulate(ref _burnTimer, ref _burnCarry, deltaTime, _burnInterval, _burnPower);
            _burnRemaining -= deltaTime;
            if (_burnRemaining <= 0f)
            {
                _burnRemaining = 0f;
                _burnTimer = 0f;
                _burnCarry = 0f;
            }
            return damage;
        }

        int TickPoison(float deltaTime)
        {
            if (_poison.Count == 0) return 0;
            float power = 0f;
            for (int i = 0; i < _poison.Count; i++) power += _poison[i].Power;
            int damage = Accumulate(ref _poisonTimer, ref _poisonCarry, deltaTime, _poisonInterval, power);
            for (int i = _poison.Count - 1; i >= 0; i--)
            {
                var stack = _poison[i];
                stack.Remaining -= deltaTime;
                if (stack.Remaining <= 0f) _poison.RemoveAt(i);
                else _poison[i] = stack;
            }
            if (_poison.Count == 0)
            {
                _poisonTimer = 0f;
                _poisonCarry = 0f;
            }
            return damage;
        }

        // 間隔ごとに「威力 × 間隔」を足し、整数の分だけ返す（端数は次へ）
        static int Accumulate(ref float timer, ref float carry, float deltaTime, float interval, float power)
        {
            timer += deltaTime;
            int damage = 0;
            while (timer >= interval - Epsilon)
            {
                timer -= interval;
                carry += power * interval;
                int whole = (int)Math.Floor(carry + Epsilon);
                damage += whole;
                carry -= whole;
            }
            if (timer < 0f) timer = 0f;
            return damage;
        }
    }
}
