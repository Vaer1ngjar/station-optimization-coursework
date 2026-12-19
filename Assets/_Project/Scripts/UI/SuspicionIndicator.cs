using System.Collections.Generic;
using MyTestDip.AI.Behaviors;
using UnityEngine;
using UnityEngine.UI;

namespace MyTestDip.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class SuspicionIndicator : MonoBehaviour
    {
        private static readonly Color32 SuspiciousColor = new Color32(255, 205, 96, 255);
        private static readonly Color32 ChaseColor = new Color32(255, 108, 112, 255);
        private readonly Dictionary<GuardAgent, float> levels = new Dictionary<GuardAgent, float>();
        private Image panel;
        private Image bar;
        private Text caption;

        private void Awake()
        {
            panel = CreateGraphic<Image>("Подозрение охраны", transform);
            RectTransform rect = panel.rectTransform;
            rect.SetAsFirstSibling();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -34f);
            rect.sizeDelta = new Vector2(196f, 36f);
            panel.color = new Color32(8, 22, 30, 225);

            caption = CreateGraphic<Text>("Состояние", rect);
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = new Vector2(0f, 4f);
            caption.rectTransform.offsetMax = Vector2.zero;
            caption.font = Resources.Load<Font>("StationMap/IBMPlexMono-Regular");
            caption.fontSize = 18;
            caption.alignment = TextAnchor.MiddleCenter;

            bar = CreateGraphic<Image>("Шкала", rect);
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = Vector2.zero;
            bar.rectTransform.offsetMin = Vector2.zero;
            bar.rectTransform.offsetMax = new Vector2(0f, 4f);
            panel.gameObject.SetActive(false);
        }

        private static T CreateGraphic<T>(string name, Transform parent) where T : Graphic
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            T graphic = child.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private void OnEnable()
        {
            GuardAgent.SuspicionChanged += OnSuspicionChanged;
        }

        private void OnDisable()
        {
            GuardAgent.SuspicionChanged -= OnSuspicionChanged;
            levels.Clear();
            panel.gameObject.SetActive(false);
        }

        private void OnSuspicionChanged(GuardAgent guard, float level)
        {
            if (guard == null || guard.gameObject.scene != gameObject.scene)
                return;

            if (level > 0f)
                levels[guard] = Mathf.Clamp01(level);
            else
                levels.Remove(guard);
        }

        private void LateUpdate()
        {
            bool visible = levels.Count > 0;
            if (panel.gameObject.activeSelf != visible)
                panel.gameObject.SetActive(visible);
            if (!visible)
                return;

            float highest = 0f;
            bool chasing = false;
            foreach (KeyValuePair<GuardAgent, float> report in levels)
            {
                highest = Mathf.Max(highest, report.Value);
                chasing |= report.Key.IsChasing;
            }

            caption.text = chasing ? "Погоня" : "Подозрение";
            bar.color = chasing ? ChaseColor : SuspiciousColor;
            bar.rectTransform.anchorMax = new Vector2(highest, 0f);
        }
    }
}
