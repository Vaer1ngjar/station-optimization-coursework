using System;
using UnityEngine;

namespace MyTestDip.Player
{
    // Предмет, который нужно выкрасть. При подборе исчезает и сообщает об этом событием.
    public class StealableItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private string itemName = "Ценный предмет";

        public string DisplayName => itemName;
        public bool IsStolen { get; private set; }

        public void RestoreState(bool stolen, bool active)
        {
            IsStolen = stolen;
            gameObject.SetActive(active);
        }

        // На это событие позже подпишутся правила уровня (победа) и сбор метрик.
        public event Action Stolen;

        // Украденный предмет уходит «в сумку», а не в руку: руки остаются свободными.
        public void Interact(PlayerInteractor interactor)
        {
            if (IsStolen || !isActiveAndEnabled) return;
            RestoreState(true, false);
            Debug.Log($"Украден предмет: {itemName}");
            Stolen?.Invoke();
        }
    }
}
