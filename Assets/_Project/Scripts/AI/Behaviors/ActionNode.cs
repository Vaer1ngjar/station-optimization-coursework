using System;

namespace MyTestDip.AI.Behaviors
{
    // Лист-действие: что-то делает и сообщает состояние (обычно Running, пока идёт к цели).
    // Само действие — метод, который передали в конструктор.
    public class ActionNode : Node
    {
        private readonly Func<NodeState> action;

        public ActionNode(Func<NodeState> action)
        {
            this.action = action;
        }

        public override NodeState Tick()
        {
            return action();
        }
    }
}
