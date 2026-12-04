using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>ファンネル（小型機）が自機の周りを回る位置。count 機を同じ間隔で円に並べ、baseDegrees だけ回す。</summary>
    public static class OrbitRing
    {
        /// <summary>index 番目の機の、自機からのずれ。count が 0 以下なら (0, 0)。</summary>
        public static Vector2 Offset(int index, int count, float baseDegrees, float radius)
        {
            if (count <= 0) return Vector2.zero;
            float degrees = baseDegrees + 360f * index / count;
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
        }

        /// <summary>角度を degreesPerSecond × deltaTime だけ進め、0 以上 360 未満に収める。</summary>
        public static float Advance(float baseDegrees, float degreesPerSecond, float deltaTime)
            => Mathf.Repeat(baseDegrees + degreesPerSecond * deltaTime, 360f);
    }
}
