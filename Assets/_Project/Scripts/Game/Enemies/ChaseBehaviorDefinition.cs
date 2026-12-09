using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>プレイヤーを追って体当たりする動き。速さは EnemyDefinition.MoveSpeed。</summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/ChaseBehavior")]
    public sealed class ChaseBehaviorDefinition : EnemyBehaviorDefinition
    {
        // 体当たりは体で行う攻撃なので、ボスは借りずにこの敵を呼ぶ
        public override bool LendsAttack => false;

        public override IEnemyBehavior Create() => new ChaseBehavior();
    }
}
