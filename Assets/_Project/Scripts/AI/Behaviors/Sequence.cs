using System.Collections.Generic;

namespace MyTestDip.AI.Behaviors
{
    // «И»: выполняет детей по порядку и останавливается на первом,
    // кто вернул не Success. Если все справились — Success.
    // Дети с Running прерывают проход: на следующем кадре всё начнётся с первого.
    public class Sequence : Node
    {
        private readonly List<Node> children = new List<Node>();

        public Sequence(params Node[] nodes)
        {
            children.AddRange(nodes);
        }

        public override NodeState Tick()
        {
            foreach (Node child in children)
            {
                NodeState state = child.Tick();
                if (state != NodeState.Success)
                    return state;
            }
            return NodeState.Success;
        }
    }
}
