using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 時間制限型の残り時間。Tick で減らし、0 になった Tick で1回だけ true を返す。
    /// 表示の秒数（切り上げ。0 になるまで 0 は出ない）、最後の warningSeconds 秒の判定、画面の縁の赤い点滅の濃さを返す。
    /// </summary>
    public sealed class CountdownClock
    {
        readonly float _limit;
        readonly float _warning;
        float _elapsed;

        /// <param name="limitSeconds">制限の秒数（0 より大きい）。</param>
        /// <param name="warningSeconds">最後のこの秒数だけ点滅する（0 以上。0 なら点滅しない）。</param>
        public CountdownClock(float limitSeconds, float warningSeconds)
        {
            if (limitSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(limitSeconds), "Limit must be positive.");
            if (warningSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(warningSeconds), "Warning must not be negative.");
            _limit = limitSeconds;
            _warning = warningSeconds;
        }

        public bool IsExpired { get; private set; }

        /// <summary>残りの秒数（0 以上）。</summary>
        public float Remaining => Math.Max(_limit - _elapsed, 0f);

        /// <summary>頭の上に出す秒数。残りを切り上げる（0.2 秒残っていれば 1）。時間切れで 0。</summary>
        public int DisplaySeconds => (int)Math.Ceiling(Remaining);

        /// <summary>最後の warningSeconds 秒の間（時間切れの後は false）。</summary>
        public bool IsWarning => !IsExpired && _warning > 0f && Remaining <= _warning;

        /// <summary>時間を進め、この Tick で時間切れになったときだけ true（1回だけ）。</summary>
        public bool Tick(float deltaTime)
        {
            if (deltaTime < 0f) throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time must not be negative.");
            if (IsExpired) return false;
            _elapsed += deltaTime;
            if (_elapsed < _limit) return false;
            IsExpired = true;
            return true;
        }

        /// <summary>
        /// 画面の縁の赤い点滅の濃さ（0〜maxAlpha）。警告が始まった瞬間は 0 から始まり、1 秒に blinksPerSecond 回、なめらかに濃くなって薄くなる。
        /// 警告の間でなければ 0。
        /// </summary>
        public float FlashAlpha(float blinksPerSecond, float maxAlpha)
        {
            if (blinksPerSecond < 0f) throw new ArgumentOutOfRangeException(nameof(blinksPerSecond), "Blinks per second must not be negative.");
            if (maxAlpha < 0f) throw new ArgumentOutOfRangeException(nameof(maxAlpha), "Max alpha must not be negative.");
            if (!IsWarning) return 0f;
            float inWarning = Math.Max(_elapsed - Math.Max(_limit - _warning, 0f), 0f);
            double wave = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * blinksPerSecond * inWarning);
            return maxAlpha * (float)wave;
        }
    }
}
