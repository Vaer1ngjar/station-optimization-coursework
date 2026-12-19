using System;
using System.Collections.Generic;
using MyTestDip.AI.Perception;
using MyTestDip.Level;
using MyTestDip.Player;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MyTestDip.AI.Behaviors
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardAgent : MonoBehaviour
    {
        [SerializeField] private GuardSettings settings;
        [SerializeField] private Transform player;
        [SerializeField] private Transform[] patrolPoints;

        private NavMeshAgent agent;
        private Node tree;
        private int patrolIndex;
        private bool hasPatrolDestination;

        private readonly GuardAwareness awareness = new GuardAwareness();
        private CharacterController capsule;
        private PlayerCrouch crouch;
        private float elapsed;
        private Vector3 searchPoint;
        private bool hasSearchPoint;
        private bool needsPath;
        private readonly List<Vector3> visited = new List<Vector3>();
        private NavMeshPath route;
        private Vector3 searchForward;
        private Vector3 searchCenter;
        private int candidateIndex;
        private bool areaSearch;
        private float previousRemaining;
        private float stalledTime;
        private bool updateChasePath;
        private float lookTime;
        private float lastReported;
        private bool captureContactActive;
        private GuardStunner stunner;

        public bool IsChasing => awareness.Alerted && awareness.SeesPlayer;
        public bool IsSearching => hasSearchPoint && !awareness.SeesPlayer;
        public int SearchPointsVisited { get; private set; }
        public float Suspicion => awareness.Suspicion;
        public Vector3 LastSeen => awareness.LastSeen;
        public static event Action<GuardAgent> Detected;
        public static event Action<GuardAgent> CaptureContact;
        public static event Action<GuardAgent, float> SuspicionChanged;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            stunner = GetComponent<GuardStunner>();
            route = new NavMeshPath();
            if (player != null)
            {
                capsule = player.GetComponent<CharacterController>();
                crouch = player.GetComponent<PlayerCrouch>();
            }

            tree = new Selector(
                new Sequence(new ConditionNode(() => IsChasing), new ActionNode(Chase)),
                new Sequence(new ConditionNode(() => awareness.SeesPlayer), new ActionNode(Watch)),
                new Sequence(new ConditionNode(() => hasSearchPoint), new ActionNode(Search)),
                new ActionNode(Patrol));
        }

        private void OnEnable() => PlayerNoise.Heard += Hear;

        private void OnDisable()
        {
            PlayerNoise.Heard -= Hear;
            SuspicionChanged?.Invoke(this, 0f);
            lastReported = 0f;
            captureContactActive = false;
            awareness.FinishSearch();
            stunner?.SetReady(false);
            hasSearchPoint = false;
            hasPatrolDestination = false;
            elapsed = 0f;
        }

        private void Update()
        {
            if (Time.timeScale == 0f)
                return;
            if (settings == null || !agent.isOnNavMesh)
            {
                captureContactActive = false;
                return;
            }

            elapsed += Time.deltaTime;
            if (elapsed >= settings.sightInterval)
            {
                SampleSight(elapsed);
                elapsed = 0f;
            }

            tree.Tick();
            // После обнаружения охранник держит шокер до конца погони и обыска.
            stunner?.SetReady(awareness.Alerted);
            if (lastReported != Suspicion)
            {
                lastReported = Suspicion;
                SuspicionChanged?.Invoke(this, Suspicion);
            }

            bool contact = CanCapture();
            if (captureContactActive != contact)
            {
                captureContactActive = contact;
                if (contact)
                    CaptureContact?.Invoke(this);
            }
        }

        public bool CanCapture()
        {
            if (!IsChasing || settings == null || capsule == null || !capsule.enabled ||
                !capsule.gameObject.activeInHierarchy)
                return false;

            if ((player.position - transform.position).sqrMagnitude > settings.captureDistance * settings.captureDistance)
                return false;

            PhysicsScene scene = gameObject.scene.GetPhysicsScene();
            Bounds body = capsule.bounds;
            Vector3 torso = transform.position + Vector3.up * (agent.height * 0.5f);
            if (!GuardSight.HasClearPath(scene, torso, body.center - torso, Physics.AllLayers, transform, player))
                return false;

            // На уровне голеней луч упирается в низкий ящик, даже если корпус игрока виден.
            const float shinHeightFraction = 0.1f;
            Vector3 guardShin = transform.position + Vector3.up * (agent.height * shinHeightFraction);
            Vector3 playerShin = body.center;
            playerShin.y = body.min.y + body.size.y * shinHeightFraction;
            return GuardSight.HasClearPath(scene, guardShin, playerShin - guardShin, Physics.AllLayers, transform, player);
        }

        private void SampleSight(float seconds)
        {
            bool wasChasing = IsChasing;
            bool wasAlerted = awareness.Alerted;
            float visibility = 0f;
            float detectionTime = settings.farDetectionSeconds;
            Vector3 position = default;
            if (capsule != null && capsule.enabled && capsule.gameObject.activeInHierarchy)
            {
                position = player.position;
                bool inShadow = ShadowZone.ContainsPoint(capsule.bounds.center);
                float range = settings.viewDistance * (inShadow ? settings.shadowRangeFactor : 1f);
                visibility = GuardSight.VisibleFraction(transform, capsule, settings.eyeHeight, range,
                    settings.viewAngle, settings.verticalHalfAngle, settings.obstacleMask, settings.sightInterval);
                float distance = Vector3.Distance(transform.position, position);
                float t = Mathf.InverseLerp(settings.nearDistance, settings.viewDistance, distance);
                detectionTime = Mathf.Lerp(settings.nearDetectionSeconds, settings.farDetectionSeconds, t);
                if (inShadow)
                    visibility *= settings.shadowRateFactor;
                if (crouch != null && crouch.IsCrouching)
                    visibility *= settings.crouchRateFactor;
            }

            awareness.Observe(visibility, position, detectionTime, settings.forgetSeconds, seconds);
            if (IsChasing)
            {
                hasSearchPoint = false;
                updateChasePath = true;
                if (!wasAlerted)
                    Detected?.Invoke(this);
            }
            else if (wasChasing)
                Investigate(awareness.LastSeen, true);
        }

        private void Hear(Vector3 point, float radius)
        {
            if (settings != null && !awareness.SeesPlayer && Vector3.Distance(transform.position, point) <= radius)
                Investigate(point, false);
        }

        private void Investigate(Vector3 point, bool fromSight)
        {
            searchPoint = point;
            searchCenter = point;
            areaSearch = fromSight;
            searchForward = awareness.LastDirection;
            if (searchForward == Vector3.zero)
                searchForward = transform.forward;
            candidateIndex = 0;
            SearchPointsVisited = 0;
            visited.Clear();
            hasSearchPoint = true;
            needsPath = true;
            lookTime = 0f;
        }

        private NodeState Watch()
        {
            if (agent.hasPath)
                agent.ResetPath();
            hasPatrolDestination = false;
            needsPath = true;
            Vector3 direction = awareness.LastSeen - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                    settings.turnSpeed * Time.deltaTime);
            return NodeState.Running;
        }

        private NodeState Chase()
        {
            hasPatrolDestination = false;
            agent.speed = settings.chaseSpeed;
            agent.stoppingDistance = settings.searchReachDistance;
            if (updateChasePath)
            {
                updateChasePath = false;
                if (GuardRoute.TryBuild(agent, awareness.LastSeen, 1f, route))
                    agent.SetPath(route);
                else
                    agent.ResetPath();
            }
            return NodeState.Running;
        }

        private NodeState Search()
        {
            hasPatrolDestination = false;
            agent.speed = awareness.Alerted ? settings.chaseSpeed : settings.patrolSpeed;
            agent.stoppingDistance = settings.searchReachDistance;
            if (needsPath)
            {
                needsPath = false;
                if (GuardRoute.TryBuild(agent, searchPoint, 1f, route))
                    StartSearchPath();
                else
                    agent.ResetPath();
            }
            if (agent.pathPending)
                return NodeState.Running;
            if (agent.hasPath && agent.remainingDistance > settings.searchReachDistance + 0.05f)
            {
                if (agent.remainingDistance < previousRemaining - 0.05f)
                {
                    previousRemaining = agent.remainingDistance;
                    stalledTime = 0f;
                }
                stalledTime += Time.deltaTime;
                if (stalledTime < settings.stuckSeconds)
                    return NodeState.Running;
                agent.ResetPath();
            }

            if (lookTime == 0f && visited.Count > 0 &&
                Vector3.Distance(transform.position, searchPoint) <= settings.searchReachDistance + 0.2f)
                SearchPointsVisited++;
            transform.Rotate(0f, settings.turnSpeed * Time.deltaTime, 0f);
            lookTime += Time.deltaTime;
            if (lookTime >= settings.searchSeconds && !TryNextSearchPoint())
            {
                awareness.FinishSearch();
                hasSearchPoint = false;
            }
            return NodeState.Running;
        }

        private void StartSearchPath()
        {
            agent.SetPath(route);
            previousRemaining = float.PositiveInfinity;
            stalledTime = 0f;
            lookTime = 0f;
        }

        private bool TryNextSearchPoint()
        {
            if (!areaSearch || visited.Count >= settings.searchPointCount)
                return false;

            // Сначала вперёд по последнему видимому курсу, затем поочерёдно по сторонам.
            const int directions = 8;
            while (candidateIndex < directions * 2)
            {
                int i = candidateIndex++;
                int side = i % directions;
                float angle = ((side + 1) / 2) * (360f / directions) * (side % 2 == 0 ? -1f : 1f);
                float radius = settings.searchRadius * (i < directions ? 0.85f : 0.5f);
                Vector3 target = searchCenter + Quaternion.AngleAxis(angle, Vector3.up) * searchForward * radius;
                if (!GuardRoute.TryBuild(agent, target, 1f, route))
                    continue;
                Vector3[] corners = route.corners;
                if (corners.Length < 2)
                    continue;
                Vector3 end = corners[corners.Length - 1];
                float fromCenter = Vector3.Distance(searchCenter, end);
                if (fromCenter > settings.searchRadius || fromCenter <= settings.searchReachDistance * 2f)
                    continue;
                bool duplicate = visited.Exists(point => Vector3.Distance(point, end) < settings.searchReachDistance * 2f);
                if (duplicate)
                    continue;

                visited.Add(end);
                searchPoint = end;
                StartSearchPath();
                return true;
            }
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            if (settings == null)
                return;
            Vector3 eye = transform.position + Vector3.up * settings.eyeHeight;
            Gizmos.color = Color.cyan;
            float halfAngle = settings.viewAngle * 0.5f;
            foreach (float angle in new[] { -halfAngle, halfAngle })
                Gizmos.DrawRay(eye, Quaternion.AngleAxis(angle, Vector3.up) * transform.forward * settings.viewDistance);
            if (hasSearchPoint)
                Gizmos.DrawWireSphere(searchPoint, settings.searchReachDistance);
        }

        private NodeState Patrol()
        {
            if (patrolPoints == null || patrolPoints.Length == 0)
                return NodeState.Failure;

            agent.stoppingDistance = 0f;
            Vector3 direction = agent.desiredVelocity;
            direction.y = 0f;
            float angle = Vector3.Angle(transform.forward, direction);
            // Пока корпус доворачивается, уменьшаем боковое смещение на углу.
            float corner = Mathf.InverseLerp(15f, 60f, angle);
            agent.speed = settings.patrolSpeed * Mathf.Lerp(1f, settings.patrolCornerSpeedMultiplier, corner);

            if (!hasPatrolDestination)
            {
                agent.SetDestination(patrolPoints[patrolIndex].position);
                hasPatrolDestination = true;
            }
            else if (!agent.pathPending && agent.remainingDistance <= settings.waypointReachDistance)
            {
                patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                agent.SetDestination(patrolPoints[patrolIndex].position);
            }

            return NodeState.Running;
        }
    }
}
