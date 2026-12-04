using System;
using PictoArcher.Core;

namespace PictoArcher.Game
{
    /// <summary>
    /// 手触り。敵に当てた・倒したとき、プレイヤーがダメージを受けたときに、一瞬時間を止め（GameClock のヒットストップ）、画面を揺らす（GameContext.Shake）。
    /// 揺れをカメラに入れるのは RootScene。燃焼・毒の小さなダメージでは止めない。当てた・倒したときの止めは、それぞれ決めた間隔に1回まで。
    /// </summary>
    public sealed class HitFeelSystem : ITickable, IDisposable
    {
        readonly IEnemyEvents _enemies;
        readonly IPlayerEvents _player;
        readonly GameClock _clock;
        readonly ScreenShake _shake;
        readonly HitFeelSettings _settings;
        readonly IntervalGate _hitGate;
        readonly IntervalGate _killGate;

        public HitFeelSystem(IEnemyEvents enemies, IPlayerEvents player, GameClock clock, ScreenShake shake, HitFeelSettings settings)
        {
            _enemies = enemies;
            _player = player;
            _clock = clock;
            _shake = shake;
            _settings = settings;
            _hitGate = new IntervalGate(settings.HitStopInterval);
            _killGate = new IntervalGate(settings.KillStopInterval);
            _shake.StepSeconds = settings.ShakeStepSeconds;
            _enemies.Damaged += HandleDamaged;
            _enemies.Died += HandleDied;
            _player.Damaged += HandlePlayerDamaged;
        }

        // 間隔はスケールなしの時間で数える（止まっている間も進む）
        public void Tick(float deltaTime)
        {
            _hitGate.Tick(_clock.UnscaledDeltaTime);
            _killGate.Tick(_clock.UnscaledDeltaTime);
        }

        /// <summary>揺れをすぐに止める（カードを選ぶとき、Pause を開くとき）。</summary>
        public void ClearShake() => _shake.Clear();

        void HandleDamaged(DamageReport report)
        {
            if (report.Killed)
            {
                // 続けて倒しても止まりっぱなしにならないよう、止めは間隔に1回まで。揺れは毎回頼む
                if (_killGate.TryPass()) _clock.RequestHitStop(_settings.KillStopSeconds);
                _shake.Request(_settings.KillShakeAmplitude, _settings.KillShakeSeconds);
                return;
            }
            if (!IsImpact(report.Kind) || !_hitGate.TryPass()) return;
            Feel(_settings.HitStopSeconds, _settings.HitShakeAmplitude, _settings.HitShakeSeconds);
        }

        // 中ボス・ボスは倒したときの Damaged のあとに Died が届くので、強いほうで上書きする
        void HandleDied(EnemyDeath death)
        {
            if (death.Definition == null || !death.Definition.ShowsBossBar) return;
            Feel(_settings.BossKillStopSeconds, _settings.BossKillShakeAmplitude, _settings.BossKillShakeSeconds);
        }

        void HandlePlayerDamaged(int amount)
            => Feel(_settings.PlayerHitStopSeconds, _settings.PlayerHitShakeAmplitude, _settings.PlayerHitShakeSeconds);

        void Feel(float stopSeconds, float shakeAmplitude, float shakeSeconds)
        {
            _clock.RequestHitStop(stopSeconds);
            _shake.Request(shakeAmplitude, shakeSeconds);
        }

        // 弾・爆発・雷のような「当たった」手応えのあるもの。燃焼・毒は毎秒の小さなダメージなので除く
        static bool IsImpact(DamageKind kind)
            => kind == DamageKind.Direct || kind == DamageKind.Explosion || kind == DamageKind.Lightning;

        public void Dispose()
        {
            _player.Damaged -= HandlePlayerDamaged;
            _enemies.Died -= HandleDied;
            _enemies.Damaged -= HandleDamaged;
            _shake.Clear();
        }
    }
}
