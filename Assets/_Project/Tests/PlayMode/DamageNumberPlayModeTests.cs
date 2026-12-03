using System;
using System.Collections;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PictoArcher.Tests.PlayMode
{
    public class DamageNumberPlayModeTests
    {
        sealed class FakeEnemies : IEnemyEvents
        {
            public event Action<DamageReport> Damaged;
            public event Action<EnemyDeath> Died { add { } remove { } }
            public void Hit(Vector2 at, int amount, bool killed = false) =>
                Damaged?.Invoke(new DamageReport(null, at, amount, DamageKind.Direct, killed));
            public bool HasListeners => Damaged != null;
        }

        FakeEnemies _enemies;
        DamageNumberSettings _settings;
        DamageNumberSystem _system;

        [SetUp]
        public void SetUp()
        {
            _enemies = new FakeEnemies();
            _settings = AssetDatabase.LoadAssetAtPath<DamageNumberSettings>("Assets/_Project/Data/Player/DamageNumberSettings.asset");
            _system = new DamageNumberSystem(_enemies, _settings);
        }

        [TearDown]
        public void TearDown() => _system.Dispose();

        static DamageNumberView[] Shown()
        {
            var all = Object.FindObjectsByType<DamageNumberView>(FindObjectsSortMode.None);
            return Array.FindAll(all, v => v.gameObject.activeSelf);
        }

        void TickFor(float seconds)
        {
            for (float t = 0f; t < seconds - 0.0001f; t += 0.02f) _system.Tick(0.02f);
        }

        [UnityTest]
        public IEnumerator Hit_ShowsTheAmountNearTheEnemy_ThenRisesAndDisappears()
        {
            _enemies.Hit(new Vector2(3f, 4f), 12);
            yield return null;
            var shown = Shown();
            Assert.AreEqual(1, shown.Length);
            Assert.AreEqual("12", shown[0].GetComponentInChildren<TMP_Text>().text);
            var start = shown[0].transform.position;
            Assert.AreEqual(3f + _settings.SpawnOffset.x, start.x, 0.01f);
            Assert.AreEqual(4f + _settings.SpawnOffset.y, start.y, 0.01f);

            TickFor(_settings.Duration * 0.5f);
            Assert.Greater(shown[0].transform.position.y, start.y, "上へ浮く");

            TickFor(_settings.Duration);
            Assert.AreEqual(0, Shown().Length, "時間が経つと消える");
            Assert.AreEqual(0, _system.ActiveCount);
        }

        [UnityTest]
        public IEnumerator Views_AreReused_NoneCreatedAfterStart()
        {
            int before = Object.FindObjectsByType<DamageNumberView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Assert.AreEqual(_settings.PoolSize, before, "最初に決まった数だけ作る");
            for (int i = 0; i < _settings.PoolSize * 3; i++) _enemies.Hit(Vector2.zero, i + 1);
            yield return null;
            Assert.AreEqual(_settings.PoolSize, Shown().Length, "多すぎるときは古いものを使い回す");
            int after = Object.FindObjectsByType<DamageNumberView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Assert.AreEqual(before, after, "数字が増えても作り足さない");
            TickFor(_settings.Duration * 2f);
            _enemies.Hit(Vector2.zero, 7);
            Assert.AreEqual(1, Shown().Length, "消えたものは使い回しに戻っている");
        }

        [UnityTest]
        public IEnumerator Dispose_UnsubscribesAndRemovesTheViews()
        {
            _system.Dispose();
            yield return null;
            Assert.IsFalse(_enemies.HasListeners, "Dispose で購読を外す");
            Assert.AreEqual(0, Object.FindObjectsByType<DamageNumberView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
            _system = new DamageNumberSystem(_enemies, _settings);   // TearDown 用
        }
    }
}
