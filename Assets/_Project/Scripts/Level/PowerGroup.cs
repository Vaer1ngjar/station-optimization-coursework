using System;
using UnityEngine;

namespace MyTestDip.Level
{
    // «Питание» группы объектов: свет в комнате, контур шлюза.
    // При включении работают объекты из onWhenPowered (лампы, лазер),
    // при выключении — объекты из onWhenUnpowered (например, зона тени на всю комнату).
    // Выключают его выключатель (LightSwitch) или вынутый предохранитель (TaskPickup).
    public class PowerGroup : MonoBehaviour
    {
        [SerializeField] private string groupName = "свет";
        [SerializeField] private bool powered = true;
        [SerializeField] private GameObject[] onWhenPowered;
        [SerializeField] private GameObject[] onWhenUnpowered;

        public bool Powered => powered;
        public string GroupName => groupName;

        // Питание включили или выключили. Подпишутся ИИ (охранник идёт проверить) и сбор метрик.
        public event Action<PowerGroup, bool> Changed;

        private void Awake()
        {
            Apply();
        }

        internal void RestorePower(bool value)
        {
            powered = value;
            Apply();
        }

        public void SetPowered(bool value)
        {
            if (powered == value) return;
            RestorePower(value);
            LevelMessages.Show(groupName + ": " + (powered ? "включено" : "выключено"));
            Changed?.Invoke(this, powered);
        }

        public void Toggle()
        {
            SetPowered(!powered);
        }

        private void Apply()
        {
            if (onWhenPowered != null) foreach (var go in onWhenPowered) if (go != null) go.SetActive(powered);
            if (onWhenUnpowered != null) foreach (var go in onWhenUnpowered) if (go != null) go.SetActive(!powered);
        }
    }
}
