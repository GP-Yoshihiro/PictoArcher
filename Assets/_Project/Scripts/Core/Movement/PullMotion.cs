using UnityEngine;

namespace PictoArcher.Core
{
    /// <summary>
    /// 「敵の死亡時に吸い寄せ」で、吸われる敵の速度。中心へ speed で進み、中心から stopDistance まで来たら止まる。
    /// 1 Tick で行き過ぎないよう、残りの距離を deltaTime で割った速さまでに抑える。
    /// </summary>
    public static class PullMotion
    {
        public static Vector2 Velocity(Vector2 position, Vector2 center, float speed, float stopDistance, float deltaTime)
        {
            var toward = center - position;
            float distance = toward.magnitude;
            if (distance <= stopDistance || distance <= 0f) return Vector2.zero;
            float capped = deltaTime > 0f ? Mathf.Min(speed, (distance - stopDistance) / deltaTime) : speed;
            return toward / distance * capped;
        }
    }
}
