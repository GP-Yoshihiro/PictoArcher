using System;
using PictoArcher.Core;

namespace PictoArcher.Game
{
    /// <summary>
    /// 戦いの出来事を音の頼みに変える（BattleScene が作る）。撃つ、当てる・倒す、被弾、拾う、レベルアップ、カード、ウェーブの全滅。
    /// 休みに入ったら次のウェーブの曲を頼む（同じ曲なら AudioSystem が流したままにする）。
    /// 燃焼・毒・雷・自爆の数え終わりでは当てた音を鳴らさない（小さなダメージが続いて鳴りっぱなしにしないため）。
    /// </summary>
    public sealed class BattleSoundSystem : ITickable, IDisposable
    {
        readonly IEnemyEvents _enemies;
        readonly IPlayerEvents _player;
        readonly PickupSystem _pickups;
        readonly LevelUpSystem _levelUp;
        readonly RunSystem _run;
        bool _finalCleared;
        readonly AudioRequests _requests;
        readonly SoundId _shot;
        bool _wasChoosing;

        public BattleSoundSystem(IEnemyEvents enemies, IPlayerEvents player, PickupSystem pickups, LevelUpSystem levelUp,
            RunSystem run, WeaponId weapon, AudioRequests requests)
        {
            _enemies = enemies;
            _player = player;
            _pickups = pickups;
            _levelUp = levelUp;
            _run = run;
            _requests = requests;
            _shot = ShotSoundOf(weapon);
            _wasChoosing = levelUp.IsChoosing;
            _enemies.Damaged += HandleEnemyDamaged;
            _enemies.Died += HandleEnemyDied;
            _player.Fired += HandleFired;
            _player.Damaged += HandlePlayerDamaged;
            _player.Died += HandlePlayerDied;
            _pickups.Collected += HandleCollected;
            _levelUp.SkillTaken += HandleSkillTaken;
            _run.RestStarted += HandleRestStarted;
            _run.FinalCleared += HandleFinalCleared;
        }

        // カードの選択が開いた Tick に1回だけ鳴らす
        public void Tick(float deltaTime)
        {
            bool choosing = _levelUp.IsChoosing;
            if (choosing && !_wasChoosing) _requests.Play(SoundId.LevelUp);
            _wasChoosing = choosing;
        }

        static SoundId ShotSoundOf(WeaponId weapon)
        {
            switch (weapon)
            {
                case WeaponId.Laser: return SoundId.ShotLaser;
                case WeaponId.Launcher: return SoundId.ShotLauncher;
                default: return SoundId.ShotGun;
            }
        }

        // 倒した当たりは Died の音だけにする
        void HandleEnemyDamaged(DamageReport report)
        {
            if (report.Killed) return;
            if (report.Kind == DamageKind.Direct) _requests.Play(SoundId.EnemyHit);
            else if (report.Kind == DamageKind.Explosion) _requests.Play(SoundId.Explosion);
        }

        // 中ボスとボス（ボスの HP バーを出す敵）は重い音
        void HandleEnemyDied(EnemyDeath death)
            => _requests.Play(death.Definition != null && death.Definition.ShowsBossBar ? SoundId.BossKilled : SoundId.EnemyKilled);

        void HandleFired() => _requests.Play(_shot);

        void HandlePlayerDamaged(int amount) => _requests.Play(SoundId.PlayerDamaged);

        void HandlePlayerDied() => _requests.Play(SoundId.PlayerDied);

        void HandleCollected(PickupKind kind, int amount)
            => _requests.Play(kind == PickupKind.Coin ? SoundId.PickupCoin : SoundId.PickupExperience);

        void HandleSkillTaken(SkillId skill, int stacks) => _requests.Play(SoundId.CardChosen);

        // 50 をクリアした休みは、ウェーブの音の代わりにクリアの音（FinalCleared は RestStarted より先に来る）
        void HandleRestStarted(int nextWave)
        {
            _requests.Play(_finalCleared ? SoundId.RunCleared : SoundId.WaveCleared);
            _finalCleared = false;
            _requests.PlayBattleMusic(nextWave);
        }

        void HandleFinalCleared() => _finalCleared = true;

        public void Dispose()
        {
            _run.FinalCleared -= HandleFinalCleared;
            _run.RestStarted -= HandleRestStarted;
            _levelUp.SkillTaken -= HandleSkillTaken;
            _pickups.Collected -= HandleCollected;
            _player.Died -= HandlePlayerDied;
            _player.Damaged -= HandlePlayerDamaged;
            _player.Fired -= HandleFired;
            _enemies.Died -= HandleEnemyDied;
            _enemies.Damaged -= HandleEnemyDamaged;
        }
    }
}
