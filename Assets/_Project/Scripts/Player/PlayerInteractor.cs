using UnityEngine;
using UnityEngine.InputSystem;

namespace MyTestDip.Player
{
    // По нажатию E пускает луч из центра камеры и взаимодействует с тем, во что попал.
    [RequireComponent(typeof(CharacterController))]
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private InputActionReference interactAction;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private PlayerHands hands;

        // Капсула самого игрока: камера внутри неё, и при взгляде вниз луч может упереться в своё же тело.
        private Collider ownBody;

        // Руки игрока: через них подобранные предметы попадают в руку.
        public PlayerHands Hands => hands;

        private void Awake()
        {
            ownBody = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            interactAction.action.Enable();
        }

        private void OnDisable()
        {
            interactAction.action.Disable();
        }

        private void Update()
        {
            if (!interactAction.action.WasPressedThisFrame())
            {
                return;
            }

            IInteractable target = FindTarget();
            if (target != null)
            {
                target.Interact(this);
            }
        }

        // Ищем ближайший объект на луче, пропуская своё тело.
        // Если ближе всего стена или пол — взаимодействовать не с чем (вернём null).
        private IInteractable FindTarget()
        {
            Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, settings.interactDistance, ~0, QueryTriggerInteraction.Ignore);

            Collider closest = null;
            float closestDistance = float.MaxValue;
            foreach (RaycastHit hit in hits)
            {
                // RaycastAll возвращает попадания в произвольном порядке, поэтому ищем ближайшее сами.
                if (hit.collider != ownBody && hit.distance < closestDistance)
                {
                    closest = hit.collider;
                    closestDistance = hit.distance;
                }
            }

            if (closest == null)
            {
                return null;
            }

            // Ищем и на самом объекте, и у родителей: коллайдер может висеть на дочернем объекте.
            return closest.GetComponentInParent<IInteractable>();
        }
    }
}
