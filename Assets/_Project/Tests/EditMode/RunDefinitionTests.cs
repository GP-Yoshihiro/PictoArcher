using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>50ウェーブの仮の構成（設計書 §6・§8）が RunDefinition のアセットに入っているか。</summary>
    public class RunDefinitionTests
    {
        const string Enemies = "Assets/_Project/Data/Enemies/";

        // 設計書 §8：通常の敵と、初めて出るウェーブ（組の A は組の1回目、B は2回目）
        static readonly (string name, int firstWave)[] Introduced =
        {
            ("Shooter", 1), ("Chaser", 2), ("SpreadShooter", 6), ("Bomber", 7), ("Lobber", 11),
            ("Hammerer", 12), ("BurstShooter", 16), ("Burner", 17), ("Striker", 21), ("TimeLimiter", 22),
        };

        // 設計書 §6：5ウェーブで1組の雑魚 A・B
        static readonly (string a, string b)[] Groups =
        {
            ("Shooter", "Chaser"), ("SpreadShooter", "Bomber"), ("Lobber", "Hammerer"), ("BurstShooter", "Burner"), ("Striker", "TimeLimiter"),
            ("Shooter", "Bomber"), ("SpreadShooter", "Hammerer"), ("Lobber", "Burner"), ("BurstShooter", "TimeLimiter"), ("Striker", "Chaser"),
        };

        RunDefinition _run;
        EnemyDefinition _splitter, _bossA, _finalBoss;

        [SetUp]
        public void SetUp()
        {
            _run = AssetDatabase.LoadAssetAtPath<RunDefinition>("Assets/_Project/Data/Waves/RunDefinition.asset");
            _splitter = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Enemies + "Splitter.asset");
            _bossA = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Enemies + "BossA.asset");
            _finalBoss = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Enemies + "FinalBoss.asset");
        }

        static int FirstWaveOf(EnemyDefinition enemy)
        {
            foreach (var (name, first) in Introduced) if (enemy.name == name) return first;
            return -1;
        }

        [Test]
        public void Tutorial_IsLinked_ChaserThenShooter()
        {
            Assert.IsNotNull(_run.Tutorial, "RunDefinition に Tutorial.asset をつなぐ");
            Assert.AreEqual("Chaser", _run.Tutorial.FirstEnemy.name, "1体目は近づいてくる敵（動かし方と自動の射撃を覚える）");
            Assert.AreEqual("Shooter", _run.Tutorial.SecondEnemy.name, "2体目は弾を撃つ敵（赤い予兆線を覚える）");
        }

        [Test]
        public void NormalEnemyHp_GrowsWithWaves()
        {
            Assert.Greater(_run.EnemyHpGrowthPerWave, 0f, "ふつうの敵の HP は、ウェーブが進むほど増える（調整値）");
        }

        [Test]
        public void LaterWaves_AreSplitIntoStages()
        {
            var bands = _run.ExtraStageFromWaves;
            Assert.AreEqual(1, PictoArcher.Core.WaveStages.Count(1, bands, 8), "ウェーブ1は1段");
            Assert.Greater(PictoArcher.Core.WaveStages.Count(49, bands, 8), 1, "後のウェーブは段階に分けて出す");
            Assert.Greater(_run.StageSeconds, 0f);
        }

        [TestCase(51, 26)]
        [TestCase(60, 35)]
        [TestCase(75, 50)]
        [TestCase(76, 26)]
        [TestCase(100, 50)]
        public void WaveFor_AfterTheLastWave_RepeatsTheSecondHalf(int wave, int source)
        {
            Assert.AreSame(_run.WaveFor(source), _run.WaveFor(wave), $"ウェーブ {wave} は 26〜50 の組をくり返して {source} の並びを使う");
        }

        [Test]
        public void EndlessWaves_HpAndDamageMultipliers_NeverDecrease()
        {
            // SC-004：51〜100 の各ウェーブの HP の倍率と攻撃の倍率が、前のウェーブ以上（今の調整値で）
            float Hp(int w) => PictoArcher.Core.WaveHpScaling.Multiplier(w, _run.EnemyHpGrowthPerWave)
                + PictoArcher.Core.WaveHpScaling.LateGrowth(w, _run.EnemyLateHpGrowthFromWave, _run.EnemyLateHpGrowthPerWave);
            float BossHp(int w) => 1f + PictoArcher.Core.WaveHpScaling.LateGrowth(w, _run.EnemyLateHpGrowthFromWave, _run.EnemyLateHpGrowthPerWave);
            float Damage(int w) => PictoArcher.Core.WaveDamageScaling.Multiplier(w, _run.EnemyDamageGrowthFromWave, _run.EnemyDamageGrowthPerWave);
            for (int w = 51; w <= 100; w++)
            {
                Assert.GreaterOrEqual(Hp(w), Hp(w - 1), $"ふつうの敵の HP の倍率（ウェーブ {w}）");
                Assert.GreaterOrEqual(BossHp(w), BossHp(w - 1), $"中ボス・ボスの HP の倍率（ウェーブ {w}）");
                Assert.GreaterOrEqual(Damage(w), Damage(w - 1), $"攻撃の倍率（ウェーブ {w}）");
            }
        }

        [Test]
        public void WaveDefinition_DefaultsToTier0()
        {
            var wave = ScriptableObject.CreateInstance<WaveDefinition>();
            Assert.AreEqual(0, wave.Tier);
            Object.DestroyImmediate(wave);
        }

        [Test]
        public void HasFiftyDistinctWaves_StartingAtWave1()
        {
            Assert.AreEqual(50, _run.Waves.Count);
            Assert.AreEqual(1, _run.StartWave);
            var seen = new HashSet<WaveDefinition>();
            for (int n = 1; n <= 50; n++)
            {
                Assert.IsNotNull(_run.WaveFor(n), "ウェーブ " + n);
                Assert.IsTrue(seen.Add(_run.WaveFor(n)), "ウェーブ " + n + " が別のウェーブと同じアセット");
            }
        }

        [Test]
        public void BossWaves_AreAtTheDesignedPlaces_BossFirst_ThenTheGroup()
        {
            for (int n = 1; n <= 50; n++)
            {
                var spawns = _run.WaveFor(n).Spawns;
                EnemyDefinition boss = n == 50 ? _finalBoss : n % 10 == 0 ? _bossA : n % 10 == 5 ? _splitter : null;
                int first = 0;
                if (boss != null)
                {
                    Assert.AreSame(boss, spawns[0].Enemy, "ウェーブ " + n + " は中ボス・ボスが先頭");
                    first = 1;
                }
                for (int i = first; i < spawns.Count; i++)
                {
                    Assert.AreNotSame(_splitter, spawns[i].Enemy, "ウェーブ " + n);
                    Assert.AreNotSame(_bossA, spawns[i].Enemy, "ウェーブ " + n);
                    Assert.AreNotSame(_finalBoss, spawns[i].Enemy, "ウェーブ " + n);
                }
            }
        }

        [Test]
        public void EveryWave_UsesItsGroup_InTheDesignedCounts()
        {
            for (int n = 1; n <= 50; n++)
            {
                var wave = _run.WaveFor(n);
                var (nameA, nameB) = Groups[PictoArcher.Core.WaveGroupPlan.Group(n)];
                Assert.AreEqual(nameA, wave.GroupA.name, "ウェーブ " + n + " の組 A");
                Assert.AreEqual(nameB, wave.GroupB.name, "ウェーブ " + n + " の組 B");

                int scale = n <= 10 ? 1 : n <= 25 ? 2 : 3;
                PictoArcher.Core.WaveGroupPlan.Counts(n, scale, out int expectedA, out int expectedB);
                int a = 0, b = 0;
                foreach (var s in wave.Spawns)
                {
                    if (s.Enemy == wave.GroupA) a++;
                    else if (s.Enemy == wave.GroupB) b++;
                }
                Assert.AreEqual(expectedA, a, "ウェーブ " + n + " の A の数");
                Assert.AreEqual(expectedB, b, "ウェーブ " + n + " の B の数");
            }
        }

        [Test]
        public void Tier_RisesEveryTenWaves()
        {
            // 中ボスは 5→0、15→1 … 45→4。ボスA は 10→0、20→1 … 40→3（出るたびに強くなる）
            for (int n = 1; n <= 50; n++) Assert.AreEqual((n - 1) / 10, _run.WaveFor(n).Tier, "ウェーブ " + n);
        }

        [Test]
        public void NormalWaves_UseOnlyIntroducedEnemies_AndEachNewEnemyAppearsOnItsFirstWave()
        {
            for (int n = 1; n <= 50; n++)
            {
                if (n % 5 == 0) continue;
                var spawns = _run.WaveFor(n).Spawns;
                Assert.That(spawns.Count, Is.InRange(3, 12), "ウェーブ " + n + " の敵の数");
                foreach (var s in spawns)
                {
                    int first = FirstWaveOf(s.Enemy);
                    Assert.AreNotEqual(-1, first, "ウェーブ " + n + " に通常の敵でない " + s.Enemy.name);
                    Assert.LessOrEqual(first, n, s.Enemy.name + " は " + first + " ウェーブから");
                }
            }
            foreach (var (name, first) in Introduced)
            {
                bool found = false;
                foreach (var s in _run.WaveFor(first).Spawns) found |= s.Enemy.name == name;
                Assert.IsTrue(found, name + " がウェーブ " + first + " に出ない");
            }
        }

        [Test]
        public void EveryWave_HasALayout_BossWavesUseTheBossLayouts()
        {
            Assert.AreEqual("Layout1_Corners", _run.WaveFor(1).ObstacleLayout.name);
            for (int n = 1; n <= 50; n++)
            {
                var layout = _run.WaveFor(n).ObstacleLayout;
                Assert.IsNotNull(layout, "ウェーブ " + n);
                Assert.AreEqual(n % 5 == 0, layout.ForBossWaves, "ウェーブ " + n + " の障害物の並び");
            }
        }

        [Test]
        public void Spawns_AreInsideTheFloor_AndNotOnObstacles()
        {
            for (int n = 1; n <= 50; n++)
            {
                var wave = _run.WaveFor(n);
                foreach (var s in wave.Spawns)
                {
                    Assert.That(Mathf.Abs(s.Position.x), Is.LessThanOrEqualTo(6.5f), "ウェーブ " + n);
                    Assert.That(Mathf.Abs(s.Position.y), Is.LessThanOrEqualTo(11f), "ウェーブ " + n);
                    foreach (var p in wave.ObstacleLayout.Placements)
                    {
                        var r = p.Bounds;
                        var grown = new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f);
                        Assert.IsFalse(grown.Contains(s.Position), "ウェーブ " + n + " の " + s.Position + " が障害物に近い");
                    }
                }
            }
        }
    }
}
