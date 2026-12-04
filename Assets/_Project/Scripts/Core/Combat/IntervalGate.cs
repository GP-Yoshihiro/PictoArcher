using System;

namespace PictoArcher.Core
{
    /// <summary>決めた間隔に1回だけ通す門。通ったら間隔を数えはじめ、その間の試しは通さない。</summary>
    public sealed class IntervalGate
    {
        readonly float _interval;
        float _cooldown;

        public IntervalGate(float interval)
        {
            if (interval < 0f) throw new ArgumentOutOfRangeException(nameof(interval), "Interval must not be negative.");
            _interval = interval;
        }

        /// <summary>通せるなら true を返し、間隔を数えはじめる。</summary>
        public bool TryPass()
        {
            if (_cooldown > 0f) return false;
            _cooldown = _interval;
            return true;
        }

        public void Tick(float deltaTime) => _cooldown = Math.Max(0f, _cooldown - deltaTime);
    }
}
