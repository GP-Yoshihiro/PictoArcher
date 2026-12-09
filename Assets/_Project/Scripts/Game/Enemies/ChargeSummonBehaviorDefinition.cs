using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// ボスA の動き：近づく → 赤い線で予告して突進 → 近づく → 赤い予兆つきで雑魚を呼ぶ → くり返す（設計書 §8 ボスA）。
    /// 範囲攻撃の登場回（ウェーブ20）からは、雑魚を呼んだあとに「近づく → 赤い円をためて範囲攻撃」を足す。
    /// 間隔を縮める登場回（ウェーブ30・40）からは、攻撃と攻撃の間に近づく秒数を縮める（予告の秒数は変えない）。
    /// 近づく速さは EnemyDefinition.MoveSpeed。HP と速さの伸びは EnemyDefinition の登場ごとの伸び。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/ChargeSummonBehavior")]
    public sealed class ChargeSummonBehaviorDefinition : EnemyBehaviorDefinition
    {
        [SerializeField, Tooltip("攻撃と攻撃の間に近づく秒数")] float _approachSeconds = 1.5f;
        [SerializeField, Tooltip("突進の前に赤い線を出して止まる秒数")] float _chargeWindupSeconds = 0.8f;
        [SerializeField, Tooltip("突進の速さ（ユニット/秒）")] float _chargeSpeed = 14f;
        [SerializeField, Tooltip("突進する距離（赤い線の長さ）")] float _chargeDistance = 9f;
        [SerializeField, Tooltip("赤い線の太さ")] float _chargeLineWidth = 2f;
        [SerializeField, Tooltip("呼ぶ雑魚の予兆の秒数。その間ボスは止まる")] float _summonWindupSeconds = 1f;
        [SerializeField, Tooltip("呼ぶ雑魚")] EnemyDefinition _summonEnemy;
        [SerializeField, Tooltip("1回に呼ぶ数")] int _summonCount = 3;
        [SerializeField, Tooltip("組の雑魚 A・B の攻撃を借りるギミックの調整値。ウェーブに組があれば、自分の攻撃と交互に出す。空ならギミックを出さない")] BossGimmickDefinition _gimmick;
        [SerializeField, Tooltip("ボスから雑魚を出す位置までの距離")] float _summonDistance = 3f;
        [SerializeField, Tooltip("雑魚を出してよい範囲（床の内側）")] Rect _summonArea = new Rect(-6f, -10.5f, 12f, 21f);

        [Header("範囲攻撃（ウェーブ20から）")]
        [SerializeField, Min(0), Tooltip("この登場回から範囲攻撃を足す（0 が最初の登場。1 でウェーブ20）")] int _areaFromTier = 1;
        [SerializeField, Tooltip("赤い円が広がりきるまでの秒数。その間ボスは止まって「ため」の動きをする")] float _areaWindupSeconds = 1.2f;
        [SerializeField, Tooltip("範囲攻撃の半径（ユニット）。中心は予告を始めたときのプレイヤーの位置")] float _areaRadius = 2.5f;
        [SerializeField, Tooltip("範囲攻撃のダメージ")] int _areaDamage = 20;
        [SerializeField, Tooltip("爆発の絵を出している秒数（ダメージは出た瞬間の1回だけ）")] float _areaSeconds = 0.25f;
        [SerializeField, Tooltip("爆発の絵のプレハブ（ShotEffect）")] ShotEffectView _areaPrefab;
        [SerializeField, Tooltip("爆発の絵の見た目の表")] SpriteVisual _areaVisual;
        [SerializeField, Tooltip("爆発の絵にかける色（赤は予兆の色なので使わない）")] Color _areaColor = new Color(1f, 0.6f, 0.15f, 0.85f);

        [Header("攻撃の間隔を縮める（ウェーブ30・40）")]
        [SerializeField, Min(0), Tooltip("この登場回から近づく秒数を縮める（2 でウェーブ30）")] int _fasterFromTier = 2;
        [SerializeField, Tooltip("1段ごとに縮める割合（0.2 で、ウェーブ30 は 0.8 倍、ウェーブ40 は 0.6 倍）")] float _intervalShrinkPerTier = 0.2f;
        [SerializeField, Range(0f, 1f), Tooltip("縮めても、元の秒数のこの割合より短くしない")] float _minIntervalShare = 0.5f;

        public float ApproachSeconds => _approachSeconds;
        public float ChargeWindupSeconds => _chargeWindupSeconds;
        public float ChargeSpeed => _chargeSpeed;
        public float ChargeDistance => _chargeDistance;
        public float ChargeLineWidth => _chargeLineWidth;
        public float SummonWindupSeconds => _summonWindupSeconds;
        public EnemyDefinition SummonEnemy => _summonEnemy;
        public BossGimmickDefinition Gimmick => _gimmick;
        public int SummonCount => _summonCount;
        public float SummonDistance => _summonDistance;
        public Rect SummonArea => _summonArea;
        public int AreaFromTier => _areaFromTier;
        public float AreaWindupSeconds => _areaWindupSeconds;
        public float AreaRadius => _areaRadius;
        public int AreaDamage => _areaDamage;
        public float AreaSeconds => _areaSeconds;
        public ShotEffectView AreaPrefab => _areaPrefab;
        public SpriteVisual AreaVisual => _areaVisual;
        public Color AreaColor => _areaColor;
        public int FasterFromTier => _fasterFromTier;
        public float IntervalShrinkPerTier => _intervalShrinkPerTier;
        public float MinIntervalShare => _minIntervalShare;

        public override IEnemyBehavior Create() => new ChargeSummonBehavior(this);
    }
}
