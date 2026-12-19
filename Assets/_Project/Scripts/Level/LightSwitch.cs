using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Выключатель на стене: по E гасит или включает свет в комнате (PowerGroup).
    // Когда свет погашен, PowerGroup включает зону тени на всю комнату.
    public class LightSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private PowerGroup lights;
        [SerializeField] private Renderer indicator;

        private void Start()
        {
            UpdateIndicator();
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (lights == null) return;
            lights.Toggle();
            UpdateIndicator();
        }

        internal void UpdateIndicator()
        {
            if (indicator == null || lights == null) return;
            var block = new MaterialPropertyBlock();
            Color color = lights.Powered ? new Color(0.2f, 1f, 0.4f) : new Color(1f, 0.1f, 0.05f);
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * 2f);
            indicator.SetPropertyBlock(block);
        }
    }
}
