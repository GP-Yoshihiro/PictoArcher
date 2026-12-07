using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 近づいて止まり、着く場所に赤い円を出してから弾を放物線で投げ、着いたところで爆発する動き（単発範囲型 Lobber）。
    /// 着く場所は予兆が始まった瞬間のプレイヤーの位置（遠ければ最大の距離まで）で、そのあとは動かない。速さは EnemyDefinition.MoveSpeed。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/LobberBehavior")]
    public sealed class LobberBehaviorDefinition : EnemyBehaviorDefinition
    {
        [SerializeField, Tooltip("投げる弾の見た目と速さ（飛ぶ時間 = 距離 ÷ 速さ）。当たりもダメージも持たない")] EnemyProjectileDefinition _shell;
        [SerializeField, Tooltip("この距離まで近づいたら止まって狙う（ユニット）")] float _attackRange = 8f;
        [SerializeField, Tooltip("投げられる最大の距離（ユニット）")] float _maxLobRange = 10f;
        [SerializeField, Tooltip("撃ってから次の予兆が始まるまでの秒数")] float _interval = 2.5f;
        [SerializeField, Tooltip("出てから最初の予兆が始まるまでの秒数（何をする敵かを早く見せる）")] float _firstDelaySeconds = 0.5f;
        [SerializeField, Tooltip("着く場所に赤い円が広がるまでの秒数")] float _windupSeconds = 0.8f;
        [SerializeField, Tooltip("弾が飛ぶ時間の下限（秒）。近くに投げても赤い円が見える時間を残す")] float _minFlightSeconds = 0.5f;
        [SerializeField, Tooltip("爆発の半径（赤い円の大きさ、ユニット）")] float _blastRadius = 2f;
        [SerializeField] int _blastDamage = 15;
        [SerializeField, Tooltip("爆発の絵を出しておく秒数")] float _blastSeconds = 0.25f;
        [SerializeField, Tooltip("爆発の絵のプレハブ（ShotEffect）")] ShotEffectView _blastPrefab;
        [SerializeField, Tooltip("爆発の絵の見た目の表")] SpriteVisual _blastVisual;
        [SerializeField, Tooltip("爆発の絵にかける色（橙など。赤は予兆の色なので使わない）")] Color _blastColor = new Color(1f, 0.6f, 0.15f, 0.85f);

        public EnemyProjectileDefinition Shell => _shell;
        public float AttackRange => _attackRange;
        public float MaxLobRange => _maxLobRange;
        public float Interval => _interval;
        public float FirstDelaySeconds => _firstDelaySeconds;
        public float WindupSeconds => _windupSeconds;
        public float MinFlightSeconds => _minFlightSeconds;
        public float BlastRadius => _blastRadius;
        public int BlastDamage => _blastDamage;
        public float BlastSeconds => _blastSeconds;
        public ShotEffectView BlastPrefab => _blastPrefab;
        public SpriteVisual BlastVisual => _blastVisual;
        public Color BlastColor => _blastColor;

        public override IEnemyBehavior Create() => new LobberBehavior(this);
    }
}
