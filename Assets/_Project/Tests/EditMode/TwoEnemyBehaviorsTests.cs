using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>敵2種（Striker、Countdown）が、予兆（赤い円、秒数と縁の点滅）のあとに攻撃するか。定義の初期値で確かめる。</summary>
    public class TwoEnemyBehaviorsTests
    {
        sealed class FakePort : IEnemyAttackPort
        {
            public readonly List<float> CircleRadii = new List<float>();
            public readonly List<HazardRequest> Hazards = new List<HazardRequest>();
            public readonly List<Vector2> CircleCenters = new List<Vector2>();
            public readonly List<(int seconds, float alpha)> Countdowns = new List<(int, float)>();
            public readonly List<(int damage, DamageKind kind)> TargetHits = new List<(int, DamageKind)>();
            public int Vanished;
            public int CirclesAtFirstAttack = -1;
            public void ShowLine(int slot, Vector2 origin, Vector2 direction, float length, float width, float progress) { }
            public void ShowCircle(Vector2 center, float radius, float progress) { CircleCenters.Add(center); CircleRadii.Add(radius * progress); }
            public void Shoot(EnemyProjectileDefinition projectile, Vector2 direction) { }
            public void SelfDestruct(float radius, int damage) { }
            public void Summon(EnemyDefinition enemy, Vector2 position, float seconds) { }
            public void PlaceHazard(in HazardRequest request) { if (CirclesAtFirstAttack < 0) CirclesAtFirstAttack = CircleRadii.Count; Hazards.Add(request); }
            public void HitTarget(int damage, DamageKind kind) => TargetHits.Add((damage, kind));
            public void SetTint(Color color) { }
            public void ShowGlow(Color color, float amount) { }
            public void ShowCountdown(CountdownView prefab, int seconds, float flashAlpha) => Countdowns.Add((seconds, flashAlpha));
            public void Vanish() => Vanished++;
        }

        const float Step = 0.05f;
        readonly List<Object> _created = new List<Object>();

        T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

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

        [Test] public void Striker_ShowsShrinkingCircleFirst_ThenStrikesWhereThePlayerWas()
        {
            var definition = Make<StrikerBehaviorDefinition>();
            var port = new FakePort();
            var behavior = definition.Create();
            var first = new Vector2(4f, 1f);
            for (float t = 0f; t < definition.Interval + definition.WindupSeconds + 0.3f; t += Step)
            {
                var target = port.Hazards.Count == 0 && port.CircleRadii.Count > 2 ? new Vector2(-6f, -6f) : first;   // 予兆が始まったあとにプレイヤーが逃げても場所は変わらない
                behavior.Tick(Step, new EnemyContext(Vector2.zero, target, 2f), port);
            }
            Assert.AreEqual(1, port.Hazards.Count);
            Assert.Greater(port.CirclesAtFirstAttack, 0, "予兆の赤い円が先に出る");
            Assert.AreEqual(first, port.Hazards[0].Center, "場所は予兆の始まりで決まる");
            Assert.AreEqual(first, port.CircleCenters[port.CircleCenters.Count - 1]);
            Assert.AreEqual(definition.StrikeRadius, port.Hazards[0].Radius);
            Assert.AreEqual(0f, port.Hazards[0].TelegraphSeconds, "予兆は敵自身が出し終えている");
            Assert.AreEqual(DamageKind.Lightning, port.Hazards[0].DamageKind);
            Assert.Greater(port.CircleRadii[0], port.CircleRadii[port.CircleRadii.Count - 1], "円は縮む");
            Assert.GreaterOrEqual(port.CircleRadii[port.CircleRadii.Count - 1], definition.StrikeRadius - 1e-3f);
        }

        [Test] public void Striker_FarTarget_NeverStrikes()
        {
            var definition = Make<StrikerBehaviorDefinition>();
            var port = new FakePort();
            Run(definition.Create(), port, Vector2.zero, new Vector2(definition.TriggerRange + 5f, 0f), 20f);
            Assert.AreEqual(0, port.Hazards.Count);
            Assert.AreEqual(0, port.CircleRadii.Count);
        }

        [Test] public void Countdown_CountsDown_FlashesOnlyInTheLastSeconds_ThenKillsAndVanishes()
        {
            var definition = Make<CountdownBehaviorDefinition>();
            var port = new FakePort();
            var behavior = definition.Create();
            Run(behavior, port, Vector2.zero, new Vector2(30f, 0f), definition.TimeLimitSeconds - 0.5f);
            Assert.AreEqual(0, port.TargetHits.Count, "時間切れまでは攻撃しない");
            Assert.AreEqual(definition.TimeLimitSeconds, port.Countdowns[0].seconds, 1);
            for (int i = 0; i < port.Countdowns.Count; i++) if (port.Countdowns[i].seconds > definition.WarningSeconds) Assert.AreEqual(0f, port.Countdowns[i].alpha);
            Assert.Greater(port.Countdowns.FindAll(c => c.alpha > 0f).Count, 0, "最後の数秒は点滅する");
            Run(behavior, port, Vector2.zero, new Vector2(30f, 0f), 1f);
            Assert.AreEqual(1, port.TargetHits.Count);
            Assert.AreEqual(int.MaxValue, port.TargetHits[0].damage, "初期値は即死");
            Assert.AreEqual(DamageKind.Timeout, port.TargetHits[0].kind, "無敵時間でも当たる種類で当てる");
            Assert.AreEqual(1, port.Vanished);
        }

        [Test] public void Countdown_BigDamageMode_DealsTheConfiguredDamage()
        {
            var definition = Make<CountdownBehaviorDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_instantKill").boolValue = false;
            so.FindProperty("_bigDamage").intValue = 77;
            so.FindProperty("_timeLimitSeconds").floatValue = 2f;
            so.ApplyModifiedPropertiesWithoutUndo();
            var port = new FakePort();
            Run(definition.Create(), port, Vector2.zero, new Vector2(30f, 0f), 3f);
            Assert.AreEqual(1, port.TargetHits.Count);
            Assert.AreEqual(77, port.TargetHits[0].damage);
        }
    }
}
