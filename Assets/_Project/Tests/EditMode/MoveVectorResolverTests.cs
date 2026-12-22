using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class MoveVectorResolverTests
    {
        // 盤面の 1 ユニットが画面の 32 ピクセル（540×960 のウィンドウ）
        const float UnitsPerPixel = 1f / 32f;
        const float MaxSpeed = 6f;
        const float Dt = 0.5f;   // 1フレームで最大 3 ユニット動ける

        static Vector2 Kb(float x, float y) => new Vector2(x, y);

        static Vector2 Follow(Vector2 fingerDelta, float sensitivity = 1f, float unitsPerPixel = UnitsPerPixel, float maxSpeed = MaxSpeed, float dt = Dt)
            => MoveVectorResolver.FollowFinger(fingerDelta, unitsPerPixel, sensitivity, maxSpeed, dt);

        [Test] public void NoInput_IsZero() =>
            Assert.AreEqual(Vector2.zero, MoveVectorResolver.Resolve(Vector2.zero, Vector2.zero));

        [Test] public void KeyboardDiagonal_IsNotFaster() =>
            Assert.AreEqual(1f, MoveVectorResolver.Resolve(Kb(1, 1), Vector2.zero).magnitude, 1e-4f);

        [Test] public void KeyboardAndDragTogether_KeyboardWins() =>
            Assert.AreEqual(new Vector2(0, 1), MoveVectorResolver.Resolve(Kb(0, 1), new Vector2(1, 0)));

        [Test] public void DragOnly_IsUsedAsIs() =>
            Assert.AreEqual(new Vector2(0.25f, 0), MoveVectorResolver.Resolve(Vector2.zero, new Vector2(0.25f, 0)));

        [Test] public void DragOnly_IsNotFaster() =>
            Assert.AreEqual(1f, MoveVectorResolver.Resolve(Vector2.zero, new Vector2(3, 4)).magnitude, 1e-4f);

        // 上限より遅い指の動き：自キャラは指と同じ距離（感度×指の移動）だけ動く
        [Test]
        public void SlowFinger_MovesSameDistanceAsFinger()
        {
            var move = Follow(new Vector2(32, 0));   // 指が 1 ユニット分動いた
            Assert.AreEqual(1f, move.x * MaxSpeed * Dt, 1e-4f);
            Assert.AreEqual(0f, move.y, 1e-4f);
        }

        [Test]
        public void Sensitivity_ScalesTheDistance()
        {
            var move = Follow(new Vector2(0, -32), sensitivity: 2f);
            Assert.AreEqual(-2f, move.y * MaxSpeed * Dt, 1e-4f);
        }

        // 上限より速い指の動き：1フレームの移動は 上限×経過時間 を超えず、超えた分はためない
        [Test]
        public void FastFinger_IsClampedToMaxSpeed() =>
            Assert.AreEqual(1f, Follow(new Vector2(3200, 0)).magnitude, 1e-4f);

        [Test]
        public void FastFinger_KeepsDirection()
        {
            var move = Follow(new Vector2(3000, 4000));
            Assert.AreEqual(0.6f, move.x, 1e-4f);
            Assert.AreEqual(0.8f, move.y, 1e-4f);
        }

        // 画面が2倍の大きさなら、同じ盤面の距離は2倍のピクセル。動く距離は同じ
        [Test]
        public void BiggerScreen_SameBoardDistance_SameMove() =>
            Assert.AreEqual(Follow(new Vector2(32, 16)), Follow(new Vector2(64, 32), unitsPerPixel: 1f / 64f));

        [Test] public void FingerStill_IsZero() =>
            Assert.AreEqual(Vector2.zero, Follow(Vector2.zero));

        [Test] public void NoTimePassed_IsZero() =>
            Assert.AreEqual(Vector2.zero, Follow(new Vector2(32, 0), dt: 0f));

        [Test] public void NoSpeed_IsZero() =>
            Assert.AreEqual(Vector2.zero, Follow(new Vector2(32, 0), maxSpeed: 0f));
    }
}
