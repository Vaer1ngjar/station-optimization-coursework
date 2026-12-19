using MyTestDip.AI.Behaviors;
using NUnit.Framework;

namespace MyTestDip.Tests.EditMode.Behaviors
{
    public class CompositeNodeTests
    {
        // Тестовый лист: возвращает заданное состояние и считает вызовы.
        private class FakeNode : Node
        {
            private readonly NodeState result;
            public int TickCount;

            public FakeNode(NodeState result)
            {
                this.result = result;
            }

            public override NodeState Tick()
            {
                TickCount++;
                return result;
            }
        }

        [Test]
        public void Selector_ReturnsFirstSuccess_AndSkipsRest()
        {
            var fail = new FakeNode(NodeState.Failure);
            var ok = new FakeNode(NodeState.Success);
            var never = new FakeNode(NodeState.Success);

            var state = new Selector(fail, ok, never).Tick();

            Assert.AreEqual(NodeState.Success, state);
            Assert.AreEqual(1, fail.TickCount);
            Assert.AreEqual(1, ok.TickCount);
            Assert.AreEqual(0, never.TickCount);
        }

        [Test]
        public void Selector_RunningChild_StopsAndReturnsRunning()
        {
            var running = new FakeNode(NodeState.Running);
            var never = new FakeNode(NodeState.Success);

            var state = new Selector(new FakeNode(NodeState.Failure), running, never).Tick();

            Assert.AreEqual(NodeState.Running, state);
            Assert.AreEqual(0, never.TickCount);
        }

        [Test]
        public void Selector_AllFail_ReturnsFailure()
        {
            var state = new Selector(new FakeNode(NodeState.Failure), new FakeNode(NodeState.Failure)).Tick();

            Assert.AreEqual(NodeState.Failure, state);
        }

        [Test]
        public void Selector_Empty_ReturnsFailure()
        {
            Assert.AreEqual(NodeState.Failure, new Selector().Tick());
        }

        [Test]
        public void Sequence_AllSuccess_ReturnsSuccess()
        {
            var state = new Sequence(new FakeNode(NodeState.Success), new FakeNode(NodeState.Success)).Tick();

            Assert.AreEqual(NodeState.Success, state);
        }

        [Test]
        public void Sequence_StopsOnFirstFailure()
        {
            var never = new FakeNode(NodeState.Success);

            var state = new Sequence(new FakeNode(NodeState.Success), new FakeNode(NodeState.Failure), never).Tick();

            Assert.AreEqual(NodeState.Failure, state);
            Assert.AreEqual(0, never.TickCount);
        }

        [Test]
        public void Sequence_RunningChild_StopsAndReturnsRunning()
        {
            var never = new FakeNode(NodeState.Success);

            var state = new Sequence(new FakeNode(NodeState.Success), new FakeNode(NodeState.Running), never).Tick();

            Assert.AreEqual(NodeState.Running, state);
            Assert.AreEqual(0, never.TickCount);
        }

        [Test]
        public void Sequence_Empty_ReturnsSuccess()
        {
            Assert.AreEqual(NodeState.Success, new Sequence().Tick());
        }

        [Test]
        public void Tree_ChaseBranchFails_FallsBackToPatrol()
        {
            // Вид дерева охранника: Selector( Sequence(условие, погоня), патруль )
            var patrol = new FakeNode(NodeState.Running);
            var chase = new FakeNode(NodeState.Running);
            var tree = new Selector(new Sequence(new FakeNode(NodeState.Failure), chase), patrol);

            var state = tree.Tick();

            Assert.AreEqual(NodeState.Running, state);
            Assert.AreEqual(0, chase.TickCount);
            Assert.AreEqual(1, patrol.TickCount);
        }
    }
}
