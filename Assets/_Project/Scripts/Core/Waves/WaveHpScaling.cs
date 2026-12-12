using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// ふつうの敵の HP を、ウェーブが進むほど増やすための計算（HP だけ。防御力はない）。
    /// ウェーブ1つごとに「元の HP × 伸びの割合」を足す。ウェーブ1は元のまま。中ボス・ボスには Multiplier を使わない（出るたびの伸びは TierScaling）。
    /// 後半（LateGrowth）の上乗せは、ふつうの敵にも中ボス・ボスにも足す。
    /// </summary>
    public static class WaveHpScaling
    {
        /// <summary>ウェーブ wave（1 から）の HP の倍率。</summary>
        public static float Multiplier(int wave, float growthPerWave)
        {
            if (wave < 1) throw new ArgumentOutOfRangeException(nameof(wave), "Wave must be 1 or more.");
            if (growthPerWave < 0f) throw new ArgumentOutOfRangeException(nameof(growthPerWave), "Growth must not be negative.");
            return 1f + growthPerWave * (wave - 1);
        }

        /// <summary>
        /// 後半の上乗せ（倍率に足す分）。fromWave より前は 0。fromWave からはウェーブ1つごとに growthPerWave を足す（fromWave で1つ分）。
        /// ふつうの敵は Multiplier に足し、中ボス・ボスは 1 に足して掛ける。
        /// </summary>
        public static float LateGrowth(int wave, int fromWave, float growthPerWave)
        {
            if (wave < 1) throw new ArgumentOutOfRangeException(nameof(wave), "Wave must be 1 or more.");
            if (fromWave < 1) throw new ArgumentOutOfRangeException(nameof(fromWave), "From wave must be 1 or more.");
            if (growthPerWave < 0f) throw new ArgumentOutOfRangeException(nameof(growthPerWave), "Growth must not be negative.");
            if (wave < fromWave) return 0f;
            return growthPerWave * (wave - fromWave + 1);
        }

        /// <summary>HP に倍率を掛ける。四捨五入（.5 は 0 から遠い側）。1 より小さくしない。</summary>
        public static int Apply(int hp, float multiplier)
        {
            return Math.Max(1, (int)Math.Round(hp * (double)multiplier, MidpointRounding.AwayFromZero));
        }
    }
}
