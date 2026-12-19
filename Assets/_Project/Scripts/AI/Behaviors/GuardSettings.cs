using UnityEngine;

namespace MyTestDip.AI.Behaviors
{
    // Числа охранника в одном ассете: их можно менять в инспекторе без правки кода.
    [CreateAssetMenu(fileName = "GuardSettings", menuName = "MyTestDip/Guard Settings")]
    public class GuardSettings : ScriptableObject
    {
        [Header("Скорость, м/с")]
        public float patrolSpeed = 1.8f;
        [Range(0.3f, 1f)] public float patrolCornerSpeedMultiplier = 0.55f;
        public float chaseSpeed = 4f;

        [Header("Поимка")]
        [Tooltip("Максимальная дистанция поимки в погоне, м.")]
        [Min(0f)] public float captureDistance = 1.5f;

        [Header("Зрение")]
        public float viewDistance = 12f;
        // Полный угол конуса: 100 значит ±50° от направления взгляда.
        public float viewAngle = 100f;
        [Range(0f, 90f)] public float verticalHalfAngle = 60f;
        [Min(0.01f)] public float sightInterval = 0.1f;
        // Высота глаз охранника от его ног.
        public float eyeHeight = 1.6f;
        // Что считается преградой для луча зрения (стены, ящики).
        public LayerMask obstacleMask = Physics.DefaultRaycastLayers;

        [Header("Обнаружение")]
        [Tooltip("До этой дистанции охранник замечает игрока за минимальное время, м.")]
        [Min(0f)] public float nearDistance = 3f;
        [Min(0.01f)] public float nearDetectionSeconds = 0.5f;
        [Min(0.01f)] public float farDetectionSeconds = 2f;
        [Range(0f, 1f)] public float shadowRangeFactor = 0.6f;
        [Range(0f, 1f)] public float shadowRateFactor = 0.5f;
        [Range(0f, 1f)] public float crouchRateFactor = 0.7f;
        [Min(0.01f)] public float forgetSeconds = 3f;

        [Header("Поиск")]
        [Min(0f)] public float searchSeconds = 1.8f;
        [Min(0.5f)] public float searchRadius = 4f;
        [Range(0, 6)] public int searchPointCount = 3;
        [Min(0.5f)] public float stuckSeconds = 2f;
        [Tooltip("Скорость поворота при осмотре, градусов в секунду.")]
        [Min(0f)] public float turnSpeed = 90f;
        [Min(0f)] public float searchReachDistance = 0.6f;

        [Header("Патруль")]
        // Насколько близко надо подойти к точке, чтобы считать её достигнутой.
        public float waypointReachDistance = 0.5f;
    }
}
