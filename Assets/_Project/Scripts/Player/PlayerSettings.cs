using UnityEngine;

namespace MyTestDip.Player
{
    // Все числа игрока в одном ассете: их можно менять в инспекторе без правки кода.
    [CreateAssetMenu(fileName = "PlayerSettings", menuName = "MyTestDip/Player Settings")]
    public class PlayerSettings : ScriptableObject
    {
        [Header("Скорость, м/с")]
        public float walkSpeed = 3f;
        public float sprintSpeed = 5.5f;
        public float crouchSpeed = 1.5f;
        public float gravity = -20f;

        [Header("Выносливость, секунды")]
        [Min(0.1f)] public float sprintDuration = 4f;
        [Min(0.1f)] public float staminaRecoveryDuration = 8f;

        [Header("Шаги — длина шага и радиусы слышимости, м")]
        [Min(0.1f)] public float footstepDistance = 1.4f;
        [Min(0.1f)] public float glassStepDistance = 0.45f;
        [Min(0f)] public float crouchNoiseRadius = 2f;
        [Min(0f)] public float walkNoiseRadius = 6f;
        [Min(0f)] public float sprintNoiseRadius = 12f;

        [Header("Обзор мышью")]
        public float mouseSensitivity = 0.1f;
        public float maxLookAngle = 80f;

        [Header("Приседание")]
        public float standHeight = 1.8f;
        public float crouchHeight = 1.0f;
        public float crouchTransitionSpeed = 4f;
        public float cameraOffsetFromTop = 0.15f;

        [Header("Взаимодействие")]
        public float interactDistance = 2.5f;

        [Header("Бросок")]
        public float throwSpeed = 12f;
        // Добавка вверх к направлению взгляда, чтобы предмет летел дугой.
        public float throwUpward = 0.15f;

        [Header("Покачивание рук при ходьбе")]
        public float bobFrequency = 1.6f;
        public float bobAmplitude = 0.015f;
    }
}
