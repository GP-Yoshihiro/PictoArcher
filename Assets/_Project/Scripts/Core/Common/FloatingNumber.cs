using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// ダメージ数字1つの動き。始めてから決まった時間のあいだ上へ浮き（だんだんゆっくりに）、後ろの部分で薄くなって消える。
    /// 表示の方法は持たない（View が Rise と Alpha を写す）。
    /// </summary>
    public sealed class FloatingNumber
    {
        readonly float _duration;
        readonly float _riseDistance;
        readonly float _fadeStart;
        float _elapsed;

        /// <param name="duration">出てから消えるまでの秒数。</param>
        /// <param name="riseDistance">消えるまでに上へ動く距離（ユニット）。</param>
        /// <param name="fadeStart">薄くなり始める割合（0 なら最初から、1 なら消える瞬間まで薄くしない）。</param>
        public FloatingNumber(float duration, float riseDistance, float fadeStart)
        {
            if (duration <= 0f) throw new ArgumentOutOfRangeException(nameof(duration));
            _duration = duration;
            _riseDistance = riseDistance;
            _fadeStart = Math.Min(Math.Max(fadeStart, 0f), 0.999f);
        }

        public bool IsActive { get; private set; }
        /// <summary>進み具合（0〜1）。</summary>
        public float Progress => Math.Min(_elapsed / _duration, 1f);
        /// <summary>今、上へ浮いている距離。</summary>
        public float Rise => RiseAt(_elapsed, _duration, _riseDistance);

        /// <summary>出てから elapsed 秒たったときに浮いている距離。出した直後が速く、だんだん止まる。</summary>
        public static float RiseAt(float elapsed, float duration, float riseDistance)
        {
            float remaining = 1f - Math.Min(Math.Max(elapsed / duration, 0f), 1f);
            return riseDistance * (1f - remaining * remaining);
        }
        /// <summary>今の濃さ（1 が元の濃さ、0 が消えた）。</summary>
        public float Alpha
        {
            get
            {
                float p = Progress;
                if (p <= _fadeStart) return 1f;
                return 1f - (p - _fadeStart) / (1f - _fadeStart);
            }
        }

        public void Begin()
        {
            _elapsed = 0f;
            IsActive = true;
        }

        public void End() => IsActive = false;

        /// <summary>時間を進める。まだ出ているなら true、消えた（または出ていない）なら false。</summary>
        public bool Tick(float deltaTime)
        {
            if (!IsActive) return false;
            _elapsed += deltaTime;
            if (_elapsed >= _duration) IsActive = false;
            return IsActive;
        }
    }
}
