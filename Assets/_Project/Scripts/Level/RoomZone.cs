using UnityEngine;

namespace MyTestDip.Level
{
    // Метка комнаты: невидимый объём-триггер на всю комнату.
    // Сам ничего не делает — по нему другие системы узнают, в какой комнате игрок.
    [RequireComponent(typeof(BoxCollider))]
    public class RoomZone : MonoBehaviour
    {
        [SerializeField] private RoomId room;

        public RoomId Room => room;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.8f);
            DrawBox();
        }

        private void DrawBox()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
