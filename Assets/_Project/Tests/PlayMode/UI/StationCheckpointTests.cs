#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MyTestDip.AI.Behaviors;
using MyTestDip.Level;
using MyTestDip.Player;
using MyTestDip.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MyTestDip.Tests.PlayMode.UI
{
    public sealed class StationCheckpointTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Levels/Sector1_Main.unity";
        private const string Blue = "S1_KeyCard_Blue";
        private const string Red = "S1_KeyCard_Red";

        private static event Action<Scene> StationLoading;
        private readonly List<string> keysAdded = new List<string>();
        private readonly List<string> cardsCollected = new List<string>();
        private StationCheckpointSession session;
        private PlayerInventory inventory;
        private StealableItem target;
        private int thefts;
        private int catches;
        private float originalTimeScale;
        private CursorLockMode originalCursorLock;
        private bool originalCursorVisible;

        private PlayerInteractor Player => inventory.GetComponent<PlayerInteractor>();
        private PowerGroup Emergency => GameObject.Find("S1_Circuit_Emergency").GetComponent<PowerGroup>();
        private Door Gate => GameObject.Find("S1_Gate").GetComponent<Door>();

        // Подписываемся раньше игрового BeforeSceneLoad: восстановление может пройти
        // прямо в sceneLoaded, ещё до первого Start новой сцены.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void RegisterObserver()
        {
            StationLoading = null;
            SceneManager.sceneLoaded -= ObserveStation;
            SceneManager.sceneLoaded += ObserveStation;
        }

        private static void ObserveStation(Scene scene, LoadSceneMode mode)
        {
            if (scene.path == ScenePath)
                StationLoading?.Invoke(scene);
        }

        private void ObserveItems(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            inventory = roots.SelectMany(root => root.GetComponentsInChildren<PlayerInventory>(true)).Single();
            target = roots.SelectMany(root => root.GetComponentsInChildren<StealableItem>(true)).Single();
            inventory.KeyAdded += OnKeyAdded;
            target.Stolen += OnTheft;
        }

        private void OnKeyAdded(string id) => keysAdded.Add(id);
        private void OnCardCollected(KeyCardItem card) => cardsCollected.Add(card.KeyId);
        private void OnTheft() => thefts++;
        private void OnCatch() => catches++;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            originalTimeScale = Time.timeScale;
            originalCursorLock = Cursor.lockState;
            originalCursorVisible = Cursor.visible;
            Time.timeScale = 1f;
            catches = thefts = 0;
            keysAdded.Clear();
            cardsCollected.Clear();
            StationLoading += ObserveItems;
            KeyCardItem.Collected += OnCardCollected;
            StationCheckpointSession.Caught += OnCatch;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            session = Object.FindAnyObjectByType<StationCheckpointSession>();
            Assert.IsNotNull(session);
            Assert.IsTrue(inventory != null && target != null, "Наблюдатель должен видеть события с момента загрузки.");
            Assert.AreEqual(0, session.CatchCount);
            Assert.IsFalse(session.IsCaught);
        }

        [UnityTearDown]
        public IEnumerator UnloadStation()
        {
            StationLoading -= ObserveItems;
            KeyCardItem.Collected -= OnCardCollected;
            StationCheckpointSession.Caught -= OnCatch;
            if (inventory != null) inventory.KeyAdded -= OnKeyAdded;
            if (target != null) target.Stolen -= OnTheft;
            try
            {
                Scene station = SceneManager.GetSceneByPath(ScenePath);
                if (station.IsValid() && station.isLoaded)
                {
                    // Дадим компонентам станции отключить ввод до запуска следующей фикстуры.
                    Scene empty = SceneManager.CreateScene("StationCheckpointTests_Empty");
                    Assert.IsTrue(SceneManager.SetActiveScene(empty));
                    yield return SceneManager.UnloadSceneAsync(station);
                    yield return null;
                    Assert.IsFalse(station.isLoaded);
                    Assert.AreEqual(empty, SceneManager.GetActiveScene());
                }
            }
            finally
            {
                Time.timeScale = originalTimeScale;
                Cursor.lockState = originalCursorLock;
                Cursor.visible = originalCursorVisible;
            }
        }

        [UnityTest]
        public IEnumerator CaptureLowersCameraAndRevealsBothButtonsAfterFullFade()
        {
            Transform camera = Player.GetComponentInChildren<Camera>().transform;
            float initialHeight = camera.localPosition.y;
            Quaternion initialRotation = camera.localRotation;
            var hands = camera.GetComponentInChildren<PlayerHands>();
            var grip = hands.transform.Find("ArmRight/CoverallArm").GetComponent<MeshFilter>();
            Mesh relaxed = grip.sharedMesh;
            var bottle = GameObject.Find("Bottle_1").GetComponent<ThrowableItem>();
            bottle.Interact(Player);
            Assert.AreSame(bottle, hands.HeldItem);
            Assert.AreNotSame(relaxed, grip.sharedMesh);
            var guard = GameObject.Find("S1_G3_Corridor").GetComponent<GuardStunner>();
            Transform deviceOnBelt = guard.Device;
            Assert.AreSame(guard.BeltMount, deviceOnBelt.parent);
            var pistolMesh = deviceOnBelt.GetComponentInChildren<MeshFilter>();
            Assert.Greater(pistolMesh.sharedMesh.vertexCount, 1000, "На охраннике должна быть сетка M20-E.");
            var pistolRenderer = pistolMesh.GetComponent<MeshRenderer>();
            Assert.IsNotNull(pistolRenderer.sharedMaterial.GetTexture("_BaseMap"), "M20-E использует текстуры модели.");
            yield return CatchInCorridor();

            var overlay = Object.FindAnyObjectByType<CaughtOverlay>();
            var background = overlay.GetComponent<UnityEngine.UI.Image>();
            Transform actions = overlay.transform.Find("Действия");
            Assert.IsFalse(actions.gameObject.activeSelf);
            Assert.Less(background.color.a, 1f);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreSame(bottle, hands.HeldItem);
            Assert.AreNotSame(relaxed, grip.sharedMesh);

            Assert.IsTrue(guard.InHand, "К моменту поимки шокер уже должен быть в кисти.");
            Assert.AreSame(deviceOnBelt, guard.Device, "Охранник использует тот же объект шокера.");
            Assert.IsNull(guard.BeltMount.Find("Шокер"), "Крепление остаётся пустым.");
            var arc = guard.Device.Find("Разряд").GetComponent<LineRenderer>();
            Assert.IsTrue(arc.enabled, "Разряд должен начаться сразу в момент поимки.");
            Assert.AreEqual(initialHeight, camera.localPosition.y, 0.1f, "Падение начинается после разряда.");
            var arm = guard.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightUpperArm);
            Quaternion armPose = arm.localRotation;
            Quaternion stunnerPose = guard.Device.rotation;

            yield return Until(() => background.color.a >= 1f, "Экран должен затемниться во время паузы.");
            Assert.IsFalse(arc.enabled, "Дуга должна погаснуть после короткого разряда.");
            Assert.Less(Quaternion.Angle(armPose, arm.localRotation), 1f, "Рука остаётся в позе погони.");
            Assert.Less(Quaternion.Angle(stunnerPose, guard.Device.rotation), 1f);
            Assert.Less(camera.localPosition.y, initialHeight - 0.5f);
            Assert.Greater(Quaternion.Angle(camera.localRotation, initialRotation), 40f);
            yield return Until(() => actions.gameObject.activeSelf, "После затемнения должны появиться действия.");
            Assert.IsTrue(actions.Find("Продолжить").gameObject.activeInHierarchy);
            Assert.IsTrue(actions.Find("Меню").gameObject.activeInHierarchy);
            yield return Continue(1, RoomId.Med_Sluice);
            var restoredHands = Player.GetComponentInChildren<PlayerHands>();
            Assert.IsFalse(restoredHands.HasItem);
            Assert.AreSame(relaxed, restoredHands.transform.Find("ArmRight/CoverallArm").GetComponent<MeshFilter>().sharedMesh);
            foreach (var stunner in Object.FindObjectsByType<GuardStunner>(FindObjectsSortMode.None))
                Assert.AreSame(stunner.BeltMount, stunner.Device.parent);
        }

        [UnityTest]
        public IEnumerator CaptureReusesAudioSourceAndClipsAfterCheckpointReload()
        {
            GameObject previousAudio = GameObject.Find("Звук поимки");
            if (previousAudio != null)
            {
                Object.Destroy(previousAudio);
                yield return null;
            }

            yield return CatchInCorridor();
            GameObject audio = GameObject.Find("Звук поимки");
            Assert.IsNotNull(audio);
            AudioSource source = null;
            yield return Until(() =>
            {
                source = audio.GetComponentInChildren<AudioSource>();
                return source != null && source.clip != null && source.clip.name == "Crack";
            }, "Разряд должен загрузиться и запуститься во время паузы.");
            AudioClip crack = source.clip;
            Assert.AreEqual(0f, Time.timeScale);

            yield return Until(() => source.clip != null && source.clip.name == "Impact",
                "Удар должен использовать освободившийся источник.");
            AudioClip impact = source.clip;
            yield return Continue(1, RoomId.Med_Sluice);

            Assert.AreSame(audio, GameObject.Find("Звук поимки"));
            yield return CatchInCorridor();
            Assert.AreSame(crack, source.clip, "При повторной поимке используется кэш разряда.");
            yield return Until(() => source.clip == impact, "Удар также должен использовать кэш.");
            Assert.AreEqual(1, audio.GetComponentsInChildren<AudioSource>().Length);
            yield return Continue(2, RoomId.Med_Sluice);
        }

        [UnityTest]
        public IEnumerator StartRestoresPowerAndCountsTwoGuardsAsOneCatchThenAllowsAnotherCatch()
        {
            Assert.IsFalse(Emergency.Powered);
            TogglePower();
            Assert.IsTrue(Emergency.Powered);

            var contact = new Vector3(15f, 0.06f, 20f);
            GuardAgent first = PositionGuard("S1_G3_Corridor", contact + Vector3.left, Vector3.forward);
            GuardAgent second = PositionGuard("S1_G1_Wards", contact + Vector3.right, Vector3.forward);
            MovePlayer(contact + Vector3.forward * 3f);
            yield return Until(() => first.IsChasing && second.IsChasing, "Оба охранника должны начать погоню.");
            MovePlayer(contact);
            Assert.IsTrue(first.CanCapture() && second.CanCapture(), "Оба охранника должны иметь физический контакт.");
            Assert.IsTrue(session.TryCatch(first));
            Assert.IsFalse(session.TryCatch(second));
            Assert.IsFalse(session.TryCatch(first));
            yield return Continue(1, RoomId.Med_Sluice);

            Assert.IsFalse(Emergency.Powered);
            AssertCard(Blue, false);
            AssertCard(Red, false);
            Assert.IsTrue(target.gameObject.activeInHierarchy);
            Assert.IsFalse(target.IsStolen);

            yield return CatchInCorridor();
            yield return Continue(2, RoomId.Med_Sluice);
            AssertItemEvents(0);
        }

        [UnityTest]
        public IEnumerator BlueCardRestoresEarlierPowerAndRollsBackRedCardTerminalAndGate()
        {
            TogglePower();
            Assert.IsTrue(Emergency.Powered);
            TakeCard(Blue);
            TakeCard(Red);
            var terminal = Object.FindAnyObjectByType<UnlockTerminal>();
            terminal.Interact(Player);
            Assert.IsTrue(terminal.IsUnlocked);
            yield return SolveGate();
            TogglePower();
            Assert.IsFalse(Emergency.Powered);

            yield return CatchInCorridor();
            yield return Continue(1, RoomId.Med_Doctor);
            AssertCard(Blue, true);
            AssertCard(Red, false);
            Assert.IsTrue(Emergency.Powered, "Аварийный контур включили до получения К1.");
            Assert.IsFalse(Object.FindAnyObjectByType<UnlockTerminal>().IsUnlocked);
            Assert.IsFalse(Object.FindAnyObjectByType<CodePanel>().IsSolved);
            Assert.IsTrue(Gate.RequiresKey);
            Assert.IsFalse(target.IsStolen);
            AssertItemEvents(0, Blue, Red);

            TakeCard(Red);
            AssertItemEvents(0, Blue, Red, Red);
        }

        [UnityTest]
        public IEnumerator CheckpointRestoresBottleAndRemovesItsShards()
        {
            TakeCard(Blue);
            var bottle = GameObject.Find("Bottle_1").GetComponent<ThrowableItem>();
            Vector3 originalPosition = bottle.transform.position;
            var originalParent = bottle.transform.parent.name;
            bottle.transform.position = new Vector3(5, 1.4f, 5);
            Physics.SyncTransforms();
            bottle.Throw(Vector3.down * 4);
            yield return Until(() => !bottle.gameObject.activeSelf, "Бутылка должна разбиться.");
            Assert.IsNotNull(Object.FindAnyObjectByType<BrokenGlass>());

            yield return CatchInCorridor();
            yield return Continue(1, RoomId.Med_Doctor);
            var restored = GameObject.Find("Bottle_1").GetComponent<ThrowableItem>();
            Assert.IsTrue(restored.ItemCollider.enabled);
            Assert.AreEqual(originalParent, restored.transform.parent.name);
            Assert.Less(Vector3.Distance(originalPosition, restored.transform.position), 0.15f);
            Assert.IsNull(Object.FindAnyObjectByType<BrokenGlass>());
        }

        [UnityTest]
        public IEnumerator TheftRestoresVaultWithOpenPassageAndPlayerCanWinAtExit()
        {
            TakeCard(Blue);
            TakeCard(Red);
            yield return SolveGate();
            MovePlayer(target.transform.position + Vector3.back);
            target.Interact(Player);
            Assert.IsTrue(target.IsStolen);
            AssertItemEvents(1, Blue, Red);

            yield return CatchInCorridor();
            yield return Continue(1, RoomId.Med_Vault);
            AssertCard(Blue, true);
            AssertCard(Red, true);
            Assert.IsTrue(target.IsStolen);
            Assert.IsFalse(target.gameObject.activeInHierarchy);
            Assert.IsTrue(Object.FindAnyObjectByType<CodePanel>().IsSolved);
            Assert.IsFalse(Gate.RequiresKey);
            AssertItemEvents(1, Blue, Red);

            int wins = 0;
            var exit = Object.FindAnyObjectByType<ExitZone>();
            exit.Reached += () => wins++;
            MovePlayer(exit.GetComponent<BoxCollider>().bounds.center);
            yield return Until(() => wins > 0, "Вход в стартовый шлюз с восстановленным предметом должен дать победу.");
            Assert.AreEqual(1, wins);
            AssertItemEvents(1, Blue, Red);
        }

        [UnityTest]
        public IEnumerator GlassAndWallBlockCaptureAtCloseRangeDuringChase()
        {
            var glass = GameObject.Find("Glass_18_16").GetComponent<BoxCollider>();
            Vector3 pane = glass.bounds.center;
            pane.y = 0.06f;
            GuardAgent guard = PositionGuard("S1_G3_Corridor", pane + Vector3.forward * 0.68f, Vector3.back);
            MovePlayer(pane + Vector3.back * 0.65f);
            yield return Until(() => guard.IsChasing, "Охранник должен увидеть игрока сквозь бронестекло.");
            AssertCloseButBlocked(guard, glass);

            var wall = GameObject.Find("Wall_14_24").GetComponent<BoxCollider>();
            Vector3 edge = wall.bounds.center;
            edge.y = 0.06f;
            PositionGuard(guard.name, edge + Vector3.back * 0.68f, Vector3.forward);
            MovePlayer(edge + Vector3.forward * 0.65f);
            // Проверяем до следующего опроса зрения, пока охранник ещё в погоне.
            AssertCloseButBlocked(guard, wall);
            Assert.AreEqual(0, catches);
            Assert.AreEqual(0, session.CatchCount);
        }

        private void AssertCloseButBlocked(GuardAgent guard, Collider obstacle)
        {
            Assert.IsTrue(guard.IsChasing);
            Vector3 from = guard.transform.position + Vector3.up;
            Vector3 to = Player.GetComponent<CharacterController>().bounds.center;
            Assert.IsTrue(obstacle.Raycast(new Ray(from, to - from), out _, Vector3.Distance(from, to)));
            Assert.Less(Vector3.Distance(guard.transform.position, Player.transform.position), 1.5f);
            Assert.IsFalse(session.TryCatch(guard), obstacle.name);
            Assert.IsFalse(session.IsCaught);
        }

        private IEnumerator CatchInCorridor()
        {
            var spot = new Vector3(15f, 0.06f, 20f);
            GuardAgent guard = PositionGuard("S1_G3_Corridor", spot, Vector3.right);
            MovePlayer(spot + Vector3.right * 3f);
            yield return Until(() => guard.IsChasing, "Охранник должен заметить игрока в центральном коридоре.");
            Assert.IsFalse(session.IsCaught);
            var stunner = guard.GetComponent<GuardStunner>();
            var hand = guard.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            Assert.AreSame(hand, stunner.Device.parent, "Во время погони шокер должен быть в правой кисти.");
            MovePlayer(guard.transform.position + Vector3.right * 1.1f);
            yield return Until(() => session.IsCaught, "Контакт во время погони должен вызвать поимку.");
        }

        private static GuardAgent PositionGuard(string name, Vector3 point, Vector3 forward)
        {
            var guard = Object.FindObjectsByType<GuardAgent>().Single(g => g.name == name);
            var agent = guard.GetComponent<NavMeshAgent>();
            Assert.IsTrue(agent.Warp(point), $"Не удалось поставить {name} на NavMesh.");
            agent.isStopped = true;
            agent.updateRotation = false;
            guard.transform.rotation = Quaternion.LookRotation(forward);
            Physics.SyncTransforms();
            return guard;
        }

        private IEnumerator Continue(int expectedCatches, RoomId room)
        {
            Assert.IsTrue(session.IsCaught);
            Assert.AreEqual(expectedCatches, catches);
            Assert.AreEqual(expectedCatches, session.CatchCount);
            Assert.AreEqual(0f, Time.timeScale);
            Scene previous = session.gameObject.scene;
            session.ContinueFromCheckpoint();
            yield return Until(() => SceneManager.GetActiveScene().path == ScenePath &&
                SceneManager.GetActiveScene().handle != previous.handle && session == null,
                "Продолжение должно перезагрузить сцену космической станции.", 90f);
            yield return null;
            session = Object.FindAnyObjectByType<StationCheckpointSession>();
            Assert.IsNotNull(session);
            Assert.AreEqual(session.gameObject.scene, inventory.gameObject.scene);
            Assert.IsFalse(session.IsCaught);
            Assert.AreEqual(expectedCatches, session.CatchCount);
            Assert.AreEqual(expectedCatches, catches);
            Assert.AreEqual(1f, Time.timeScale);
            var zone = Object.FindObjectsByType<RoomZone>().Single(z => z.Room == room);
            Assert.IsTrue(zone.GetComponent<BoxCollider>().bounds.Contains(Player.GetComponent<CharacterController>().bounds.center),
                $"После восстановления игрок должен находиться в комнате {room}.");
            Assert.AreEqual(1f, Player.GetComponent<PlayerMovement>().StaminaFraction);
            var guards = Object.FindObjectsByType<GuardAgent>();
            Assert.IsNotEmpty(guards);
            Assert.IsTrue(guards.All(g => !g.IsChasing && !g.IsSearching), "Погоня и обыск должны завершиться.");
        }

        private IEnumerator SolveGate()
        {
            var panel = Object.FindAnyObjectByType<CodePanel>();
            Vector3 near = panel.transform.position + Vector3.back;
            near.y = 0.06f;
            MovePlayer(near);
            panel.Interact(Player);
            yield return Until(() => panel.IsSolved, "Игрок остался у панели, шлюз Д2 должен открыться.");
            Assert.IsFalse(Gate.RequiresKey);
        }

        private void TogglePower() => GameObject.Find("S1_Switch_Emergency").GetComponent<LightSwitch>().Interact(Player);

        private void TakeCard(string id)
        {
            Card(id).Interact(Player);
            AssertCard(id, true);
        }

        private static KeyCardItem Card(string id) =>
            Object.FindObjectsByType<KeyCardItem>(FindObjectsInactive.Include).Single(c => c.KeyId == id);

        private void AssertCard(string id, bool taken)
        {
            Assert.AreEqual(taken, inventory.HasKey(id), id);
            Assert.AreEqual(!taken, Card(id).gameObject.activeInHierarchy, id);
        }

        private void AssertItemEvents(int expectedThefts, params string[] expectedKeys)
        {
            CollectionAssert.AreEqual(expectedKeys, keysAdded);
            CollectionAssert.AreEqual(expectedKeys, cardsCollected);
            Assert.AreEqual(expectedThefts, thefts);
        }

        private void MovePlayer(Vector3 point)
        {
            var controller = Player.GetComponent<CharacterController>();
            controller.enabled = false;
            Player.transform.position = point;
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        private static IEnumerator Until(Func<bool> ready, string message, float seconds = 15f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(ready(), message);
        }
    }
}
#endif
