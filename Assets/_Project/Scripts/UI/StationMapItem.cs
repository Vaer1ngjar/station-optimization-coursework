using System;
using System.Collections.Generic;
using MyTestDip.Level;
using MyTestDip.Player;
using UnityEngine;

namespace MyTestDip.UI
{
    internal sealed class StationMapItem
    {
        private readonly Component pickup;
        private readonly Renderer[] models;
        private readonly string label;
        private RectTransform marker;
        private Vector3 lastSeen;
        private RaycastHit[] visibilityHits = new RaycastHit[8];

        public bool IsPresent => pickup != null && pickup.gameObject.activeInHierarchy;
        public Vector3 Position => pickup.transform.position;

        private StationMapItem(Component pickup, string label)
        {
            this.pickup = pickup;
            this.label = label;
            models = pickup.GetComponentsInChildren<Renderer>(true);
        }

        public static List<StationMapItem> FindIn(GameObject[] roots)
        {
            var items = new List<StationMapItem>();
            foreach (GameObject root in roots)
            {
                foreach (KeyCardItem card in root.GetComponentsInChildren<KeyCardItem>(true))
                    items.Add(new StationMapItem(card, card.DisplayName));
                foreach (TaskPickup task in root.GetComponentsInChildren<TaskPickup>(true))
                    items.Add(new StationMapItem(task, task.DisplayName));
                foreach (StealableItem target in root.GetComponentsInChildren<StealableItem>(true))
                    items.Add(new StationMapItem(target, target.DisplayName));
            }

            return items;
        }

        public bool CanSee(Camera camera, Transform player)
        {
            if (marker != null && marker.gameObject.activeSelf && Position == lastSeen)
                return false;

            foreach (Renderer model in models)
            {
                if (!model.enabled || !model.gameObject.activeInHierarchy
                    || (camera.cullingMask & (1 << model.gameObject.layer)) == 0)
                    continue;

                Vector3 point = model.bounds.center;
                Vector3 viewport = camera.WorldToViewportPoint(point);
                if (viewport.z < camera.nearClipPlane || viewport.z > camera.farClipPlane
                    || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f)
                    continue;

                if (HasClearView(camera.transform.position, point, player))
                    return true;
            }

            return false;
        }

        public void Remember(StationMapView view, Vector2 mapPosition)
        {
            if (marker == null)
                marker = view.CreateItemMarker(label);

            view.MoveItemMarker(marker, mapPosition);
            marker.gameObject.SetActive(true);
            lastSeen = Position;
        }

        public void Hide()
        {
            if (marker != null)
                marker.gameObject.SetActive(false);
        }

        private bool HasClearView(Vector3 origin, Vector3 point, Transform player)
        {
            Vector3 direction = point - origin;
            Ray ray = new Ray(origin, direction.normalized);
            float distance = direction.magnitude;
            int count = Physics.RaycastNonAlloc(ray, visibilityHits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            // В полном буфере могут оказаться только коллайдеры игрока и предмета, а за ними — стена.
            while (count == visibilityHits.Length)
            {
                Array.Resize(ref visibilityHits, visibilityHits.Length * 2);
                count = Physics.RaycastNonAlloc(ray, visibilityHits, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            for (int i = 0; i < count; i++)
            {
                Transform obstacle = visibilityHits[i].collider.transform;
                if (!obstacle.IsChildOf(pickup.transform) && !obstacle.IsChildOf(player))
                    return false;
            }

            return true;
        }
    }
}
