using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 敵の攻撃の周期：待つ → 予兆（赤い線・円）→ 攻撃 → 待つ。Tick で進め、攻撃する瞬間に true を返す。
    /// 攻撃は必ず予兆のあとに起こる。1回の Tick で攻撃するのは多くても1回。
    /// 最初の予兆までの待ち（firstInterval）は、2回目からの待ち（interval）と別に決められる。
    /// </summary>
    public sealed class AttackCycle
    {
        readonly float _interval;
        readonly float _windup;
        float _wait;
        float _elapsed;
        bool _held;

        /// <param name="interval">攻撃から次の予兆が始まるまでの秒数（0 以上）。最初の予兆までも同じだけ待つ。</param>
        /// <param name="windup">予兆の秒数（0 より大きい）。</param>
        public AttackCycle(float interval, float windup) : this(interval, windup, interval) { }

        /// <param name="interval">攻撃から次の予兆が始まるまでの秒数（0 以上）。</param>
        /// <param name="windup">予兆の秒数（0 より大きい）。</param>
        /// <param name="firstInterval">作ってから最初の予兆が始まるまでの秒数（0 以上）。</param>
        public AttackCycle(float interval, float windup, float firstInterval)
        {
            if (interval < 0f) throw new ArgumentOutOfRangeException(nameof(interval), "Interval must not be negative.");
            if (windup <= 0f) throw new ArgumentOutOfRangeException(nameof(windup), "Windup must be positive.");
            if (firstInterval < 0f) throw new ArgumentOutOfRangeException(nameof(firstInterval), "First interval must not be negative.");
            _interval = interval;
            _windup = windup;
            _wait = firstInterval;
        }

        public AttackPhase Phase { get; private set; }

        /// <summary>予兆の進み具合（0〜1）。待っている間は 0。</summary>
        public float Progress => Phase == AttackPhase.Telegraphing ? Math.Min(_elapsed / _windup, 1f) : 0f;

        /// <summary>時間を進める。この Tick で予兆が終わって攻撃する瞬間なら true。</summary>
        public bool Tick(float deltaTime) => Tick(deltaTime, true);

        /// <summary>
        /// 時間を進める。この Tick で予兆が終わって攻撃する瞬間なら true。
        /// canStartTelegraph が false の間は、待ちが終わっても予兆を始めず「いつでも始められる」所で止めておき、
        /// true になった Tick ですぐ予兆を始める（その Tick では撃たない）。予兆の途中は false でも進めて撃つ。
        /// </summary>
        public bool Tick(float deltaTime, bool canStartTelegraph)
        {
            if (deltaTime < 0f) throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time must not be negative.");
            _elapsed += deltaTime;
            if (Phase == AttackPhase.Waiting && _elapsed >= _wait)
            {
                if (!canStartTelegraph)
                {
                    _elapsed = _wait;
                    _held = true;
                    return false;
                }
                _elapsed = _held ? 0f : _elapsed - _wait;   // 止めていた所から始めた Tick では撃たない
                _held = false;
                Phase = AttackPhase.Telegraphing;
            }
            if (Phase == AttackPhase.Telegraphing && _elapsed >= _windup)
            {
                _elapsed = 0f;
                _wait = _interval;
                Phase = AttackPhase.Waiting;
                return true;
            }
            return false;
        }

        /// <summary>待ちの最初に戻す（止まっていた敵が動き出すときなど）。戻したあとは interval だけ待つ。</summary>
        public void Reset()
        {
            Phase = AttackPhase.Waiting;
            _elapsed = 0f;
            _wait = _interval;
            _held = false;
        }
    }
}
