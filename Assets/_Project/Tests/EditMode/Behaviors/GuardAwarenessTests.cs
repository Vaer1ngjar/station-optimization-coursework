using MyTestDip.AI.Perception;
using NUnit.Framework;
using UnityEngine;

namespace MyTestDip.Tests.EditMode.Behaviors
{
    public class GuardAwarenessTests
    {
        [Test]
        public void PartialExposureBuildsMoreSlowlyAndFadesBehindCover()
        {
            var memory = new GuardAwareness();
            memory.Observe(1f / 3f, Vector3.forward, 0.5f, 3f, 0.5f);
            Assert.AreEqual(1f / 3f, memory.Suspicion, 0.001f);
            memory.Observe(0f, Vector3.back, 0.5f, 3f, 1f);
            Assert.AreEqual(0f, memory.Suspicion, 0.001f);
            Assert.IsFalse(memory.Alerted);
            Assert.AreEqual(Vector3.forward, memory.LastSeen);
        }

        [Test]
        public void LostContactKeepsLastVisiblePositionAndHeadingUntilReacquired()
        {
            var memory = new GuardAwareness();
            memory.Observe(1f, Vector3.zero, 1f, 2f, 0.5f);
            memory.Observe(1f, Vector3.right, 1f, 2f, 0.5f);
            memory.Observe(0f, Vector3.back, 1f, 2f, 3f);
            Assert.IsTrue(memory.Alerted);
            Assert.AreEqual(Vector3.right, memory.LastDirection);
            Assert.AreEqual(Vector3.right, memory.LastSeen);
            memory.Observe(0.3f, Vector3.left, 1f, 2f, 0.1f);
            Assert.AreEqual(1f, memory.Suspicion);
            Assert.AreEqual(Vector3.left, memory.LastSeen);
        }
    }
}
