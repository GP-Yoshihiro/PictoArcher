using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>地面の範囲攻撃：範囲の中にいる間だけ、有効になってから間隔ごとに当たる。見た目のプレハブなしで確かめる。</summary>
    public class EnemyHazardSystemTests
    {
        sealed class FakePlayer : ITarget, IHittable
        {
            public Vector2 Position { get; set; }
            public bool IsAlive => true;
            public int Hits;
            public void TakeHit(Damage damage) => Hits++;
        }

        static HazardRequest Request(float telegraph, float active, float interval, Vector2 center) =>
            new HazardRequest(center, 2f, telegraph, active, interval, 5, DamageKind.Burn, null, null, Color.white);

        [Test] public void Blast_HitsOnceAfterTelegraph_WhenPlayerInside()
        {
            var player = new FakePlayer { Position = new Vector2(1f, 0f) };
            var system = new EnemyHazardSystem(null, player, player);
            system.Place(Request(1f, 0.25f, 0.25f, Vector2.zero));
            for (int i = 0; i < 7; i++) system.Tick(0.125f);
            Assert.AreEqual(0, player.Hits);
            for (int i = 0; i < 8; i++) system.Tick(0.125f);
            Assert.AreEqual(1, player.Hits);
            Assert.AreEqual(0, system.Count);
        }

        [Test] public void Blast_Misses_WhenPlayerOutside()
        {
            var player = new FakePlayer { Position = new Vector2(5f, 0f) };
            var system = new EnemyHazardSystem(null, player, player);
            system.Place(Request(0.5f, 0.25f, 0.25f, Vector2.zero));
            for (int i = 0; i < 16; i++) system.Tick(0.125f);
            Assert.AreEqual(0, player.Hits);
        }

        [Test] public void Flame_HitsEveryInterval_WhileInside_AndDisappearsAfterBurnSeconds()
        {
            var player = new FakePlayer { Position = Vector2.zero };
            var system = new EnemyHazardSystem(null, player, player);
            system.Place(Request(0f, 3f, 0.5f, Vector2.zero));
            for (int i = 0; i < 32; i++) system.Tick(0.125f);
            Assert.AreEqual(6, player.Hits);
            Assert.AreEqual(0, system.Count);
        }

        [Test] public void Flame_StopsHitting_WhenPlayerLeaves()
        {
            var player = new FakePlayer { Position = Vector2.zero };
            var system = new EnemyHazardSystem(null, player, player);
            system.Place(Request(0f, 3f, 0.5f, Vector2.zero));
            for (int i = 0; i < 4; i++) system.Tick(0.125f);   // 0.5 秒：2回
            player.Position = new Vector2(10f, 0f);
            for (int i = 0; i < 28; i++) system.Tick(0.125f);
            Assert.AreEqual(2, player.Hits);
        }

        [Test] public void FourEnemies_UseTheirOwnBehaviorDefinitions()
        {
            string Behavior(string name) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/" + name + ".asset").Behavior.GetType().Name;
            Assert.AreEqual("LobberBehaviorDefinition", Behavior("Lobber"));
            Assert.AreEqual("SpinnerBehaviorDefinition", Behavior("Hammerer"));
            Assert.AreEqual("BurstShooterBehaviorDefinition", Behavior("BurstShooter"));
            Assert.AreEqual("BurnerBehaviorDefinition", Behavior("Burner"));
        }
    }
}
