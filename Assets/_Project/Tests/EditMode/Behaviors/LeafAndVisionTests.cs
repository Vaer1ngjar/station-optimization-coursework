using MyTestDip.AI.Behaviors;
using NUnit.Framework;
using UnityEngine;

namespace MyTestDip.Tests.EditMode.Behaviors
{
    public class LeafAndVisionTests
    {
        [Test]
        public void ConditionNode_True_ReturnsSuccess()
        {
            Assert.AreEqual(NodeState.Success, new ConditionNode(() => true).Tick());
        }

        [Test]
        public void ConditionNode_False_ReturnsFailure()
        {
            Assert.AreEqual(NodeState.Failure, new ConditionNode(() => false).Tick());
        }

        [Test]
        public void ActionNode_ReturnsWhatActionReturns()
        {
            int calls = 0;
            var node = new ActionNode(() => { calls++; return NodeState.Running; });

            Assert.AreEqual(NodeState.Running, node.Tick());
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void Vision_TargetInFront_Visible()
        {
            Assert.IsTrue(GuardVision.IsInCone(Vector3.zero, Vector3.forward, new Vector3(0, 0, 5), 10f, 100f));
        }

        [Test]
        public void Vision_TargetTooFar_NotVisible()
        {
            Assert.IsFalse(GuardVision.IsInCone(Vector3.zero, Vector3.forward, new Vector3(0, 0, 20), 10f, 100f));
        }

        [Test]
        public void Vision_TargetBehind_NotVisible()
        {
            Assert.IsFalse(GuardVision.IsInCone(Vector3.zero, Vector3.forward, new Vector3(0, 0, -5), 10f, 100f));
        }

        [Test]
        public void Vision_TargetCloseAndFarBelowEyes_Visible()
        {
            // Игрок вплотную и на 1.3 м ниже глаз: в 3D это 65° вниз, но по горизонтали он прямо впереди.
            Vector3 eye = new Vector3(0, 1.6f, 0);
            Vector3 target = new Vector3(0, 0.3f, 0.6f);

            Assert.IsTrue(GuardVision.IsInCone(eye, Vector3.forward, target, 10f, 100f));
        }

        [Test]
        public void Vision_TargetAtEdgeOfCone()
        {
            // Полный угол 100° -> граница на 50° от взгляда: 40° виден, 60° нет.
            Vector3 at40 = Quaternion.Euler(0, 40, 0) * Vector3.forward * 5f;
            Vector3 at60 = Quaternion.Euler(0, 60, 0) * Vector3.forward * 5f;

            Assert.IsTrue(GuardVision.IsInCone(Vector3.zero, Vector3.forward, at40, 10f, 100f));
            Assert.IsFalse(GuardVision.IsInCone(Vector3.zero, Vector3.forward, at60, 10f, 100f));
        }
    }
}
