using UnityEngine;
using UnityEngine.AI;

namespace MyTestDip.AI.Behaviors
{
    // На обычных углах сохраняем фазу шага, для разворота назад проигрываем отдельный клип.
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardAnimation : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField, Min(0f)] private float speedSmoothing = 0.1f;
        [SerializeField, Range(0f, 20f)] private float maxTurnLean = 9f;
        [SerializeField, Min(0.01f)] private float turnLeanSmoothing = 0.14f;
        [SerializeField] private GuardReverseMotion reverseMotion;
        [SerializeField, Range(145f, 179f)] private float reverseTurnAngle = 155f;

        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int ReversePhase = Animator.StringToHash("ReversePhase");
        private static readonly int ReverseTurn = Animator.StringToHash("Base Layer.ReverseTurn");
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");

        private NavMeshAgent agent;
        private GuardAgent guard;
        private bool wasWalking;
        private bool reversing;
        private bool previousAgentStop;
        private bool previousAgentRotation;
        private float phase;
        private float turnStartYaw;
        private float turnAngle;
        private float keepWalkPoseUntil;
        private Vector3 previousRootOffset;
        private Transform chest;
        private Quaternion chestPose;
        private bool leanApplied;
        private float previousYaw;
        private float lean;
        private float leanVelocity;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            guard = GetComponent<GuardAgent>();
        }

        private void OnEnable()
        {
            previousYaw = transform.eulerAngles.y;
            lean = 0f;
            leanVelocity = 0f;
            wasWalking = false;
            keepWalkPoseUntil = 0f;
        }

        private void Update()
        {
            // Снимаем прошлый наклон до обновления Animator, чтобы он не накапливался вне камеры.
            RestoreChestPose();
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
            {
                ReleaseNavigation();
                wasWalking = false;
                return;
            }

            if (!agent.isOnNavMesh)
            {
                if (reversing)
                    EndReverse(false);
                animator.SetFloat(Speed, 0f, speedSmoothing, Time.deltaTime);
                wasWalking = false;
                return;
            }

            bool chasing = guard != null && guard.IsChasing;
            if (reversing)
            {
                if (chasing)
                    EndReverse(true);
                else
                    UpdateReverse();
                return;
            }

            float speed = agent.velocity.magnitude;
            if (chasing || Time.time >= keepWalkPoseUntil)
                animator.SetFloat(Speed, speed, speedSmoothing, Time.deltaTime);

            Vector3 desired = agent.desiredVelocity;
            desired.y = 0f;
            float angle = Vector3.SignedAngle(transform.forward, desired, Vector3.up);
            if (!chasing && wasWalking && guard != null && guard.isActiveAndEnabled &&
                reverseMotion != null && reverseMotion.clip != null && animator.isInitialized &&
                desired.sqrMagnitude > 0.09f && Mathf.Abs(angle) >= reverseTurnAngle &&
                !animator.IsInTransition(0) && animator.HasState(0, ReverseTurn))
            {
                BeginReverse(angle);
                return;
            }

            wasWalking = !chasing && speed > 0.65f;
        }

        private void BeginReverse(float angle)
        {
            previousAgentStop = agent.isStopped;
            previousAgentRotation = agent.updateRotation;
            agent.isStopped = true;
            agent.updateRotation = false;
            agent.velocity = Vector3.zero;

            reversing = true;
            wasWalking = false;
            phase = 0f;
            turnStartYaw = transform.eulerAngles.y;
            // Клиповый разворот идёт вправо и заканчивается ровно по новому курсу.
            turnAngle = Mathf.Repeat(angle, 360f);
            previousRootOffset = reverseMotion.PositionAt(0f);
            lean = 0f;
            leanVelocity = 0f;
            animator.SetFloat(ReversePhase, 0f);
            animator.CrossFadeInFixedTime(ReverseTurn, 0.12f);
        }

        private void UpdateReverse()
        {
            phase = Mathf.Clamp01(phase + Time.deltaTime / reverseMotion.duration);
            Vector3 rootOffset = reverseMotion.PositionAt(phase);
            Vector3 step = Quaternion.Euler(0f, turnStartYaw, 0f) * (rootOffset - previousRootOffset);
            // Move оставляет шаг клипа на NavMesh и сохраняет рассчитанный маршрут.
            agent.Move(step);
            transform.position = agent.nextPosition;
            previousRootOffset = rootOffset;

            float yaw = turnStartYaw + reverseMotion.yaw.Evaluate(phase) * turnAngle;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            animator.SetFloat(ReversePhase, phase);
            if (phase >= 1f)
                EndReverse(false);
        }

        private void EndReverse(bool chasing)
        {
            ReleaseNavigation();
            if (!chasing)
                keepWalkPoseUntil = Time.time + 0.13f;
            // В конце клипа левая стопа в воздухе, как у начала цикла ходьбы.
            animator.CrossFadeInFixedTime(Locomotion, chasing ? 0.10f : 0.13f, 0, 0f);
        }

        private void ReleaseNavigation()
        {
            if (!reversing)
                return;

            if (agent.isOnNavMesh)
                agent.isStopped = previousAgentStop;
            agent.updateRotation = previousAgentRotation;
            reversing = false;
        }

        private void LateUpdate()
        {
            float yaw = transform.eulerAngles.y;
            float yawDelta = Mathf.DeltaAngle(previousYaw, yaw);
            previousYaw = yaw;

            if (reversing || Time.deltaTime <= 0f || animator == null || !animator.isActiveAndEnabled ||
                !animator.isInitialized || !animator.isHuman)
                return;

            if (chest == null)
                chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null)
                return;

            float yawSpeed = yawDelta / Time.deltaTime;
            float turn = Mathf.Clamp(yawSpeed / Mathf.Max(1f, agent.angularSpeed), -1f, 1f);
            float movement = agent.isOnNavMesh ? Mathf.Clamp01(agent.velocity.magnitude) : 0f;
            lean = Mathf.SmoothDamp(lean, -turn * movement * maxTurnLean, ref leanVelocity, turnLeanSmoothing);

            chestPose = chest.localRotation;
            chest.rotation = Quaternion.AngleAxis(lean, transform.forward) * chest.rotation;
            leanApplied = true;
        }

        private void OnDisable()
        {
            RestoreChestPose();
            ReleaseNavigation();
        }

        private void RestoreChestPose()
        {
            if (leanApplied && chest != null)
                chest.localRotation = chestPose;
            leanApplied = false;
        }
    }
}
