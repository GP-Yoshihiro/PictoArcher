using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>
    /// キャラの足元の影と縁取り（#161）が、出たときに出て、点滅・被弾の光りの間も残り、敵が倒れたら消えるか。
    /// </summary>
    public class CharacterAuraPlayModeTests
    {
        const string DataPath = "Assets/_Project/Data/Enemies/";
        const float Step = 0.05f;

        sealed class FakePlayer : ITarget, IHittable
        {
            public Vector2 Position { get; set; }
            public bool IsAlive => true;
            public void TakeHit(Damage damage) { }
        }

        readonly List<GameObject> _created = new List<GameObject>();
        readonly List<IEnemyTarget> _spawned = new List<IEnemyTarget>();
        EnemySystem _system;
        EnemyProjectileSystem _projectiles;

        [TearDown]
        public void TearDown()
        {
            if (_system != null) _system.Spawned -= HandleSpawned;
            _system?.Dispose();
            _projectiles?.Dispose();
            _system = null;
            _projectiles = null;
            _spawned.Clear();
            foreach (var go in _created) if (go != null) Object.Destroy(go);
            _created.Clear();
        }

        void HandleSpawned(IEnemyTarget enemy) => _spawned.Add(enemy);

        void SetupEnemies()
        {
            var player = new FakePlayer { Position = new Vector2(0f, -10f) };
            _projectiles = new EnemyProjectileSystem(player);
            var spawn = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/SpawnTelegraph.prefab").GetComponent<SpawnTelegraphView>();
            var settings = AssetDatabase.LoadAssetAtPath<SpawnTelegraphSettings>(DataPath + "SpawnTelegraphSettings.asset");
            var attack = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/AttackTelegraph.prefab").GetComponent<AttackTelegraphView>();
            _system = new EnemySystem(new EnemyRegistry(), spawn, settings, attack, _projectiles, player, player);
            _system.Spawned += HandleSpawned;
        }

        static EnemyDefinition Load(string name) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DataPath + name + ".asset");

        /// <summary>敵を1体出し、出るまで Tick を進める。</summary>
        IEnumerator SpawnOne(string name)
        {
            _system.Spawn(Load(name), Vector2.zero, 0.1f);
            for (int i = 0; i < 100 && _spawned.Count == 0; i++)
            {
                _system.Tick(Step);
                yield return null;
            }
            Assert.AreEqual(1, _spawned.Count, $"{name} が出ませんでした");
        }

        static EnemyView ViewOf(IEnemyTarget enemy) => ((EnemyUnit)enemy).View;

        static void AssertShown(CharacterAuraView aura, string because)
        {
            Assert.IsNotNull(aura, "CharacterAuraView がつながっていません");
            Assert.IsTrue(aura.Shadow.enabled, "影が出ていません：" + because);
            Assert.IsTrue(aura.Aura.enabled, "縁取りが出ていません：" + because);
        }

        [UnityTest]
        public IEnumerator Player_ShowsShadowAndAura_AndKeepsThemWhileBlinking()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab");
            var go = Object.Instantiate(prefab);
            _created.Add(go);
            var view = go.GetComponent<PlayerView>();
            view.Init(Vector2.zero);
            yield return null;

            AssertShown(view.Aura, "プレイヤーを出した直後");
            Assert.AreEqual(view.Aura.Settings.AuraColor, view.Aura.Aura.color, "縁取りの色は調整値（青）");

            view.SetVisible(false);   // 無敵の点滅で体の絵を消したとき
            yield return null;
            Assert.IsFalse(view.Sprite.enabled);
            AssertShown(view.Aura, "無敵の点滅で体が消えている間も残る");
        }

        [UnityTest]
        public IEnumerator Enemy_ShowsShadowAndAura_KeepsThemWhileFlashing_AndHidesThemWhenItDies()
        {
            SetupEnemies();
            yield return SpawnOne("Chaser");
            var enemy = _spawned[0];
            var view = ViewOf(enemy);
            AssertShown(view.Aura, "敵を出した直後");
            Assert.AreEqual(view.Aura.Settings.AuraColor, view.Aura.Aura.color, "縁取りの色は調整値（赤）");

            enemy.TakeHit(new Damage(1));   // 被弾して白く光る
            _system.Tick(Step * 0.1f);
            yield return null;
            Assert.IsTrue(enemy.IsAlive);
            AssertShown(view.Aura, "被弾して白く光っている間も残る");

            enemy.TakeHit(new Damage(99999));
            _system.Tick(Step * 0.1f);
            yield return null;
            Assert.IsFalse(enemy.IsAlive);
            if (view != null)
            {
                Assert.IsFalse(view.Aura.Shadow.enabled, "倒れたら影を消す");
                Assert.IsFalse(view.Aura.Aura.enabled, "倒れたら縁取りを消す");
            }
        }

        [UnityTest]
        public IEnumerator MidBoss_ShadowIsScaledByTheCharacterScale()
        {
            SetupEnemies();
            yield return SpawnOne("Splitter");   // 中ボス（見た目の倍率 2）
            var enemy = (EnemyUnit)_spawned[0];
            var view = enemy.View;
            float scale = enemy.Definition.Visual.Scale;
            Assert.Greater(scale, 1f, "中ボスの見た目の倍率は 1 より大きいはず");
            AssertShown(view.Aura, "中ボスを出した直後");

            var settings = view.Aura.Settings;
            var shadow = view.Aura.Shadow;
            float rootScale = view.transform.localScale.x;
            float shadowWidth = shadow.sprite.bounds.size.x * shadow.transform.lossyScale.x;
            Assert.AreEqual(settings.ShadowSize.x * scale * rootScale, shadowWidth, 0.01f, "影の幅は調整値 × 見た目の倍率");
            var aura = view.Aura.Aura;
            float auraWidth = aura.sprite.bounds.size.x * aura.transform.lossyScale.x;
            Assert.AreEqual(settings.AuraSize * scale * rootScale, auraWidth, 0.01f, "縁取りの直径は調整値 × 見た目の倍率（体の絵についていく）");
        }
    }
}
