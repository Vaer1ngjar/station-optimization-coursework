using System;
using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Сейф с ключ-картой на посту охраны. Заперт, пока его не разблокируют с терминала (Terminal).
    // Разблокированный открывается по E — внутри появляется содержимое (ключ-карта, её берут отдельно).
    public class Safe : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject content;
        [SerializeField] private Renderer indicator;
        [SerializeField] private Color lockedColor = new Color(1f, 0.1f, 0.05f);
        [SerializeField] private Color unlockedColor = new Color(0.2f, 1f, 0.4f);

        public bool IsUnlocked { get; private set; }
        public bool IsOpen { get; private set; }
        internal bool ContentActive => content != null && content.activeSelf;

        internal void RestoreState(bool unlocked, bool open, bool contentActive)
        {
            IsUnlocked = unlocked;
            IsOpen = open;
            if (content != null) content.SetActive(contentActive);
            UpdateIndicator();
        }

        // Сейф разблокировали с терминала. По схеме постовой после этого задерживается в серверной.
        public event Action Unlocked;

        private void Awake()
        {
            if (!IsOpen && content != null) content.SetActive(false);
            UpdateIndicator();
        }

        public void Unlock()
        {
            if (IsUnlocked) return;
            IsUnlocked = true;
            UpdateIndicator();
            LevelMessages.Show("Сейф с пропусками разблокирован");
            Unlocked?.Invoke();
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!IsUnlocked)
            {
                LevelMessages.Show("Сейф заперт: разблокируйте его с терминала в серверной");
                return;
            }
            if (IsOpen) return;
            IsOpen = true;
            if (content != null) content.SetActive(true);
            LevelMessages.Show("Сейф открыт");
        }

        private void UpdateIndicator()
        {
            if (indicator == null) return;
            var block = new MaterialPropertyBlock();
            Color color = IsUnlocked ? unlockedColor : lockedColor;
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * 2f);
            indicator.SetPropertyBlock(block);
        }
    }
}
