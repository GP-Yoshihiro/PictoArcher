using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>敵4種（Lobber、Spinner、BurstShooter、Burner）が、予兆（赤い円・線）のあとに攻撃するか。定義の初期値で確かめる。</summary>
    public class FourEnemyBehaviorsTests
    {
        sealed class FakePort : IEnemyAttackPort
        {
            public int Lines, Circles, Shots, TargetHits;
            public readonly List<HazardRequest> Hazards = new List<HazardRequest>();
            public int CirclesAtFirstAttack = -1;
            public void ShowLine(int slot, Vector2 origin, Vector2 direction, float length, float width, float progress) => Lines++;
            public void ShowCircle(Vector2 center, float radius, float progress) => Circles++;
            public void Shoot(EnemyProjectileDefinition projectile, Vector2 direction) { Mark(); Shots++; }
            public void SelfDestruct(float radius, int damage) { }
            public void Summon(EnemyDefinition enemy, Vector2 position, float seconds) { }
            public void PlaceHazard(in HazardRequest request) { Mark(); Hazards.Add(request); }
            public void HitTarget(int damage, DamageKind kind) { Mark(); TargetHits++; }
            public void SetTint(Color color) { }
            public void ShowGlow(Color color, float amount) { }
            public void ShowCountdown(CountdownView prefab, int seconds, float flashAlpha) { }
            public void Vanish() { }
            void Mark() { if (CirclesAtFirstAttack < 0) CirclesAtFirstAttack = Circles + Lines; }
        }

        const float Step = 0.05f;
        readonly List<Object> _created = new List<Object>();

        T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        EnemyProjectileDefinition Projectile() => Make<EnemyProjectileDefinition>();

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _created) Object.DestroyImmediate(asset);
            _created.Clear();
        }

        static void Run(IEnemyBehavior behavior, FakePort port, Vector2 self, Vector2 target, float seconds)
        {
            for (float t = 0f; t < seconds; t += Step) behavior.Tick(Step, new EnemyContext(self, target, 2f), port);
        }

        [Test] public void Lobber_ShowsCircleAtLandingFirst_ThenLobsHazardWithShell()
        {
            var definition = Make<LobberBehaviorDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_shell").objectReferenceValue = Projectile();
            so.ApplyModifiedPropertiesWithoutUndo();
            var port = new FakePort();
            Run(definition.Create(), port, Vector2.zero, new Vector2(5f, 0f), definition.Interval + definition.WindupSeconds + 0.3f);
            Assert.AreEqual(1, port.Hazards.Count);
            Assert.Greater(port.CirclesAtFirstAttack, 0, "予兆の赤い円が先に出る");
            Assert.AreEqual(new Vector2(5f, 0f), port.Hazards[0].Center);
            Assert.AreEqual(definition.BlastRadius, port.Hazards[0].Radius);
            Assert.AreEqual(5f / definition.Shell.Speed, port.Hazards[0].TelegraphSeconds, 1e-3f);
            Assert.IsNotNull(port.Hazards[0].Shell);
        }

        [Test] public void Lobber_FarTarget_LandsAtMaxRange()
        {
            var definition = Make<LobberBehaviorDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_shell").objectReferenceValue = Projectile();
            so.FindProperty("_attackRange").floatValue = 50f;
            so.FindProperty("_maxLobRange").floatValue = 4f;
            so.ApplyModifiedPropertiesWithoutUndo();
            var port = new FakePort();
            Run(definition.Create(), port, Vector2.zero, new Vector2(30f, 0f), definition.Interval + definition.WindupSeconds + 0.3f);
            Assert.AreEqual(4f, port.Hazards[0].Center.x, 1e-3f);
        }

        [Test] public void BurstShooter_ShowsThickLine_ThenShootsFiveInTheSameDirection()
        {
            var definition = Make<BurstShooterBehaviorDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_projectile").objectReferenceValue = Projectile();
            so.ApplyModifiedPropertiesWithoutUndo();
            var port = new FakePort();
            Run(definition.Create(), port, Vector2.zero, new Vector2(4f, 0f),
                definition.Interval + definition.WindupSeconds + definition.ShotGapSeconds * definition.BurstCount + 0.5f);
            Assert.AreEqual(5, port.Shots);
            Assert.Greater(port.CirclesAtFirstAttack, 0, "予兆の赤い線が先に出る");
        }

        [Test] public void Spinner_ShowsCircleFirst_ThenHitsTargetOnceWhileSpinning()
        {
            var definition = Make<SpinnerBehaviorDefinition>();
            var port = new FakePort();
            Run(definition.Create(), port, Vector2.zero, new Vector2(1.5f, 0f), definition.Interval + definition.WindupSeconds + definition.SpinSeconds + 0.3f);
            Assert.AreEqual(1, port.TargetHits);
            Assert.Greater(port.CirclesAtFirstAttack, 0, "回る範囲の赤い円が先に出る");
            Assert.Greater(port.Lines, 0, "回っている間はハンマーの向きの赤い線が出る");
        }

        [Test] public void Spinner_TargetOutsideReach_IsNotHit()
        {
            var definition = Make<SpinnerBehaviorDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_triggerRange").floatValue = 50f;
            so.ApplyModifiedPropertiesWithoutUndo();
            var port = new FakePort();
            Run(definition.Create(), port, Vector2.zero, new Vector2(definition.HammerReach + definition.TargetRadius + 1f, 0f),
                definition.Interval + definition.WindupSeconds + definition.SpinSeconds + 0.3f);
            Assert.AreEqual(0, port.TargetHits);
        }

        [Test] public void Burner_ShowsCircleFirst_ThenLeavesBurningFloorWithoutTelegraphDelay()
        {
            var definition = Make<BurnerBehaviorDefinition>();
            var port = new FakePort();
            Run(definition.Create(), port, Vector2.zero, new Vector2(3f, 0f), definition.Interval + definition.WindupSeconds + 0.3f);
            Assert.AreEqual(1, port.Hazards.Count);
            Assert.Greater(port.CirclesAtFirstAttack, 0, "燃える場所の赤い円が先に出る");
            Assert.AreEqual(0f, port.Hazards[0].TelegraphSeconds);
            Assert.AreEqual(definition.BurnSeconds, port.Hazards[0].ActiveSeconds);
            Assert.AreEqual(DamageKind.Burn, port.Hazards[0].DamageKind);
        }

        [Test] public void Burner_FarAway_DoesNotIgnite()
        {
            var definition = Make<BurnerBehaviorDefinition>();
            var port = new FakePort();
            Run(definition.Create(), port, Vector2.zero, new Vector2(100f, 0f), definition.Interval * 3f);
            Assert.AreEqual(0, port.Hazards.Count);
        }

        [Test] public void Shooter_InRange_ShowsLineAfterFirstDelay_NotAfterInterval()
        {
            var definition = Make<ShooterBehaviorDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_projectile").objectReferenceValue = Projectile();
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.Less(definition.FirstDelaySeconds, definition.Interval, "最初の待ちは2回目からの待ちより短い");
            var behavior = definition.Create();
            var port = new FakePort();
            Run(behavior, port, Vector2.zero, new Vector2(4f, 0f), definition.FirstDelaySeconds - 0.1f);
            Assert.AreEqual(0, port.Lines, "最初の待ちの間は線を出さない");
            Run(behavior, port, Vector2.zero, new Vector2(4f, 0f), 0.2f);
            Assert.Greater(port.Lines, 0, "出てから FirstDelaySeconds で赤い線を出す");
            Assert.AreEqual(0, port.Shots, "線を出してすぐには撃たない");
        }

        [Test] public void Shooter_WalksOutOfRange_ThenShowsLineAsSoonAsInRange()
        {
            var definition = Make<ShooterBehaviorDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_projectile").objectReferenceValue = Projectile();
            so.ApplyModifiedPropertiesWithoutUndo();
            var behavior = definition.Create();
            var port = new FakePort();
            var far = new Vector2(definition.AttackRange + 5f, 0f);
            Run(behavior, port, Vector2.zero, far, definition.Interval + 1f);
            Assert.AreEqual(0, port.Lines, "射程の外では線を出さない");
            Assert.AreEqual(0, port.Shots);
            behavior.Tick(Step, new EnemyContext(Vector2.zero, new Vector2(4f, 0f), 2f), port);
            Assert.Greater(port.Lines, 0, "歩く間に待ちが済んでいるので、射程に入ったらすぐ線を出す");
            Assert.AreEqual(0, port.Shots, "予兆なしには撃たない");
        }

        [Test] public void BurstShooter_WalksOutOfRange_ThenShowsLineAsSoonAsInRange()
        {
            var definition = Make<BurstShooterBehaviorDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_projectile").objectReferenceValue = Projectile();
            so.ApplyModifiedPropertiesWithoutUndo();
            var behavior = definition.Create();
            var port = new FakePort();
            var far = new Vector2(definition.AttackRange + 5f, 0f);
            Run(behavior, port, Vector2.zero, far, definition.Interval + 1f);
            Assert.AreEqual(0, port.Lines, "射程の外では線を出さない");
            behavior.Tick(Step, new EnemyContext(Vector2.zero, new Vector2(4f, 0f), 2f), port);
            Assert.Greater(port.Lines, 0, "射程に入ったらすぐ太い赤い線を出す");
            Assert.AreEqual(0, port.Shots, "予兆なしには撃たない");
        }

        [Test] public void Lobber_WalksOutOfRange_ThenShowsCircleAsSoonAsInRange()
        {
            var definition = Make<LobberBehaviorDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_shell").objectReferenceValue = Projectile();
            so.ApplyModifiedPropertiesWithoutUndo();
            var behavior = definition.Create();
            var port = new FakePort();
            var far = new Vector2(definition.AttackRange + 5f, 0f);
            Run(behavior, port, Vector2.zero, far, definition.Interval + 1f);
            Assert.AreEqual(0, port.Circles, "射程の外では円を出さない");
            behavior.Tick(Step, new EnemyContext(Vector2.zero, new Vector2(4f, 0f), 2f), port);
            Assert.Greater(port.Circles, 0, "射程に入ったらすぐ着く場所に赤い円を出す");
            Assert.AreEqual(0, port.Hazards.Count, "予兆なしには投げない");
        }
    }
}
