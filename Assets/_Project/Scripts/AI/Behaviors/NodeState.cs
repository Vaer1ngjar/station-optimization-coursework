namespace MyTestDip.AI.Behaviors
{
    // Ответ узла дерева на один вызов Tick.
    public enum NodeState
    {
        Success, // задача выполнена
        Failure, // задача не удалась или условие не выполнено
        Running  // задача ещё выполняется (например, охранник идёт к точке)
    }
}
