using System.Collections;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>プログラムで出す敵の動き（Striker の揺れ、Hammerer の回転、Bomber の点滅）と、動きのない敵は動かないこと。</summary>
    public class EnemyMotionPlayModeTests
    {
        [SetUp] public void ClearSave() => SaveFileIsolation.Clear();

        const string DataPath = "Assets/_Project/Data/Enemies/";
        const float Step = 0.02f;

        sealed class FakePlayer : ITarget, IHittable
        {
            public Vector2 Position { get; set; }
            public bool IsAlive => true;
            public void TakeHit(Damage damage) { }
        }

        static EnemySystem NewSystem(FakePlayer player)
        {
            var telegraph = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/SpawnTelegraph.prefab").GetComponent<SpawnTelegraphView>();
            var settings = AssetDatabase.LoadAssetAtPath<SpawnTelegraphSettings>(DataPath + "SpawnTelegraphSettings.asset");
            var attack = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/AttackTelegraph.prefab").GetComponent<AttackTelegraphView>();
            return new EnemySystem(new EnemyRegistry(), telegraph, settings, attack, new EnemyProjectileSystem(player), player, player);
        }

        static EnemyUnit Spawn(EnemySystem system, string name)
        {
            EnemyUnit spawned = null;
            system.Spawned += e => spawned = (EnemyUnit)e;
            system.Spawn(AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DataPath + name + ".asset"), Vector2.zero, 0.1f);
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

        // 0〜360 の角度を -180〜180 にして、まっすぐからのずれを見る
        static float TiltOf(Transform sprite) => Mathf.Abs(Mathf.DeltaAngle(0f, sprite.localEulerAngles.z));

        [UnityTest]
        public IEnumerator Striker_SpriteBobsUpAndDown_RootDoesNot()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(50f, 0f) });
            var unit = Spawn(system, "Striker");
            var sprite = unit.View.Sprite.transform;
            float rootY = unit.View.transform.position.y;

            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < 100; i++)   // 2 秒（0.8 回／秒なら1周期より長い）
            {
                system.Tick(Step);
                min = Mathf.Min(min, sprite.localPosition.y);
                max = Mathf.Max(max, sprite.localPosition.y);
                Assert.AreEqual(rootY, unit.View.transform.position.y, 1e-4f, "根（当たり判定）は上下に動かない");
            }
            Assert.Greater(max - min, 0.2f, "絵は上下に揺れる（高さ 0.1875 の上下で幅は約 0.375）");
            Assert.AreEqual(0f, TiltOf(sprite), 1e-3f, "揺れるだけで回らない");

            system.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hammerer_SpriteSpinsOnlyAfterWindup()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(1f, 0f) });
            var unit = Spawn(system, "Hammerer");
            var sprite = unit.View.Sprite.transform;

            bool spun = false;
            for (int i = 0; i < 250 && !spun; i++)   // 待ち 2 秒 + ため 0.8 秒より長く
            {
                system.Tick(Step);
                if (TiltOf(sprite) > 1f) spun = true;
            }
            Assert.IsTrue(spun, "ハンマーを回している間は、絵が回る");

            system.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bomber_BlinksWhiteDuringFuse()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(1f, 0f) });
            var unit = Spawn(system, "Bomber");

            bool on = false, offAfterOn = false;
            for (int i = 0; i < 120 && unit.IsAlive; i++)
            {
                system.Tick(Step);
                if (!unit.IsAlive) break;
                float flash = FlashOf(unit);
                if (flash > 0.5f) on = true;
                else if (on && flash == 0f) offAfterOn = true;
            }
            Assert.IsTrue(on, "導火線の間は白く光る");
            Assert.IsTrue(offAfterOn, "光ったり消えたりする（点滅）");

            system.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hammerer_KilledWhileSpinning_StandsStraight()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(1f, 0f) });
            var unit = Spawn(system, "Hammerer");
            var sprite = unit.View.Sprite.transform;
            for (int i = 0; i < 250 && TiltOf(sprite) <= 1f; i++) system.Tick(Step);
            Assert.Greater(TiltOf(sprite), 1f, "倒す前は回っている");

            unit.TakeHit(new Damage(unit.MaxHp));
            Assert.IsFalse(unit.IsAlive);
            Assert.AreEqual(0f, TiltOf(sprite), 1e-3f, "やられの絵はまっすぐ");
            int checkedTicks = 0;
            for (int i = 0; i < 10; i++)
            {
                system.Tick(Step);
                if (unit.IsRemovable) break;   // やられの絵が終わって片付けられた
                Assert.AreEqual(0f, TiltOf(sprite), 1e-3f, "倒れたあとは回らない");
                checkedTicks++;
            }
            Assert.Greater(checkedTicks, 0, "やられの絵の途中で確かめている");

            system.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bomber_AfterSelfDestruct_DoesNotBlink()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(1f, 0f) });
            var unit = Spawn(system, "Bomber");
            for (int i = 0; i < 120 && unit.IsAlive; i++) system.Tick(Step);
            Assert.IsFalse(unit.IsAlive, "自爆して倒れる");
            for (int i = 0; i < 10; i++)
            {
                system.Tick(Step);
                if (unit.IsRemovable) break;   // やられの絵が終わって片付けられた
                Assert.AreEqual(0f, FlashOf(unit), "倒れたあとは点滅しない");
            }

            system.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Chaser_WithoutMotion_SpriteStaysStill()
        {
            var system = NewSystem(new FakePlayer { Position = new Vector2(50f, 0f) });
            var unit = Spawn(system, "Chaser");
            var sprite = unit.View.Sprite.transform;
            Vector3 start = sprite.localPosition;

            for (int i = 0; i < 50; i++)
            {
                system.Tick(Step);
                Assert.AreEqual(start.y, sprite.localPosition.y, 1e-5f, "動きのない敵は揺れない");
                Assert.AreEqual(0f, TiltOf(sprite), 1e-3f, "動きのない敵は回らない");
                Assert.AreEqual(0f, FlashOf(unit), "動きのない敵は点滅しない");
            }

            system.Dispose();
            yield return null;
        }
    }
}
