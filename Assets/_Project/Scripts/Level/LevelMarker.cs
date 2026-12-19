using UnityEngine;

namespace MyTestDip.Level
{
    // Что за точка стоит на уровне.
    public enum MarkerKind
    {
        Locker,      // шкаф, в который можно залезть
        Camera,      // камера наблюдения
        Laser,       // лазерный луч в проёме
        Switch,      // выключатель света или рубильник
        VentEntry,   // вход в вентиляцию
        ReservePost, // резервный пост: сюда встаёт охранник, если адаптация усиливает маршрут
        GatePanel,   // панель шлюза (мини-игра)
        // Объекты задач сектора 1 (схема 02, версия 4). Новые значения — только в конец списка.
        StationMap,  // схема станции с подсказкой
        Fuse,        // предохранитель контура шлюза
        Handle,      // аварийная рукоятка
        Terminal,    // терминал, открывающий сейф
        Safe         // сейф с ключ-картой
    }

    // Метка механики на уровне: ID из docs/LEVEL.md и вид.
    // Сама ничего не делает — по ней механики (камеры, шкафы, вентиляция) найдут свои места.
    public class LevelMarker : MonoBehaviour
    {
        [SerializeField] private string markerId;
        [SerializeField] private MarkerKind kind;

        public string MarkerId => markerId;
        public MarkerKind Kind => kind;

        private void OnDrawGizmos()
        {
            Gizmos.color = kind == MarkerKind.Laser || kind == MarkerKind.Camera ? Color.red : Color.yellow;
            Gizmos.DrawWireCube(transform.position, Vector3.one * 0.5f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward);
        }
    }
}
