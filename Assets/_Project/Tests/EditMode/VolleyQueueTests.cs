using System.Collections.Generic;
using NUnit.Framework;
using PictoArcher.Core;
using UnityEngine;

namespace PictoArcher.Tests.EditMode
{
    public class VolleyQueueTests
    {
        static ShotSpec At(float delay) => new ShotSpec(Vector2.right, Vector2.zero, delay);

        [Test] public void NothingDue_UntilTheDelayPasses()
        {
            var queue = new VolleyQueue();
            var due = new List<ShotSpec>();
            queue.Add(At(0.2f));
            queue.Tick(0.1f, due);
            Assert.AreEqual(0, due.Count);
            Assert.AreEqual(1, queue.Count);
        }

        [Test] public void Due_WhenDelayReachesZero_AndIsRemoved()
        {
            var queue = new VolleyQueue();
            var due = new List<ShotSpec>();
            queue.Add(At(0.2f));
            queue.Tick(0.1f, due);
            queue.Tick(0.1f, due);
            Assert.AreEqual(1, due.Count);
            Assert.AreEqual(0, queue.Count);
        }

        [Test] public void OnlyTheReadyOnesComeOut_InOrder()
        {
            var queue = new VolleyQueue();
            var due = new List<ShotSpec>();
            queue.Add(At(0.1f));
            queue.Add(At(0.5f));
            queue.Add(At(0.1f));
            queue.Tick(0.2f, due);
            Assert.AreEqual(2, due.Count);
            Assert.AreEqual(1, queue.Count);
        }

        [Test] public void Clear_DropsPending()
        {
            var queue = new VolleyQueue();
            queue.Add(At(1f));
            queue.Clear();
            Assert.AreEqual(0, queue.Count);
        }
    }
}
