using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>1発ぶんの撃ち方。Direction は長さ 1 の向き、Offset は撃つ位置のずれ、Delay は撃つまでの待ち秒（0 ならその場）。</summary>
    public struct ShotSpec
    {
        public Vector2 Direction;
        public Vector2 Offset;
        public float Delay;

        public ShotSpec(Vector2 direction, Vector2 offset, float delay)
        {
            Direction = direction;
            Offset = offset;
            Delay = delay;
        }
    }
}
