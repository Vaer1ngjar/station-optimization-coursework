using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyTestDip.Player
{
    // Руки игрока: держат предмет и бросают его по левой кнопке мыши.
    // Висит на объекте Arms вместе с Animator: так анимация может вызвать OnThrowRelease в нужный кадр.
    public class PlayerHands : MonoBehaviour
    {
        // Имена параметров в Animator Controller.
        private const string HasItemParameter = "HasItem";
        private const string ThrowParameter = "Throw";

        [SerializeField] private PlayerSettings settings;
        [SerializeField] private InputActionReference throwAction;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform handSlot;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private CharacterController playerBody;
        [SerializeField] private MeshFilter rightHand;
        [SerializeField] private Mesh gripMesh;

        private ThrowableItem heldItem;
        private bool isThrowing;
        private Mesh relaxedMesh;

        // Сообщает, что игрок что-то бросил. Пригодится профилю игрока (частота отвлечений).
        public event Action ItemThrown;

        public bool HasItem => heldItem != null;
        public ThrowableItem HeldItem => heldItem;

        private void Awake()
        {
            if (rightHand != null)
            {
                relaxedMesh = rightHand.sharedMesh;
            }
        }

        private void OnEnable()
        {
            throwAction.action.Enable();
        }

        private void OnDisable()
        {
            throwAction.action.Disable();
        }

        // Взять предмет в руку. Если рука занята — ничего не делаем.
        public bool TryTake(ThrowableItem item)
        {
            if (HasItem)
            {
                return false;
            }

            heldItem = item;
            item.AttachTo(handSlot);
            if (rightHand != null && gripMesh != null)
            {
                rightHand.sharedMesh = gripMesh;
            }
            animator.SetBool(HasItemParameter, true);
            return true;
        }

        private void Update()
        {
            if (HasItem && !isThrowing && throwAction.action.WasPressedThisFrame())
            {
                // Сам предмет ещё в руке: его отпустит анимация в момент взмаха (OnThrowRelease).
                isThrowing = true;
                animator.SetTrigger(ThrowParameter);
            }
        }

        // Вызывается событием анимации (Animation Event) в кадре, где рука выпрямляется.
        public void OnThrowRelease()
        {
            if (heldItem == null)
            {
                return;
            }

            // Предмет не должен столкнуться с капсулой самого игрока.
            Physics.IgnoreCollision(heldItem.ItemCollider, playerBody);

            Vector3 direction = (cameraTransform.forward + Vector3.up * settings.throwUpward).normalized;
            heldItem.Throw(direction * settings.throwSpeed);

            heldItem = null;
            isThrowing = false;
            if (rightHand != null)
            {
                rightHand.sharedMesh = relaxedMesh;
            }
            animator.SetBool(HasItemParameter, false);
            ItemThrown?.Invoke();
        }
    }
}
