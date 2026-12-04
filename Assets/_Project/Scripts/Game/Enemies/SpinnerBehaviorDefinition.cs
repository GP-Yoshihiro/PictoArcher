using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 近づいて、回る範囲に赤い円を広げてから、ハンマーを振り回しながら近づく動き（ハンマー回転型 Spinner）。
    /// 回っている間は円と、ハンマーの向きの赤い線を出す。1回の回転でプレイヤーに当たるのは1度だけ。速さは EnemyDefinition.MoveSpeed。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/SpinnerBehavior")]
    public sealed class SpinnerBehaviorDefinition : EnemyBehaviorDefinition
    {
        [SerializeField, Tooltip("この距離まで近づいたら、振り回す支度を始める（ユニット）")] float _triggerRange = 4f;
        [SerializeField, Tooltip("振り回し終わってから次の予兆が始まるまでの秒数")] float _interval = 2f;
        [SerializeField, Tooltip("赤い円が回る範囲まで広がるまでの秒数（止まっている）")] float _windupSeconds = 0.8f;
        [SerializeField, Tooltip("振り回す秒数")] float _spinSeconds = 1.5f;
        [SerializeField, Tooltip("1秒に回る角度（度）")] float _degreesPerSecond = 540f;
        [SerializeField, Tooltip("ハンマーの届く距離（赤い円の半径、ユニット）")] float _hammerReach = 2.5f;
        [SerializeField, Tooltip("当たりに足す、プレイヤーの体の半径（ユニット）")] float _targetRadius = 0.4f;
        [SerializeField] int _hammerDamage = 20;
        [SerializeField, Tooltip("振り回している間の速さの割合（1 でふだんの速さ）")] float _spinMoveFactor = 0.5f;
        [SerializeField, Tooltip("ハンマーの向きの赤い線の太さ（ユニット）")] float _lineWidth = 0.5f;

        public float TriggerRange => _triggerRange;
        public float Interval => _interval;
        public float WindupSeconds => _windupSeconds;
        public float SpinSeconds => _spinSeconds;
        public float DegreesPerSecond => _degreesPerSecond;
        public float HammerReach => _hammerReach;
        public float TargetRadius => _targetRadius;
        public int HammerDamage => _hammerDamage;
        public float SpinMoveFactor => _spinMoveFactor;
        public float LineWidth => _lineWidth;

        public override IEnemyBehavior Create() => new SpinnerBehavior(this);
    }
}
