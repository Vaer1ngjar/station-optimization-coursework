using System;
using UnityEngine;

namespace MyTestDip.Player
{
    // Что игрок несёт с собой, кроме бутылки в руке: ключ-карты и предметы задач
    // (предохранитель, рукоятка). Всё хранится одинаково — по ID.
    // Висит на объекте игрока рядом с PlayerInteractor.
    public class PlayerInventory : MonoBehaviour
    {
        private readonly KeyRing keyRing = new KeyRing();

        // Игрок взял карту. Подпишутся интерфейс и сбор метрик.
        public event Action<string> KeyAdded;

        public bool HasKey(string keyId)
        {
            return keyRing.Has(keyId);
        }

        public string[] CaptureKeys() => keyRing.CopyKeys();

        public void RestoreKeys(string[] savedKeys) => keyRing.ReplaceKeys(savedKeys);

        public void AddKey(string keyId)
        {
            if (keyRing.Add(keyId))
            {
                Debug.Log($"В рюкзаке: {keyId}");
                KeyAdded?.Invoke(keyId);
            }
        }
    }
}
