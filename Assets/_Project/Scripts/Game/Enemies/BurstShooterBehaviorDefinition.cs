using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 近づいて止まり、太い赤い線で予告してから、同じ向きに弾を続けて撃つ動き（五発連射型 BurstShooter）。
    /// 向きは予兆が始まった瞬間に決まり、連射の間は動かない。速さは EnemyDefinition.MoveSpeed。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/BurstShooterBehavior")]
    public sealed class BurstShooterBehaviorDefinition : EnemyBehaviorDefinition
    {
        [SerializeField] EnemyProjectileDefinition _projectile;
        [SerializeField, Tooltip("この距離まで近づいたら止まって狙う（ユニット）")] float _attackRange = 7f;
        [SerializeField, Tooltip("連射が終わってから次の予兆が始まるまでの秒数")] float _interval = 2.5f;
        [SerializeField, Tooltip("出てから最初の予兆が始まるまでの秒数（何をする敵かを早く見せる）")] float _firstDelaySeconds = 0.5f;
        [SerializeField, Tooltip("太い赤い線を出してから撃ち始めるまでの秒数")] float _windupSeconds = 1f;
        [SerializeField, Tooltip("1回の連射で撃つ弾の数")] int _burstCount = 5;
        [SerializeField, Tooltip("弾と弾の間の秒数")] float _shotGapSeconds = 0.15f;
        [SerializeField, Tooltip("赤い線の長さ（ユニット）")] float _lineLength = 12f;
        [SerializeField, Tooltip("赤い線の太さ（ユニット。ふつうの単発より太くして見分ける）")] float _lineWidth = 0.8f;

        public EnemyProjectileDefinition Projectile => _projectile;
        public float AttackRange => _attackRange;
        public float Interval => _interval;
        public float FirstDelaySeconds => _firstDelaySeconds;
        public float WindupSeconds => _windupSeconds;
        public int BurstCount => _burstCount;
        public float ShotGapSeconds => _shotGapSeconds;
        public float LineLength => _lineLength;
        public float LineWidth => _lineWidth;

        public override IEnemyBehavior Create() => new BurstShooterBehavior(this);
    }
}
