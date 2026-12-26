using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// ウェーブの並び。0 はチュートリアル、1〜50 が本編で、50 が最後のボス（ここまで倒すとクリア）。
    /// 51 から先はエンドレスで、後半の 26〜50 の組をくり返す（51→26 … 75→50、76→26 …）。
    /// </summary>
    public static class WaveLayout
    {
        /// <summary>本編のウェーブの数。50 を倒すとクリア（そのあともエンドレスで続く）。</summary>
        public const int TotalWaves = 50;

        /// <summary>エンドレスでくり返す組の最初のウェーブ（後半の 26〜50）。</summary>
        public const int EndlessLoopFrom = 26;

        public static WaveKind GetKind(int wave)
        {
            if (wave < 0) throw new ArgumentOutOfRangeException(nameof(wave));
            if (wave == 0) return WaveKind.Tutorial;
            wave = SourceWave(wave);
            if (wave == TotalWaves) return WaveKind.FinalBoss;
            if (wave % 10 == 5) return WaveKind.MiniBoss;
            if (wave % 10 == 0) return WaveKind.Boss;
            return WaveKind.Combat;
        }

        /// <summary>ウェーブ wave（1 から）で使う本編のウェーブの番号。1〜50 はそのまま、51 から先は 26〜50 をくり返す。</summary>
        public static int SourceWave(int wave)
        {
            if (wave < 1) throw new ArgumentOutOfRangeException(nameof(wave));
            if (wave <= TotalWaves) return wave;
            int loop = TotalWaves - EndlessLoopFrom + 1;
            return EndlessLoopFrom + (wave - TotalWaves - 1) % loop;
        }

        /// <summary>50 を倒したあとのエンドレスのウェーブなら true。</summary>
        public static bool IsEndless(int wave) => wave > TotalWaves;
    }
}
