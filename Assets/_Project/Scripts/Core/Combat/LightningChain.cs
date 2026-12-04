using System.Collections.Generic;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 雷の連鎖先の選び方。最初に当たった敵から、いまの敵に一番近い（range 以内、ちょうども含む）まだ選んでいない敵へ、count 回までたどる。
    /// </summary>
    public static class LightningChain
    {
        /// <summary>
        /// results を、たどった順の positions の index で置き換え、その数を返す。
        /// excludedIndex は最初に当たった敵（選ばない）。なければ -1。
        /// </summary>
        public static int Build(Vector2 origin, IReadOnlyList<Vector2> positions, int excludedIndex, int count, float range, List<int> results)
        {
            results.Clear();
            var from = origin;
            float sqrRange = range * range;
            for (int link = 0; link < count; link++)
            {
                int best = -1;
                float bestSqr = float.MaxValue;
                for (int i = 0; i < positions.Count; i++)
                {
                    if (i == excludedIndex || results.Contains(i)) continue;
                    float sqr = (positions[i] - from).sqrMagnitude;
                    if (sqr > sqrRange || sqr >= bestSqr) continue;
                    best = i;
                    bestSqr = sqr;
                }
                if (best < 0) break;
                results.Add(best);
                from = positions[best];
            }
            return results.Count;
        }
    }
}
