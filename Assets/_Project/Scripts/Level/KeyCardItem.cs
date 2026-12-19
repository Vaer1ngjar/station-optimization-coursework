using System;
using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Ключ-карта на уровне. Игрок смотрит на неё и жмёт E — карта уходит в PlayerInventory и исчезает.
    public class KeyCardItem : MonoBehaviour, IInteractable
    {
        internal const string BlueCardId = "S1_KeyCard_Blue";

        [SerializeField] private string keyId = "S1_KeyCard";
        [SerializeField] private string displayName = "ключ-карта";

        public string KeyId => keyId;
        public bool IsBlueCheckpoint => keyId == BlueCardId;
        public string DisplayName => displayName;

        public static event Action<KeyCardItem> Collected;

        public void Interact(PlayerInteractor interactor)
        {
            if (!isActiveAndEnabled) return;
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory == null)
            {
                Debug.LogWarning("У игрока нет PlayerInventory — карту некуда положить");
                return;
            }

            inventory.AddKey(keyId);
            LevelMessages.Show("Взята " + displayName);
            gameObject.SetActive(false);
            Collected?.Invoke(this);
        }
    }
}
