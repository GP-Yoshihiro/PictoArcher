using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>
    /// 敵の攻撃が本物のプレイヤー（PlayerSystem とプレハブの当たり）に届いて、HP が減るか。攻撃ごとに1つ。
    /// 敵の弾と、敵の体・地面・直接の攻撃の2つの入り口に「関所」を置き、確かめる攻撃のダメージだけを本物のプレイヤーへ通す。
    /// ほかの攻撃（接触など）が先に当たって無敵時間に入り、確かめたい攻撃が消えるのを防ぐため。
    /// </summary>
    public class EnemyAttackDamagePlayModeTests
    {
        const string DataPath = "Assets/_Project/Data/Enemies/";
        const float SpawnSeconds = 0.1f;

        sealed class FakeInput : IMoveInput
        {
            public Vector2 ReadMove(float sensitivity, float maxSpeed, float deltaTime) => Vector2.zero;
        }

        /// <summary>通すと決めたダメージだけを本物のプレイヤーに渡す。HP が実際に減ったものを、時刻とともに記録する。</summary>
        sealed class Gate : IHittable
        {
            readonly PlayerSystem _player;
            readonly Func<float> _clock;
            public Func<Damage, bool> Pass = _ => false;
            public readonly List<Damage> Landed = new List<Damage>();
            public readonly List<float> LandedAt = new List<float>();

            public Gate(PlayerSystem player, Func<float> clock)
            {
                _player = player;
                _clock = clock;
            }

            public readonly List<string> Seen = new List<string>();

            public void TakeHit(Damage damage)
            {
                Seen.Add($"{damage.Kind}:{damage.Amount}@{_clock():0.00}");
                if (!Pass(damage)) return;
                int before = _player.Hp;
                _player.TakeHit(damage);
                if (_player.Hp >= before) return;
                Landed.Add(damage);
                LandedAt.Add(_clock());
            }
        }

        readonly List<IEnemyTarget> _spawned = new List<IEnemyTarget>();
        PlayerSystem _player;
        PlayerProjectileSystem _playerShots;
        EnemyProjectileSystem _enemyShots;
        EnemySystem _system;
        Gate _shotGate;   // 敵の弾（EnemyProjectileSystem）から
        Gate _bodyGate;   // 接触・自爆・地面・直接の攻撃（EnemySystem）から
        readonly BoardFrameRequests _boardFrames = new BoardFrameRequests();   // 縁の点滅の枠の頼み（#142）
        float _now;

        [SetUp]
        public void SetUp()
        {
            SaveFileIsolation.Clear();
            _spawned.Clear();
            _now = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            _system?.Dispose();
            _enemyShots?.Dispose();
            _player?.Dispose();
            _playerShots?.Dispose();
            _system = null;
            _enemyShots = null;
            _player = null;
            _playerShots = null;
        }

        static EnemyDefinition Load(string name) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DataPath + name + ".asset");
        static int BulletDamage => AssetDatabase.LoadAssetAtPath<EnemyProjectileDefinition>(DataPath + "EnemyBullet.asset").Damage;
        static int Contact(string name) => Load(name).ContactDamage;
        static T Behavior<T>(string name) where T : class => Load(name).Behavior as T;
        static int SelfDestructDamage => Behavior<BomberBehaviorDefinition>("Bomber").BlastDamage;   // 組の相方（Bomber）から借りた自爆も同じ量

        void Setup(Vector2 playerPosition)
        {
            // プレイヤーは撃たないよう、敵の名簿とは別の空の名簿を見る
            var noTargets = new EnemyRegistry();
            var shotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/PlayerShot.prefab").GetComponent<PlayerProjectileView>();
            var effectPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Projectiles/ShotEffect.prefab").GetComponent<ShotEffectView>();
            _playerShots = new PlayerProjectileSystem(noTargets, shotPrefab, effectPrefab);
            _player = new PlayerSystem(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab").GetComponent<PlayerView>(),
                playerPosition,
                AssetDatabase.LoadAssetAtPath<PlayerStats>("Assets/_Project/Data/Player/PlayerStats.asset"),
                AssetDatabase.LoadAssetAtPath<PlayerVisual>("Assets/_Project/Data/Visuals/PlayerVisual.asset").Gun,
                AssetDatabase.LoadAssetAtPath<GunWeaponDefinition>("Assets/_Project/Data/Player/GunWeapon.asset").Create(),
                new FakeInput(), noTargets, _playerShots);

            _shotGate = new Gate(_player, () => _now);
            _bodyGate = new Gate(_player, () => _now);
            _enemyShots = new EnemyProjectileSystem(_shotGate);
            var spawn = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/SpawnTelegraph.prefab").GetComponent<SpawnTelegraphView>();
            var settings = AssetDatabase.LoadAssetAtPath<SpawnTelegraphSettings>(DataPath + "SpawnTelegraphSettings.asset");
            var attack = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/AttackTelegraph.prefab").GetComponent<AttackTelegraphView>();
            _system = new EnemySystem(new EnemyRegistry(), spawn, settings, attack, _enemyShots, _player, _bodyGate, boardFrames: _boardFrames);
            _system.Spawned += _spawned.Add;
        }

        /// <summary>BattleScene と同じ順に、物理の1歩ごとに進める。until が true になるか seconds 経ったら止める。</summary>
        IEnumerator Run(float seconds, Func<bool> until, Action<float> eachStep = null)
        {
            while (_now < seconds && !until())
            {
                float dt = Time.fixedDeltaTime;
                _player.Tick(dt);
                _system.Tick(dt);
                _enemyShots.Tick(dt);
                _now += dt;
                eachStep?.Invoke(dt);
                yield return new WaitForFixedUpdate();
            }
        }

        IEnumerator RunUntilLanded(Gate gate, float seconds) => Run(seconds, () => gate.Landed.Count > 0);

        // ボスは雑魚と同じ速さでプレイヤーを押し続ける（ここには壁がない）ので、雑魚が出たらボスを倒して、雑魚が追いつけるようにする
        // 最初に出したのがボス（_spawned[0]）で、そのあとに出たのは呼んだ雑魚、という前提。ボスより先にほかの敵を出すテストでは使えない
        void RemoveBossOnceSummonsAppear()
        {
            if (_spawned.Count > 1 && _spawned[0].IsAlive) _spawned[0].TakeHit(new Damage(1000000));
        }

        void AssertLanded(Gate gate, int amount, DamageKind kind, string attack)
        {
            Assert.Greater(gate.Landed.Count, 0, attack + " がプレイヤーに当たって HP が減る（届いたダメージ " + string.Join(", ", gate.Seen.Take(12))
                + $"／プレイヤーの位置 {_player.Position}／HP {_player.Hp}）");
            Assert.AreEqual(kind, gate.Landed[0].Kind, attack + " のダメージの種類");
            Assert.AreEqual(amount, gate.Landed[0].Amount, attack + " のダメージの量");
            Assert.AreEqual(_player.MaxHp - gate.Landed.Sum(d => d.Amount), _player.Hp, "減った HP は当たったダメージの合計");
        }

        // ---- ふつうの敵 ----

        [UnityTest]
        public IEnumerator Shooter_SingleShot_HitsThePlayer()
        {
            Setup(new Vector2(5f, 0f));
            _shotGate.Pass = _ => true;
            _system.Spawn(Load("Shooter"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_shotGate, 8f);
            AssertLanded(_shotGate, BulletDamage, DamageKind.Direct, "単発攻撃の弾");
        }

        [UnityTest]
        public IEnumerator SpreadShooter_ThreeWayFan_HitsThePlayer()
        {
            Setup(new Vector2(5f, 0f));
            _shotGate.Pass = _ => true;
            _system.Spawn(Load("SpreadShooter"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_shotGate, 8f);
            AssertLanded(_shotGate, BulletDamage, DamageKind.Direct, "三発扇の弾");
        }

        [UnityTest]
        public IEnumerator BurstShooter_FiveBurst_HitsThePlayer()
        {
            Setup(new Vector2(5f, 0f));
            _shotGate.Pass = _ => true;
            _system.Spawn(Load("BurstShooter"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_shotGate, 8f);
            AssertLanded(_shotGate, BulletDamage, DamageKind.Direct, "五発連射の弾");
        }

        [UnityTest]
        public IEnumerator Lobber_SingleArea_HitsThePlayer()
        {
            Setup(new Vector2(5f, 0f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Explosion;
            _system.Spawn(Load("Lobber"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 8f);
            AssertLanded(_bodyGate, Behavior<LobberBehaviorDefinition>("Lobber").BlastDamage, DamageKind.Explosion, "単発範囲の着弾");
        }

        [UnityTest]
        public IEnumerator Chaser_Contact_HitsThePlayer()
        {
            Setup(new Vector2(3f, 0f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Direct;
            _system.Spawn(Load("Chaser"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 8f);
            AssertLanded(_bodyGate, Contact("Chaser"), DamageKind.Direct, "接触");
        }

        [UnityTest]
        public IEnumerator Bomber_SelfDestruct_HitsThePlayer()
        {
            Setup(new Vector2(1.5f, 0f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Explosion;
            _system.Spawn(Load("Bomber"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 8f);
            AssertLanded(_bodyGate, SelfDestructDamage, DamageKind.Explosion, "自爆");
        }

        [UnityTest]
        public IEnumerator Burner_GroundBurn_HitsThePlayer()
        {
            Setup(new Vector2(1.5f, 0f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Burn;
            _system.Spawn(Load("Burner"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 8f);
            AssertLanded(_bodyGate, Behavior<BurnerBehaviorDefinition>("Burner").FlameDamage, DamageKind.Burn, "地面燃焼");
        }

        [UnityTest]
        public IEnumerator Striker_Lightning_HitsThePlayer()
        {
            Setup(new Vector2(4f, 0f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Lightning;
            _system.Spawn(Load("Striker"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 8f);
            AssertLanded(_bodyGate, Behavior<StrikerBehaviorDefinition>("Striker").StrikeDamage, DamageKind.Lightning, "落雷");
        }

        [UnityTest]
        public IEnumerator Hammerer_HammerSpin_HitsThePlayer()
        {
            Setup(new Vector2(2f, 0f));
            int contact = Contact("Hammerer");
            _bodyGate.Pass = d => d.Kind == DamageKind.Direct && d.Amount != contact;   // 接触（15）は通さず、ハンマー（20）だけ
            _system.Spawn(Load("Hammerer"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 8f);
            AssertLanded(_bodyGate, Behavior<SpinnerBehaviorDefinition>("Hammerer").HammerDamage, DamageKind.Direct, "ハンマー回転");
        }

        [UnityTest]
        public IEnumerator TimeLimiter_TimeLimit_HitsThePlayerWhenTimeRunsOut()
        {
            Setup(new Vector2(6f, 0f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Timeout;
            _system.Spawn(Load("TimeLimiter"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 25f);
            AssertLanded(_bodyGate, Behavior<CountdownBehaviorDefinition>("TimeLimiter").BigDamage, DamageKind.Timeout, "時間制限");
            Assert.GreaterOrEqual(_bodyGate.LandedAt[0], 20f, "制限時間（20 秒）が過ぎてから当たる");
        }

        [UnityTest]
        public IEnumerator TimeLimiter_Countdown_AsksToFitItsEdgeFlashToTheBoard()
        {
            // 全画面でも縁の点滅が盤面の縁に出るよう、カウントダウンの表示を作ったら枠を Root に頼む（#142）
            _boardFrames.Clear();
            Setup(new Vector2(6f, 0f));
            _system.Spawn(Load("TimeLimiter"), Vector2.zero, SpawnSeconds);
            yield return Run(SpawnSeconds + 2f, () => _boardFrames.Count > 0);
            yield return Run(_now + 0.5f, () => false);   // 表示が出ている間、毎 Tick 頼み直さないこと
            var frames = new List<BoardFrameView>();
            _boardFrames.DrainTo(frames);
            Assert.AreEqual(1, frames.Count, "カウントダウンの表示を作ったら、縁の点滅の枠を1回だけ頼む");
            Assert.IsNotNull(frames[0].GetComponentInParent<CountdownView>(), "頼んだ枠はカウントダウンの表示のもの");
        }

        // ---- 中ボス ----

        [UnityTest]
        public IEnumerator Splitter_Contact_HitsThePlayer()
        {
            Setup(new Vector2(3f, 0f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Direct;
            _system.Spawn(Load("Splitter"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 8f);
            AssertLanded(_bodyGate, Contact("Splitter"), DamageKind.Direct, "中ボスの接触");
        }

        [UnityTest]
        public IEnumerator Splitter_SplitChildren_HitThePlayer()
        {
            Setup(new Vector2(4f, 0f));
            int child = Contact("SplitterMini");
            _bodyGate.Pass = d => d.Kind == DamageKind.Direct && d.Amount == child;   // 中ボス本体の接触（15）は通さない
            _system.Spawn(Load("Splitter"), Vector2.zero, SpawnSeconds);
            yield return Run(1f, () => _spawned.Count > 0);
            Assert.AreEqual(1, _spawned.Count);
            _spawned[0].TakeHit(new Damage(110));   // 300 → 190。1つ目のしきい値を切って分裂する
            yield return RunUntilLanded(_bodyGate, 10f);
            Assert.Greater(_spawned.Count, 1, "分裂した子が出ている");
            AssertLanded(_bodyGate, child, DamageKind.Direct, "分裂した子の接触");
        }

        [UnityTest]
        public IEnumerator Splitter_Gimmick_BorrowedShot_HitsThePlayer()
        {
            Setup(new Vector2(4f, 0f));
            _shotGate.Pass = _ => true;
            _system.Spawn(Load("Splitter"), Vector2.zero, SpawnSeconds, 0, false, new EnemyPair(Load("Shooter"), Load("Bomber")));
            yield return RunUntilLanded(_shotGate, 15f);
            AssertLanded(_shotGate, BulletDamage, DamageKind.Direct, "中ボスのギミック（借りた単発攻撃）");
        }

        [UnityTest]
        public IEnumerator Splitter_Gimmick_BorrowedSelfDestruct_HitsThePlayer()
        {
            Setup(new Vector2(4f, 0f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Explosion;
            _system.Spawn(Load("Splitter"), Vector2.zero, SpawnSeconds, 0, false, new EnemyPair(Load("Shooter"), Load("Bomber")));
            yield return RunUntilLanded(_bodyGate, 20f);
            AssertLanded(_bodyGate, SelfDestructDamage, DamageKind.Explosion, "中ボスのギミック（借りた自爆）");
            Assert.IsTrue(_spawned[0].IsAlive, "借りた自爆で中ボスは倒れない");
        }

        // ---- ボスA ----

        [UnityTest]
        public IEnumerator BossA_Charge_HitsThePlayer()
        {
            var behavior = (ChargeSummonBehaviorDefinition)Load("BossA").Behavior;
            Setup(new Vector2(0f, -7f));   // 近づく間（1.5 秒）には届かず、突進（9）で届く
            int contact = Contact("BossA");
            _bodyGate.Pass = d => d.Kind == DamageKind.Direct && d.Amount == contact;
            _system.Spawn(Load("BossA"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 6f);
            AssertLanded(_bodyGate, contact, DamageKind.Direct, "ボスA の突進");
            float chargeStart = SpawnSeconds + behavior.ApproachSeconds + behavior.ChargeWindupSeconds;
            float chargeEnd = chargeStart + behavior.ChargeDistance / behavior.ChargeSpeed;
            Assert.That(_bodyGate.LandedAt[0], Is.InRange(chargeStart - 0.1f, chargeEnd + 0.3f), "近づく間ではなく突進で当たる");
        }

        [UnityTest]
        public IEnumerator BossA_Summon_SummonedEnemies_HitThePlayer()
        {
            var behavior = (ChargeSummonBehaviorDefinition)Load("BossA").Behavior;
            Setup(new Vector2(0f, -5f));
            int summoned = behavior.SummonEnemy.ContactDamage;
            _bodyGate.Pass = d => d.Kind == DamageKind.Direct && d.Amount == summoned;   // ボスA の接触（20）は通さない
            _system.Spawn(Load("BossA"), Vector2.zero, SpawnSeconds);
            yield return Run(25f, () => _bodyGate.Landed.Count > 0, _ => RemoveBossOnceSummonsAppear());
            Assert.Greater(_spawned.Count, 1, "ボスA が雑魚を呼んでいる");
            AssertLanded(_bodyGate, summoned, DamageKind.Direct, "ボスA が呼んだ雑魚の接触");
        }

        [UnityTest]
        public IEnumerator BossA_AreaAttack_FromItsSecondAppearance_HitsThePlayer()
        {
            var behavior = (ChargeSummonBehaviorDefinition)Load("BossA").Behavior;
            Setup(new Vector2(0f, -5f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Explosion;
            _system.Spawn(Load("BossA"), Vector2.zero, SpawnSeconds, behavior.AreaFromTier);
            yield return RunUntilLanded(_bodyGate, 15f);
            AssertLanded(_bodyGate, behavior.AreaDamage, DamageKind.Explosion, "ボスA の範囲攻撃（ウェーブ 20 から）");
        }

        [UnityTest]
        public IEnumerator BossA_Gimmick_BorrowedShot_HitsThePlayer()
        {
            Setup(new Vector2(0f, -5f));
            _shotGate.Pass = _ => true;
            _system.Spawn(Load("BossA"), Vector2.zero, SpawnSeconds, 0, false, new EnemyPair(Load("Shooter"), Load("Bomber")));
            yield return RunUntilLanded(_shotGate, 15f);
            AssertLanded(_shotGate, BulletDamage, DamageKind.Direct, "ボスA のギミック（借りた単発攻撃）");
        }

        [UnityTest]
        public IEnumerator BossA_Gimmick_BorrowedSelfDestruct_HitsThePlayer()
        {
            Setup(new Vector2(0f, -5f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Explosion;   // 最初の登場（範囲攻撃なし）なので、爆発は借りた自爆だけ
            _system.Spawn(Load("BossA"), Vector2.zero, SpawnSeconds, 0, false, new EnemyPair(Load("Shooter"), Load("Bomber")));
            yield return RunUntilLanded(_bodyGate, 20f);
            AssertLanded(_bodyGate, SelfDestructDamage, DamageKind.Explosion, "ボスA のギミック（借りた自爆）");
            Assert.IsTrue(_system.HasBoss, "借りた自爆でボスは倒れない");
        }

        // ---- 最後のボス ----

        [UnityTest]
        public IEnumerator FinalBoss_Charge_HitsThePlayer()
        {
            var behavior = (FinalBossBehaviorDefinition)Load("FinalBoss").Behavior;
            Setup(new Vector2(0f, -7f));   // 近づく間（1.2 秒）には届かず、突進（10）で届く
            int contact = Contact("FinalBoss");
            _bodyGate.Pass = d => d.Kind == DamageKind.Direct && d.Amount == contact;
            _system.Spawn(Load("FinalBoss"), Vector2.zero, SpawnSeconds);
            yield return RunUntilLanded(_bodyGate, 6f);
            AssertLanded(_bodyGate, contact, DamageKind.Direct, "最後のボスの突進");
            float chargeStart = SpawnSeconds + behavior.ApproachSeconds + behavior.ChargeWindupSeconds;
            float chargeEnd = chargeStart + behavior.ChargeDistance / behavior.ChargeSpeed;
            Assert.That(_bodyGate.LandedAt[0], Is.InRange(chargeStart - 0.1f, chargeEnd + 0.3f), "近づく間ではなく突進で当たる");
        }

        [UnityTest]
        public IEnumerator FinalBoss_Barrage_HitsThePlayer()
        {
            var behavior = (FinalBossBehaviorDefinition)Load("FinalBoss").Behavior;
            Setup(new Vector2(0f, -5f));
            _shotGate.Pass = _ => true;
            _system.Spawn(Load("FinalBoss"), Vector2.zero, SpawnSeconds);
            int most = 0;
            yield return Run(15f, () => _shotGate.Landed.Count > 0, _ => most = Mathf.Max(most, _enemyShots.Count));
            AssertLanded(_shotGate, BulletDamage, DamageKind.Direct, "最後のボスの弾幕");
            Assert.AreEqual(behavior.BarrageCount, most, "弾幕の弾の数");
        }

        [UnityTest]
        public IEnumerator FinalBoss_Summon_SummonedEnemies_HitThePlayer()
        {
            var behavior = (FinalBossBehaviorDefinition)Load("FinalBoss").Behavior;
            Setup(new Vector2(0f, -5f));
            int summoned = behavior.SummonEnemy.ContactDamage;
            _bodyGate.Pass = d => d.Kind == DamageKind.Direct && d.Amount == summoned;   // ボスの接触（30）は通さない
            _system.Spawn(Load("FinalBoss"), Vector2.zero, SpawnSeconds);
            yield return Run(25f, () => _bodyGate.Landed.Count > 0, _ => RemoveBossOnceSummonsAppear());
            Assert.Greater(_spawned.Count, 1, "最後のボスが雑魚を呼んでいる");
            AssertLanded(_bodyGate, summoned, DamageKind.Direct, "最後のボスが呼んだ雑魚の接触");
        }

        [UnityTest]
        public IEnumerator FinalBoss_BelowHalfHp_EnragedBarrage_HitsThePlayer()
        {
            var behavior = (FinalBossBehaviorDefinition)Load("FinalBoss").Behavior;
            Setup(new Vector2(0f, -5f));
            _shotGate.Pass = _ => true;
            _system.Spawn(Load("FinalBoss"), Vector2.zero, SpawnSeconds);
            yield return Run(1f, () => _spawned.Count > 0);
            Assert.AreEqual(1, _spawned.Count);
            _spawned[0].TakeHit(new Damage(Mathf.CeilToInt(_system.BossMaxHp * (1f - behavior.EnrageHpRatio)) + 1));   // HP を半分より下にする
            Assert.Less(_system.BossHp, _system.BossMaxHp * behavior.EnrageHpRatio);
            int most = 0;
            yield return Run(15f, () => _shotGate.Landed.Count > 0, _ => most = Mathf.Max(most, _enemyShots.Count));
            AssertLanded(_shotGate, BulletDamage, DamageKind.Direct, "半分を切ったあとの弾幕");
            Assert.AreEqual(behavior.EnragedBarrageCount, most, "半分を切ると弾幕の弾が増える");
        }

        [UnityTest]
        public IEnumerator FinalBoss_Gimmick_BorrowedSelfDestruct_HitsThePlayer()
        {
            Setup(new Vector2(0f, -5f));
            _bodyGate.Pass = d => d.Kind == DamageKind.Explosion;   // 最後のボスに爆発の攻撃はないので、借りた自爆だけ
            _system.Spawn(Load("FinalBoss"), Vector2.zero, SpawnSeconds, 0, false, new EnemyPair(Load("Shooter"), Load("Bomber")));
            yield return RunUntilLanded(_bodyGate, 20f);
            AssertLanded(_bodyGate, SelfDestructDamage, DamageKind.Explosion, "最後のボスのギミック（借りた自爆）");
            Assert.IsTrue(_system.HasBoss, "借りた自爆でボスは倒れない");
        }
    }
}
