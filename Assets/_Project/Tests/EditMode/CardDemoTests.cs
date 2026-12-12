using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PictoArcher.Core;
using PictoArcher.Game;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class CardDemoTests
    {
        static IEnumerable<CardDemoPattern> AllPatterns => (CardDemoPattern[])Enum.GetValues(typeof(CardDemoPattern));

        static List<CardDemoActor> At(CardDemoPattern pattern, float t)
        {
            var actors = new List<CardDemoActor>();
            CardDemo.Sample(pattern, t, actors);
            return actors;
        }

        static List<CardDemoActor> Of(List<CardDemoActor> actors, CardDemoRole role) => actors.FindAll(a => a.Role == role);

        static CardDemoActor First(CardDemoPattern pattern, float t, CardDemoRole role)
        {
            var found = Of(At(pattern, t), role);
            Assert.IsNotEmpty(found, pattern + " の t=" + t + " に " + role + " がいる");
            return found[0];
        }

        [Test] public void EverySkill_HasAPatternWithTheSameNameAndNumber()
        {
            foreach (SkillId id in Enum.GetValues(typeof(SkillId)))
                Assert.AreEqual(id.ToString(), ((CardDemoPattern)(int)id).ToString(), "SkillId を数字のまま読み替える");
            Assert.AreEqual(Enum.GetValues(typeof(SkillId)).Length, (int)CardDemoPattern.Coin, "コインは強化のすぐあと");
        }

        [Test] public void NullList_Throws()
            => Assert.Throws<ArgumentNullException>(() => CardDemo.Sample(CardDemoPattern.Heal, 0f, null));

        [Test] public void AllPatterns_AlwaysShowSomethingInsideTheStage()
        {
            foreach (var pattern in AllPatterns)
            {
                for (int i = 0; i <= 100; i++)
                {
                    float t = i / 100f;
                    var actors = At(pattern, t);
                    Assert.IsNotEmpty(actors, pattern + " の t=" + t + " に何も出ていない");
                    foreach (var a in actors)
                    {
                        Assert.LessOrEqual(Mathf.Abs(a.Position.x), CardDemo.HalfWidth + 0.001f, pattern + " の " + a.Role + " が横にはみ出る");
                        Assert.LessOrEqual(Mathf.Abs(a.Position.y), CardDemo.HalfHeight + 0.001f, pattern + " の " + a.Role + " が縦にはみ出る");
                        Assert.Greater(a.Alpha, 0f, pattern + " に見えない役者がいる");
                        Assert.LessOrEqual(a.Alpha, 1f);
                        Assert.Greater(a.Size.x, 0f);
                        Assert.Greater(a.Size.y, 0f);
                    }
                }
            }
        }

        [Test] public void AllPatterns_LoopWithoutAJump()
        {
            foreach (var pattern in AllPatterns)
            {
                var end = At(pattern, 0.9995f);
                var start = At(pattern, 0f);
                Assert.AreEqual(start.Count, end.Count, pattern + " のつなぎ目で数が変わる");
                for (int i = 0; i < start.Count; i++)
                {
                    Assert.AreEqual(start[i].Role, end[i].Role, pattern + " のつなぎ目で役が入れ替わる");
                    Assert.Less(Vector2.Distance(start[i].Position, end[i].Position), 0.2f, pattern + " の " + start[i].Role + " がつなぎ目で跳ぶ");
                    Assert.Less(Vector2.Distance(start[i].Size, end[i].Size), 0.2f, pattern + " の " + start[i].Role + " の大きさがつなぎ目で跳ぶ");
                }
            }
        }

        [Test] public void TimeOutsideZeroToOne_Wraps()
        {
            foreach (var pattern in AllPatterns)
            {
                var a = At(pattern, 0.25f);
                var b = At(pattern, 1.25f);
                Assert.AreEqual(a.Count, b.Count, pattern.ToString());
                for (int i = 0; i < a.Count; i++) Assert.Less(Vector2.Distance(a[i].Position, b[i].Position), 0.001f, pattern.ToString());
            }
        }

        [Test] public void Heal_PlayerGlowsGreen_AndTheBarFills()
        {
            Assert.AreEqual(CardDemoTint.None, First(CardDemoPattern.Heal, 0.1f, CardDemoRole.Player).Tint);
            Assert.AreEqual(CardDemoTint.Heal, First(CardDemoPattern.Heal, 0.4f, CardDemoRole.Player).Tint);
            var before = Of(At(CardDemoPattern.Heal, 0.1f), CardDemoRole.Bar).Last();
            var after = Of(At(CardDemoPattern.Heal, 0.6f), CardDemoRole.Bar).Last();
            Assert.AreEqual(CardDemoTint.Heal, after.Tint);
            Assert.Greater(after.Size.x, before.Size.x + 2f, "HPバーが戻る");
        }

        [Test] public void MaxHpUp_TheWholeBarGetsLonger()
        {
            var before = First(CardDemoPattern.MaxHpUp, 0.1f, CardDemoRole.Bar);
            var after = First(CardDemoPattern.MaxHpUp, 0.6f, CardDemoRole.Bar);
            Assert.Greater(after.Size.x, before.Size.x + 2f, "バーの枠ごと伸びる");
        }

        [Test] public void AttackUp_BigShotMakesTheEnemyFlash()
        {
            var shot = First(CardDemoPattern.AttackUp, 0.3f, CardDemoRole.Shot);
            Assert.Greater(shot.Size.x, CardDemo.ShotSize * 1.5f);
            Assert.AreEqual(CardDemoTint.Bright, First(CardDemoPattern.AttackUp, 0.5f, CardDemoRole.Enemy).Tint, "当たった敵が光る");
        }

        [Test] public void MoveSpeedUp_PlayerRunsAcross_LeavingAfterimages()
        {
            var players = Of(At(CardDemoPattern.MoveSpeedUp, 0.3f), CardDemoRole.Player);
            Assert.GreaterOrEqual(players.Count, 2, "残像が出る");
            Assert.IsTrue(players.Any(p => p.Alpha < 1f), "残像は薄い");
            Assert.AreEqual(1, Of(At(CardDemoPattern.MoveSpeedUp, 0f), CardDemoRole.Player).Count, "止まっている間は残像がない");
            Assert.Greater(Mathf.Abs(players.Last().Position.x - First(CardDemoPattern.MoveSpeedUp, 0f, CardDemoRole.Player).Position.x), 3f, "横切る");
        }

        [Test] public void AttackSpeedUp_TheRightPlayerFiresMoreOften()
        {
            for (int i = 0; i < 10; i++)
            {
                var shots = Of(At(CardDemoPattern.AttackSpeedUp, i / 10f), CardDemoRole.Shot);
                int left = shots.Count(s => s.Position.x < 0f);
                int right = shots.Count(s => s.Position.x > 0f);
                Assert.Greater(right, left, "右（速い）のほうが弾が多い");
            }
        }

        [Test] public void FrontShot_ShotsFlyUpSideBySide()
        {
            var shots = Of(At(CardDemoPattern.FrontShot, 0.4f), CardDemoRole.Shot);
            Assert.GreaterOrEqual(shots.Count, 2);
            Assert.IsTrue(shots.All(s => Mathf.Abs(s.Position.y - shots[0].Position.y) < 0.01f), "横に並ぶ");
            Assert.AreEqual(shots.Count, shots.Select(s => Mathf.Round(s.Position.x * 10f)).Distinct().Count(), "x がそれぞれ違う");
            var later = Of(At(CardDemoPattern.FrontShot, 0.5f), CardDemoRole.Shot);
            Assert.Greater(later[0].Position.y, shots[0].Position.y, "上へ飛ぶ");
        }

        static Vector2 ShotMove(CardDemoPattern pattern, Func<CardDemoActor, bool> pick, float from, float to)
        {
            var a = Of(At(pattern, from), CardDemoRole.Shot).First(pick);
            int index = Of(At(pattern, from), CardDemoRole.Shot).IndexOf(a);
            var b = Of(At(pattern, to), CardDemoRole.Shot)[index];
            return b.Position - a.Position;
        }

        [Test] public void DiagonalShot_HasShotsAt45Degrees()
        {
            var right = ShotMove(CardDemoPattern.DiagonalShot, s => s.Position.x > 0.5f, 0.3f, 0.35f);
            var left = ShotMove(CardDemoPattern.DiagonalShot, s => s.Position.x < -0.5f, 0.3f, 0.35f);
            Assert.AreEqual(45f, Vector2.SignedAngle(Vector2.right, right), 1f);
            Assert.AreEqual(135f, Vector2.SignedAngle(Vector2.right, left), 1f);
        }

        // 弾ごとの進む向き（右から反時計回りの度。-180〜180）を小さい順に
        static List<float> ShotAngles(CardDemoPattern pattern, float from, float to)
        {
            var a = Of(At(pattern, from), CardDemoRole.Shot);
            var b = Of(At(pattern, to), CardDemoRole.Shot);
            Assert.AreEqual(a.Count, b.Count);
            var angles = new List<float>();
            for (int i = 0; i < a.Count; i++)
            {
                float angle = Vector2.SignedAngle(Vector2.right, b[i].Position - a[i].Position);
                angles.Add(angle < -179f ? 180f : angle);
            }
            angles.Sort();
            return angles;
        }

        static void AssertAngles(float[] expected, List<float> actual)
        {
            Assert.AreEqual(expected.Length, actual.Count, string.Join(", ", actual));
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], actual[i], 1f, string.Join(", ", actual));
        }

        static float EnemyAngle(CardDemoPattern pattern)
        {
            var player = First(pattern, 0.3f, CardDemoRole.Player);
            var enemy = First(pattern, 0.3f, CardDemoRole.Enemy);
            return Vector2.SignedAngle(Vector2.right, enemy.Position - player.Position);
        }

        [Test] public void SideShot_MainShotToTheEnemy_PlusScreenLeftAndRight()
        {
            Assert.AreEqual(45f, EnemyAngle(CardDemoPattern.SideShot), 1f, "敵は斜め上（狙う向きと関係なく左右に飛ぶのを見せる）");
            AssertAngles(new[] { 0f, 45f, 180f }, ShotAngles(CardDemoPattern.SideShot, 0.3f, 0.35f));
        }

        [Test] public void RearShot_MainShotToTheEnemy_PlusScreenUpAndDown()
        {
            Assert.AreEqual(45f, EnemyAngle(CardDemoPattern.RearShot), 1f);
            AssertAngles(new[] { -90f, 45f, 90f }, ShotAngles(CardDemoPattern.RearShot, 0.3f, 0.35f));
        }

        [Test] public void MultiShot_TwoShotsInALine()
        {
            var shots = Of(At(CardDemoPattern.MultiShot, 0.4f), CardDemoRole.Shot);
            Assert.AreEqual(2, shots.Count);
            Assert.AreEqual(shots[0].Position.x, shots[1].Position.x, 0.01f, "同じ向きに続けて");
            Assert.Greater(Mathf.Abs(shots[0].Position.y - shots[1].Position.y), 0.5f);
        }

        [Test] public void WallBounce_ShotTurnsBackAtTheWall()
        {
            float before = ShotMove(CardDemoPattern.WallBounce, s => true, 0.4f, 0.45f).x;
            float after = ShotMove(CardDemoPattern.WallBounce, s => true, 0.72f, 0.77f).x;
            Assert.Greater(before, 0f);
            Assert.Less(after, 0f, "壁で跳ね返る");
        }

        [Test] public void EnemyBounce_ShotHitsOneEnemy_ThenHeadsToAnother()
        {
            var enemies = Of(At(CardDemoPattern.EnemyBounce, 0f), CardDemoRole.Enemy);
            Assert.AreEqual(2, enemies.Count);
            var first = ShotMove(CardDemoPattern.EnemyBounce, s => true, 0.15f, 0.2f);
            var second = ShotMove(CardDemoPattern.EnemyBounce, s => true, 0.45f, 0.5f);
            Assert.Greater(Vector2.Angle(first, second), 30f, "敵に当たって向きが変わる");
            Assert.AreEqual(0f, Vector2.Angle(second, enemies[1].Position - enemies[0].Position), 1f, "次の敵へ向かう");
        }

        [Test] public void Pierce_ShotPassesThroughBothEnemies()
        {
            var actors = At(CardDemoPattern.Pierce, 0.7f);
            var enemies = Of(actors, CardDemoRole.Enemy);
            Assert.AreEqual(2, enemies.Count, "敵は消えない");
            Assert.Greater(Of(actors, CardDemoRole.Shot)[0].Position.y, enemies.Max(e => e.Position.y), "弾は奥の敵の向こうまで進む");
        }

        [Test] public void Fire_HitEnemyFlickersOrange()
        {
            var tints = Enumerable.Range(35, 50).Select(i => First(CardDemoPattern.Fire, i / 100f, CardDemoRole.Enemy).Tint).ToList();
            Assert.Contains(CardDemoTint.Fire, tints);
            Assert.Contains(CardDemoTint.None, tints, "点滅する");
            Assert.AreEqual(CardDemoTint.None, First(CardDemoPattern.Fire, 0.1f, CardDemoRole.Enemy).Tint, "当たる前は普通の色");
        }

        [Test] public void Ice_HitEnemyTurnsBlueAndSlowsDown()
        {
            float y(float t) => First(CardDemoPattern.Ice, t, CardDemoRole.Enemy).Position.y;
            float before = Mathf.Abs(y(0.2f) - y(0.1f));
            float after = Mathf.Abs(y(0.6f) - y(0.5f));
            Assert.Greater(before, 0f);
            Assert.Less(after, before / 2f, "遅くなる");
            Assert.AreEqual(CardDemoTint.Ice, First(CardDemoPattern.Ice, 0.5f, CardDemoRole.Enemy).Tint);
            Assert.AreEqual(CardDemoTint.None, First(CardDemoPattern.Ice, 0.2f, CardDemoRole.Enemy).Tint);
        }

        [Test] public void Lightning_BoltsLinkTheHitEnemyToItsNeighbours()
        {
            var actors = At(CardDemoPattern.Lightning, 0.4f);
            var enemies = Of(actors, CardDemoRole.Enemy);
            var bolts = Of(actors, CardDemoRole.Bolt);
            Assert.AreEqual(2, bolts.Count);
            for (int i = 0; i < bolts.Count; i++)
            {
                var from = enemies[0].Position;
                var to = enemies[i + 1].Position;
                Assert.Less(Vector2.Distance((from + to) / 2f, bolts[i].Position), 0.01f, "稲妻は2体の間");
                Assert.AreEqual(Vector2.Distance(from, to), bolts[i].Size.x, 0.01f, "稲妻の長さ＝2体の間の距離");
                Assert.AreEqual(CardDemoTint.Lightning, bolts[i].Tint);
            }
            Assert.IsEmpty(Of(At(CardDemoPattern.Lightning, 0.1f), CardDemoRole.Bolt), "当たる前は稲妻がない");
        }

        [Test] public void Poison_MarksStackUpWithEachHit()
        {
            int Marks(float t) => At(CardDemoPattern.Poison, t).Count(a => a.Role == CardDemoRole.Blast && a.Tint == CardDemoTint.Poison);
            Assert.AreEqual(0, Marks(0.1f));
            Assert.Greater(Marks(0.75f), Marks(0.3f), "毒が重なる");
            Assert.GreaterOrEqual(Marks(0.3f), 1);
        }

        [Test] public void AreaUp_TheSecondShotIsBigger()
        {
            var small = First(CardDemoPattern.AreaUp, 0.2f, CardDemoRole.Shot);
            var big = First(CardDemoPattern.AreaUp, 0.65f, CardDemoRole.Shot);
            Assert.Greater(big.Size.x, small.Size.x * 1.5f);
        }

        [Test] public void Shrink_PlayerGetsSmaller()
        {
            var before = First(CardDemoPattern.Shrink, 0.1f, CardDemoRole.Player);
            var after = First(CardDemoPattern.Shrink, 0.6f, CardDemoRole.Player);
            Assert.Less(after.Size.x, before.Size.x * 0.75f);
        }

        [Test] public void DeathBlasts_SpreadInTheirShape()
        {
            var vertical = First(CardDemoPattern.DeathBlastVertical, 0.5f, CardDemoRole.Blast);
            var horizontal = First(CardDemoPattern.DeathBlastHorizontal, 0.5f, CardDemoRole.Blast);
            var ring = First(CardDemoPattern.DeathBlastRing, 0.5f, CardDemoRole.Blast);
            Assert.Greater(vertical.Size.y, vertical.Size.x * 3f, "縦に長い");
            Assert.Greater(horizontal.Size.x, horizontal.Size.y * 3f, "横に長い");
            Assert.AreEqual(ring.Size.x, ring.Size.y, 0.01f, "円");
            Assert.Greater(ring.Size.x, 3f);
            int Enemies(CardDemoPattern p, float t) => Of(At(p, t), CardDemoRole.Enemy).Count;
            Assert.Less(Enemies(CardDemoPattern.DeathBlastRing, 0.5f), Enemies(CardDemoPattern.DeathBlastRing, 0.1f), "撃たれた敵は倒れる");
        }

        [Test] public void DeathPull_EnemiesAreDrawnToWhereTheEnemyFell()
        {
            var center = First(CardDemoPattern.DeathPull, 0.1f, CardDemoRole.Enemy).Position;
            float Farthest(float t) => Of(At(CardDemoPattern.DeathPull, t), CardDemoRole.Enemy).Max(e => Vector2.Distance(e.Position, center));
            Assert.Less(Farthest(0.7f), Farthest(0.2f) / 2f, "周りの敵が寄る");
            Assert.AreEqual(center, First(CardDemoPattern.DeathPull, 0.5f, CardDemoRole.PullRing).Position);
        }

        [Test] public void ExpGainUp_OrbsFlyToThePlayer_AndTheBarFillsFast()
        {
            var player = First(CardDemoPattern.ExpGainUp, 0.1f, CardDemoRole.Player).Position;
            float Mean(float t) => Of(At(CardDemoPattern.ExpGainUp, t), CardDemoRole.Experience).Average(e => Vector2.Distance(e.Position, player));
            Assert.Less(Mean(0.3f), Mean(0.1f));
            var before = Of(At(CardDemoPattern.ExpGainUp, 0.1f), CardDemoRole.Bar).Last();
            var after = Of(At(CardDemoPattern.ExpGainUp, 0.7f), CardDemoRole.Bar).Last();
            Assert.AreEqual(CardDemoTint.Gold, after.Tint);
            Assert.Greater(after.Size.x, before.Size.x + 4f);
        }

        [Test] public void Orbiter_CirclesThePlayer_AndShoots()
        {
            var player = First(CardDemoPattern.Orbiter, 0.1f, CardDemoRole.Player).Position;
            var a = First(CardDemoPattern.Orbiter, 0.1f, CardDemoRole.Orbiter).Position;
            var b = First(CardDemoPattern.Orbiter, 0.4f, CardDemoRole.Orbiter).Position;
            Assert.AreEqual(Vector2.Distance(a, player), Vector2.Distance(b, player), 0.01f, "同じ半径で回る");
            Assert.Greater(Vector2.Distance(a, b), 1f);
            Assert.IsTrue(Enumerable.Range(0, 20).Any(i => Of(At(CardDemoPattern.Orbiter, i / 20f), CardDemoRole.Shot).Count > 0), "小型機が撃つ");
        }

        [Test] public void Wildcard_ShowsRareSparkles()
            => Assert.IsTrue(At(CardDemoPattern.Wildcard, 0.3f).Any(a => a.Tint == CardDemoTint.Rare));

        [Test] public void Coin_CoinsPopUp()
        {
            Assert.IsEmpty(Of(At(CardDemoPattern.Coin, 0f), CardDemoRole.Coin));
            var coins = Of(At(CardDemoPattern.Coin, 0.35f), CardDemoRole.Coin);
            Assert.GreaterOrEqual(coins.Count, 2);
            var player = First(CardDemoPattern.Coin, 0.35f, CardDemoRole.Player).Position;
            Assert.IsTrue(coins.All(c => c.Position.y > player.y), "上へ跳ねる");
        }
    }
}
