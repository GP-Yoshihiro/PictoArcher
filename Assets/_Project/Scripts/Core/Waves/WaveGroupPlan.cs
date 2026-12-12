using System;

namespace PictoArcher.Core
{
    /// <summary>
    /// 5ウェーブを1組にして、2種類の雑魚 A・B を組で出すときの数と並び。
    /// 組の中の割合は 1回目 A×3、2回目 B×3、3回目 A×3＋B×1、4回目 A×1＋B×3、5回目 ボス＋A×1＋B×1。これに倍率を掛ける。
    /// </summary>
    public static class WaveGroupPlan
    {
        public const int WavesPerGroup = 5;
        const int BossSlot = WavesPerGroup - 1;

        /// <summary>何組目か（0 が最初。ウェーブ 1〜5 が 0）。</summary>
        public static int Group(int wave) => (CheckWave(wave) - 1) / WavesPerGroup;

        /// <summary>組の中の何回目か（0〜4。4 がボスの回）。</summary>
        public static int Slot(int wave) => (CheckWave(wave) - 1) % WavesPerGroup;

        /// <summary>組の最後（中ボス・ボス）の回か。</summary>
        public static bool IsBossWave(int wave) => Slot(wave) == BossSlot;

        /// <summary>このウェーブに出す A と B の数（ボスは数えない）。scale は1以上の倍率。</summary>
        public static void Counts(int wave, int scale, out int a, out int b)
        {
            if (scale < 1) throw new ArgumentOutOfRangeException(nameof(scale), "Scale must be 1 or more.");
            BaseCounts(Slot(wave), out a, out b);
            a *= scale;
            b *= scale;
        }

        // 組の中の何回目かごとの、倍率 1 のときの A と B の数
        static void BaseCounts(int slot, out int a, out int b)
        {
            switch (slot)
            {
                case 0: a = 3; b = 0; return;
                case 1: a = 0; b = 3; return;
                case 2: a = 3; b = 1; return;
                case 3: a = 1; b = 3; return;
                default: a = 1; b = 1; return;
            }
        }

        /// <summary>
        /// A と B をなるべく均等に混ぜた並び（true が B）。少ない方を等間隔に置く（A6・B2 なら A A A B A A A B）。
        /// ウェーブの段階は並びの前から分けるので、どの段階にも両方が入りやすい。
        /// </summary>
        public static bool[] Order(int a, int b)
        {
            if (a < 0) throw new ArgumentOutOfRangeException(nameof(a), "Count must not be negative.");
            if (b < 0) throw new ArgumentOutOfRangeException(nameof(b), "Count must not be negative.");
            int total = a + b;
            var order = new bool[total];
            for (int i = 0; i < total; i++) order[i] = (i + 1) * b / total > i * b / total;
            return order;
        }

        static int CheckWave(int wave)
        {
            if (wave < 1) throw new ArgumentOutOfRangeException(nameof(wave), "Wave must be 1 or more.");
            return wave;
        }
    }
}
