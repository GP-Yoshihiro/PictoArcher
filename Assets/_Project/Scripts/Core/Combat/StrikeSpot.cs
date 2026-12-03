using System;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>落雷の場所と予兆の大きさの決め方。場所は予兆が始まる時点で1回だけ決め、そのあとプレイヤーが動いても変えない。</summary>
    public static class StrikeSpot
    {
        /// <summary>
        /// 狙う位置を中心に、半径 scatterRadius の円の中のどこかを返す（scatterRadius が 0 ならちょうどそこ）。
        /// angle01 と distance01（どちらも 0〜1）は乱数から渡す。distance01 の平方根を使うので、円の中に均等にばらける。
        /// </summary>
        public static Vector2 Choose(Vector2 target, float scatterRadius, float angle01, float distance01)
        {
            if (scatterRadius < 0f) throw new ArgumentOutOfRangeException(nameof(scatterRadius), "Scatter radius must not be negative.");
            if (scatterRadius == 0f) return target;
            float angle = Clamp01(angle01) * 2f * (float)Math.PI;
            float distance = scatterRadius * (float)Math.Sqrt(Clamp01(distance01));
            return target + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * distance;
        }

        /// <summary>予兆の赤い円の半径。progress（0〜1）で startRadius から endRadius（落ちる範囲）まで縮む。</summary>
        public static float TelegraphRadius(float progress, float startRadius, float endRadius)
        {
            if (startRadius < 0f) throw new ArgumentOutOfRangeException(nameof(startRadius), "Start radius must not be negative.");
            if (endRadius < 0f) throw new ArgumentOutOfRangeException(nameof(endRadius), "End radius must not be negative.");
            return startRadius + (endRadius - startRadius) * Clamp01(progress);
        }

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
