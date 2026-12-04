using UnityEngine;

namespace PictoArcher.Game
{
    /// <summary>
    /// 手触り（ヒットストップと画面の揺れ）の調整値。止める秒はスケールなしの時間。
    /// 揺れの振れ幅はユニット（1 ユニット＝16px なので 0.0625 が 1px）。
    /// </summary>
    [CreateAssetMenu(menuName = "PictoArcher/HitFeelSettings")]
    public sealed class HitFeelSettings : ScriptableObject
    {
        [Header("敵に当てた（倒していない）")]
        [SerializeField, Min(0f), Tooltip("止める秒")] float _hitStopSeconds = 0.016f;
        [SerializeField, Min(0f), Tooltip("当てたときに止めるのは、この秒に1回まで（連射でカクカクさせない）")] float _hitStopInterval = 0.12f;
        [SerializeField, Min(0f), Tooltip("揺れの振れ幅（ユニット）")] float _hitShakeAmplitude = 0.0625f;
        [SerializeField, Min(0f), Tooltip("揺れの秒")] float _hitShakeSeconds = 0.06f;

        [Header("敵を倒した")]
        [SerializeField, Min(0f)] float _killStopSeconds = 0.04f;
        [SerializeField, Min(0f), Tooltip("倒したときの止めは、この秒に1回まで（燃焼や爆発でたくさん続けて倒しても止まりっぱなしにしない）")] float _killStopInterval = 0.15f;
        [SerializeField, Min(0f)] float _killShakeAmplitude = 0.125f;
        [SerializeField, Min(0f)] float _killShakeSeconds = 0.12f;

        [Header("中ボス・ボスを倒した")]
        [SerializeField, Min(0f)] float _bossKillStopSeconds = 0.15f;
        [SerializeField, Min(0f)] float _bossKillShakeAmplitude = 0.375f;
        [SerializeField, Min(0f)] float _bossKillShakeSeconds = 0.4f;

        [Header("プレイヤーがダメージを受けた")]
        [SerializeField, Min(0f)] float _playerHitStopSeconds = 0.06f;
        [SerializeField, Min(0f)] float _playerHitShakeAmplitude = 0.25f;
        [SerializeField, Min(0f)] float _playerHitShakeSeconds = 0.2f;

        [Header("揺れ方")]
        [SerializeField, Min(0.005f), Tooltip("揺れの向きを変える間隔（秒）")] float _shakeStepSeconds = 1f / 30f;

        public float HitStopSeconds => _hitStopSeconds;
        public float HitStopInterval => _hitStopInterval;
        public float HitShakeAmplitude => _hitShakeAmplitude;
        public float HitShakeSeconds => _hitShakeSeconds;
        public float KillStopSeconds => _killStopSeconds;
        public float KillStopInterval => _killStopInterval;
        public float KillShakeAmplitude => _killShakeAmplitude;
        public float KillShakeSeconds => _killShakeSeconds;
        public float BossKillStopSeconds => _bossKillStopSeconds;
        public float BossKillShakeAmplitude => _bossKillShakeAmplitude;
        public float BossKillShakeSeconds => _bossKillShakeSeconds;
        public float PlayerHitStopSeconds => _playerHitStopSeconds;
        public float PlayerHitShakeAmplitude => _playerHitShakeAmplitude;
        public float PlayerHitShakeSeconds => _playerHitShakeSeconds;
        public float ShakeStepSeconds => _shakeStepSeconds;
    }
}
