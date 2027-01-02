using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>指の追従（#177）。長さは盤面のユニット。1フレームで最大 3 ユニット動ける。</summary>
    public class FingerFollowerTests
    {
        const float MaxSpeed = 6f;
        const float Dt = 0.5f;
        const float Reach = MaxSpeed * Dt;
        const float Slack = 0.05f;

        FingerFollower _follower;

        [SetUp] public void SetUp() => _follower = new FingerFollower();

        // このフレームに動く距離（ユニット）
        Vector2 Move(float x, float y = 0f, float dt = Dt) => _follower.Follow(new Vector2(x, y), MaxSpeed, dt, Slack) * (MaxSpeed * dt);

        static void AreClose(Vector2 expected, Vector2 actual) => Assert.Less(Vector2.Distance(expected, actual), 1e-3f, $"{expected} / {actual}");

        [Test]
        public void SlowFinger_MovesSameDistanceAsFinger()
        {
            AreClose(new Vector2(1f, -0.5f), Move(1f, -0.5f));
            AreClose(Vector2.zero, Move(0f));
        }

        // 上限を超えた分は、指を押したまま止めていても、上限の速さで追いついて止まる
        [Test]
        public void FastFinger_IsCapped_AndCatchesUpAtTheSameSpeed()
        {
            AreClose(new Vector2(Reach, 0f), Move(7f));
            AreClose(new Vector2(Reach, 0f), Move(0f));
            AreClose(new Vector2(1f, 0f), Move(0f));
            AreClose(Vector2.zero, Move(0f));
        }

        [Test]
        public void FastFinger_KeepsDirection() => AreClose(new Vector2(0.6f, 0.8f) * Reach, Move(30f, 40f));

        // 逆へ動かしたら、遅れた分は捨ててすぐ向きを変える
        [Test]
        public void ReversedFinger_DropsTheLag_AndTurnsAtOnce()
        {
            Move(7f);
            AreClose(new Vector2(-1f, 0f), Move(-1f));
            AreClose(Vector2.zero, Move(0f));
        }

        // ゆっくり逆へ戻したときも、しきい値を超えたところで向きを変える。そこまでに戻した分も動く
        [Test]
        public void SlowReverse_TurnsWhenTheSlackIsExceeded()
        {
            Move(20f);
            Assert.Greater(Move(-0.03f).x, 0f);
            AreClose(new Vector2(-0.06f, 0f), Move(-0.03f));
        }

        // 止めた指の震えでは、遅れた分を捨てない
        [Test]
        public void TremblingFinger_KeepsCatchingUp()
        {
            float moved = Move(7f).x;
            for (int i = 0; i < 6; i++) moved += Move(i % 2 == 0 ? -0.03f : 0.03f).x;
            Assert.AreEqual(7f, moved, 1e-3f);
        }

        // 横へ曲げただけでは捨てない（指の今の位置へ向かう）
        [Test]
        public void SidewaysFinger_KeepsTheLag()
        {
            var moved = Move(6f) + Move(0f, 3f);
            for (int i = 0; i < 3; i++) moved += Move(0f);
            AreClose(new Vector2(6f, 3f), moved);
        }

        [Test]
        public void Reset_DropsTheLag()
        {
            Move(7f);
            _follower.Reset();
            AreClose(Vector2.zero, Move(0f));
        }

        // 時間が止まったフレーム（ヒットストップ）の指の動きは、動き出してから追いつく
        [Test]
        public void NoTimePassed_IsZero_AndCatchesUpLater()
        {
            Assert.AreEqual(Vector2.zero, _follower.Follow(new Vector2(1f, 0f), MaxSpeed, 0f, Slack));
            AreClose(new Vector2(1f, 0f), Move(0f));
        }

        [Test]
        public void NoSpeed_IsZero() => Assert.AreEqual(Vector2.zero, _follower.Follow(new Vector2(1f, 0f), 0f, Dt, Slack));
    }
}
