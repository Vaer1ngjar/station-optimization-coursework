using UnityEngine;

namespace MyTestDip.AI.Behaviors
{
    // Простое зрение: расстояние и угол. Чистая математика без сцены — её легко тестировать.
    // Преграды (стены) проверяет GuardAgent лучом. Полноценное зрение — в ветке perception.
    public static class GuardVision
    {
        // Конус считается по горизонтали (вид сверху): разница по высоте не важна.
        // Иначе игрок вплотную оказывается «под ногами» — далеко ниже глаз — и выпадает из конуса.
        public static bool IsInCone(Vector3 eye, Vector3 forward, Vector3 target, float distance, float fullAngle)
        {
            Vector3 toTarget = target - eye;
            toTarget.y = 0f;
            forward.y = 0f;

            if (toTarget.magnitude > distance)
                return false;

            float angle = Vector3.Angle(forward, toTarget);
            return angle <= fullAngle / 2f;
        }
    }
}
