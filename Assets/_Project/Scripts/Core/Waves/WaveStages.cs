using System;
using System.Collections.Generic;

namespace PictoArcher.Core
{
    /// <summary>
    /// 1ウェーブの敵を何段階（群れ）に分けて出すかの計算。
    /// 段階の数は「このウェーブから1つ増やす」の並びで決め、敵の数より多くしない。分けるときは前から均等に、余りは前の段階に足す。
    /// </summary>
    public static class WaveStages
    {
        /// <param name="extraStageFromWaves">昇順。wave がこの番号以上なら段階を1つ足す（[11, 31] なら 1〜10 は1段、11〜30 は2段、31〜 は3段）。</param>
        public static int Count(int wave, IReadOnlyList<int> extraStageFromWaves, int enemyCount)
        {
            if (wave < 1) throw new ArgumentOutOfRangeException(nameof(wave), "Wave must be 1 or more.");
            int count = 1;
            for (int i = 0; i < extraStageFromWaves.Count; i++)
            {
                if (i > 0 && extraStageFromWaves[i] <= extraStageFromWaves[i - 1]) throw new ArgumentException("Stage bands must be ascending.", nameof(extraStageFromWaves));
                if (wave >= extraStageFromWaves[i]) count++;
            }
            return Math.Max(1, Math.Min(count, enemyCount));
        }

        /// <summary>各段階に出す敵の数。余りは前の段階に1体ずつ足す（5体を2段なら 3・2）。</summary>
        public static int[] Split(int enemyCount, int stageCount)
        {
            if (enemyCount < 0) throw new ArgumentOutOfRangeException(nameof(enemyCount), "Enemy count must not be negative.");
            if (stageCount < 1) throw new ArgumentOutOfRangeException(nameof(stageCount), "Stage count must be 1 or more.");
            var sizes = new int[stageCount];
            int each = enemyCount / stageCount;
            int extra = enemyCount % stageCount;
            for (int i = 0; i < stageCount; i++) sizes[i] = each + (i < extra ? 1 : 0);
            return sizes;
        }
    }
}
