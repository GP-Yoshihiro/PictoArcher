using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 連射1回分：count 発を gapSeconds ごとに撃つ。Start した次の Tick で1発目、そのあと gapSeconds ごとに1発ずつ。
    /// Tick は、その Tick で撃つ弾の数を返す（大きく進めたら続けて複数）。
    /// </summary>
    public sealed class BurstSequence
    {
        readonly int _count;
        readonly float _gap;
        float _elapsed;
        int _fired;

        public BurstSequence(int count, float gapSeconds)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), "Count must be at least 1.");
            if (gapSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(gapSeconds), "Gap must not be negative.");
            _count = count;
            _gap = gapSeconds;
        }

        public bool IsActive { get; private set; }

        public void Start()
        {
            IsActive = true;
            _elapsed = 0f;
            _fired = 0;
        }

        public int Tick(float deltaTime)
        {
            if (deltaTime < 0f) throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time must not be negative.");
            if (!IsActive) return 0;
            _elapsed += deltaTime;
            int shots = 0;
            while (_fired < _count && _fired * _gap <= _elapsed)
            {
                _fired++;
                shots++;
            }
            if (_fired >= _count) IsActive = false;
            return shots;
        }
    }
}
