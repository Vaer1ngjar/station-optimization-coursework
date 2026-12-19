using System;
using System.Collections.Generic;
using MyTestDip.Level;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MyTestDip.AI.Behaviors
{
    public static class GuardRoute
    {
        private static Collider[] hits = new Collider[16];

        // Во время обыска охраннику не нужно повторно проверять уже посещённую точку.
        public static bool HasNearbyPoint(List<Vector3> visited, Vector3 candidate, float radius)
        {
            if (radius <= 0f) return false;
            float radiusSquared = radius * radius;
            foreach (Vector3 point in visited)
            {
                if ((point - candidate).sqrMagnitude < radiusSquared)
                    return true;
            }
            return false;
        }

        public static bool TryBuild(NavMeshAgent agent, Vector3 goal, float sampleDistance, NavMeshPath path)
        {
            if (path == null) return false;
            path.ClearCorners();
            if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh || sampleDistance < 0f)
                return false;

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(goal, out NavMeshHit endpoint, sampleDistance, filter))
                return false;

            if (agent.CalculatePath(endpoint.position, path) && path.status == NavMeshPathStatus.PathComplete
                && AllowsPath(agent, path, endpoint.position, goal))
                return true;

            path.ClearCorners();
            return false;
        }

        private static bool AllowsPath(NavMeshAgent agent, NavMeshPath path, Vector3 endpoint, Vector3 goal)
        {
            PhysicsScene scene = agent.gameObject.scene.GetPhysicsScene();
            Vector3 offset = Vector3.up * (agent.height * 0.5f);
            Vector3 start = agent.nextPosition;
            foreach (Vector3 corner in path.corners)
            {
                if (!AllowsSegment(scene, start + offset, corner + offset)) return false;
                start = corner;
            }

            // SamplePosition может выбрать сетку по другую сторону тонкой стены.
            Vector3 goalOnFloor = new Vector3(goal.x, endpoint.y, goal.z);
            return AllowsSegment(scene, start + offset, endpoint + offset)
                && AllowsSegment(scene, endpoint + offset, goalOnFloor + offset);
        }

        private static bool AllowsSegment(PhysicsScene scene, Vector3 start, Vector3 end)
        {
            // Зазор для корпуса уже заложен при запекании NavMesh. Здесь проверяем линию пути.
            const float probeRadius = 0.01f;
            int count = scene.OverlapCapsule(start, end, probeRadius, hits, ~0, QueryTriggerInteraction.Collide);
            while (count == hits.Length)
            {
                Array.Resize(ref hits, hits.Length * 2);
                count = scene.OverlapCapsule(start, end, probeRadius, hits, ~0, QueryTriggerInteraction.Collide);
            }

            for (int i = 0; i < count; i++)
            {
                Collider hit = hits[i];
                if (hit.TryGetComponent(out RoomZone zone) &&
                    (zone.Room == RoomId.Vault || zone.Room == RoomId.Med_Vault))
                    return false;

                Door door = hit.GetComponentInParent<Door>();
                if (door != null)
                {
                    if (door.BlocksGuardPassage(start, end)) return false;
                    continue;
                }

                // Статичная стена может ещё не попасть в запечённую сетку.
                if (!hit.isTrigger && hit.attachedRigidbody == null && !(hit is CharacterController)
                    && hit.GetComponentInParent<NavMeshAgent>() == null)
                    return false;
            }
            return true;
        }
    }
}
