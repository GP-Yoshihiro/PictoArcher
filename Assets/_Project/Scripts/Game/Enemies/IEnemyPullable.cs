using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>引き寄せられる敵（「敵の死亡時に吸い寄せ」）。IEnemyTarget に足さず別にして、既存の敵の実装を変えない。</summary>
    public interface IEnemyPullable
    {
        /// <summary>seconds の間、center へ speed で引き寄せる。</summary>
        void Pull(Vector2 center, float speed, float seconds);
    }
}
