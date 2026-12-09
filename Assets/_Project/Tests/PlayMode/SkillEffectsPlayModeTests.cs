using System.Collections;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PictoArcher.Tests.PlayMode
{
    // 強化の後半（炎・雷・死亡時の爆発・経験値・小型機）が、本物の敵と System でつながって動くことの確認
    public class SkillEffectsPlayModeTests
    {
        sealed class FakePlayer : ITarget, IHittable, IPlayerStatus
        {
            public Vector2 Position { get; set; } = new Vector2(50f, 0f);
            public bool IsAlive => true;
            public int Hp { get; set; } = 100;
            public int MaxHp { get; set; } = 100;
            public bool IsDead => false;
            public bool IsInvulnerable => false;
            public void TakeHit(Damage damage) { }
        }

        GameObject _canvas;
        EnemyRegistry _registry;
        FakePlayer _player;
        EnemySystem _enemies;
        PlayerProjectileSystem _shots;
        LevelUpSystem _levelUp;
        SkillEffectSystem _effects;
        ElementEffectSystem _elements;
        DeathEffectSystem _deaths;
        EnemyDefinition _chaser;
        SkillCatalog _catalog;
        System.Collections.Generic.List<DamageReport> _reports;

        [SetUp]
        public void SetUp()
        {
            SaveFileIsolation.Clear();
            _canvas = new GameObject("Canvas", typeof(Canvas));
            var cards = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/CardSelect.prefab"), _canvas.transform).GetComponent<CardSelectView>();
            var settings = AssetDatabase.LoadAssetAtPath<LevelUpSettings>("Assets/_Project/Data/Player/LevelUpSettings.asset");
            _catalog = AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/SkillCatalog.asset");
            _chaser = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Chaser.asset");
            _player = new FakePlayer();
            _registry = new EnemyRegistry();
            var telegraph = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/SpawnTelegraph.prefab").GetComponent<SpawnTelegraphView>();
            var telegraphSettings = AssetDatabase.LoadAssetAtPath<SpawnTelegraphSettings>("Assets/_Project/Data/Enemies/SpawnTelegraphSettings.asset");
            var attack = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/AttackTelegraph.prefab").GetComponent<AttackTelegraphView>();
            _enemies = new EnemySystem(_registry, telegraph, telegraphSettings, attack, new EnemyProjectileSystem(_player), _player, _player);
            var shot = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/PlayerShot.prefab").GetComponent<PlayerProjectileView>();
            var effect = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/ShotEffect.prefab").GetComponent<ShotEffectView>();
            _shots = new PlayerProjectileSystem(_registry, shot, effect);
            _levelUp = new LevelUpSystem(settings, _catalog, cards, _player, new System.Random(1));
            _elements = new ElementEffectSystem(_shots, _registry, _catalog);
            _deaths = new DeathEffectSystem(_catalog, _levelUp, _enemies, _registry, _shots);
            _reports = new System.Collections.Generic.List<DamageReport>();
            _enemies.Damaged += _reports.Add;
        }

        [TearDown]
        public void TearDown()
        {
            _deaths.Dispose();
            _elements.Dispose();
            _effects?.Dispose();
            _levelUp.Dispose();
            _enemies.Dispose();
            _shots.Dispose();
            Object.Destroy(_canvas);
        }

        IEnemyTarget Spawn(Vector2 position)
        {
            IEnemyTarget spawned = null;
            void Capture(IEnemyTarget e) => spawned = e;
            _enemies.Spawned += Capture;
            _enemies.Spawn(_chaser, position, 0.1f);
            _enemies.Tick(0.2f);
            _enemies.Spawned -= Capture;
            Assert.IsNotNull(spawned);
            return spawned;
        }

        [UnityTest]
        public IEnumerator Burn_HitByABeam_KeepsDamagingOverTime()
        {
            // 炎は ShotTraits に入れるだけなので、SkillEffectSystem の代わりに調整値から直接入れる
            var fire = _catalog.DefinitionOf(SkillId.Fire);
            _shots.Traits.Burn = new StatusEffect(StatusKind.Burn, fire.Seconds, fire.AmountPerStack, fire.SecondarySeconds);
            var enemy = Spawn(new Vector2(5f, 0f));
            int before = enemy.IsAlive ? ((EnemyUnit)enemy).Hp : 0;

            _shots.FireBeam(Vector2.zero, Vector2.right, 10f, 0.5f, 1, null, 0.2f, 0.1f);
            for (int i = 0; i < 8; i++) _enemies.Tick(0.25f);

            Assert.Less(((EnemyUnit)enemy).Hp, before - 3, "当たった 1 のほかに、炎で減る");
            Assert.IsTrue(_reports.Exists(r => r.Kind == DamageKind.Burn));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Lightning_ChainsToTheNearbyEnemy()
        {
            var lightning = _catalog.DefinitionOf(SkillId.Lightning);
            _shots.Traits.ChainCount = Mathf.RoundToInt(lightning.SecondaryAmount);
            _shots.Traits.ChainDamageRatio = 1f;
            _shots.Traits.ChainRange = lightning.Distance;
            var near = Spawn(new Vector2(5f, 0f));
            var other = Spawn(new Vector2(5f, 3f));
            int before = ((EnemyUnit)other).Hp;

            _shots.FireBeam(Vector2.zero, Vector2.right, 10f, 0.5f, 5, null, 0.2f, 0.1f);

            Assert.Less(((EnemyUnit)near).Hp, ((EnemyUnit)near).MaxHp);
            Assert.Less(((EnemyUnit)other).Hp, before, "線の外の敵にも雷が飛ぶ");
            Assert.IsTrue(_reports.Exists(r => r.Kind == DamageKind.Lightning));
            yield return null;
        }

        [UnityTest]
        public IEnumerator DeathBlastRing_HurtsNeighboursWhenAnEnemyDies()
        {
            _levelUp.Grant(SkillId.DeathBlastRing, 1);
            var dying = Spawn(new Vector2(5f, 0f));
            var neighbour = Spawn(new Vector2(6f, 0f));
            var far = Spawn(new Vector2(5f, 20f));

            dying.TakeHit(new Damage(1000));
            _deaths.Tick(0f);

            Assert.Less(((EnemyUnit)neighbour).Hp, ((EnemyUnit)neighbour).MaxHp, "近くの敵は爆発を受ける");
            Assert.AreEqual(((EnemyUnit)far).MaxHp, ((EnemyUnit)far).Hp, "遠くの敵は受けない");
            Assert.IsTrue(_reports.Exists(r => r.Kind == DamageKind.Explosion));
            yield return null;
        }

        [UnityTest]
        public IEnumerator DeathPull_MarksNeighboursForPulling()
        {
            _levelUp.Grant(SkillId.DeathPull, 1);
            var dying = Spawn(new Vector2(0f, 8f));
            var neighbour = Spawn(new Vector2(2f, 8f));
            var before = neighbour.Position;

            dying.TakeHit(new Damage(1000));
            _deaths.Tick(0f);
            for (int i = 0; i < 5; i++)
            {
                _enemies.Tick(0.1f);
                yield return new WaitForFixedUpdate();
            }

            Assert.Less(Vector2.Distance(neighbour.Position, new Vector2(0f, 8f)), Vector2.Distance(before, new Vector2(0f, 8f)) - 0.2f, "死んだ位置へ近づく");
        }

        [UnityTest]
        public IEnumerator DeathPull_WaitsForTheCooldown()
        {
            _levelUp.Grant(SkillId.DeathPull, 1);
            float cooldown = _catalog.DefinitionOf(SkillId.DeathPull).SecondarySeconds;
            // FakePlayer は右（+x）にいるので、追いかけると隣の敵は倒れた位置から離れる。近づくのは吸い寄せだけ
            var first = Spawn(new Vector2(-6f, 8f));
            var firstNeighbour = Spawn(new Vector2(-4f, 8f));
            var second = Spawn(new Vector2(2f, 8f));
            var secondNeighbour = Spawn(new Vector2(4f, 8f));
            float firstX = first.Position.x;
            float secondX = second.Position.x;
            float firstGap = Mathf.Abs(firstNeighbour.Position.x - firstX);
            float secondGap = Mathf.Abs(secondNeighbour.Position.x - secondX);

            // 1体目で吸い寄せが起き、すぐ後の2体目はクールタイムの間なので起きない
            first.TakeHit(new Damage(1000));
            _deaths.Tick(0f);
            second.TakeHit(new Damage(1000));
            _deaths.Tick(0f);
            for (int i = 0; i < 5; i++)
            {
                _enemies.Tick(0.1f);
                yield return new WaitForFixedUpdate();
            }

            Assert.Less(Mathf.Abs(firstNeighbour.Position.x - firstX), firstGap - 0.2f, "1体目の周りは吸い寄せられる");
            Assert.GreaterOrEqual(Mathf.Abs(secondNeighbour.Position.x - secondX), secondGap - 0.05f, "クールタイムの間は吸い寄せが起きない");

            // クールタイムが明けると、また起きる
            _deaths.Tick(cooldown + 0.1f);
            var third = Spawn(secondNeighbour.Position - new Vector2(2f, 0f));
            float thirdX = third.Position.x;
            float thirdGap = Mathf.Abs(secondNeighbour.Position.x - thirdX);
            third.TakeHit(new Damage(1000));
            _deaths.Tick(0f);
            for (int i = 0; i < 5; i++)
            {
                _enemies.Tick(0.1f);
                yield return new WaitForFixedUpdate();
            }

            Assert.Less(Mathf.Abs(secondNeighbour.Position.x - thirdX), thirdGap - 0.2f, "クールタイムが明けると吸い寄せられる");
        }

        [UnityTest]
        public IEnumerator ExpGainUp_RaisesTheMultiplier()
        {
            _levelUp.ExperienceBoost.Multiplier = TierScaling.Scale(1f, _catalog.DefinitionOf(SkillId.ExpGainUp).AmountPerStack, 1);
            Assert.Greater(_levelUp.ExperienceBoost.Multiplier, 1.2f);
            Assert.AreEqual(5, _levelUp.ExperienceBoost.Apply(4));
            yield return null;
        }
    }
}
