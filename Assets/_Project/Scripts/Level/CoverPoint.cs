using UnityEngine;

namespace MyTestDip.Level
{
    // Метка укрытия: висит на самом объекте (ящик, шкаф, стол), который перекрывает взгляд охраны.
    // ID нужен профилю игрока, чтобы считать, какими укрытиями он пользуется чаще.
    public class CoverPoint : MonoBehaviour
    {
        // ID из docs/LEVEL.md, раздел 7 (например, Cover_Hall_Desk).
        [SerializeField] private string coverId;
        // Низкое укрытие прячет только присевшего игрока, высокое — и стоящего.
        [SerializeField] private bool isLow = true;

        public string CoverId => coverId;
        public bool IsLow => isLow;

        private void OnDrawGizmos()
        {
            Gizmos.color = isLow ? Color.green : Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.2f, 0.4f);
        }
    }
}
