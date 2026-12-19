using System;
using MyTestDip.AI.Behaviors;
using MyTestDip.Level;
using MyTestDip.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace MyTestDip.UI
{
    public sealed class StationCheckpointSession : MonoBehaviour
    {
        private const string StationScene = "Assets/_Project/Scenes/Levels/Sector1_Main.unity";

        // Свободные места у пола в кабинете врача и в хранилище космической станции.
        private static readonly Vector3 DoctorSpawn = new Vector3(63f, 0.06f, 10f);
        private static readonly Vector3 VaultSpawn = new Vector3(45f, 0.06f, 58f);

        // На время перезагрузки храним данные вне сцены.
        private sealed class Checkpoint
        {
            public StationProgress Progress;
            public Vector3 Position;
            public Quaternion Rotation;
            public int CatchCount;
            public float ResumeSpeed;
        }

        private static Checkpoint restoring;
        private Checkpoint checkpoint;
        private CharacterController player;
        private StealableItem target;
        private ExitZone exit;
        private float timeBeforeCatch;
        private bool won;
        private bool loading;

        public static event Action Caught;
        public bool IsCaught { get; private set; }
        public int CatchCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            restoring = null;
            Caught = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != StationScene)
                return;

            var root = new GameObject("Контрольная точка станции");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<StationCheckpointSession>().Begin(scene);
        }

        private void Begin(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent(out PlayerInventory inventory))
                    player = inventory.GetComponent<CharacterController>();
                if (target == null)
                    target = root.GetComponentInChildren<StealableItem>(true);
                if (exit == null)
                    exit = root.GetComponentInChildren<ExitZone>(true);
            }

            if (player == null || target == null || exit == null)
            {
                Debug.LogError("Для контрольных точек станции нужны игрок, цель кражи и выход.");
                return;
            }

            if (restoring == null)
                Save(player.transform.position, player.transform.rotation);
            else
                Restore(scene);

            KeyCardItem.Collected += OnCardCollected;
            target.Stolen += OnTargetStolen;
            exit.Reached += OnExit;
            GuardAgent.CaptureContact += OnGuardContact;
        }

        private void OnDestroy()
        {
            KeyCardItem.Collected -= OnCardCollected;
            if (target != null) target.Stolen -= OnTargetStolen;
            if (exit != null) exit.Reached -= OnExit;
            GuardAgent.CaptureContact -= OnGuardContact;
            if (IsCaught)
                Time.timeScale = timeBeforeCatch;
        }

        private void OnCardCollected(KeyCardItem card)
        {
            if (!IsCaught && !won && card.gameObject.scene == gameObject.scene && card.IsBlueCheckpoint)
                Save(DoctorSpawn, Quaternion.LookRotation(Vector3.forward));
        }

        private void OnTargetStolen()
        {
            if (!IsCaught && !won)
                Save(VaultSpawn, Quaternion.LookRotation(Vector3.back));
        }

        private void OnExit() => won = true;

        private void Save(Vector3 position, Quaternion rotation)
        {
            checkpoint = new Checkpoint
            {
                Progress = StationProgress.Capture(gameObject.scene),
                Position = position,
                Rotation = rotation
            };
        }

        private void OnGuardContact(GuardAgent guard) => TryCatch(guard);

        public bool TryCatch(GuardAgent guard)
        {
            if (IsCaught || won || checkpoint == null || guard == null ||
                guard.gameObject.scene != gameObject.scene || !guard.CanCapture())
                return false;

            IsCaught = true;
            CatchCount++;
            timeBeforeCatch = Time.timeScale;
            Time.timeScale = 0f;
            StopPlayerInput();
            Camera camera = player.GetComponentInChildren<Camera>();
            CaughtOverlay.Show(guard, camera != null ? camera.transform : null, ContinueFromCheckpoint, RestartStation);
            Caught?.Invoke();
            return true;
        }

        private void StopPlayerInput()
        {
            player.GetComponent<PlayerMovement>().enabled = false;
            player.GetComponent<PlayerLook>().enabled = false;
            player.GetComponent<PlayerCrouch>().enabled = false;
            player.GetComponent<PlayerInteractor>().enabled = false;
            player.GetComponentInChildren<PlayerHands>().enabled = false;
            player.GetComponent<Crosshair>().enabled = false;
        }

        public void ContinueFromCheckpoint() => LoadStation(true);

        private void RestartStation() => LoadStation(false);

        private void LoadStation(bool fromCheckpoint)
        {
            if (!IsCaught || loading)
                return;
            loading = true;
            if (fromCheckpoint)
            {
                checkpoint.CatchCount = CatchCount;
                checkpoint.ResumeSpeed = timeBeforeCatch;
                restoring = checkpoint;
            }
            Scene scene = gameObject.scene;
            try
            {
                if (scene.buildIndex >= 0 && SceneManager.LoadSceneAsync(scene.buildIndex, LoadSceneMode.Single) != null)
                    return;
#if UNITY_EDITOR
                if (scene.buildIndex < 0 && EditorSceneManager.LoadSceneAsyncInPlayMode(scene.path,
                        new LoadSceneParameters(LoadSceneMode.Single)) != null)
                    return;
#endif
                Debug.LogError("Не удалось загрузить сцену для возврата к контрольной точке.");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            restoring = null;
            loading = false;
            CaughtOverlay.Show(null, null, ContinueFromCheckpoint, RestartStation);
        }

        private void Restore(Scene scene)
        {
            checkpoint = restoring;
            restoring = null;
            CatchCount = checkpoint.CatchCount;
            checkpoint.Progress.Restore(scene);
            player.enabled = false;
            player.transform.SetPositionAndRotation(checkpoint.Position, checkpoint.Rotation);
            player.enabled = true;
            Physics.SyncTransforms();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Time.timeScale = checkpoint.ResumeSpeed;
        }
    }
}
