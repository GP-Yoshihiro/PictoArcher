using System.Collections;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>被弾の白い光り（シェーダーの _FlashAmount）と、強化版の見た目（少し大きく、色が濃い）。</summary>
    public class EnemyLookPlayModeTests
    {
        [SetUp] public void ClearSave() => SaveFileIsolation.Clear();

        const string ChaserPath = "Assets/_Project/Data/Enemies/Chaser.asset";

        sealed class FakePlayer : ITarget, IHittable
        {
            public Vector2 Position { get; set; }
            public bool IsAlive => true;
            public void TakeHit(Damage damage) { }
        }

        static EnemySystem NewSystem(FakePlayer player)
        {
            var telegraph = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/SpawnTelegraph.prefab").GetComponent<SpawnTelegraphView>();
            var settings = AssetDatabase.LoadAssetAtPath<SpawnTelegraphSettings>("Assets/_Project/Data/Enemies/SpawnTelegraphSettings.asset");
            var attack = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/AttackTelegraph.prefab").GetComponent<AttackTelegraphView>();
            return new EnemySystem(new EnemyRegistry(), telegraph, settings, attack, new EnemyProjectileSystem(player), player, player);
        }

        static EnemyUnit SpawnChaser(EnemySystem system, bool upgraded = false)
        {
            EnemyUnit spawned = null;
            system.Spawned += e => spawned = (EnemyUnit)e;
            system.Spawn(AssetDatabase.LoadAssetAtPath<EnemyDefinition>(ChaserPath), Vector2.zero, 0.1f, 0, upgraded);
            system.Tick(0.2f);
            Assert.IsNotNull(spawned, "予兆のあとに敵が出る");
            return spawned;
        }

        static float FlashOf(EnemyUnit unit)
        {
            var block = new MaterialPropertyBlock();
            unit.View.Sprite.GetPropertyBlock(block);
            return block.GetFloat("_FlashAmount");
        }

        [UnityTest]
        public IEnumerator Hit_ShinesWhite_ThenFadesBackAfterFlashSeconds()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(50f, 0f) });
            var unit = SpawnChaser(system);
            Assert.AreEqual(0f, FlashOf(unit), "当たる前は光らない");

            unit.TakeHit(new Damage(1));
            system.Tick(0.01f);
            Assert.Greater(FlashOf(unit), 0.5f, "当たった直後は白く光る");

            system.Tick(unit.View.Look.FlashSeconds + 0.05f);
            Assert.AreEqual(0f, FlashOf(unit), "時間が過ぎると元の色に戻る");

            system.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator KillingHit_AlsoShines()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(50f, 0f) });
            var unit = SpawnChaser(system);

            unit.TakeHit(new Damage(unit.MaxHp));
            Assert.IsFalse(unit.IsAlive);
            system.Tick(0.01f);
            Assert.Greater(FlashOf(unit), 0.5f, "倒した一撃でも白く光る");

            system.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator UpgradedSpawn_BodyIsScaledToo()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(50f, 0f) });
            var normal = SpawnChaser(system);
            var upgraded = SpawnChaser(system, upgraded: true);
            Physics2D.SyncTransforms();

            float ratio = upgraded.Body.bounds.extents.x / normal.Body.bounds.extents.x;
            Assert.AreEqual(upgraded.View.Look.UpgradedScale, ratio, 1e-3f, "当たり判定も同じ倍率で大きい");

            system.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BurnDamage_DoesNotShine()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(50f, 0f) });
            var unit = SpawnChaser(system);

            unit.TakeHit(new Damage(1, DamageKind.Burn));
            system.Tick(0.01f);
            Assert.AreEqual(0f, FlashOf(unit), "炎の続くダメージでは光らない");
            Assert.Less(unit.Hp, unit.MaxHp, "ダメージは入っている");

            system.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator UpgradedSpawn_IsLargerAndDarker_NormalSpawnIsNot()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(50f, 0f) });
            var normal = SpawnChaser(system);
            var upgraded = SpawnChaser(system, upgraded: true);
            var look = upgraded.View.Look;

            Assert.IsFalse(normal.IsUpgraded);
            Assert.IsTrue(upgraded.IsUpgraded);
            Assert.AreEqual(1f, normal.View.transform.localScale.x, 1e-4f, "ふつうは大きさそのまま");
            Assert.AreEqual(Color.white, normal.View.Sprite.color, "ふつうは色そのまま");
            Assert.AreEqual(look.UpgradedScale, upgraded.View.transform.localScale.x, 1e-4f, "強化版は大きい");
            Assert.AreEqual(look.UpgradedScale, upgraded.View.transform.localScale.y, 1e-4f, "強化版は大きい");
            var color = upgraded.View.Sprite.color;
            Assert.Less(color.r, 1f, "強化版は色が濃い");
            Assert.AreEqual(color.r, color.g, 1e-4f, "色は変えずに暗くするだけ");
            Assert.AreEqual(color.r, color.b, 1e-4f, "色は変えずに暗くするだけ");

            system.Dispose();
            yield return null;
        }
    }
}
