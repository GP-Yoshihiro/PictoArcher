using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>
    /// ボスのギミック：組の雑魚 A の攻撃のすぐあとに B の攻撃を出す（設計書 §8）。
    /// 借りた攻撃はボスの口を通る。自爆でボスは倒れず、その場の爆発に変わる。体当たり・時間制限の敵は借りずに呼ぶ。
    /// </summary>
    public class BorrowedAttackGimmickTests
    {
        sealed class FakePort : IEnemyAttackPort
        {
            public int Lines, Circles, Shots, SelfDestructs, Vanishes, Countdowns;
            public readonly List<HazardRequest> Hazards = new List<HazardRequest>();
            public readonly List<EnemyDefinition> Summons = new List<EnemyDefinition>();
            public void ShowLine(int slot, Vector2 origin, Vector2 direction, float length, float width, float progress) => Lines++;
            public void ShowCircle(Vector2 center, float radius, float progress) => Circles++;
            public void Shoot(EnemyProjectileDefinition projectile, Vector2 direction) => Shots++;
            public void SelfDestruct(float radius, int damage) => SelfDestructs++;
            public void PlaceHazard(in HazardRequest request) => Hazards.Add(request);
            public void HitTarget(int damage, DamageKind kind) { }
            public void Summon(EnemyDefinition enemy, Vector2 position, float seconds) => Summons.Add(enemy);
            public void SetTint(Color color) { }
            public void ShowGlow(Color color, float amount) { }
            public void ShowCountdown(CountdownView prefab, int seconds, float flashAlpha) => Countdowns++;
            public void Vanish() => Vanishes++;
        }

        const string Enemies = "Assets/_Project/Data/Enemies/";
        const float Step = 0.05f;
        BossGimmickDefinition _gimmick;
        FakePort _inner;

        [SetUp]
        public void SetUp()
        {
            _gimmick = AssetDatabase.LoadAssetAtPath<BossGimmickDefinition>(Enemies + "BossGimmick.asset");
            _inner = new FakePort();
        }

        static EnemyDefinition Load(string name) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Enemies + name + ".asset");

        [Test]
        public void Port_SelfDestruct_BecomesABlastAtTheBoss_AndDoesNotKillTheBoss()
        {
            var port = new LentAttackPort(_gimmick);
            port.BeginTick(_inner, new Vector2(1f, 6f));
            port.SelfDestruct(2f, 30);

            Assert.AreEqual(0, _inner.SelfDestructs, "ボスの自爆（ボスが消える）は呼ばない");
            Assert.AreEqual(1, _inner.Hazards.Count, "代わりにその場の爆発を置く");
            Assert.AreEqual(new Vector2(1f, 6f), _inner.Hazards[0].Center);
            Assert.AreEqual(2f, _inner.Hazards[0].Radius);
            Assert.AreEqual(30, _inner.Hazards[0].Damage);
            Assert.AreEqual(0f, _inner.Hazards[0].TelegraphSeconds, "予告の赤い円は自爆の前に出し終えている");
            Assert.IsTrue(port.IsFinished, "自爆したら借りた攻撃は終わり");
        }

        [Test]
        public void Port_Vanish_AndCountdown_DoNotReachTheBoss()
        {
            var port = new LentAttackPort(_gimmick);
            port.BeginTick(_inner, Vector2.zero);
            port.ShowCountdown(null, 3, 0f);
            port.Vanish();
            Assert.AreEqual(0, _inner.Vanishes, "ボスは消えない");
            Assert.AreEqual(0, _inner.Countdowns, "残り時間の表示はボスに出さない");
            Assert.IsTrue(port.IsFinished);

            port.Restart();
            Assert.IsFalse(port.IsFinished, "次の攻撃でやり直せる");
        }

        [Test]
        public void Port_PassesTelegraphsAndShots_AndMarksActivity()
        {
            var port = new LentAttackPort(_gimmick);
            port.BeginTick(_inner, Vector2.zero);
            Assert.IsFalse(port.WasActive);
            port.ShowLine(0, Vector2.zero, Vector2.down, 5f, 0.3f, 0.5f);
            port.ShowCircle(Vector2.zero, 1f, 0.5f);
            port.Shoot(null, Vector2.down);
            Assert.AreEqual(1, _inner.Lines, "赤い線はそのまま出す");
            Assert.AreEqual(1, _inner.Circles, "赤い円はそのまま出す");
            Assert.AreEqual(1, _inner.Shots);
            Assert.IsTrue(port.WasActive);

            port.BeginTick(_inner, Vector2.zero);
            Assert.IsFalse(port.WasActive, "Tick ごとに数え直す");
        }

        [Test]
        public void Gimmick_LendsShooter_ThenSummonsChasers_ThenEnds()
        {
            var gimmick = new BorrowedAttackGimmick(_gimmick);
            var pair = new EnemyPair(Load("Shooter"), Load("Chaser"));
            gimmick.Begin(pair);
            // 単発の射程（12）の中に相手を置く。射程の外では借りた動きのまま近づく
            var context = new EnemyContext(new Vector2(0f, 6f), new Vector2(0f, -4f), new Vector2(0f, -4f), 2f, 1f, 0, pair);

            bool done = false;
            float elapsed = 0f;
            float limit = _gimmick.MaxSecondsPerAttack + _gimmick.SummonWindupSeconds + 2f;
            while (!done && elapsed < limit)
            {
                done = gimmick.Tick(Step, context, _inner, out _);
                elapsed += Step;
            }

            Assert.IsTrue(done, "A と B を出し終えたら終わる");
            Assert.Greater(_inner.Lines, 0, "A（単発）の赤い予告線が出る");
            Assert.Greater(_inner.Shots, 0, "A の弾をボスが撃つ");
            Assert.AreEqual(_gimmick.SummonCount, _inner.Summons.Count, "B（体当たり）は借りずに呼ぶ");
            foreach (var summoned in _inner.Summons) Assert.AreEqual("Chaser", summoned.name);
        }

        [Test]
        public void Gimmick_LendsBomber_WithoutKillingTheBoss()
        {
            var gimmick = new BorrowedAttackGimmick(_gimmick);
            var pair = new EnemyPair(Load("Bomber"), Load("Bomber"));
            gimmick.Begin(pair);
            var context = new EnemyContext(new Vector2(0f, 6f), new Vector2(0f, 5f), new Vector2(0f, 5f), 2f, 1f, 0, pair);

            bool done = false;
            for (float t = 0f; !done && t < _gimmick.MaxSecondsPerAttack * 2f + 1f; t += Step) done = gimmick.Tick(Step, context, _inner, out _);

            Assert.IsTrue(done);
            Assert.AreEqual(0, _inner.SelfDestructs, "ボスは自爆しない");
            Assert.Greater(_inner.Circles, 0, "自爆の前に赤い円で予告する");
            Assert.AreEqual(2, _inner.Hazards.Count, "A・B それぞれ1回だけ爆発する");
        }

        [Test]
        public void Gimmick_WithAnEmptyPair_EndsAtOnce()
        {
            var gimmick = new BorrowedAttackGimmick(_gimmick);
            gimmick.Begin(default);
            var context = new EnemyContext(Vector2.zero, Vector2.down, 2f);
            Assert.IsTrue(gimmick.Tick(Step, context, _inner, out var velocity));
            Assert.AreEqual(Vector2.zero, velocity);
        }

        [Test]
        public void OnlyChaseAndCountdown_CannotBeLent()
        {
            foreach (var name in new[] { "Shooter", "SpreadShooter", "BurstShooter", "Bomber", "Lobber", "Hammerer", "Burner", "Striker" })
                Assert.IsTrue(Load(name).Behavior.LendsAttack, name + " の攻撃はボスが借りられる");
            Assert.IsFalse(Load("Chaser").Behavior.LendsAttack, "体当たりは借りずに呼ぶ");
            Assert.IsFalse(Load("TimeLimiter").Behavior.LendsAttack, "時間制限は借りずに呼ぶ");
        }

        [Test]
        public void Bosses_AreLinkedToTheGimmick()
        {
            Assert.IsNotNull(_gimmick, "Data/Enemies/BossGimmick.asset がある");
            Assert.AreSame(_gimmick, ((ChargeSummonBehaviorDefinition)Load("BossA").Behavior).Gimmick, "ボスA");
            Assert.AreSame(_gimmick, ((FinalBossBehaviorDefinition)Load("FinalBoss").Behavior).Gimmick, "最後のボス");
            Assert.AreSame(_gimmick, ((ChaseGimmickBehaviorDefinition)Load("Splitter").Behavior).Gimmick, "中ボス");
        }
    }
}
