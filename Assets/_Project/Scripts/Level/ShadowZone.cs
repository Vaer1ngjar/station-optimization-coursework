using System.Collections.Generic;
using UnityEngine;

namespace MyTestDip.Level
{
    // Зона тени: объём-триггер, внутри которого игрока замечают медленнее и с меньшей дистанции.
    [RequireComponent(typeof(BoxCollider))]
    public class ShadowZone : MonoBehaviour
    {
        private static readonly List<ShadowZone> activeZones = new List<ShadowZone>();
        private BoxCollider volume;

        // ID из docs/LEVEL.md, раздел 7 (например, Shadow_Hall).
        [SerializeField] private string zoneId;

        public string ZoneId => zoneId;

        private void OnEnable()
        {
            volume = GetComponent<BoxCollider>();
            activeZones.Add(this);
        }

        private void OnDisable()
        {
            activeZones.Remove(this);
        }

        public static bool ContainsPoint(Vector3 point)
        {
            foreach (ShadowZone zone in activeZones)
            {
                BoxCollider box = zone.volume;
                if (!box.enabled)
                    continue;

                // В координатах зоны коробка остаётся прямой даже после поворота в сцене.
                Vector3 local = box.transform.InverseTransformPoint(point) - box.center;
                Vector3 half = box.size * 0.5f;
                if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z)
                    return true;
            }
            return false;
        }

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.1f, 0f, 0.3f, 0.35f);
            Gizmos.DrawCube(box.center, box.size);
        }
    }
}
