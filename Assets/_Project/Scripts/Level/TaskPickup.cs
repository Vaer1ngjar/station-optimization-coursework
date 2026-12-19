using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Предмет задачи, который игрок забирает в рюкзак по E: предохранитель, аварийная рукоятка.
    // Если указан powerToCut — вынимание предмета обесточивает эту группу (предохранитель → контур шлюза).
    public class TaskPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string itemId = "S1_Fuse";
        [SerializeField] private string displayName = "предохранитель";
        [SerializeField] private PowerGroup powerToCut;

        public string ItemId => itemId;
        public string DisplayName => displayName;

        public void Interact(PlayerInteractor interactor)
        {
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory == null)
            {
                Debug.LogWarning("У игрока нет PlayerInventory — предмет некуда положить");
                return;
            }

            inventory.AddKey(itemId);
            LevelMessages.Show("Взят предмет: " + displayName);
            if (powerToCut != null) powerToCut.SetPowered(false);
            gameObject.SetActive(false);
        }
    }
}
