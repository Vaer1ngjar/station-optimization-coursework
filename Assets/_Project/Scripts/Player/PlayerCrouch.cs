using UnityEngine;
using UnityEngine.InputSystem;

namespace MyTestDip.Player
{
    // Приседание по нажатию C (переключатель). Плавно меняет высоту капсулы и камеры.
    // Точка (pivot) игрока — у ног, поэтому при смене высоты ноги остаются на полу.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerCrouch : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private InputActionReference crouchAction;
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;

        public bool IsCrouching { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            SetHeight(settings.standHeight);
        }

        private void OnEnable()
        {
            crouchAction.action.Enable();
        }

        private void OnDisable()
        {
            crouchAction.action.Disable();
        }

        private void Update()
        {
            if (crouchAction.action.WasPressedThisFrame())
            {
                if (!IsCrouching)
                {
                    IsCrouching = true;
                }
                else if (CanStandUp())
                {
                    IsCrouching = false;
                }
            }

            float targetHeight = IsCrouching ? settings.crouchHeight : settings.standHeight;
            float newHeight = Mathf.MoveTowards(controller.height, targetHeight, settings.crouchTransitionSpeed * Time.deltaTime);
            SetHeight(newHeight);
        }

        private void SetHeight(float height)
        {
            controller.height = height;
            controller.center = new Vector3(0f, height / 2f, 0f);
            cameraTransform.localPosition = new Vector3(0f, height - settings.cameraOffsetFromTop, 0f);
        }

        // Есть ли место над головой, чтобы встать. Пускаем шар от макушки вверх.
        private bool CanStandUp()
        {
            float radius = controller.radius * 0.9f;
            Vector3 start = transform.position + Vector3.up * (controller.height - controller.radius);
            float distance = settings.standHeight - controller.height;
            return !Physics.SphereCast(start, radius, Vector3.up, out _, distance, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
