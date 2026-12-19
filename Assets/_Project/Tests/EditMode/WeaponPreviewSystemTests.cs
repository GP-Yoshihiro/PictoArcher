using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public sealed class WeaponPreviewSystemTests
    {
        sealed class FakeCanvas : IWeaponPreviewCanvas
        {
            public int Begins;
            public int Ends;
            public void Begin() => Begins++;
            public void Draw(Sprite sprite, Vector2 center, Vector2 size, float degrees, bool mirrored, Color color) { }
            public void End() => Ends++;
        }

        readonly List<Object> _created = new List<Object>();
        WeaponPreviewSettings _settings;
        FakeCanvas _canvas;
        WeaponPreviewSystem _system;

        [SetUp]
        public void SetUp()
        {
            _settings = Make<WeaponPreviewSettings>();
            // 調整値の並びに左右されないよう、9 ユニット離して横に並べる
            Set(_settings, typeof(WeaponPreviewSettings), "_playerPosition", new Vector2(-4.5f, 0f));
            Set(_settings, typeof(WeaponPreviewSettings), "_targetPosition", new Vector2(4.5f, 0f));
            _canvas = new FakeCanvas();
            _system = new WeaponPreviewSystem(_settings, _canvas);
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            for (int i = 0; i < _created.Count; i++) Object.DestroyImmediate(_created[i]);
            _created.Clear();
        }

        [Test]
        public void Gun_FiresOncePerInterval()
        {
            _system.Show(Weapon<GunWeaponDefinition>(0.5f), null);

            _system.Tick(0.01f);
            Assert.That(_system.ShotsFired, Is.EqualTo(1), "見せ始めてすぐ1発目を撃つ");
            _system.Tick(0.25f);
            Assert.That(_system.ShotsFired, Is.EqualTo(1), "間隔の前は撃たない");
            _system.Tick(0.25f);
            Assert.That(_system.ShotsFired, Is.EqualTo(2), "間隔が来たら次を撃つ");
        }

        [Test]
        public void Gun_ShotDisappearsWhenItReachesTheTarget()
        {
            _system.Show(Weapon<GunWeaponDefinition>(10f), null);

            _system.Tick(0.01f);
            Assert.That(_system.ShotCount, Is.EqualTo(1));
            for (int i = 0; i < 10; i++) _system.Tick(0.1f);

            Assert.That(_system.ShotCount, Is.EqualTo(0), "的に入った弾は消える");
            Assert.That(_system.Hits, Is.EqualTo(1));
            Assert.That(_system.EffectCount, Is.EqualTo(0), "銃は爆発しない");
        }

        [Test]
        public void Gun_FastShotDoesNotSkipOverTheTargetInALongFrame()
        {
            var gun = Weapon<GunWeaponDefinition>(10f);
            Set(gun, typeof(GunWeaponDefinition), "_projectileSpeed", 100f);
            _system.Show(gun, null);

            _system.Tick(0.01f);
            _system.Tick(0.5f);

            Assert.That(_system.Hits, Is.EqualTo(1), "1フレームで的を飛び越えても当たる");
            Assert.That(_system.ShotCount, Is.EqualTo(0));
        }

        [Test]
        public void Laser_ShorterThanTheTargetKeepsItsOwnLength()
        {
            var laser = Weapon<LaserWeaponDefinition>(10f);
            Set(laser, typeof(LaserWeaponDefinition), "_length", 3f);
            _system.Show(laser, null);

            _system.Tick(0.01f);

            Assert.That(_system.LastBeamReach, Is.EqualTo(3f).Within(1e-4f), "届かない光線は定義の長さのまま");
            Assert.That(_system.Hits, Is.EqualTo(0));
        }

        [Test]
        public void Laser_BeamStopsAtTheNearSideOfTheTarget()
        {
            var laser = Weapon<LaserWeaponDefinition>(10f);
            _system.Show(laser, null);

            _system.Tick(0.01f);

            float expected = Vector2.Distance(_settings.PlayerPosition, _settings.TargetPosition) - _settings.TargetRadius;
            Assert.That(_system.LastBeamReach, Is.EqualTo(expected).Within(1e-4f), "光線は的の手前で止まる");
            Assert.That(_system.EffectCount, Is.EqualTo(1));
            Assert.That(_system.Hits, Is.EqualTo(1));

            _system.Tick(laser.ShowSeconds + 0.01f);
            Assert.That(_system.EffectCount, Is.EqualTo(0), "見せる秒数が過ぎたら光線は消える");
        }

        [Test]
        public void Launcher_ExplodesWhereItHitsTheTarget()
        {
            _system.Show(Weapon<LauncherWeaponDefinition>(10f), null);

            _system.Tick(0.01f);
            int effectsBeforeHit = _system.EffectCount;
            for (int i = 0; i < 10 && _system.ShotCount > 0; i++) _system.Tick(0.1f);

            Assert.That(effectsBeforeHit, Is.EqualTo(0));
            Assert.That(_system.ShotCount, Is.EqualTo(0), "当たった弾は消える");
            Assert.That(_system.EffectCount, Is.EqualTo(1), "当たった所で爆発する");
            Assert.That(_system.Hits, Is.EqualTo(1));
        }

        [Test]
        public void Show_ChangingTheWeaponClearsShotsAndRestartsTheTimer()
        {
            _system.Show(Weapon<GunWeaponDefinition>(10f), null);
            _system.Tick(0.01f);
            Assert.That(_system.ShotCount, Is.EqualTo(1));

            _system.Show(Weapon<LaserWeaponDefinition>(10f), null);
            Assert.That(_system.ShotCount, Is.EqualTo(0), "替えたら前の武器の弾は消える");
            Assert.That(_system.ShotsFired, Is.EqualTo(0));

            _system.Tick(0.01f);
            Assert.That(_system.ShotsFired, Is.EqualTo(1), "替えた武器はすぐ撃ち始める");
            Assert.That(_system.EffectCount, Is.EqualTo(1));
        }

        [Test]
        public void Tick_DrawsOneFramePerTick()
        {
            _system.Show(Weapon<GunWeaponDefinition>(0.5f), null);
            int begins = _canvas.Begins;

            _system.Tick(0.01f);

            Assert.That(_canvas.Begins, Is.EqualTo(begins + 1));
            Assert.That(_canvas.Ends, Is.EqualTo(_canvas.Begins));
        }

        T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        T Weapon<T>(float fireInterval) where T : WeaponDefinition
        {
            var weapon = Make<T>();
            Set(weapon, typeof(WeaponDefinition), "_fireInterval", fireInterval);
            return weapon;
        }

        static void Set(object target, System.Type type, string field, object value)
            => type.GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    }
}
