using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// プレイヤーを追い、近づいたら間隔ごとに足を止めて、足元に薄い赤い円を出してから床に炎を残す動き（地面燃焼型 Burner）。
    /// 炎は決めた秒数で消え、範囲の中にいると間隔ごとにダメージを受ける。炎は敵が倒れても残る。速さは EnemyDefinition.MoveSpeed。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/BurnerBehavior")]
    public sealed class BurnerBehaviorDefinition : EnemyBehaviorDefinition
    {
        [SerializeField, Tooltip("この距離まで近づくと、炎を出す間隔を数え始める（ユニット）")] float _triggerRange = 7f;
        [SerializeField, Tooltip("炎を出してから次の予兆が始まるまでの秒数")] float _interval = 3f;
        [SerializeField, Tooltip("足元の赤い円が広がるまでの秒数（止まっている）")] float _windupSeconds = 0.8f;
        [SerializeField, Tooltip("炎の半径（赤い円の大きさ、ユニット）")] float _flameRadius = 1.8f;
        [SerializeField, Tooltip("炎が燃えている秒数")] float _burnSeconds = 4f;
        [SerializeField, Tooltip("炎の上にいるとき、ダメージを受ける間隔（秒）")] float _damageInterval = 0.5f;
        [SerializeField, Tooltip("1回に受けるダメージ")] int _flameDamage = 4;
        [SerializeField, Tooltip("炎の絵のプレハブ（ShotEffect）")] ShotEffectView _flamePrefab;
        [SerializeField, Tooltip("炎の絵の見た目の表")] SpriteVisual _flameVisual;
        [SerializeField, Tooltip("炎の絵にかける色（橙。赤は予兆の色なので使わない）")] Color _flameColor = new Color(1f, 0.55f, 0.1f, 0.6f);

        public float TriggerRange => _triggerRange;
        public float Interval => _interval;
        public float WindupSeconds => _windupSeconds;
        public float FlameRadius => _flameRadius;
        public float BurnSeconds => _burnSeconds;
        public float DamageInterval => _damageInterval;
        public int FlameDamage => _flameDamage;
        public ShotEffectView FlamePrefab => _flamePrefab;
        public SpriteVisual FlameVisual => _flameVisual;
        public Color FlameColor => _flameColor;

        public override IEnemyBehavior Create() => new BurnerBehavior(this);
    }
}
