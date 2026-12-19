using UnityEngine;

namespace MyTestDip.Player
{
    [RequireComponent(typeof(Rigidbody), typeof(MeshCollider))]
    public sealed class GlassShard : MonoBehaviour
    {
        private Rigidbody body;
        private float supportedAt = float.NegativeInfinity;
        private float restingTime;

        public MeshCollider Shape { get; private set; }
        public bool IsSettled { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            Shape = GetComponent<MeshCollider>();
        }

        internal void Launch(Vector3 velocity, Vector3 spin)
        {
            body.linearVelocity = velocity;
            body.angularVelocity = spin;
        }

        private void OnCollisionStay(Collision collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.45f)
                {
                    supportedAt = Time.fixedTime;
                    return;
                }
            }
        }

        private void FixedUpdate()
        {
            if (IsSettled)
                return;

            bool supported = Time.fixedTime - supportedAt <= Time.fixedDeltaTime * 2f;
            bool slow = body.linearVelocity.sqrMagnitude < 0.012f && body.angularVelocity.sqrMagnitude < 0.35f;
            restingTime = supported && slow ? restingTime + Time.fixedDeltaTime : 0f;
            if (restingTime < 0.24f && !body.IsSleeping())
                return;

            IsSettled = true;
            body.isKinematic = true;
            Shape.isTrigger = true;
        }

        internal bool IsUnderfoot(Vector3 feet)
        {
            if (!IsSettled)
                return false;

            // Небольшой допуск по высоте учитывает зазор капсулы игрока до пола.
            var ray = new Ray(feet + Vector3.up * 0.1f, Vector3.down);
            return Shape.Raycast(ray, out _, 0.24f);
        }
    }
}
