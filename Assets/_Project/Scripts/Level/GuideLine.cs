using UnityEngine;

namespace MyTestDip.Level
{
    // Линия разметки на полу: показывает игроку путь (например, вариант «Низ» или «Верх» к шлюзу).
    // В игре ничего не делает — это данные для редакторной команды
    // «MyTestDip/Линии на полу: перестроить», которая прокладывает путь между точками по NavMesh
    // и кладёт на пол светящуюся полосу со стрелками.
    public class GuideLine : MonoBehaviour
    {
        [Tooltip("Точки маршрута по порядку. Между ними путь строится по NavMesh сам.")]
        [SerializeField] private Transform[] points;
        [SerializeField] private Material material;
        [SerializeField] private float width = 0.12f;
        [Tooltip("Через сколько метров ставить стрелку направления.")]
        [SerializeField] private float arrowSpacing = 3f;

        public Transform[] Points => points;
        public Material Material => material;
        public float Width => width;
        public float ArrowSpacing => arrowSpacing;

        private void OnDrawGizmos()
        {
            if (points == null) return;
            Gizmos.color = material != null ? material.color : Color.white;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null) continue;
                Gizmos.DrawSphere(points[i].position, 0.2f);
                if (i > 0 && points[i - 1] != null) Gizmos.DrawLine(points[i - 1].position, points[i].position);
            }
        }
    }
}
