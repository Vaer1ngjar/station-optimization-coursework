using System.Collections.Generic;

namespace MyTestDip.AI.Behaviors
{
    // «ИЛИ»: пробует детей по порядку и останавливается на первом,
    // кто вернул не Failure. Если все провалились — Failure.
    public class Selector : Node
    {
        private readonly List<Node> children = new List<Node>();

        public Selector(params Node[] nodes)
        {
            children.AddRange(nodes);
        }

        public override NodeState Tick()
        {
            foreach (Node child in children)
            {
                NodeState state = child.Tick();
                if (state != NodeState.Failure)
                    return state;
            }
            return NodeState.Failure;
        }
    }
}
