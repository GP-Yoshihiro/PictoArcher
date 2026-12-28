using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PictoArcher.Tests.PlayMode
{
    public class WaveFlowPlayModeTests
    {
        // 保存は Main が読むので、前のテストの記録や武器を持ち越さないよう、毎回消してから始める
        [SetUp] public void ClearSave() => SaveFileIsolation.Clear();

        const float Step = 0.1f;

        sealed class FakePlayer : ITarget, IHittable, IPlayerStatus
        {
            public Vector2 Position { get; set; } = new Vector2(50f, 0f);
            public bool IsAlive => !IsDead;
            public bool IsDead { get; set; }
            public int Hp => 100;
            public int MaxHp => 100;
            public bool IsInvulnerable => false;
            public int LastDamage { get; private set; }
            public void TakeHit(Damage damage) => LastDamage = damage.Amount;
        }

        sealed class Rig
        {
            public const float TestHpGrowthPerWave = 0.04f;
            public readonly EnemyRegistry Registry = new EnemyRegistry();
            public readonly FakePlayer Player = new FakePlayer();
            public readonly List<IEnemyTarget> Spawned = new List<IEnemyTarget>();
            public EnemySystem Enemies;
            public WaveSpawnSystem Waves;
            public RunSystem Run;
            RunDefinition _definition;
            readonly bool _ownsDefinition;

            // definition を渡すとそのアセットで回す（渡さなければ試しの2ウェーブ。段階に分けるのは stageFromWave から。0 なら分けない）
            public Rig(int startWave, RunDefinition definition = null, int stageFromWave = 0)
            {
                _ownsDefinition = definition == null;
                _definition = _ownsDefinition ? NewTestDefinition(startWave, stageFromWave) : definition;

                var telegraph = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/SpawnTelegraph.prefab").GetComponent<SpawnTelegraphView>();
                var settings = AssetDatabase.LoadAssetAtPath<SpawnTelegraphSettings>("Assets/_Project/Data/Enemies/SpawnTelegraphSettings.asset");
                var attack = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/AttackTelegraph.prefab").GetComponent<AttackTelegraphView>();
                Enemies = new EnemySystem(Registry, telegraph, settings, attack, new EnemyProjectileSystem(Player), Player, Player);
                Enemies.Spawned += e => Spawned.Add(e);
                Waves = new WaveSpawnSystem(Enemies);
                Run = new RunSystem(_definition, Waves, Player);
                Run.Begin();
            }

            static RunDefinition NewTestDefinition(int startWave, int stageFromWave)
            {
                var definition = ScriptableObject.CreateInstance<RunDefinition>();
                var so = new SerializedObject(definition);
                var waves = so.FindProperty("_waves");
                waves.arraySize = 2;
                waves.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<WaveDefinition>("Assets/_Project/Data/Waves/Wave_Test_A.asset");
                waves.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<WaveDefinition>("Assets/_Project/Data/Waves/Wave_Test_B.asset");
                so.FindProperty("_startWave").intValue = startWave;
                so.FindProperty("_restSeconds").floatValue = 1.5f;
                so.FindProperty("_endDelaySeconds").floatValue = 0.5f;
                so.FindProperty("_enemyHpGrowthPerWave").floatValue = TestHpGrowthPerWave;
                var stages = so.FindProperty("_extraStageFromWaves");
                stages.arraySize = stageFromWave > 0 ? 1 : 0;
                if (stageFromWave > 0) stages.GetArrayElementAtIndex(0).intValue = stageFromWave;
                so.ApplyModifiedPropertiesWithoutUndo();
                return definition;
            }

            // BattleScene と同じ順に回す
            public void Tick(float seconds)
            {
                for (float t = 0f; t < seconds - 0.0001f; t += Step)
                {
                    Enemies.Tick(Step);
                    Waves.Tick(Step);
                    Run.Tick(Step);
                }
            }

            public void KillAll(int damage = 1000)
            {
                var alive = new List<IEnemyTarget>(Registry.Active);
                for (int i = 0; i < alive.Count; i++) alive[i].TakeHit(new Damage(damage));
                // 最後の1体に2発同時に当たっても、ウェーブは1つだけ進む
                if (alive.Count > 0) alive[alive.Count - 1].TakeHit(new Damage(damage));
            }

            public void Dispose()
            {
                Run.Dispose();
                Waves.Dispose();
                Enemies.Dispose();
                Registry.Clear();
                if (_ownsDefinition) Object.DestroyImmediate(_definition);
            }
        }

        bool _battleLoaded;

        [UnityTest]
        public IEnumerator Waves_SpawnAfterTelegraph_AdvanceOneAtATime_AndRestBeforeNext()
        {
            var rig = new Rig(1);
            Assert.AreEqual(1, rig.Run.CurrentWave);
            Assert.AreEqual(3, rig.Enemies.PendingCount, "始まるとすぐ予兆が3つ出る");
            rig.Tick(1f);
            Assert.AreEqual(3, rig.Spawned.Count, "予兆のあとに3体出る");

            rig.KillAll();
            rig.Tick(Step);
            Assert.AreEqual(2, rig.Run.CurrentWave, "全滅すると 2/50 になる");

            rig.Tick(1f);
            Assert.AreEqual(0, rig.Enemies.PendingCount, "休みの間は出さない");
            rig.Tick(0.6f);
            Assert.AreEqual(5, rig.Enemies.PendingCount, "約1.5秒あとに5つの予兆");
            rig.Tick(1f);
            Assert.AreEqual(8, rig.Spawned.Count);

            rig.KillAll();
            rig.Tick(1.6f);
            Assert.AreEqual(3, rig.Run.CurrentWave, "3ウェーブ目へ（1つずつ進む）");
            rig.Tick(1f);
            Assert.AreEqual(11, rig.Spawned.Count, "3ウェーブ目は最初のウェーブを使い回す");
            Assert.IsFalse(rig.Run.IsOver);
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaveCleared_RaisesRestStartedWithTheNextWave()
        {
            var rig = new Rig(1);
            var rests = new List<int>();
            rig.Run.RestStarted += n => rests.Add(n);
            rig.Tick(1f);
            rig.KillAll();
            rig.Tick(Step);
            CollectionAssert.AreEqual(new[] { 2 }, rests, "休みに入ると次のウェーブの番号が1回だけ届く");
            rig.Tick(1.6f);
            CollectionAssert.AreEqual(new[] { 2 }, rests, "休みが終わっても増えない");
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClearingWave50_RaisesFinalClearedOnce_ThenRestsBeforeWave51()
        {
            var rig = new Rig(50);
            var rests = new List<int>();
            int finals = 0;
            rig.Run.RestStarted += n => rests.Add(n);
            rig.Run.FinalCleared += () => finals++;
            rig.Tick(1f);
            rig.KillAll();
            rig.Tick(Step);
            Assert.AreEqual(1, finals, "50 を全滅させるとクリアが1回だけ届く");
            CollectionAssert.AreEqual(new[] { 51 }, rests, "クリアのあとも休みに入り、次は 51");
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerDeathDuringRest_StopsTheNextWave_AndEndsAfterDelay()
        {
            var rig = new Rig(1);
            rig.Tick(1f);
            rig.KillAll();
            rig.Tick(Step);
            rig.Player.IsDead = true;
            rig.Tick(Step);
            Assert.IsFalse(rig.Run.IsOver, "少し待ってから終わる");
            rig.Tick(3f);

            Assert.AreEqual(0, rig.Enemies.PendingCount, "死んだあとは次のウェーブを始めない");
            Assert.AreEqual(3, rig.Spawned.Count);
            Assert.IsTrue(rig.Run.IsOver);
            Assert.IsFalse(rig.Run.IsCleared);
            Assert.AreEqual(1f + Step, rig.Run.ElapsedSeconds, 0.0001f, "死んだあとの時間は数えない");
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClearingWave50_IsCleared_ButKeepsGoingToWave51()
        {
            var rig = new Rig(50);
            Assert.AreEqual(50, rig.Run.CurrentWave);
            rig.Tick(1f);
            rig.KillAll();
            rig.Tick(Step);
            Assert.IsTrue(rig.Run.IsCleared, "50/50 を全滅させるとクリア");
            Assert.IsFalse(rig.Run.IsOver, "クリアしても終わらず、エンドレスへ進む");
            Assert.AreEqual(1f, rig.Run.ClearSeconds, 0.0001f, "クリアタイムは最後の敵を倒した所");
            int before = rig.Spawned.Count;
            rig.Tick(1.6f);   // 休み
            Assert.AreEqual(51, rig.Run.CurrentWave);
            rig.Tick(1f);     // 予兆が終わって敵が出る
            Assert.GreaterOrEqual(rig.Spawned.Count - before, 1, "51 の敵が出る");
            Assert.AreEqual(1f, rig.Run.ClearSeconds, 0.0001f, "クリアタイムはあとで変わらない");
            Assert.Greater(rig.Run.ElapsedSeconds, rig.Run.ClearSeconds, "遊んだ時間は 51 からも数える");
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator DyingInTheEndlessWaves_EndsAsClearedAtTheReachedWave()
        {
            var rig = new Rig(50);
            rig.Tick(1f);
            rig.KillAll();
            rig.Tick(Step);
            rig.Tick(1.6f);   // 休み
            rig.Tick(1f);     // 51 の敵が出る
            Assert.AreEqual(51, rig.Run.CurrentWave);
            rig.Player.IsDead = true;
            rig.Tick(1f);
            Assert.IsTrue(rig.Run.IsOver, "エンドレスで死ぬと終わる");
            Assert.IsTrue(rig.Run.IsCleared, "50 はクリアしたまま");
            Assert.AreEqual(51, rig.Run.CurrentWave, "到達ウェーブは死んだウェーブ");
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator RealRun_AllFiftyWavesSpawnAndClear_InOrder_ThenTheEndlessWavesFollow()
        {
            var run = AssetDatabase.LoadAssetAtPath<RunDefinition>("Assets/_Project/Data/Waves/RunDefinition.asset");
            var rig = new Rig(1, run);
            int clears = 0;
            rig.Waves.Cleared += () => clears++;
            for (int n = 1; n <= 52; n++)
            {
                Assert.AreEqual(n, rig.Run.CurrentWave);
                int before = rig.Spawned.Count;
                rig.Tick(1f);   // 予兆が終わって敵が出る
                Assert.GreaterOrEqual(rig.Spawned.Count - before, 1, "ウェーブ " + n + " の敵が出る");
                // 分裂する中ボスは子を出し、後のウェーブは段階に分けて出すので、クリアになるまで倒し続ける
                for (int i = 0; i < 100 && clears < n; i++)
                {
                    rig.KillAll(100000);
                    rig.Tick(Step);
                }
                if (n == 50) Assert.IsTrue(rig.Run.IsCleared, "50 ウェーブを全部クリアした");
                rig.Tick(1.6f);   // 休み（50 のあとも休んで 51 へ）
            }
            Assert.IsFalse(rig.Run.IsOver, "エンドレスの 51・52 も出てクリアでき、まだ終わらない");
            Assert.AreEqual(53, rig.Run.CurrentWave);
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaveTier_IsPassedToTheSpawnedEnemies()
        {
            var wave = ScriptableObject.CreateInstance<WaveDefinition>();
            var so = new SerializedObject(wave);
            var spawns = so.FindProperty("_spawns");
            spawns.arraySize = 1;
            spawns.GetArrayElementAtIndex(0).FindPropertyRelative("_enemy").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Splitter.asset");
            so.FindProperty("_telegraphSeconds").floatValue = 0.3f;
            so.FindProperty("_tier").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();

            var rig = new Rig(1);
            var spawner = new WaveSpawnSystem(rig.Enemies);
            spawner.Begin(wave);
            for (int i = 0; i < 10; i++) { rig.Enemies.Tick(Step); spawner.Tick(Step); }
            var boss = rig.Spawned.Find(e => ((EnemyUnit)e).Definition.name == "Splitter");
            Assert.IsNotNull(boss);
            Assert.AreEqual(2, ((EnemyUnit)boss).Tier);

            spawner.Dispose();
            rig.Dispose();
            Object.DestroyImmediate(wave);
            yield return null;
        }

        static WaveDefinition OneEnemyWave(string enemy)
        {
            var wave = ScriptableObject.CreateInstance<WaveDefinition>();
            var so = new SerializedObject(wave);
            var spawns = so.FindProperty("_spawns");
            spawns.arraySize = 1;
            spawns.GetArrayElementAtIndex(0).FindPropertyRelative("_enemy").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/" + enemy + ".asset");
            so.FindProperty("_telegraphSeconds").floatValue = 0.3f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return wave;
        }

        static EnemyUnit SpawnWithHpMultiplier(Rig rig, string enemy, float hpMultiplier, float damageMultiplier = 1f, float bossHpMultiplier = 1f)
        {
            rig.Tick(1f);   // ランのウェーブ1の敵を先に出し切る（あとで探す敵と混ざらないように）
            int before = rig.Spawned.Count;
            var wave = OneEnemyWave(enemy);
            var spawner = new WaveSpawnSystem(rig.Enemies);
            spawner.Begin(wave, hpMultiplier, 1, 1f, damageMultiplier, bossHpMultiplier);
            for (int i = 0; i < 10; i++) { rig.Enemies.Tick(Step); spawner.Tick(Step); }
            EnemyUnit unit = null;
            for (int i = before; i < rig.Spawned.Count && unit == null; i++)
            {
                if (((EnemyUnit)rig.Spawned[i]).Definition.name == enemy) unit = (EnemyUnit)rig.Spawned[i];
            }
            spawner.Dispose();
            Object.DestroyImmediate(wave);
            return unit;
        }

        [UnityTest]
        public IEnumerator WaveHpMultiplier_RaisesNormalEnemyHp()
        {
            var rig = new Rig(1);
            var chaser = SpawnWithHpMultiplier(rig, "Chaser", 2f);
            Assert.IsNotNull(chaser);
            Assert.AreEqual(chaser.Definition.MaxHp * 2, chaser.MaxHp, "ふつうの敵はウェーブの倍率で HP が増える");
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaveDamageMultiplier_RaisesNormalEnemyDamage_ButNotBosses()
        {
            var rig = new Rig(1);
            var chaser = SpawnWithHpMultiplier(rig, "Chaser", 1f, 1.5f);
            Assert.IsNotNull(chaser);
            chaser.HitTarget(10, DamageKind.Direct);
            Assert.AreEqual(15, rig.Player.LastDamage, "ふつうの敵はウェーブの倍率でダメージが増える");
            var boss = SpawnWithHpMultiplier(rig, "BossA", 1f, 1.5f);
            Assert.IsNotNull(boss);
            boss.HitTarget(10, DamageKind.Direct);
            Assert.AreEqual(10, rig.Player.LastDamage, "ボスには掛けない");
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaveHpMultiplier_SkipsBosses()
        {
            var rig = new Rig(1);
            var boss = SpawnWithHpMultiplier(rig, "BossA", 2f);
            Assert.IsNotNull(boss);
            Assert.AreEqual(boss.Definition.MaxHp, boss.MaxHp, "ボスには掛けない（出るたびの伸びだけ）");
            var splitter = SpawnWithHpMultiplier(rig, "Splitter", 2f);
            Assert.IsNotNull(splitter);
            Assert.AreEqual(splitter.Definition.MaxHp, splitter.MaxHp, "中ボスにも掛けない");
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BossHpMultiplier_RaisesOnlyBossesAndMiniBosses()
        {
            var rig = new Rig(1);
            var boss = SpawnWithHpMultiplier(rig, "BossA", 1f, 1f, 2f);
            Assert.IsNotNull(boss);
            Assert.AreEqual(boss.Definition.MaxHp * 2, boss.MaxHp, "ボスには後半の上乗せを掛ける");
            var splitter = SpawnWithHpMultiplier(rig, "Splitter", 1f, 1f, 2f);
            Assert.IsNotNull(splitter);
            Assert.AreEqual(splitter.Definition.MaxHp * 2, splitter.MaxHp, "中ボスにも掛ける");
            var chaser = SpawnWithHpMultiplier(rig, "Chaser", 1f, 1f, 2f);
            Assert.IsNotNull(chaser);
            Assert.AreEqual(chaser.Definition.MaxHp, chaser.MaxHp, "ふつうの敵はウェーブの倍率だけ（上乗せは RunSystem がそちらに足す）");
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaveHpMultiplier_AlsoRaisesSplitChildren()
        {
            var rig = new Rig(1);
            var splitter = SpawnWithHpMultiplier(rig, "Splitter", 2f);
            Assert.IsNotNull(splitter);
            int before = rig.Spawned.Count;
            splitter.TakeHit(new Damage(110));   // 分裂を頼む（子は次の Tick に出る）
            rig.Enemies.Tick(Step);
            var children = rig.Spawned.GetRange(before, rig.Spawned.Count - before);
            Assert.Greater(children.Count, 0, "分裂の子が出る");
            foreach (var e in children)
            {
                var child = (EnemyUnit)e;
                Assert.AreEqual(WaveHpScaling.Apply(child.Definition.MaxHp, 2f), child.MaxHp, "分裂の子はウェーブの倍率で出る");
            }
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator LaterWave_SpawnsNormalEnemiesWithMoreHp()
        {
            var rig = new Rig(11);
            rig.Tick(1f);
            Assert.Greater(rig.Spawned.Count, 0);
            float multiplier = WaveHpScaling.Multiplier(11, Rig.TestHpGrowthPerWave);
            foreach (var e in rig.Spawned)
            {
                var unit = (EnemyUnit)e;
                if (unit.Definition.ShowsBossBar || unit.Definition.HpGrowthPerTier > 0f) continue;   // 中ボス・ボスには掛けない
                Assert.AreEqual(WaveHpScaling.Apply(unit.Definition.MaxHp, multiplier), unit.MaxHp, unit.Definition.name + " はウェーブ11の倍率で出る");
            }
            rig.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator SplitterWave_ClearsOnlyAfterChildrenDie_EvenWhenParentDiesBeforeSplitting()
        {
            var wave = ScriptableObject.CreateInstance<WaveDefinition>();
            var so = new SerializedObject(wave);
            var spawns = so.FindProperty("_spawns");
            spawns.arraySize = 1;
            spawns.GetArrayElementAtIndex(0).FindPropertyRelative("_enemy").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Splitter.asset");
            spawns.GetArrayElementAtIndex(0).FindPropertyRelative("_position").vector2Value = Vector2.zero;
            so.FindProperty("_telegraphSeconds").floatValue = 0.3f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var rig = new Rig(1);
            rig.Tick(1f);
            rig.KillAll();
            rig.Tick(1.6f);   // 2ウェーブ目の予兆が出ている（使わない）
            var spawner = new WaveSpawnSystem(rig.Enemies);
            var spawned = new List<IEnemyTarget>();
            rig.Enemies.Spawned += e => spawned.Add(e);
            int cleared = 0;
            spawner.Cleared += () => cleared++;
            spawner.Begin(wave);
            for (int i = 0; i < 10; i++) { rig.Enemies.Tick(Step); spawner.Tick(Step); }
            var boss = spawned.Find(e => e.Position == Vector2.zero);
            Assert.IsNotNull(boss, "中ボスが出る");

            boss.TakeHit(new Damage(110));    // 分裂を頼む（子はまだ出ていない）
            boss.TakeHit(new Damage(1000));   // 次の Tick より前に本体が死ぬ
            for (int i = 0; i < 3; i++) { rig.Enemies.Tick(Step); spawner.Tick(Step); }
            Assert.AreEqual(0, cleared, "子が生きている間はクリアにならない");

            foreach (var e in spawned.FindAll(e => e.IsAlive)) e.TakeHit(new Damage(10000));
            rig.Enemies.Tick(Step);
            spawner.Tick(Step);
            Assert.AreEqual(1, cleared, "子も全部倒すとクリア");

            spawner.Dispose();
            rig.Dispose();
            Object.DestroyImmediate(wave);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Battle_ShowsWaveAndHeadHp_AndSpawnsTheFirstWave()
        {
            SaveFileIsolation.ClearWithTutorialDone();   // 2回目以降のプレイ（ウェーブ1から、操作案内なし）
            _battleLoaded = true;
            yield return RootLoader.LoadToHome();
            var home = Object.FindAnyObjectByType<HomeScene>();
            var gun = (UiButtonRelay)typeof(HomeScene).GetField("_gunButton", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(home);
            gun.GetComponent<Button>().onClick.Invoke();
            yield return null;   // 銃を選ぶ
            var start = (UiButtonRelay)typeof(HomeScene).GetField("_startButton", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(home);
            start.GetComponent<Button>().onClick.Invoke();
            for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != "Battle"; i++) yield return null;
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);
            yield return new WaitForSeconds(1.3f);

            Assert.AreEqual(1, Object.FindObjectsByType<PlayerView>().Length, "プレイヤーが1人");
            Assert.AreEqual(1, Object.FindObjectsByType<HeadHpView>().Length, "頭上の HP");
            Assert.GreaterOrEqual(Object.FindObjectsByType<EnemyView>().Length, 1, "最初のウェーブの敵が出る");
            Assert.AreEqual(4, Object.FindObjectsByType<ObstacleView>().Length, "1ウェーブ目の障害物（四隅）が出る");
            var hud = Object.FindAnyObjectByType<HudView>();
            // テストの asmdef は TextMeshPro を参照しないので、文字はリフレクションで読む。ふだんはウェーブの番号を出さず、始まりの大きな n/50 だけ
            var hudFlags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var banner = (Component)typeof(HudView).GetField("_banner", hudFlags).GetValue(hud);
            Assert.AreEqual("1/50", (string)banner.GetType().GetProperty("text").GetValue(banner), "ウェーブの始まりに真ん中へ大きく出す");
            Assert.AreEqual(0, hud.ShownStageDots, "1段のウェーブでは段階の点を出さない");

            // HP は頭上のバーだけ（数字は出さない）。緑の中身が残りの割合
            var headHp = Object.FindAnyObjectByType<HeadHpView>();
            Assert.That(headHp.ShownValue, Is.InRange(0.01f, 1f), "緑の中身は残りの HP の割合");
            Assert.GreaterOrEqual(headHp.ShownTrail, headHp.ShownValue, "白い帯は緑より短くならない");
            foreach (var part in headHp.GetComponentsInChildren<Component>(true))
                StringAssert.DoesNotContain("TextMeshPro", part.GetType().Name, "頭上の HP に数字（TextMeshPro）を出さない");

            // ボスの HP バー：ボスがいない間は隠れていて、ボスが出たら HP の割合を写す
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var bar = (GameObject)typeof(HudView).GetField("_bossBar", flags).GetValue(hud);
            var fill = (RectTransform)typeof(HudView).GetField("_bossFill", flags).GetValue(hud);
            Assert.IsFalse(bar.activeSelf, "ボスがいない間は隠す");
            var battle = Object.FindAnyObjectByType<BattleScene>();
            // ⏸ は押せる所 128×128（小さくした）
            var pause = (UiButtonRelay)typeof(BattleScene).GetField("_pauseButton", flags).GetValue(battle);
            Assert.AreEqual(new Vector2(128f, 128f), ((RectTransform)pause.transform).sizeDelta, "⏸ は 128×128");
            // 照明：シーンの Global Light 2D と FieldVisual がつながっていて、ウェーブ1の照明になっている
            var fieldLight = (UnityEngine.Rendering.Universal.Light2D)typeof(BattleScene).GetField("_fieldLight", flags).GetValue(battle);
            var fieldVisual = (FieldVisual)typeof(BattleScene).GetField("_fieldVisual", flags).GetValue(battle);
            Assert.IsNotNull(fieldLight, "BattleScene に照明がつながっている");
            Assert.IsNotNull(fieldVisual, "BattleScene に照明の表がつながっている");
            Assert.AreEqual(UnityEngine.Rendering.Universal.Light2D.LightType.Global, fieldLight.lightType, "フィールド全体の照明");
            Assert.AreEqual(fieldVisual.LightingFor(1), fieldLight.color, "ウェーブ1の照明");
            // ウェーブ10 を倒して休みに入ったとき（RestStarted(11)）に、休みの間でウェーブ11の照明へ変わる
            typeof(BattleScene).GetMethod("HandleRestStarted", flags).Invoke(battle, new object[] { 11 });
            var lighting11 = fieldVisual.LightingFor(11);
            for (float t = 0f; t < 4f && !SameColor(lighting11, fieldLight.color); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(SameColor(lighting11, fieldLight.color), "休みの間にウェーブ11の照明になる: " + fieldLight.color);
            var enemies = (EnemySystem)typeof(BattleScene).GetField("_enemySystem", flags).GetValue(battle);
            IEnemyTarget boss = null;
            System.Action<IEnemyTarget> spawned = e => { if (((EnemyUnit)e).Definition.ShowsBossBar) boss = e; };
            enemies.Spawned += spawned;
            enemies.Spawn(AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/BossA.asset"), new Vector2(0f, 6f), 0.1f);
            // バッチモードではフレームが短いので、フレーム数ではなく時間で待つ
            for (float t = 0f; t < 3f && boss == null; t += Time.deltaTime) yield return null;
            enemies.Spawned -= spawned;
            Assert.IsNotNull(boss, "ボスが出る");
            yield return null;
            Assert.IsTrue(bar.activeSelf, "ボスが出たらバーを出す");
            boss.TakeHit(new Damage(300));
            yield return null;
            Assert.That(fill.anchorMax.x, Is.InRange(0.3f, 0.5f), "バーの長さは残りの HP の割合");
            boss.TakeHit(new Damage(100000));
            yield return null;
            Assert.IsFalse(bar.activeSelf, "倒したらバーを隠す");
        }

        [UnityTest]
        public IEnumerator Battle_FirstPlay_StartsAtWave0WithOneEnemyAndTheGuide()
        {
            yield return StartFirstPlayBattle();
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var battle = Object.FindAnyObjectByType<BattleScene>();
            var run = (RunSystem)typeof(BattleScene).GetField("_runSystem", flags).GetValue(battle);
            var enemies = (EnemySystem)typeof(BattleScene).GetField("_enemySystem", flags).GetValue(battle);
            Assert.AreEqual(0, run.CurrentWave, "初めて遊ぶとウェーブ0（チュートリアル）から");
            Assert.AreEqual(1, enemies.PendingCount + Object.FindObjectsByType<EnemyView>().Length, "敵は1体だけ");
            Assert.AreEqual(4, Object.FindObjectsByType<ObstacleView>().Length, "障害物は1ウェーブ目の並び（四隅）");
            var hud = Object.FindAnyObjectByType<HudView>();
            var banner = (Component)typeof(HudView).GetField("_banner", flags).GetValue(hud);
            Assert.IsFalse(banner.gameObject.activeSelf, "ウェーブ0の間は n/50 を出さない");
            Assert.IsTrue(Object.FindAnyObjectByType<ControlGuideView>(FindObjectsInactive.Include).gameObject.activeInHierarchy, "操作案内が出る");
        }

        [UnityTest]
        public IEnumerator Battle_FirstPlay_FinishingTheTutorial_SavesItAsDone()
        {
            yield return StartFirstPlayBattle();
            var battle = Object.FindAnyObjectByType<BattleScene>();
            yield return PlayTutorialUntilSecondEnemy(battle);
            var registry = BattleField<EnemyRegistry>(battle, "_enemies");
            registry.Active[0].TakeHit(new Damage(100000));
            for (int i = 0; i < 10; i++) yield return null;

            Assert.IsTrue(BattleField<GameContext>(battle, "_context").TutorialDone, "2体目を倒したら済みになる");
            Assert.IsTrue(new JsonFileSaveStore(JsonFileSaveStore.DefaultPath()).Load().TutorialDone, "済みはファイルにも保存される");
        }

        [UnityTest]
        public IEnumerator Battle_FirstPlay_DyingBeforeTheEnd_DoesNotSaveItAsDone()
        {
            yield return StartFirstPlayBattle();
            var battle = Object.FindAnyObjectByType<BattleScene>();
            yield return PlayTutorialUntilSecondEnemy(battle);
            // 死んだあとで2体目が倒れても（燃える効果など）、済みにしない
            var player = BattleField<PlayerSystem>(battle, "_player");
            player.TakeHit(new Damage(99999));
            Assert.IsTrue(player.IsDead);
            BattleField<EnemyRegistry>(battle, "_enemies").Active[0].TakeHit(new Damage(100000));
            for (int i = 0; i < 10; i++) yield return null;

            Assert.IsFalse(BattleField<GameContext>(battle, "_context").TutorialDone, "途中で死んだら、次もチュートリアルから");
            Assert.IsFalse(new JsonFileSaveStore(JsonFileSaveStore.DefaultPath()).Load().TutorialDone);
        }

        static bool SameColor(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 1e-3f && Mathf.Abs(a.g - b.g) < 1e-3f && Mathf.Abs(a.b - b.b) < 1e-3f;

        static T BattleField<T>(BattleScene battle, string field) where T : class =>
            typeof(BattleScene).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(battle) as T;

        // [SetUp] で保存を消しているので初めてのプレイ（チュートリアルがまだ）。Home から銃を選んで戦いを始める
        IEnumerator StartFirstPlayBattle()
        {
            _battleLoaded = true;
            yield return RootLoader.LoadToHome();
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var home = Object.FindAnyObjectByType<HomeScene>();
            ((UiButtonRelay)typeof(HomeScene).GetField("_gunButton", flags).GetValue(home)).GetComponent<Button>().onClick.Invoke();
            yield return null;
            ((UiButtonRelay)typeof(HomeScene).GetField("_startButton", flags).GetValue(home)).GetComponent<Button>().onClick.Invoke();
            for (int i = 0; i < 300 && SceneManager.GetActiveScene().name != "Battle"; i++) yield return null;
            Assert.AreEqual("Battle", SceneManager.GetActiveScene().name);
            yield return null;
        }

        // 1体目を倒し、出たカードを選び、2体目が出るまで進める（本物のシーンのまま）
        static IEnumerator PlayTutorialUntilSecondEnemy(BattleScene battle)
        {
            var registry = BattleField<EnemyRegistry>(battle, "_enemies");
            var levelUp = BattleField<LevelUpSystem>(battle, "_levelUp");
            var cardSelect = BattleField<CardSelectView>(battle, "_cardSelect");
            for (float t = 0f; t < 5f && registry.Active.Count == 0; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(1, registry.Active.Count, "1体目が出る");
            registry.Active[0].TakeHit(new Damage(100000));
            for (float t = 0f; t < 5f && !levelUp.IsChoosing; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(levelUp.IsChoosing, "1体目を倒すとカードが出る");
            // 拾った経験値でもう1回上がることもあるので、カードが出ている間は左のカードを選び続ける
            for (float t = 0f; t < 5f && registry.Active.Count == 0; t += Time.unscaledDeltaTime)
            {
                if (levelUp.IsChoosing) cardSelect.transform.Find("Panel/Card0").GetComponent<Button>().onClick.Invoke();
                yield return null;
            }
            Assert.AreEqual(1, registry.Active.Count, "カードを選び終えると2体目が出る");
            Assert.IsFalse(BattleField<GameContext>(battle, "_context").TutorialDone, "まだ済みではない");
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (!_battleLoaded) yield break;
            _battleLoaded = false;
            SceneManager.LoadScene(SceneTransform.RootSceneName);
            yield return null;
            yield return null;
        }

        // ランのウェーブ1を出し切ってから、別の spawner で Wave_Test_B（Chaser 5体）を段階に分けて出す
        sealed class StageRig
        {
            public readonly Rig Rig = new Rig(1);
            public readonly WaveSpawnSystem Spawner;
            public readonly int Before;
            public bool Cleared;
            readonly WaveDefinition _wave;

            public StageRig(int stageCount, float stageSeconds, string wavePath = "Assets/_Project/Data/Waves/Wave_Test_B.asset")
            {
                _wave = AssetDatabase.LoadAssetAtPath<WaveDefinition>(wavePath);
                Rig.Tick(1f);
                Before = Rig.Spawned.Count;
                Spawner = new WaveSpawnSystem(Rig.Enemies);
                Spawner.Cleared += () => Cleared = true;
                Spawner.Begin(_wave, 1f, stageCount, stageSeconds);
            }

            public int SpawnedCount => Rig.Spawned.Count - Before;

            public void Tick(float seconds)
            {
                for (float t = 0f; t < seconds - 0.0001f; t += Step) { Rig.Enemies.Tick(Step); Spawner.Tick(Step); }
            }

            public void KillSpawned()
            {
                for (int i = Before; i < Rig.Spawned.Count; i++) if (Rig.Spawned[i].IsAlive) Rig.Spawned[i].TakeHit(new Damage(1000));
            }

            public void KillBoss()
            {
                for (int i = Before; i < Rig.Spawned.Count; i++)
                {
                    if (Rig.Spawned[i] is EnemyUnit unit && unit.Definition.IsBoss) unit.TakeHit(new Damage(1000000));
                }
            }

            public void Dispose()
            {
                Spawner.Dispose();
                Rig.Dispose();
            }
        }

        const string BossWavePath = "Assets/_Project/Data/Waves/Wave10.asset";   // 中ボスと雑魚2体。2段なら 2・1

        [UnityTest]
        public IEnumerator Stages_BossDeath_StopsTheRemainingStages_AndTheWaveClearsWhenTheRestDie()
        {
            var stages = new StageRig(2, 2f, BossWavePath);
            stages.Tick(1.5f);
            Assert.AreEqual(2, stages.SpawnedCount);

            stages.KillBoss();
            stages.Tick(5f);
            Assert.AreEqual(0, stages.Rig.Enemies.PendingCount, "ボスが倒れたら、秒数がたっても次の段階の予兆は出ない");
            Assert.AreEqual(2, stages.SpawnedCount);
            Assert.IsFalse(stages.Cleared, "残っている雑魚を倒すまではクリアにしない");

            stages.KillSpawned();
            stages.Tick(0.3f);
            Assert.IsTrue(stages.Cleared);

            stages.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stages_BossDeath_CancelsTheNextStageTelegraphs()
        {
            var stages = new StageRig(2, 1f, BossWavePath);
            stages.Tick(1.5f);
            stages.Tick(0.9f);
            Assert.AreEqual(1, stages.Rig.Enemies.PendingCount, "秒数がたって次の段階の予兆が出ている");

            stages.KillBoss();
            stages.Tick(0.1f);
            Assert.AreEqual(0, stages.Rig.Enemies.PendingCount, "倒された瞬間に、出かけの予兆も消す");
            stages.Tick(2f);
            Assert.AreEqual(2, stages.SpawnedCount);

            stages.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stages_NextStageComesWhenFieldIsCleared_AndWaveClearsAfterTheLast()
        {
            var stages = new StageRig(2, 30f);
            Assert.AreEqual(3, stages.Rig.Enemies.PendingCount, "5体を2段に分けると、最初は3つだけ予兆が出る");
            stages.Tick(1.5f);
            Assert.AreEqual(3, stages.SpawnedCount);

            stages.KillSpawned();
            stages.Tick(0.3f);
            Assert.IsFalse(stages.Cleared, "途中の段階で0体になってもクリアにしない");
            Assert.AreEqual(2, stages.Rig.Enemies.PendingCount, "倒しきるとすぐ次の2つの予兆が出る");

            stages.Tick(1.5f);
            Assert.AreEqual(5, stages.SpawnedCount);
            Assert.IsFalse(stages.Cleared);
            stages.KillSpawned();
            stages.Tick(0.3f);
            Assert.IsTrue(stages.Cleared, "最後の段階を倒したらクリア");

            stages.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stages_NextStageComesAfterTime_EvenIfEnemiesRemain()
        {
            var stages = new StageRig(2, 2f);
            stages.Tick(1.5f);
            Assert.AreEqual(3, stages.SpawnedCount);
            Assert.AreEqual(0, stages.Rig.Enemies.PendingCount, "決めた秒数がたつまでは次を出さない");

            stages.Tick(1.6f);
            Assert.AreEqual(2, stages.Rig.Enemies.PendingCount, "敵が残っていても、決めた秒数で次の予兆が出る");
            stages.Tick(1.2f);
            Assert.AreEqual(5, stages.SpawnedCount);
            for (int i = stages.Before; i < stages.Before + 3; i++) Assert.IsTrue(stages.Rig.Spawned[i].IsAlive, "前の段階の敵は残ったまま");
            Assert.IsFalse(stages.Cleared);

            stages.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator LaterWave_RunSplitsTheWaveIntoStages()
        {
            // 試しの定義で、ウェーブ2（Wave_Test_B、5体）から2段にする
            var rig = new Rig(2, stageFromWave: 2);
            Assert.AreEqual(3, rig.Enemies.PendingCount, "ランから始めても、段階に分けて出る");
            rig.Dispose();
            yield return null;
        }
    }
}
