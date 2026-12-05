using System;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>当てた・倒した・被弾したときに、時間を止めて画面を揺らすか。</summary>
    public class HitFeelSystemTests
    {
        sealed class FakeEnemies : IEnemyEvents
        {
            public event Action<DamageReport> Damaged;
            public event Action<EnemyDeath> Died;
            public void Hit(DamageKind kind, bool killed = false) => Damaged?.Invoke(new DamageReport(null, Vector2.zero, 1, kind, killed));
            public void Die(EnemyDefinition definition) => Died?.Invoke(new EnemyDeath(definition, Vector2.zero, 0, 0));
            public bool HasListeners => Damaged != null || Died != null;
        }

        sealed class FakePlayer : IPlayerEvents
        {
            public event Action Fired { add { } remove { } }
            public event Action<int> Damaged;
            public event Action Died { add { } remove { } }
            public void Hit() => Damaged?.Invoke(1);
            public bool HasListeners => Damaged != null;
        }

        FakeEnemies _enemies;
        FakePlayer _player;
        GameClock _clock;
        ScreenShake _shake;
        HitFeelSettings _settings;
        HitFeelSystem _system;
        EnemyDefinition _boss;

        // 値はコードの既定値（HitFeelSettings.asset と同じ）
        [SetUp] public void SetUp()
        {
            _enemies = new FakeEnemies();
            _player = new FakePlayer();
            _clock = new GameClock();
            _shake = new ScreenShake();
            _settings = ScriptableObject.CreateInstance<HitFeelSettings>();
            _system = new HitFeelSystem(_enemies, _player, _clock, _shake, _settings);
        }

        [TearDown] public void TearDown()
        {
            _system.Dispose();
            Object.DestroyImmediate(_settings);
            if (_boss != null) Object.DestroyImmediate(_boss);
        }

        // 止まった長さを、スケールなしの時間で測る
        float StoppedSeconds()
        {
            float t = 0f;
            const float Dt = 0.001f;
            while (_clock.IsHitStopped && t < 5f) { _clock.Advance(Dt); t += Dt; }
            return t;
        }

        [TestCase(DamageKind.Direct)]
        [TestCase(DamageKind.Explosion)]
        [TestCase(DamageKind.Lightning)]
        public void Hit_StopsAndShakes(DamageKind kind)
        {
            _enemies.Hit(kind);
            Assert.IsTrue(_clock.IsHitStopped);
            Assert.AreEqual(_settings.HitShakeAmplitude, _shake.CurrentAmplitude, 1e-5f);
            Assert.AreEqual(_settings.HitStopSeconds, StoppedSeconds(), 0.002f);
        }

        [TestCase(DamageKind.Burn)]
        [TestCase(DamageKind.Poison)]
        public void SmallDamageOverTime_DoesNotStop(DamageKind kind)
        {
            _enemies.Hit(kind);
            Assert.IsFalse(_clock.IsHitStopped);
            Assert.IsFalse(_shake.IsShaking);
        }

        [Test] public void Hits_StopOnlyOncePerInterval()
        {
            _enemies.Hit(DamageKind.Direct);
            StoppedSeconds();
            _shake.Clear();
            _clock.Advance(0.05f);
            _system.Tick(0f);
            _enemies.Hit(DamageKind.Direct);
            Assert.IsFalse(_clock.IsHitStopped, "間隔の間の2回目は止めない");
            Assert.IsFalse(_shake.IsShaking);
            _clock.Advance(_settings.HitStopInterval);
            _system.Tick(0f);
            _enemies.Hit(DamageKind.Direct);
            Assert.IsTrue(_clock.IsHitStopped, "間隔がたてばまた止める");
        }

        [Test] public void Kill_StopsLongerAndShakesHarder_EvenFromBurn()
        {
            _enemies.Hit(DamageKind.Burn, killed: true);
            Assert.AreEqual(_settings.KillShakeAmplitude, _shake.CurrentAmplitude, 1e-5f);
            Assert.AreEqual(_settings.KillStopSeconds, StoppedSeconds(), 0.002f);
        }

        [Test] public void Kills_StopOnlyOncePerInterval_ButStillShake()
        {
            _enemies.Hit(DamageKind.Burn, killed: true);
            StoppedSeconds();
            _shake.Clear();
            _clock.Advance(0.05f);
            _system.Tick(0f);
            _enemies.Hit(DamageKind.Burn, killed: true);
            Assert.IsFalse(_clock.IsHitStopped, "続けて倒しても止まりっぱなしにしない");
            Assert.IsTrue(_shake.IsShaking, "揺れは毎回");
            _clock.Advance(_settings.KillStopInterval);
            _system.Tick(0f);
            _enemies.Hit(DamageKind.Burn, killed: true);
            Assert.IsTrue(_clock.IsHitStopped, "間隔がたてばまた止める");
        }

        [Test] public void BossKill_StopsLongest()
        {
            _boss = ScriptableObject.CreateInstance<EnemyDefinition>();
            SetBoss(_boss);
            _enemies.Hit(DamageKind.Direct, killed: true);
            _enemies.Die(_boss);
            Assert.AreEqual(_settings.BossKillShakeAmplitude, _shake.CurrentAmplitude, 1e-5f);
            Assert.AreEqual(_settings.BossKillStopSeconds, StoppedSeconds(), 0.002f);
        }

        [Test] public void OrdinaryDeath_DoesNotAddTheBossFeel()
        {
            _boss = ScriptableObject.CreateInstance<EnemyDefinition>();
            _enemies.Hit(DamageKind.Direct, killed: true);
            _enemies.Die(_boss);
            Assert.AreEqual(_settings.KillShakeAmplitude, _shake.CurrentAmplitude, 1e-5f);
        }

        [Test] public void PlayerDamaged_StopsAndShakes()
        {
            _player.Hit();
            Assert.AreEqual(_settings.PlayerHitShakeAmplitude, _shake.CurrentAmplitude, 1e-5f);
            Assert.AreEqual(_settings.PlayerHitStopSeconds, StoppedSeconds(), 0.002f);
        }

        [Test] public void Dispose_Unsubscribes_AndStopsTheShake()
        {
            _player.Hit();
            _system.Dispose();
            Assert.IsFalse(_enemies.HasListeners);
            Assert.IsFalse(_player.HasListeners);
            Assert.IsFalse(_shake.IsShaking);
            _system = new HitFeelSystem(new FakeEnemies(), new FakePlayer(), _clock, _shake, _settings);   // TearDown 用
        }

        static void SetBoss(EnemyDefinition definition)
        {
            var so = new UnityEditor.SerializedObject(definition);
            so.FindProperty("_showsBossBar").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
