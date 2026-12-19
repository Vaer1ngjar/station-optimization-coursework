using System.Collections.Generic;
using MyTestDip.Level;
using MyTestDip.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MyTestDip.UI
{
    [DisallowMultipleComponent]
    public sealed class StationMap : MonoBehaviour
    {
        private const string SectorScene = "Assets/_Project/Scenes/Levels/Sector1_Main.unity";

        private Transform player;
        private Camera playerCamera;
        private List<StationMapItem> items;
        private Crosshair crosshair;
        private bool restoreCrosshair;
        private InputAction toggleMap;
        private StationMapView view;
        private Vector2 worldCenter;
        private float pixelsPerMeter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneLoader()
        {
            SceneManager.sceneLoaded -= AddToSector;
            SceneManager.sceneLoaded += AddToSector;
        }

        private static void AddToSector(Scene scene, LoadSceneMode mode)
        {
            if (!Application.isPlaying || scene.path != SectorScene)
                return;

            Transform rooms = null;
            PlayerMovement movement = null;
            GameObject[] roots = scene.GetRootGameObjects();
            foreach (GameObject root in roots)
            {
                if (root.name == "Zones")
                    rooms = root.transform.Find("Rooms");

                if (root.TryGetComponent(out PlayerMovement playerMovement))
                    movement = playerMovement;
            }

            if (rooms == null || movement == null)
            {
                Debug.LogError("Для карты станции нужны Zones/Rooms и игрок с компонентом PlayerMovement.");
                return;
            }

            RoomZone[] zones = rooms.GetComponentsInChildren<RoomZone>();
            if (zones.Length == 0)
            {
                Debug.LogError("В группе комнат нет зон для карты станции.");
                return;
            }

            GameObject mapObject = new GameObject("Карта станции", typeof(RectTransform));
            mapObject.SetActive(false);
            SceneManager.MoveGameObjectToScene(mapObject, scene);
            StationMap map = mapObject.AddComponent<StationMap>();
            map.player = movement.transform;
            map.playerCamera = movement.GetComponentInChildren<Camera>();
            map.items = StationMapItem.FindIn(roots);
            map.crosshair = movement.GetComponent<Crosshair>();
            map.CreateMap(zones, roots);
            mapObject.AddComponent<SuspicionIndicator>();
            map.toggleMap = new InputAction("Station Map", InputActionType.Button, "<Keyboard>/m");
            mapObject.SetActive(true);
        }

        private void OnEnable()
        {
            toggleMap?.Enable();
            StationCheckpointSession.Caught += HideOnCatch;
        }

        private void OnDisable()
        {
            StationCheckpointSession.Caught -= HideOnCatch;
            toggleMap?.Disable();
            if (view != null && view.IsOpen)
                SetMapVisible(false);
        }

        private void HideOnCatch()
        {
            view.IsOpen = false;
            GetComponent<SuspicionIndicator>().enabled = false;
        }

        private void OnDestroy()
        {
            toggleMap?.Dispose();
        }

        private void LateUpdate()
        {
            if (toggleMap == null || Time.timeScale == 0f)
                return;

            if (toggleMap.WasPressedThisFrame())
                SetMapVisible(!view.IsOpen);

            if (view.IsOpen)
                view.MoveMarker(MapPosition(player.position));

            foreach (StationMapItem item in items)
            {
                if (!item.IsPresent)
                    item.Hide();
                else if (!view.IsOpen && playerCamera != null && item.CanSee(playerCamera, player))
                    item.Remember(view, MapPosition(item.Position));
            }
        }

        private void SetMapVisible(bool visible)
        {
            view.IsOpen = visible;
            if (crosshair == null)
                return;

            if (visible)
            {
                restoreCrosshair = crosshair.enabled;
                crosshair.enabled = false;
            }
            else
            {
                crosshair.enabled = restoreCrosshair;
            }
        }

        private void CreateMap(RoomZone[] zones, GameObject[] roots)
        {
            Bounds station = zones[0].GetComponent<BoxCollider>().bounds;
            float upperCorridorStart = float.PositiveInfinity;
            foreach (RoomZone zone in zones)
            {
                Bounds bounds = zone.GetComponent<BoxCollider>().bounds;
                station.Encapsulate(bounds);
                if (zone.Room == RoomId.Med_UpperCorridor)
                    upperCorridorStart = bounds.min.z;
            }

            worldCenter = new Vector2(station.center.x, station.center.z);
            Vector2 diagramSize = StationMapView.DiagramSize;
            pixelsPerMeter = Mathf.Min(diagramSize.x / station.size.x, diagramSize.y / station.size.z);
            List<StationMapPassage> passages = StationMapPassage.FindIn(roots, MapPosition, pixelsPerMeter);
            view = new StationMapView(gameObject, pixelsPerMeter, passages);

            foreach (RoomZone zone in zones)
            {
                Bounds bounds = zone.GetComponent<BoxCollider>().bounds;
                Vector3 maximum = bounds.max;
                // Зоны боковых коридоров захватывают углы верхнего.
                if (zone.Room == RoomId.Med_WestCorridor || zone.Room == RoomId.Med_EastCorridor)
                    maximum.z = Mathf.Min(maximum.z, upperCorridorStart);

                view.AddZone(zone.Room, MapPosition(bounds.min), MapPosition(maximum));
            }
        }

        private Vector2 MapPosition(Vector3 position)
        {
            return (new Vector2(position.x, position.z) - worldCenter) * pixelsPerMeter;
        }
    }
}
