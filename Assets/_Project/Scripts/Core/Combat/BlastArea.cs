using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 死亡時の爆発の当たり判定。縦・横の帯は中心から length の先まで、幅は片側 halfWidth。円は半径 length（halfWidth は使わない）。境界も当たる。
    /// </summary>
    public static class BlastArea
    {
        public static bool Contains(BlastShape shape, Vector2 center, Vector2 point, float length, float halfWidth)
        {
            var delta = point - center;
            switch (shape)
            {
                case BlastShape.Vertical: return Mathf.Abs(delta.x) <= halfWidth && Mathf.Abs(delta.y) <= length;
                case BlastShape.Horizontal: return Mathf.Abs(delta.y) <= halfWidth && Mathf.Abs(delta.x) <= length;
                default: return delta.sqrMagnitude <= length * length;
            }
        }
    }
}
