using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class BlastAreaTests
    {
        [Test] public void Vertical_IsATallStrip()
        {
            Assert.IsTrue(BlastArea.Contains(BlastShape.Vertical, Vector2.zero, new Vector2(0.5f, 7f), 8f, 1f));
            Assert.IsFalse(BlastArea.Contains(BlastShape.Vertical, Vector2.zero, new Vector2(1.5f, 0f), 8f, 1f));
            Assert.IsFalse(BlastArea.Contains(BlastShape.Vertical, Vector2.zero, new Vector2(0f, 9f), 8f, 1f));
        }

        [Test] public void Horizontal_IsAWideStrip()
        {
            Assert.IsTrue(BlastArea.Contains(BlastShape.Horizontal, Vector2.zero, new Vector2(-7f, 0.5f), 8f, 1f));
            Assert.IsFalse(BlastArea.Contains(BlastShape.Horizontal, Vector2.zero, new Vector2(0f, 1.5f), 8f, 1f));
            Assert.IsFalse(BlastArea.Contains(BlastShape.Horizontal, Vector2.zero, new Vector2(9f, 0f), 8f, 1f));
        }

        [Test] public void Ring_IsACircleOfTheGivenRadius()
        {
            Assert.IsTrue(BlastArea.Contains(BlastShape.Ring, Vector2.zero, new Vector2(2f, 2f), 3f, 99f));
            Assert.IsFalse(BlastArea.Contains(BlastShape.Ring, Vector2.zero, new Vector2(3f, 3f), 3f, 99f));
        }

        [Test] public void Edges_AreInclusive()
        {
            Assert.IsTrue(BlastArea.Contains(BlastShape.Vertical, Vector2.zero, new Vector2(1f, 8f), 8f, 1f));
            Assert.IsTrue(BlastArea.Contains(BlastShape.Ring, Vector2.zero, new Vector2(3f, 0f), 3f, 0f));
        }

        [Test] public void CenterIsRelativeToTheBlast() =>
            Assert.IsTrue(BlastArea.Contains(BlastShape.Vertical, new Vector2(5, 5), new Vector2(5.2f, 11f), 8f, 1f));
    }
}
