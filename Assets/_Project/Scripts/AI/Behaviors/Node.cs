namespace MyTestDip.AI.Behaviors
{
    // Базовый класс любого узла дерева поведения.
    // Tick вызывается каждый кадр и возвращает состояние узла.
    public abstract class Node
    {
        public abstract NodeState Tick();
    }
}
