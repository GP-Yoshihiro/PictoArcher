using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    /// <summary>マスの位置から、繰り返す絵の切れ端の番号を選ぶ計算。</summary>
    public class TilePatternTests
    {
        [TestCase(0, 0, 0)]
        [TestCase(1, 0, 1)]
        [TestCase(0, 1, 4)]
        [TestCase(4, 0, 0)]
        [TestCase(3, 7, 31)]
        [TestCase(0, 8, 0)]
        public void IndexOf_InsideAndWrapping(int x, int y, int expected) => Assert.That(TilePattern.IndexOf(x, y, 4, 8), Is.EqualTo(expected));

        [TestCase(-1, 0, 3)]
        [TestCase(0, -1, 28)]
        [TestCase(-5, -9, 31)]
        [TestCase(-8, -15, 4)]
        public void IndexOf_NegativeCellsContinueThePattern(int x, int y, int expected) => Assert.That(TilePattern.IndexOf(x, y, 4, 8), Is.EqualTo(expected));

        [TestCase(0, 8)]
        [TestCase(-2, 8)]
        [TestCase(4, 0)]
        [TestCase(4, -1)]
        public void IndexOf_NoColumnsOrRows_GivesMinusOne(int columns, int rows) => Assert.That(TilePattern.IndexOf(3, 3, columns, rows), Is.EqualTo(-1));
    }
}
