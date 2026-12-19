using System;
using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Терминал РАЗБЛ. Д2 в серверной (путь «Взлом»): работает при включённом аварийном контуре
    // и с синей картой К1, по E разблокирует панель шлюза Д2.
    // Головоломка «провода» — второй слой сборки, пока срабатывает по нажатию.
    public class UnlockTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private PowerGroup emergency;
        [SerializeField] private string blueCardId = KeyCardItem.BlueCardId;

        public bool IsUnlocked { get; internal set; }

        // Шлюз разблокирован с терминала — подпишутся ИИ и сбор метрик.
        public event Action Unlocked;

        public void Interact(PlayerInteractor interactor)
        {
            if (IsUnlocked)
            {
                LevelMessages.Show("Терминал: шлюз Д2 уже разблокирован");
                return;
            }

            var inventory = interactor.GetComponent<PlayerInventory>();
            bool hasCard = inventory != null && inventory.HasKey(blueCardId);
            bool powered = emergency != null && emergency.Powered;

            string why = GateD2Lock.TerminalWhyLocked(powered, hasCard);
            if (why != null)
            {
                LevelMessages.Show(why);
                return;
            }

            IsUnlocked = true;
            LevelMessages.Show("Терминал: панель шлюза Д2 разблокирована");
            Unlocked?.Invoke();
        }
    }
}
