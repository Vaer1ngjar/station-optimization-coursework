using System;
using UnityEngine;

namespace MyTestDip.Player
{
    public static class PlayerNoise
    {
        // Точка шума в мировых координатах и радиус слышимости в метрах.
        public static event Action<Vector3, float> Heard;

        internal static void Emit(Vector3 point, float radius)
        {
            if (radius > 0f)
            {
                Heard?.Invoke(point, radius);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetListeners()
        {
            Heard = null;
        }
    }
}
