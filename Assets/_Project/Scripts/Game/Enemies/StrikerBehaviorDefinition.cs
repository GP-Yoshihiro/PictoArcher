using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// プレイヤーを追い、近づいたら間隔ごとに足を止めて、プレイヤーのいる場所に大きな赤い円を出し、縮み終わったらそこへ雷を落とす動き（落雷型 Striker）。
    /// 速さは EnemyDefinition.MoveSpeed。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/StrikerBehavior")]
    public sealed class StrikerBehaviorDefinition : EnemyBehaviorDefinition
    {
        [SerializeField, Tooltip("この距離まで近づくと、雷を落とす間隔を数え始める（ユニット）")] float _triggerRange = 9f;
        [SerializeField, Tooltip("雷が落ちてから次の予兆が始まるまでの秒数")] float _interval = 2.5f;
        [SerializeField, Tooltip("赤い円が縮み終わるまでの秒数（このあいだ敵は止まる）")] float _windupSeconds = 1.2f;
        [SerializeField, Tooltip("赤い円の最初の半径（縮み始めの大きさ、ユニット）")] float _telegraphStartRadius = 3.5f;
        [SerializeField, Tooltip("雷の半径（円が縮んだあとの大きさ、ユニット）")] float _strikeRadius = 1.5f;
        [SerializeField, Tooltip("狙う場所を、プレイヤーからどれだけばらけさせるか（半径、ユニット。0 ならプレイヤーのいる場所）")] float _scatterRadius = 0f;
        [SerializeField, Tooltip("雷のダメージ")] int _strikeDamage = 15;
        [SerializeField, Tooltip("稲妻の絵を出している秒数（ダメージは落ちた瞬間の1回だけ）")] float _strikeSeconds = 0.25f;
        [SerializeField, Tooltip("稲妻の絵のプレハブ（ShotEffect）")] ShotEffectView _strikePrefab;
        [SerializeField, Tooltip("稲妻の絵の見た目の表")] SpriteVisual _strikeVisual;
        [SerializeField, Tooltip("稲妻の絵にかける色（白。赤は予兆の色なので使わない）")] Color _strikeColor = new Color(1f, 1f, 1f, 0.9f);

        public float TriggerRange => _triggerRange;
        public float Interval => _interval;
        public float WindupSeconds => _windupSeconds;
        public float TelegraphStartRadius => _telegraphStartRadius;
        public float StrikeRadius => _strikeRadius;
        public float ScatterRadius => _scatterRadius;
        public int StrikeDamage => _strikeDamage;
        public float StrikeSeconds => _strikeSeconds;
        public ShotEffectView StrikePrefab => _strikePrefab;
        public SpriteVisual StrikeVisual => _strikeVisual;
        public Color StrikeColor => _strikeColor;

        public override IEnemyBehavior Create() => new StrikerBehavior(this);
    }
}
