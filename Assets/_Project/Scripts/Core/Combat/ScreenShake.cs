using System;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 画面の揺れ。頼まれた振れ幅から、長さの間にだんだん小さくなり、終わればちょうど 0 に戻る。
    /// 向きは決まった8方向を StepSeconds ごとに順に回す（乱数を使わない）。
    /// 時間はスケールなしで進める（ヒットストップで時間が止まっている間も揺れる）。
    /// </summary>
    public sealed class ScreenShake
    {
        const int DirectionCount = 8;
        const float Diagonal = 0.70710677f;

        // 決まった8方向を、左右・上下・斜めと反対向きが交互になる順に並べる（static の配列は持てないので switch で返す）
        static Vector2 DirectionAt(int index)
        {
            switch (index)
            {
                case 0: return new Vector2(1f, 0f);
                case 1: return new Vector2(-1f, 0f);
                case 2: return new Vector2(0f, 1f);
                case 3: return new Vector2(0f, -1f);
                case 4: return new Vector2(Diagonal, Diagonal);
                case 5: return new Vector2(-Diagonal, -Diagonal);
                case 6: return new Vector2(-Diagonal, Diagonal);
                default: return new Vector2(Diagonal, -Diagonal);
            }
        }

        float _amplitude;
        float _duration;
        float _remaining;
        float _elapsed;
        float _stepSeconds = 1f / 30f;

        /// <summary>向きを変える間隔（秒）。</summary>
        public float StepSeconds
        {
            get => _stepSeconds;
            set
            {
                if (value <= 0f) throw new ArgumentOutOfRangeException(nameof(value), "Step seconds must be positive.");
                _stepSeconds = value;
            }
        }

        public bool IsShaking => _remaining > 0f;

        /// <summary>今の揺れの大きさ（ユニット）。揺れていなければ 0。</summary>
        public float CurrentAmplitude => IsShaking ? _amplitude * (_remaining / _duration) : 0f;

        /// <summary>今のずれ。揺れていなければちょうど Vector2.zero。</summary>
        public Vector2 Offset
        {
            get
            {
                if (!IsShaking) return Vector2.zero;
                int step = (int)(_elapsed / _stepSeconds);
                return DirectionAt(step % DirectionCount) * CurrentAmplitude;
            }
        }

        /// <summary>amplitude（ユニット）で seconds 秒揺らす。今の揺れのほうが強ければ何もしない（弱い揺れで強い揺れを消さない）。</summary>
        public void Request(float amplitude, float seconds)
        {
            if (amplitude < 0f) throw new ArgumentOutOfRangeException(nameof(amplitude), "Amplitude must not be negative.");
            if (seconds < 0f) throw new ArgumentOutOfRangeException(nameof(seconds), "Seconds must not be negative.");
            if (amplitude <= 0f || seconds <= 0f) return;
            if (amplitude < CurrentAmplitude) return;
            _amplitude = amplitude;
            _duration = seconds;
            _remaining = seconds;
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (!IsShaking) return;
            _remaining = Math.Max(0f, _remaining - unscaledDeltaTime);
            _elapsed += unscaledDeltaTime;
            if (!IsShaking) _elapsed = 0f;
        }

        /// <summary>すぐに止める。</summary>
        public void Clear()
        {
            _remaining = 0f;
            _elapsed = 0f;
        }
    }
}
