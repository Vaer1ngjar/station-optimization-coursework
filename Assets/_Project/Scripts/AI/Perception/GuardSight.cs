using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyTestDip.AI.Perception
{
    public static class GuardSight
    {
        private static RaycastHit[] hits = new RaycastHit[8];

        public static float VisibleFraction(Transform guard, CharacterController target, float eyeHeight,
            float range, float angle, float verticalHalfAngle, LayerMask mask, float drawDuration)
        {
            if (guard == null || target == null || !target.enabled || !target.gameObject.activeInHierarchy || range <= 0f)
                return 0f;

            Bounds body = target.bounds;
            Vector3 eye = guard.position + Vector3.up * eyeHeight;
            Vector3 horizontal = body.center - eye;
            horizontal.y = 0f;
            Vector3 forward = guard.forward;
            forward.y = 0f;
            float distance = horizontal.magnitude;
            if (distance > range || Vector3.Angle(forward, horizontal) > angle * 0.5f)
                return 0f;

            // Вплотную голова присевшего может оказаться ниже конуса. Послабление
            // действует только на своём уровне пола, в пределах радиуса капсулы по высоте.
            bool closeOnFloor = distance <= eyeHeight && Mathf.Abs(body.min.y - guard.position.y) <= body.extents.x;
            PhysicsScene scene = guard.gameObject.scene.GetPhysicsScene();
            int obstacleLayers = mask.value & Physics.DefaultRaycastLayers;
            int visible = 0;
            for (int i = -1; i <= 1; i++)
            {
                // 10%, 50%, 90% текущей высоты капсулы.
                Vector3 point = body.center + Vector3.up * (i * body.extents.y * 0.8f);
                Vector3 direction = point - eye;
                float pitch = Mathf.Atan2(Mathf.Abs(direction.y), distance) * Mathf.Rad2Deg;
                bool inView = pitch <= verticalHalfAngle || (closeOnFloor && direction.y < 0f);
                bool clear = inView && direction.sqrMagnitude <= range * range
                    && HasClearPath(scene, eye, direction, obstacleLayers, guard, target.transform);
                if (clear)
                    visible++;
                if (drawDuration > 0f)
                    Debug.DrawLine(eye, point, clear ? Color.green : Color.red, drawDuration);
            }
            return visible / 3f;
        }

        public static bool HasClearPath(PhysicsScene scene, Vector3 origin, Vector3 direction, int mask,
            Transform guard, Transform target)
        {
            float length = direction.magnitude;
            if (length <= Mathf.Epsilon)
                return true;

            Vector3 ray = direction / length;
            int count = scene.Raycast(origin, ray, hits, length, mask, QueryTriggerInteraction.Ignore);
            // Полный буфер мог пропустить стену за коллайдером самого персонажа.
            while (count == hits.Length)
            {
                Array.Resize(ref hits, hits.Length * 2);
                count = scene.Raycast(origin, ray, hits, length, mask, QueryTriggerInteraction.Ignore);
            }
            for (int i = 0; i < count; i++)
            {
                Transform obstacle = hits[i].collider.transform;
                if (!obstacle.IsChildOf(guard) && !obstacle.IsChildOf(target))
                    return false;
            }
            return true;
        }
    }
}
