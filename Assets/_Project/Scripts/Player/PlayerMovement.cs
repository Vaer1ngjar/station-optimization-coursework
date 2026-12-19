using UnityEngine;
using UnityEngine.InputSystem;

namespace MyTestDip.Player
{
    // Ходьба, бег и гравитация. Двигаем капсулу через CharacterController.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private PlayerCrouch crouch;

        private CharacterController controller;
        private float verticalVelocity;
        private float distanceSinceStep;
        private float distanceSinceCrunch = float.PositiveInfinity;
        private bool sprintBlockedUntilRelease;

        public bool IsSprinting { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float StaminaFraction { get; private set; } = 1f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            moveAction.action.Enable();
            sprintAction.action.Enable();
        }

        private void OnDisable()
        {
            distanceSinceStep = 0f;
            distanceSinceCrunch = float.PositiveInfinity;
            moveAction.action.Disable();
            sprintAction.action.Disable();
        }

        private void Update()
        {
            Vector2 input = moveAction.action.ReadValue<Vector2>();

            // Переводим ввод WASD в направление относительно того, куда смотрит игрок.
            Vector3 direction = transform.right * input.x + transform.forward * input.y;

            bool isCrouching = crouch != null && crouch.IsCrouching;
            UpdateSprint(isCrouching, input.y > 0f);

            Vector3 horizontalVelocity = direction * ChooseSpeed(isCrouching);
            CurrentSpeed = horizontalVelocity.magnitude;

            // На земле слегка прижимаем вниз, чтобы isGrounded не мигал; в воздухе падаем с ускорением.
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            verticalVelocity += settings.gravity * Time.deltaTime;

            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            Vector3 start = transform.position;
            bool wasGrounded = controller.isGrounded;
            controller.Move(velocity * Time.deltaTime);
            if (!wasGrounded || !controller.isGrounded)
            {
                distanceSinceStep = 0f;
            }
            else if (CurrentSpeed > 0f)
            {
                EmitFootsteps(start, transform.position, isCrouching);
            }
        }

        private void UpdateSprint(bool isCrouching, bool movingForward)
        {
            bool sprintHeld = sprintAction.action.IsPressed();
            if (!sprintHeld)
            {
                sprintBlockedUntilRelease = false;
            }

            IsSprinting = sprintHeld && !sprintBlockedUntilRelease
                && !isCrouching && movingForward && StaminaFraction > 0f;

            if (IsSprinting)
            {
                StaminaFraction = Mathf.MoveTowards(StaminaFraction, 0f,
                    Time.deltaTime / Mathf.Max(0.1f, settings.sprintDuration));
                if (StaminaFraction == 0f)
                {
                    // После истощения нужно отпустить Shift, иначе бег включался бы рывками.
                    sprintBlockedUntilRelease = true;
                    IsSprinting = false;
                }
                return;
            }

            StaminaFraction = Mathf.MoveTowards(StaminaFraction, 1f,
                Time.deltaTime / Mathf.Max(0.1f, settings.staminaRecoveryDuration));
        }

        private void EmitFootsteps(Vector3 start, Vector3 end, bool isCrouching)
        {
            // Берём реальный путь капсулы после столкновений: упираясь в стену, игрок не шагает.
            Vector3 delta = end - start;
            delta.y = 0f;
            float distance = delta.magnitude;
            if (distance <= 0f)
            {
                return;
            }

            BrokenGlass glass = BrokenGlass.Underfoot(end, gameObject.scene);
            distanceSinceCrunch += distance;
            if (glass != null)
            {
                distanceSinceStep = 0f;
                if (distanceSinceCrunch >= Mathf.Max(0.1f, settings.glassStepDistance))
                {
                    glass.Crunch(end);
                    distanceSinceCrunch = 0f;
                }
                return;
            }

            float stepLength = Mathf.Max(0.1f, settings.footstepDistance);
            float radius = IsSprinting ? settings.sprintNoiseRadius : settings.walkNoiseRadius;
            if (isCrouching)
            {
                radius = settings.crouchNoiseRadius;
            }
            distanceSinceStep += distance;
            while (distanceSinceStep >= stepLength)
            {
                distanceSinceStep -= stepLength;
                float fraction = 1f - distanceSinceStep / distance;
                PlayerNoise.Emit(Vector3.Lerp(start, end, fraction), radius);
            }
        }

        private float ChooseSpeed(bool isCrouching)
        {
            if (isCrouching)
            {
                return settings.crouchSpeed;
            }
            if (IsSprinting)
            {
                return settings.sprintSpeed;
            }
            return settings.walkSpeed;
        }
    }
}
