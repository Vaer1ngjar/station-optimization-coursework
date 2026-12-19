#if UNITY_EDITOR
using System.Collections;
using MyTestDip.Player;
using MyTestDip.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MyTestDip.Tests.PlayMode.UI
{
    public sealed class StationMapTests
    {
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;
        private InputSettings.BackgroundBehavior backgroundInput;

        [SetUp]
        public void RouteTestInputToGame()
        {
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            backgroundInput = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [TearDown]
        public void RemoveVirtualDevices()
        {
            if (keyboard != null && keyboard.added)
                InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added)
                InputSystem.RemoveDevice(mouse);
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            InputSystem.settings.backgroundBehavior = backgroundInput;
        }

        private void SendKeys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

        private void SendMouseDelta(float x)
        {
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(x, 0f));
        }

        [UnityTest]
        public IEnumerator MapTogglesAndTracksPlayerWithoutStoppingControls()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            const string scenePath = "Assets/_Project/Scenes/Levels/Sector1_Main.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            StationMap map = Object.FindAnyObjectByType<StationMap>();
            Assert.That(map, Is.Not.Null);
            Transform panel = map.transform.Find("Затемнение/Планшет/Панель/Карта станции");
            RectTransform marker = (RectTransform)panel.Find("Игрок");
            PlayerMovement movement = Object.FindAnyObjectByType<PlayerMovement>();
            Crosshair crosshair = movement.GetComponent<Crosshair>();

            Transform tabletCase = map.transform.Find("Затемнение/Планшет/Корпус");
            Assert.That(tabletCase, Is.Not.Null);
            Assert.That(tabletCase.GetComponent<CanvasRenderer>(), Is.Not.Null);
            Assert.That(panel.Find("Зоны").childCount, Is.EqualTo(16));
            Transform passages = panel.Find("Проёмы");
            Assert.That(passages.childCount, Is.EqualTo(20));
            var restricted = new System.Collections.Generic.List<Vector2>();
            foreach (RectTransform passage in passages)
            {
                if (passage.name == "Проём с доступом")
                    restricted.Add(passage.anchoredPosition);
            }

            Transform eastCorridor = panel.Find("Зоны/Вост. коридор");
            foreach (RectTransform edge in eastCorridor)
            {
                if (edge.name == "Стена")
                    Assert.That(edge.sizeDelta.x, Is.LessThan(edge.sizeDelta.y));
            }
            CollectionAssert.AreEquivalent(new[] { new Vector2(288f, -96f), new Vector2(0f, 288f) }, restricted);
            Assert.That(panel.gameObject.activeInHierarchy, Is.False);
            Assert.That(crosshair.enabled, Is.True);

            SendKeys(Key.M);
            yield return null;
            yield return null;
            Assert.That(panel.gameObject.activeInHierarchy, Is.True);
            Assert.That(crosshair.enabled, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            AssertMarkerPosition(marker, movement.transform.position);

            Vector3 beforeMove = movement.transform.position;
            float beforeLook = movement.transform.eulerAngles.y;
            SendMouseDelta(30f);
            SendKeys(Key.M, Key.W);
            yield return new WaitForSeconds(0.2f);
            SendKeys();
            yield return null;
            Assert.That(panel.gameObject.activeInHierarchy, Is.True);
            Assert.That(Vector3.Distance(movement.transform.position, beforeMove), Is.GreaterThan(0.25f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(beforeLook, movement.transform.eulerAngles.y)), Is.GreaterThan(1f));
            AssertMarkerPosition(marker, movement.transform.position);

            SendKeys(Key.M);
            yield return null;
            SendKeys();
            yield return null;
            Assert.That(panel.gameObject.activeInHierarchy, Is.False);
            Assert.That(crosshair.enabled, Is.True);

            beforeMove = movement.transform.position;
            beforeLook = movement.transform.eulerAngles.y;
            SendMouseDelta(-30f);
            SendKeys(Key.W);
            yield return new WaitForSeconds(0.2f);
            SendKeys();
            yield return null;
            Assert.That(Vector3.Distance(movement.transform.position, beforeMove), Is.GreaterThan(0.25f));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(beforeLook, movement.transform.eulerAngles.y)), Is.GreaterThan(1f));

            // Проверяем проекцию у северной границы, отдельно от маршрута и открытия Д2.
            CharacterController controller = movement.GetComponent<CharacterController>();
            controller.enabled = false;
            movement.transform.position = new Vector3(49f, 0.08f, 62.6f);
            controller.enabled = true;
            SendKeys(Key.M);
            yield return null;
            SendKeys();
            yield return null;
            Assert.That(panel.gameObject.activeInHierarchy, Is.True);
            Assert.That(marker.anchoredPosition.x, Is.EqualTo(60f).Within(0.5f));
            Assert.That(marker.anchoredPosition.y, Is.EqualTo(367.2f).Within(0.5f));
        }

        [UnityTest]
        public IEnumerator KeyCardAppearsAfterClearViewAndDisappearsOnPickup()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            const string scenePath = "Assets/_Project/Scenes/Levels/Sector1_Main.unity";
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            StationMap map = Object.FindAnyObjectByType<StationMap>();
            Transform pins = map.transform.Find("Затемнение/Планшет/Панель/Карта станции/Предметы");
            PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
            Camera camera = player.GetComponentInChildren<Camera>();
            GameObject card = GameObject.Find("S1_KeyCard_Blue");
            Quaternion forward = player.transform.rotation;
            Vector3 visiblePosition = camera.transform.position + camera.transform.forward * 1.25f;

            card.transform.position = camera.transform.position - camera.transform.forward;
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Assert.That(pins.Find("синяя карта К1"), Is.Null, "Карта за спиной не должна появиться.");

            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = camera.transform.position + camera.transform.forward * 0.75f;
            wall.transform.localScale = Vector3.one * 0.35f;
            card.transform.position = visiblePosition;
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Assert.That(pins.Find("синяя карта К1"), Is.Null, "Стена закрывает предмет.");

            wall.SetActive(false);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Transform pin = pins.Find("синяя карта К1");
            Assert.That(pin, Is.Not.Null);

            player.transform.rotation = forward * Quaternion.Euler(0f, 180f, 0f);
            SendKeys(Key.M);
            yield return null;
            SendKeys();
            yield return null;
            Assert.That(pin.gameObject.activeInHierarchy, Is.True, "Метка остаётся после поворота камеры.");

            player.transform.rotation = forward;
            Physics.SyncTransforms();
            SendKeys(Key.E);
            yield return null;
            SendKeys();
            yield return null;
            Assert.That(player.GetComponent<PlayerInventory>().HasKey("S1_KeyCard_Blue"), Is.True);
            Assert.That(pin.gameObject.activeSelf, Is.False, "Взятый предмет исчезает с открытой карты.");
            Object.Destroy(wall);
        }

        private static void AssertMarkerPosition(RectTransform marker, Vector3 playerPosition)
        {
            Assert.That(marker.anchoredPosition.x, Is.EqualTo((playerPosition.x - 44f) * 12f).Within(0.5f));
            Assert.That(marker.anchoredPosition.y, Is.EqualTo((playerPosition.z - 32f) * 12f).Within(0.5f));
        }
    }
}
#endif
