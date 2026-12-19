using System;

namespace MyTestDip.AI.Behaviors
{
    // Лист-условие: задаёт вопрос «да/нет». Сам вопрос — метод, который передали в конструктор.
    // Да -> Success, нет -> Failure. Никогда не возвращает Running.
    public class ConditionNode : Node
    {
        private readonly Func<bool> check;

        public ConditionNode(Func<bool> check)
        {
            this.check = check;
        }

        public override NodeState Tick()
        {
            return check() ? NodeState.Success : NodeState.Failure;
        }
    }
}
