using UnityEngine;
using UnityEngine.InputSystem;

namespace MyTestDip.Player
{
    // Обзор мышью: влево-вправо крутим всё тело, вверх-вниз — только камеру.
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private Transform cameraTransform;

        // Текущий наклон камеры вверх-вниз в градусах.
        private float pitch;

        private void OnEnable()
        {
            lookAction.action.Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            lookAction.action.Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            // Смещение мыши за кадр уже зависит от времени кадра, поэтому Time.deltaTime не нужен.
            Vector2 mouseDelta = lookAction.action.ReadValue<Vector2>() * settings.mouseSensitivity;

            transform.Rotate(0f, mouseDelta.x, 0f);

            pitch -= mouseDelta.y;
            pitch = Mathf.Clamp(pitch, -settings.maxLookAngle, settings.maxLookAngle);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
