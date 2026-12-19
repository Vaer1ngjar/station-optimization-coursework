using System;
using UnityEngine;

namespace MyTestDip.Player
{
    // Предмет, который можно взять в руку и бросить (бутылка).
    // В руке физика выключена — предмет просто следует за кистью. После броска физика включается снова.
    [RequireComponent(typeof(Rigidbody))]
    public class ThrowableItem : MonoBehaviour, IInteractable
    {
        // Как предмет лежит в руке: сдвиг и поворот относительно точки хвата.
        // У моделей разная опорная точка (у бутылки — донышко), поэтому позу задаём для каждого предмета.
        [SerializeField] private Vector3 holdOffset;
        [SerializeField] private Vector3 holdRotation;
        [SerializeField, Min(0f), Tooltip("Радиус слышимости первого удара после броска, м")]
        private float impactNoiseRadius = 16f;
        [SerializeField] private BrokenGlass brokenGlass;
        [SerializeField] private AudioClip breakSound;

        private Rigidbody body;
        private Collider itemCollider;
        private Collider thrower;
        private bool isFlying;
        private Vector3 incomingVelocity;
        // Сглаживание полёта из настроек Rigidbody: в руке его выключаем, при броске возвращаем.
        private RigidbodyInterpolation flightInterpolation;

        // Первый контакт после каждого броска.
        public event Action<Vector3> Landed;

        public Collider ItemCollider => itemCollider;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            itemCollider = GetComponent<Collider>();
            flightInterpolation = body.interpolation;
            Landed += EmitImpactNoise;
        }

        private void EmitImpactNoise(Vector3 point)
        {
            PlayerNoise.Emit(point, impactNoiseRadius);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor.Hands != null)
            {
                interactor.Hands.TryTake(this);
            }
        }

        // Кладём предмет в руку: делаем его дочерним объектом точки хвата.
        public void AttachTo(Transform handSlot)
        {
            isFlying = false;
            thrower = handSlot.GetComponentInParent<CharacterController>();
            body.isKinematic = true;
            // Иначе интерполяция каждый кадр ставит предмет на старое место, и он «зависает» вместо того, чтобы идти с рукой.
            body.interpolation = RigidbodyInterpolation.None;
            itemCollider.enabled = false;
            transform.SetParent(handSlot);
            transform.localPosition = holdOffset;
            transform.localRotation = Quaternion.Euler(holdRotation);
        }

        // Отпускаем предмет и задаём ему скорость полёта.
        public void Throw(Vector3 velocity)
        {
            transform.SetParent(null);
            itemCollider.enabled = true;
            body.isKinematic = false;
            body.interpolation = flightInterpolation;
            body.linearVelocity = velocity;
            incomingVelocity = velocity;
            isFlying = true;
        }

        private void FixedUpdate()
        {
            if (isFlying)
                incomingVelocity = body.linearVelocity;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!isFlying)
            {
                return;
            }

            // Шумим только при первом ударе, а не на каждом отскоке.
            isFlying = false;
            ContactPoint contact = collision.GetContact(0);
            if (brokenGlass != null)
            {
                Vector3 scale = transform.lossyScale;
                brokenGlass.BreakAt(body, scale, incomingVelocity, contact, thrower);
                gameObject.SetActive(false);
                if (breakSound != null)
                    AudioSource.PlayClipAtPoint(breakSound, contact.point, 0.8f);
            }
            Landed?.Invoke(contact.point);
        }
    }
}
