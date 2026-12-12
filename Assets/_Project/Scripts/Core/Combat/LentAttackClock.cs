using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// ボスがほかの敵の攻撃を1回借りるときの、終わりの時計。
    /// 予告を一度出したあと、予告が tailSeconds 出ていなければ終わり（撃ち終わった）。予告を出さないままでも maxSeconds で終わる。
    /// </summary>
    public sealed class LentAttackClock
    {
        // 秒数を足していくと誤差で少し足りなくなるので、この分は終わったとみなす
        const float Epsilon = 1e-4f;

        readonly float _tailSeconds;
        readonly float _maxSeconds;
        float _elapsed;
        float _quiet;
        bool _telegraphed;

        public LentAttackClock(float tailSeconds, float maxSeconds)
        {
            if (tailSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(tailSeconds), "Tail must not be negative.");
            if (maxSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(maxSeconds), "Limit must be positive.");
            _tailSeconds = tailSeconds;
            _maxSeconds = maxSeconds;
        }

        /// <summary>はじめからにする（次の攻撃を借りる前に呼ぶ）。</summary>
        public void Restart()
        {
            _elapsed = 0f;
            _quiet = 0f;
            _telegraphed = false;
        }

        /// <summary>telegraphShown はこの Tick に予告を出したか。終わったら true を返す。</summary>
        public bool Tick(float deltaTime, bool telegraphShown)
        {
            _elapsed += deltaTime;
            if (telegraphShown)
            {
                _telegraphed = true;
                _quiet = 0f;
            }
            else if (_telegraphed)
            {
                _quiet += deltaTime;
            }
            return (_telegraphed && _quiet >= _tailSeconds - Epsilon) || _elapsed >= _maxSeconds - Epsilon;
        }
    }
}
