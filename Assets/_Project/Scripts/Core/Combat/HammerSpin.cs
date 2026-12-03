using System;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// ハンマーを振り回す動き1回分。ハンマーの先の向き（度）を一定の速さで回し、決めた秒数で止まる。
    /// 当たりは、この Tick で回った扇形（前の向き〜今の向き、届く距離まで）の中に相手がいるか（Sweeps）で見る。
    /// 1フレームで大きく回っても、通り過ぎた相手を取りこぼさない。
    /// </summary>
    public sealed class HammerSpin
    {
        readonly float _degreesPerSecond;
        readonly float _seconds;
        float _remaining;

        /// <param name="degreesPerSecond">1秒に回る角度（度）。負なら逆回り。</param>
        /// <param name="seconds">回る秒数（0 より大きい）。</param>
        public HammerSpin(float degreesPerSecond, float seconds)
        {
            if (seconds <= 0f) throw new ArgumentOutOfRangeException(nameof(seconds), "Seconds must be positive.");
            _degreesPerSecond = degreesPerSecond;
            _seconds = seconds;
        }

        public bool IsSpinning { get; private set; }

        /// <summary>ハンマーの先の今の向き（度）。</summary>
        public float Angle { get; private set; }

        /// <summary>直前の Tick の前の向き（度）。</summary>
        public float PreviousAngle { get; private set; }

        /// <summary>startDegrees の向きから回り始める。</summary>
        public void Start(float startDegrees)
        {
            IsSpinning = true;
            Angle = startDegrees;
            PreviousAngle = startDegrees;
            _remaining = _seconds;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime < 0f) throw new ArgumentOutOfRangeException(nameof(deltaTime), "Delta time must not be negative.");
            if (!IsSpinning) return;
            float step = Math.Min(deltaTime, _remaining);
            PreviousAngle = Angle;
            Angle += _degreesPerSecond * step;
            _remaining -= step;
            if (_remaining <= 0f) IsSpinning = false;
        }

        /// <summary>origin を中心に、fromDegrees から toDegrees まで回った扇形（半径 reach）の中に target がいれば true。向きの大小は問わない。</summary>
        public static bool Sweeps(Vector2 origin, Vector2 target, float reach, float fromDegrees, float toDegrees)
        {
            var offset = target - origin;
            if (offset.sqrMagnitude > reach * reach) return false;
            if (offset.sqrMagnitude < 1e-8f) return true;
            float low = Math.Min(fromDegrees, toDegrees);
            float arc = Math.Abs(toDegrees - fromDegrees);
            if (arc >= 360f) return true;
            float bearing = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            return Mathf.Repeat(bearing - low, 360f) <= arc;
        }
    }
}
