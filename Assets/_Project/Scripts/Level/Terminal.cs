using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Терминал в серверной: по E разблокирует сейф с пропусками на посту охраны.
    public class Terminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private Safe safe;

        public void Interact(PlayerInteractor interactor)
        {
            if (safe == null)
            {
                Debug.LogWarning("Терминал не связан с сейфом");
                return;
            }
            if (safe.IsUnlocked)
            {
                LevelMessages.Show("Терминал: сейф уже разблокирован");
                return;
            }
            safe.Unlock();
        }
    }
}
