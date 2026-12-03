using System;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>放物線で投げる攻撃（単発範囲型）の着弾点と飛ぶ時間の計算。</summary>
    public static class LobShot
    {
        /// <summary>target に着弾する。origin から maxRange より遠ければ、その向きの maxRange の所にする。</summary>
        public static Vector2 Landing(Vector2 origin, Vector2 target, float maxRange)
        {
            var offset = target - origin;
            if (offset.sqrMagnitude <= maxRange * maxRange) return target;
            return origin + offset.normalized * maxRange;
        }

        /// <summary>飛ぶ時間。距離 ÷ 速さ。ただし minSeconds より短くしない（近くに投げても予兆の円が見える時間を残す）。</summary>
        public static float FlightSeconds(float distance, float speed, float minSeconds)
        {
            if (speed <= 0f) throw new ArgumentOutOfRangeException(nameof(speed), "Speed must be positive.");
            return Math.Max(distance / speed, minSeconds);
        }
    }
}
