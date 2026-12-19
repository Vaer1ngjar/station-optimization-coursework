using System;
using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.Level
{
    // Зона выхода в стартовом шлюзе. Срабатывает, только когда предмет уже украден (LEVEL.md, раздел 13).
    // Если target не задан — зона просто метка (старые сцены).
    [RequireComponent(typeof(BoxCollider))]
    public class ExitZone : MonoBehaviour
    {
        [SerializeField] private StealableItem target;

        public bool IsReached { get; internal set; }

        // Игрок вышел с предметом — победа. Подпишутся правила уровня и сбор метрик.
        public event Action Reached;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (target == null || !target.IsStolen || IsReached) return;
            if (other.GetComponentInParent<PlayerInventory>() == null) return;
            IsReached = true;
            LevelMessages.Show("Ты выбрался с предметом — сектор пройден");
            Reached?.Invoke();
        }

        private void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0f, 1f, 0.3f, 0.35f);
            Gizmos.DrawCube(box.center, box.size);
        }
    }
}
