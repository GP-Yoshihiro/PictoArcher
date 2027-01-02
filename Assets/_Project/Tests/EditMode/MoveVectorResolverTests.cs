using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class MoveVectorResolverTests
    {
        static Vector2 Kb(float x, float y) => new Vector2(x, y);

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
    }
}
