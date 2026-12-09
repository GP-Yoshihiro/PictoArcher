using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// ふつうの敵がプレイヤーに与えるダメージを、後半のウェーブで増やすための計算。
    /// fromWave より前は元のまま。fromWave からはウェーブ1つごとに「元のダメージ × 伸びの割合」を足す（fromWave で1つ分）。
    /// 中ボス・ボスには使わない。
    /// </summary>
    public static class WaveDamageScaling
    {
        /// <summary>ウェーブ wave（1 から）のダメージの倍率。</summary>
        public static float Multiplier(int wave, int fromWave, float growthPerWave)
        {
            if (wave < 1) throw new ArgumentOutOfRangeException(nameof(wave), "Wave must be 1 or more.");
            if (fromWave < 1) throw new ArgumentOutOfRangeException(nameof(fromWave), "From wave must be 1 or more.");
            if (growthPerWave < 0f) throw new ArgumentOutOfRangeException(nameof(growthPerWave), "Growth must not be negative.");
            if (wave < fromWave) return 1f;
            return 1f + growthPerWave * (wave - fromWave + 1);
        }

        /// <summary>ダメージに倍率を掛ける。四捨五入（.5 は 0 から遠い側）。0 以下はそのまま、正なら 1 より小さくせず、int を超えない。</summary>
        public static int Apply(int damage, float multiplier)
        {
            if (damage <= 0) return damage;
            double scaled = Math.Round(damage * (double)multiplier, MidpointRounding.AwayFromZero);
            if (scaled >= int.MaxValue) return int.MaxValue;
            return Math.Max(1, (int)scaled);
        }
    }
}
