using System.Collections.Generic;
using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// まっすぐの光線（レーザー）が、どの敵に当たってどこまで伸びるか。
    /// 光線の上の敵に近い順に当たり、貫通の数だけ敵を抜ける。その次の敵（貫通なしなら最初の敵）で止まる。
    /// </summary>
    public static class BeamPath
    {
        /// <summary>
        /// origin から direction の向きへ長さ length（壁があれば壁まで）、太さの半分 radius の光線を出す。
        /// 当たる点の番号を近い順に hitIndices へ入れ（先に空にする）、光線の長さを返す。
        /// 当たるのは近い順に「貫通の数＋1」個まで（同じ距離なら一覧の先のもの）。上限まで当たったら最後に当たった点まで、
        /// そうでなければ length まで伸びる。direction は向きだけを使い、向きがなければ何にも当たらず 0 を返す。pierce が負なら 0。
        /// </summary>
        public static float Resolve(Vector2 origin, Vector2 direction, float length, float radius,
            IReadOnlyList<Vector2> points, int pierce, List<int> hitIndices)
        {
            hitIndices.Clear();
            // 向きのない光線はどこにも届かない
            if (direction.sqrMagnitude <= 0f) return 0f;
            var unit = direction.normalized;
            for (int i = 0; i < points.Count; i++)
            {
                if (!BeamHit.Hits(origin, unit, length, radius, points[i])) continue;
                // 近い順に並べて入れる（同じ距離なら先に入ったものが前）
                float along = Along(origin, unit, length, points[i]);
                int at = hitIndices.Count;
                while (at > 0 && Along(origin, unit, length, points[hitIndices[at - 1]]) > along) at--;
                hitIndices.Insert(at, i);
            }

            int maxHits = Mathf.Max(pierce, 0) + 1;
            if (hitIndices.Count < maxHits) return Mathf.Max(length, 0f);
            hitIndices.RemoveRange(maxHits, hitIndices.Count - maxHits);
            return Along(origin, unit, length, points[hitIndices[maxHits - 1]]);
        }

        // 光線の向きに沿った、origin から点までの距離（0〜length）
        static float Along(Vector2 origin, Vector2 unit, float length, Vector2 point)
            => Mathf.Clamp(Vector2.Dot(point - origin, unit), 0f, Mathf.Max(length, 0f));
    }
}
