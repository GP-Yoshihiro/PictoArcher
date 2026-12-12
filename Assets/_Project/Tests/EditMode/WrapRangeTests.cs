using System;
using NUnit.Framework;
using PictoArcher.Core;

namespace PictoArcher.Tests.EditMode
{
    public class WrapRangeTests
    {
        [Test] public void InsideTheRange_StaysAsItIs()
        {
            var range = new WrapRange(-100f, 1180f);
            Assert.AreEqual(0f, range.Wrap(0f), 1e-4f);
            Assert.AreEqual(500f, range.Wrap(500f), 1e-4f);
            Assert.AreEqual(-100f, range.Wrap(-100f), 1e-4f, "左の端はそのまま");
        }

        [Test] public void PastTheRightEnd_ComesBackFromTheLeft()
        {
            var range = new WrapRange(-100f, 1180f);
            Assert.AreEqual(-100f, range.Wrap(1180f), 1e-4f, "右の端は左の端と同じ所");
            Assert.AreEqual(-90f, range.Wrap(1190f), 1e-4f);
            Assert.AreEqual(-90f, range.Wrap(1190f + 1280f * 3f), 1e-3f, "何周しても幅の中に戻る");
        }

        [Test] public void PastTheLeftEnd_ComesBackFromTheRight()
        {
            var range = new WrapRange(0f, 10f);
            Assert.AreEqual(9f, range.Wrap(-1f), 1e-4f);
            Assert.AreEqual(9f, range.Wrap(-21f), 1e-4f);
        }

        [Test] public void JustLeftOfTheLeftEnd_StaysBelowTheRightEnd()
        {
            // -1e-7 は丸めると幅ちょうどになるが、返す値は右の端より小さい（右の端は左の端と同じ所）
            var range = new WrapRange(0f, 10f);
            float wrapped = range.Wrap(-1e-7f);
            Assert.Less(wrapped, 10f);
            Assert.GreaterOrEqual(wrapped, 0f);
        }

        [Test] public void EmptyRange_IsRefused()
        {
            Assert.Throws<ArgumentException>(() => new WrapRange(5f, 5f));
            Assert.Throws<ArgumentException>(() => new WrapRange(5f, 1f));
        }
    }
}
