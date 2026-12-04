using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>チュートリアル（ウェーブ0）：1体目 → カード → 2体目 → ウェーブ1。本物の RunDefinition.asset とつないだ Tutorial.asset で回す。</summary>
    public class TutorialPlayModeTests
    {
        const float Step = 0.1f;

        sealed class FakePlayer : ITarget, IHittable, IPlayerStatus
        {
            public Vector2 Position { get; set; } = new Vector2(0f, -2f);
            public bool IsAlive => !IsDead;
            public bool IsDead { get; set; }
            public int Hp => 100;
            public int MaxHp => 100;
            public bool IsInvulnerable => false;
            public void TakeHit(Damage damage) { }
        }

        GameObject _canvas;
        CardSelectView _cards;
        EnemyRegistry _registry;
        FakePlayer _player;
        EnemySystem _enemies;
        WaveSpawnSystem _waves;
        LevelUpSystem _levelUp;
        TutorialSystem _tutorial;
        RunSystem _run;
        readonly List<IEnemyTarget> _spawned = new List<IEnemyTarget>();
        int _cleared;

        [SetUp]
        public void SetUp()
        {
            _canvas = new GameObject("Canvas", typeof(Canvas));
            var cardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/CardSelect.prefab");
            _cards = Object.Instantiate(cardPrefab, _canvas.transform).GetComponent<CardSelectView>();
            var levelUpSettings = AssetDatabase.LoadAssetAtPath<LevelUpSettings>("Assets/_Project/Data/Player/LevelUpSettings.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/SkillCatalog.asset");
            var run = AssetDatabase.LoadAssetAtPath<RunDefinition>("Assets/_Project/Data/Waves/RunDefinition.asset");
            var telegraph = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/SpawnTelegraph.prefab").GetComponent<SpawnTelegraphView>();
            var telegraphSettings = AssetDatabase.LoadAssetAtPath<SpawnTelegraphSettings>("Assets/_Project/Data/Enemies/SpawnTelegraphSettings.asset");
            var attack = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/AttackTelegraph.prefab").GetComponent<AttackTelegraphView>();

            _registry = new EnemyRegistry();
            _player = new FakePlayer();
            _spawned.Clear();
            _cleared = 0;
            _enemies = new EnemySystem(_registry, telegraph, telegraphSettings, attack, new EnemyProjectileSystem(_player), _player, _player);
            _enemies.Spawned += e => _spawned.Add(e);
            _waves = new WaveSpawnSystem(_enemies);
            _levelUp = new LevelUpSystem(levelUpSettings, catalog, _cards, _player, new System.Random(1));
            Assert.IsNotNull(run.Tutorial, "RunDefinition.asset に Tutorial.asset をつなぐ");
            _tutorial = new TutorialSystem(run.Tutorial, _enemies, _levelUp);
            _tutorial.Cleared += () => _cleared++;
            _run = new RunSystem(run, _waves, _player, 0, _tutorial);
            _run.Begin();
        }

        [TearDown]
        public void TearDown()
        {
            _run.Dispose();
            _tutorial.Dispose();
            _levelUp.Dispose();
            _waves.Dispose();
            _enemies.Dispose();
            _registry.Clear();
            Object.Destroy(_canvas);
        }

        // BattleScene と同じ順に回す（カードを選んでいる間は戦いを進めない）
        void Tick(float seconds)
        {
            for (float t = 0f; t < seconds - 0.0001f; t += Step)
            {
                if (!_levelUp.IsChoosing)
                {
                    _enemies.Tick(Step);
                    _waves.Tick(Step);
                    _tutorial.Tick(Step);
                    _run.Tick(Step);
                }
                _levelUp.Tick(Step);
            }
        }

        void KillAll()
        {
            var alive = new List<IEnemyTarget>(_registry.Active);
            for (int i = 0; i < alive.Count; i++) alive[i].TakeHit(new Damage(100000));
        }

        Button Card(int i) => _cards.transform.Find("Panel/Card" + i).GetComponent<Button>();

        [UnityTest]
        public IEnumerator FirstPlay_TeachesWithTwoEnemiesAndACard_ThenMovesToWave1()
        {
            Assert.AreEqual(0, _run.CurrentWave, "初めて遊ぶとウェーブ0から");
            Assert.AreEqual(1, _enemies.PendingCount, "1体目の予兆だけが出る");
            Tick(1f);
            Assert.AreEqual(1, _spawned.Count);

            KillAll();
            Tick(Step);
            Assert.IsTrue(_levelUp.IsChoosing, "1体目を倒すと必ずカードが出る");
            Assert.AreEqual(2, _levelUp.Level);
            Tick(3f);
            Assert.AreEqual(0, _enemies.PendingCount, "カードを選んでいる間は2体目を出さない");

            Card(0).onClick.Invoke();
            Tick(Step);
            Assert.IsFalse(_levelUp.IsChoosing);
            Tick(2f);
            Assert.AreEqual(2, _spawned.Count, "カードを選び終えると2体目が出る");
            Assert.AreEqual(0, _run.CurrentWave);

            KillAll();
            Tick(Step);
            Assert.AreEqual(1, _cleared, "2体目を倒すとチュートリアルが終わる");
            Assert.AreEqual(1, _run.CurrentWave, "終わると 1/50 になる");
            Assert.AreEqual(0, _enemies.PendingCount, "休みの間はまだ出さない");
            Tick(2f);
            Assert.Greater(_enemies.PendingCount + _spawned.Count, 2, "休みのあとウェーブ1が始まる");
            yield return null;
        }
    }
}
