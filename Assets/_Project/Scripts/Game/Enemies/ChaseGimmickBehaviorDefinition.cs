using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// プレイヤーを追って体当たりし、決まった秒数ごとに組のギミック（組の雑魚 A の攻撃のすぐあとに B の攻撃）をはさむ動き（中ボス）。
    /// ウェーブに組がなければ追うだけ。速さは EnemyDefinition.MoveSpeed。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/ChaseGimmickBehavior")]
    public sealed class ChaseGimmickBehaviorDefinition : EnemyBehaviorDefinition
    {
        [SerializeField, Tooltip("ギミックとギミックの間に追いかける秒数（最初のギミックもこの秒数のあと）")] float _chaseSeconds = 4f;
        [SerializeField, Tooltip("組の雑魚 A・B の攻撃を借りるギミックの調整値。空ならギミックを出さない")] BossGimmickDefinition _gimmick;

        public float ChaseSeconds => _chaseSeconds;
        public BossGimmickDefinition Gimmick => _gimmick;

        // 体当たりは体で行う攻撃なので、ほかのボスは借りずにこの敵を呼ぶ
        public override bool LendsAttack => false;

        public override IEnemyBehavior Create() => new ChaseGimmickBehavior(this);
    }
}
