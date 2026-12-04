using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class LobShotTests
    {
        [Test] public void Landing_IsTheTarget_WhenWithinRange()
        {
            Assert.AreEqual(new Vector2(3f, 4f), LobShot.Landing(Vector2.zero, new Vector2(3f, 4f), 10f));
        }

        [Test] public void Landing_IsClampedToMaxRange_WhenTargetIsFar()
        {
            var landing = LobShot.Landing(new Vector2(1f, 0f), new Vector2(21f, 0f), 8f);
            Assert.AreEqual(9f, landing.x, 1e-4f);
            Assert.AreEqual(0f, landing.y, 1e-4f);
        }

        [Test] public void FlightSeconds_IsDistanceOverSpeed_NotBelowMinimum()
        {
            Assert.AreEqual(1.5f, LobShot.FlightSeconds(6f, 4f, 0.5f), 1e-4f);
            Assert.AreEqual(0.5f, LobShot.FlightSeconds(0.5f, 4f, 0.5f), 1e-4f);
        }

        [Test] public void FlightSeconds_NonPositiveSpeed_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => LobShot.FlightSeconds(1f, 0f, 0.5f));
        }
    }
}
