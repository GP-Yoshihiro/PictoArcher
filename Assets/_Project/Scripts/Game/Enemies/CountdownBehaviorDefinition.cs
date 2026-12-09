using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// プレイヤーを追い、出てから決めた秒数がたつと、プレイヤーに即死か大ダメージを与えて消える動き（時間制限型 Countdown）。
    /// 頭の上に ⏱ と残り秒数、最後の数秒は画面の縁が赤く点滅する。即死か大ダメージかは調整値（設計書 §18、プレイテストで決める）。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/Enemy/CountdownBehavior")]
    public sealed class CountdownBehaviorDefinition : EnemyBehaviorDefinition
    {
        [SerializeField, Tooltip("出てから時間切れまでの秒数")] float _timeLimitSeconds = 20f;
        [SerializeField, Tooltip("最後のこの秒数だけ、画面の縁を赤く点滅させる")] float _warningSeconds = 3f;
        [SerializeField, Tooltip("オンなら時間切れでプレイヤーが即死。オフなら Big Damage を与える")] bool _instantKill = true;
        [SerializeField, Tooltip("即死にしないときの時間切れのダメージ")] int _bigDamage = 50;
        [SerializeField, Tooltip("縁の点滅の速さ（1秒に何回）")] float _flashBlinksPerSecond = 2f;
        [SerializeField, Tooltip("縁の点滅のいちばん濃いときの濃さ（0〜1）")] float _flashMaxAlpha = 0.55f;
        [SerializeField, Tooltip("頭の上の ⏱ と秒数、縁の点滅のプレハブ")] CountdownView _viewPrefab;

        public float TimeLimitSeconds => _timeLimitSeconds;
        public float WarningSeconds => _warningSeconds;
        public bool InstantKill => _instantKill;
        public int BigDamage => _bigDamage;
        public float FlashBlinksPerSecond => _flashBlinksPerSecond;
        public float FlashMaxAlpha => _flashMaxAlpha;
        public CountdownView ViewPrefab => _viewPrefab;

        // 時間切れは体で行う攻撃なので、ボスは借りずにこの敵を呼ぶ
        public override bool LendsAttack => false;

        public override IEnemyBehavior Create() => new CountdownBehavior(this);
    }
}
