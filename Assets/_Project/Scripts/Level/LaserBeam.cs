using System;
using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Лазерный луч в проёме. Игрок пересёк луч — событие Tripped (на него подпишется ИИ: тревога).
    // Мигающий лазер (offTime > 0) гаснет на offTime секунд — в эту паузу можно проскочить.
    // Луч — триггер: зрение охраны и взаимодействие игрока его не замечают.
    [RequireComponent(typeof(BoxCollider))]
    public class LaserBeam : MonoBehaviour
    {
        [SerializeField] private string laserId = "S1_Laser_Gate";
        [SerializeField] private Renderer beam;
        [SerializeField] private float onTime = 2f;
        [Tooltip("0 — луч горит постоянно.")]
        [SerializeField] private float offTime = 0f;

        private BoxCollider zone;
        private float timer;

        public bool IsOn { get; private set; } = true;

        // Игрок пересёк луч (точка — где он стоит).
        public event Action<string, Vector3> Tripped;

        private void Awake()
        {
            zone = GetComponent<BoxCollider>();
            zone.isTrigger = true;
            timer = onTime;
        }

        private void Update()
        {
            if (offTime <= 0f) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            SetOn(!IsOn);
            timer = IsOn ? onTime : offTime;
        }

        private void SetOn(bool on)
        {
            IsOn = on;
            zone.enabled = on;
            if (beam != null) beam.enabled = on;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsOn) return;
            if (other.GetComponentInParent<PlayerInventory>() == null) return;
            LevelMessages.Show("Тревога: игрок пересёк лазер " + laserId);
            Tripped?.Invoke(laserId, other.transform.position);
        }
    }
}
