using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>仮の敵の定義13種（敵10種・中ボス1種・ボス2種）と、分裂で出る敵が揃っていて、WaveDefinition から指せる形になっているか。</summary>
    public class EnemyDefinitionAssetTests
    {
        static readonly string[] ExpectedNames =
        {
            "Shooter", "Lobber", "SpreadShooter", "BurstShooter", "Chaser", "Bomber", "Burner", "Striker", "Hammerer", "TimeLimiter",
            "Splitter", "BossA", "FinalBoss",
            "SplitterMini",   // 中ボスの分裂で出る敵（ウェーブには入れない）
        };

        static List<EnemyDefinition> LoadAll()
        {
            return AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Project/Data/Enemies" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToList();
        }

        [Test] public void ThirteenWaveDefinitionsAndSplitChildExist_WithExpectedNames()
        {
            var names = LoadAll().Select(d => d.name).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(ExpectedNames.OrderBy(n => n).ToArray(), names);
        }

        [Test] public void EveryDefinition_HasPositiveValues_Prefab_AndVisual()
        {
            foreach (var definition in LoadAll())
            {
                Assert.Greater(definition.MaxHp, 0, definition.name + " の HP");
                Assert.Greater(definition.MoveSpeed, 0f, definition.name + " の速度");
                Assert.GreaterOrEqual(definition.ContactDamage, 0, definition.name + " の接触ダメージ");
                Assert.GreaterOrEqual(definition.XpReward, 0, definition.name + " の経験値");
                Assert.GreaterOrEqual(definition.CoinReward, 0, definition.name + " のコイン");
                Assert.IsNotNull(definition.Visual, definition.name + " の見た目の表");
                Assert.IsNotNull(definition.Behavior, definition.name + " の動きと攻撃（Behavior）");
                Assert.IsNotNull(definition.Prefab, definition.name + " のプレハブ");
                Assert.IsNotNull(definition.Prefab.GetComponent<EnemyView>(), definition.name + " のプレハブに EnemyView がない");
            }
        }

        [Test] public void BossesAreTougherThanMidBoss_AndMidBossThanNormalEnemies()
        {
            var byName = LoadAll().ToDictionary(d => d.name);
            int strongestNormal = ExpectedNames.Take(10).Max(n => byName[n].MaxHp);
            Assert.Greater(byName["Splitter"].MaxHp, strongestNormal);
            Assert.Greater(byName["BossA"].MaxHp, byName["Splitter"].MaxHp);
            Assert.Greater(byName["FinalBoss"].MaxHp, byName["BossA"].MaxHp);
        }

        const string FlashMaterialPath = "Assets/_Project/Art/Materials/SpriteHitFlash.mat";
        const string LookPath = "Assets/_Project/Data/Visuals/EnemyLookSettings.asset";

        static WaveDefinition LoadWave(int number)
            => AssetDatabase.LoadAssetAtPath<WaveDefinition>($"Assets/_Project/Data/Waves/Wave{number:00}.asset");

        [Test] public void EveryEnemyPrefab_UsesHitFlashMaterial_AndLookSettings()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(FlashMaterialPath);
            Assert.IsNotNull(material, "白い光りのマテリアル");
            Assert.AreEqual("PictoArcher/SpriteHitFlash", material.shader.name);
            Assert.IsTrue(material.HasProperty("_FlashAmount") && material.HasProperty("_FlashColor"), "シェーダーに光りの値がある");
            foreach (var definition in LoadAll())
            {
                var view = definition.Prefab.GetComponent<EnemyView>();
                Assert.AreSame(material, view.Sprite.sharedMaterial, definition.name + " のプレハブのマテリアル");
                Assert.IsNotNull(view.Look, definition.name + " のプレハブに EnemyLookSettings がない");
            }
        }

        [Test] public void LookSettings_FlashIsShort_UpgradedIsLargerAndDarkerGrey()
        {
            var look = AssetDatabase.LoadAssetAtPath<EnemyLookSettings>(LookPath);
            Assert.IsNotNull(look);
            Assert.Greater(look.FlashSeconds, 0f);
            Assert.LessOrEqual(look.FlashSeconds, 0.3f, "白い光りは一瞬");
            Assert.Greater(look.UpgradedScale, 1f, "強化版は少し大きい");
            var tint = look.UpgradedTint;
            // 灰色を掛けて元の色のまま濃くする（§5 の5色にはしない）
            Assert.AreEqual(tint.r, tint.g, 1e-4f, "強化版の色は灰色");
            Assert.AreEqual(tint.r, tint.b, 1e-4f, "強化版の色は灰色");
            Assert.Less(tint.r, 1f, "強化版の色は濃い");
            Assert.Greater(tint.r, 0f);
        }

        [Test] public void StrikerBobs_HammererSpinsWhileStriking_BomberBlinksWhileTelegraphing()
        {
            var byName = LoadAll().ToDictionary(d => d.name);
            var striker = byName["Striker"].Motion;
            Assert.IsNotNull(striker, "Striker（浮く送電ロボ）に動きがある");
            Assert.Greater(striker.BobHeight, 0f);
            Assert.Greater(striker.BobFrequency, 0f);
            Assert.AreEqual(PictoArcher.Core.MotionTrigger.Always, striker.BobTrigger);

            var hammerer = byName["Hammerer"].Motion;
            Assert.IsNotNull(hammerer, "Hammerer（ハンマーを振る作業ロボ）に動きがある");
            Assert.AreNotEqual(0f, hammerer.SpinDegreesPerSecond);
            Assert.AreEqual(PictoArcher.Core.MotionTrigger.WhileStriking, hammerer.SpinTrigger);

            var bomber = byName["Bomber"].Motion;
            Assert.IsNotNull(bomber, "Bomber（自爆型）に動きがある");
            Assert.Greater(bomber.BlinkStartFrequency, 0f);
            Assert.Greater(bomber.BlinkEndFrequency, bomber.BlinkStartFrequency, "爆発が近いほど速く点滅する");
            Assert.Greater(bomber.BlinkStrength, 0f);
            Assert.LessOrEqual(bomber.BlinkStrength, 1f);
            Assert.AreEqual(PictoArcher.Core.MotionTrigger.WhileTelegraphing, bomber.BlinkTrigger);

            foreach (var definition in LoadAll())
                if (definition.Motion != null) Assert.DoesNotThrow(() => { var _ = definition.Motion.Settings; }, definition.name + " の動きの値");
        }

        [Test] public void UpgradedSpawns_AreEveryMinionInWaves26To50_AndNeverTheBoss()
        {
            // 26〜50 は組の2周目。雑魚はすべて強化版、中ボス・ボスは強化版にしない
            for (int number = 1; number <= 50; number++)
            {
                var wave = LoadWave(number);
                Assert.IsNotNull(wave, "Wave" + number);
                foreach (var spawn in wave.Spawns)
                {
                    bool boss = spawn.Enemy.ShowsBossBar || spawn.Enemy.name == "Splitter";
                    bool expected = number >= 26 && !boss;
                    Assert.AreEqual(expected, spawn.Upgraded, "Wave" + number + " の " + spawn.Enemy.name);
                }
            }
        }
    }
}
